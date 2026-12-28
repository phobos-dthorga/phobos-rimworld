using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// What a plant can do to a sealed room (Framework 0.832.0; docs/development/strategic-submarine-plant.md, SP22 to SP27, the hub's SB27): batteries
/// on charge give off hydrogen, a running burner takes it and carbon monoxide out, the room's hydrogen is watched against the point where it can
/// catch, and at that point a spark in the room (a running machine or a fire) sets it off. Only on a map told to be a sealed room
/// (<see cref="SealedRooms.Is"/>: one laid out from a hull plan); on any other map it costs one look-up a rare tick. Every step follows from what is in the room,
/// never a roll. Leaking and burning need no setting in RimWorld (the owner, 16 Dec 2026), so it has none.
/// </summary>
/// <summary>
/// Which open maps are sealed rooms (Framework 0.954.0, slice fh-s2.2): nothing leaks in or out of one, so its gases stay until something takes
/// them out, and the hydrogen of batteries on charge gathers. Whoever lays a room out tells it here as the room opens and after a load, and
/// again as it closes (the vehicle part's <c>HullMaps</c>, for a room laid out from a hull plan), so the core's gases never name that part. Not
/// saved. With nothing told, every map is an ordinary one, and this costs one look-up of an empty set.
/// </summary>
public static class SealedRooms
{
    static readonly HashSet<Map> maps = new();
    static Game? mapsOf;

    /// <summary>This map is a sealed room now.</summary>
    public static void Note(Map map)
    {
        // Another game's rooms are let go (Framework 0.958.3): a room open when a save was left kept its whole map alive for the session.
        if (mapsOf != Current.Game)
        {
            maps.Clear();
            mapsOf = Current.Game;
        }
        maps.Add(map);
    }

    /// <summary>This map is one no more (it closed, or was removed).</summary>
    public static void Forget(Map map) => maps.Remove(map);

    /// <summary>Whether a map is a sealed room.</summary>
    public static bool Is(Map? map) => map != null && maps.Count > 0 && maps.Contains(map);

    /// <summary>Every sealed room open now, for the alert.</summary>
    public static IEnumerable<Map> Maps => maps;
}

public sealed class MapComponent_PhobosSealedHazards : MapComponent
{
    /// <summary>A rare tick, 250 ticks: a tenth of an in-game hour.</summary>
    const int PassTicks = GenTicks.TickRareInterval;

    const double HoursPerPass = PassTicks / (double)GenDate.TicksPerHour;

    /// <summary>Each battery's charge at the last pass, watt-days, to see what went in since. Worked out again after a load: not saved.</summary>
    readonly Dictionary<int, float> lastStored = new();

    /// <summary>Each room's share of the point where its hydrogen catches, at the last pass: for the monitor and the alert. Not saved.</summary>
    readonly Dictionary<Room, float> shares = new();

    readonly Dictionary<Room, double> gramsAdded = new();
    readonly Dictionary<Room, int> burners = new();
    readonly HashSet<Room> sparks = new();

    public MapComponent_PhobosSealedHazards(Map map) : base(map) { }

    public static MapComponent_PhobosSealedHazards? For(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosSealedHazards>(map);

    /// <summary>The framework's battery hydrogen. Null if the Def is missing.</summary>
    public static PhobosGasDef? Hydrogen => DefDatabase<PhobosGasDef>.GetNamedSilentFail("PhobosGas_BatteryHydrogen");

    /// <summary>The highest share of the point where it catches in any room of this map at the last pass, and where.</summary>
    public (float Share, IntVec3 Cell) Worst
    {
        get
        {
            float worst = 0f;
            IntVec3 at = IntVec3.Invalid;
            foreach (KeyValuePair<Room, float> pair in shares)
            {
                if (pair.Value <= worst || pair.Key.Dereferenced || pair.Key.CellCount == 0) continue;
                worst = pair.Value;
                at = AnyCell(pair.Key);
            }
            return (worst, at);
        }
    }

    public override void MapComponentTick()
    {
        if ((Find.TickManager.TicksGame + map.uniqueID) % PassTicks != 0) return;
        if (!SealedRooms.Is(map))
        {
            if (lastStored.Count > 0 || shares.Count > 0)
            {
                lastStored.Clear();
                shares.Clear();
            }
            return;
        }
        if (Hydrogen is not { } hydrogen || MapComponent_PhobosRoomGases.For(map) is not { } gases) return;
        Look(hydrogen, gases);
    }

    void Look(PhobosGasDef hydrogen, MapComponent_PhobosRoomGases gases)
    {
        gramsAdded.Clear();
        burners.Clear();
        sparks.Clear();
        seenBatteries.Clear();
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
        {
            Room? room = building.GetRoom();
            if (room == null) continue;
            if (building.TryGetComp<CompPowerBattery>() is { } battery)
            {
                float stored = battery.StoredEnergy;
                if (lastStored.TryGetValue(building.thingIDNumber, out float was) && stored > was)
                {
                    // The game's charge is in watt-days; what went in since the last pass makes hydrogen by how full the battery is now.
                    double grams = SealedHazardRule.HydrogenGrams((stored - was) * 24.0, battery.StoredEnergyPct);
                    if (grams > 0) gramsAdded[room] = (gramsAdded.TryGetValue(room, out double g) ? g : 0) + grams;
                }
                lastStored[building.thingIDNumber] = stored;
                seenBatteries.Add(building.thingIDNumber);
                continue;
            }
            if (building.TryGetComp<CompPhobosAirPlant>() is { Props.kind: AirPlantKind.Burner } burner)
            {
                if (burner.Running) burners[room] = (burners.TryGetValue(room, out int n) ? n : 0) + 1;
                continue;
            }
            // A spark: any machine drawing power and switched on. A burner burns without a flame [A], so it is not one.
            if (building.TryGetComp<CompPowerTrader>() is { PowerOn: true } power && power.PowerOutput < 0f) sparks.Add(room);
        }
        foreach (Thing fire in map.listerThings.ThingsOfDef(ThingDefOf.Fire))
            if (fire.GetRoom() is { } room) sparks.Add(room);

        foreach (KeyValuePair<Room, double> pair in gramsAdded)
            gases.AddGas(AnyCell(pair.Key), hydrogen, (float)GasMassRule.CellsFromGrams(pair.Value, hydrogen.molarMassGramsPerMole, hydrogen.ppmAtFullConcentration));
        foreach (KeyValuePair<Room, int> pair in burners) Burn(pair.Key, pair.Value, hydrogen, gases);

        shares.Clear();
        var holding = new List<(Room room, float share)>();
        gases.RoomsHolding(hydrogen, 0.01f, holding);
        foreach ((Room room, float share) in holding)
        {
            shares[room] = share;
            HydrogenLevel level = SealedHazardRule.Level(share);
            if (level != HydrogenLevel.Clear && Seen.Wants("plant.hydrogen", null, level.ToString()))
                Seen.Note("plant.hydrogen", null, $"{share:P0} of the point it catches", level.ToString(), new[] { new KeyValuePair<string, double>("share", share) });
            if (SealedHazardRule.Ignites(share, sparks.Contains(room))) Catch(room, share, hydrogen, gases);
        }
        // Batteries taken down or gone are forgotten.
        if (lastStored.Count > seenBatteries.Count)
            foreach (int id in lastStored.Keys.Where(id => !seenBatteries.Contains(id)).ToList()) lastStored.Remove(id);
    }

    /// <summary>The batteries seen this pass. Not saved.</summary>
    readonly HashSet<int> seenBatteries = new();

    /// <summary>A cell of the room, for the gas engine's calls by cell.</summary>
    static IntVec3 AnyCell(Room room) => room.Cells.FirstOrDefault();

    /// <summary>A room's running burners take hydrogen and carbon monoxide out (SP24).</summary>
    void Burn(Room room, int count, PhobosGasDef hydrogen, MapComponent_PhobosRoomGases gases)
    {
        (double h2, double co) = SealedHazardRule.BurnersTake(count, HoursPerPass);
        Take(room, hydrogen, h2, gases);
        if (PhobosGasRulesDef.Current.fireCarbonMonoxideGas is { } monoxide) Take(room, monoxide, co, gases);
        if (Seen.Wants("plant.burner-took", null)) Seen.Note("plant.burner-took", null, $"{count} burner(s) in a room of {room.CellCount} cells");
    }

    static void Take(Room room, PhobosGasDef gas, double grams, MapComponent_PhobosRoomGases gases)
    {
        float share = gases.Concentration(AnyCell(room), gas);
        if (share <= 0f || gas.molarMassGramsPerMole <= 0f) return;
        double held = share * room.CellCount;
        double taken = GasMassRule.CellsFromGrams(grams, gas.molarMassGramsPerMole, gas.ppmAtFullConcentration);
        gases.Scale(room, gas, (float)SealedHazardRule.Kept(held, taken));
    }

    /// <summary>It catches (SP26): a burst of flame from the room's middle, as far as the gas reached, and the gas is gone. A letter says why.</summary>
    void Catch(Room room, float share, PhobosGasDef hydrogen, MapComponent_PhobosRoomGases gases)
    {
        double held = share * room.CellCount;
        IntVec3 middle = room.ExtentsClose.CenterCell;
        IntVec3 centre = middle.GetRoom(map) == room && middle.Standable(map) ? middle : room.Cells.FirstOrFallback(c => c.Standable(map), AnyCell(room));
        float reach = (float)SealedHazardRule.Reach(held);
        gases.Scale(room, hydrogen, 0f);
        shares.Remove(room);
        GenExplosion.DoExplosion(centre, map, reach, DamageDefOf.Flame, null);
        Find.LetterStack.ReceiveLetter("PhobosSealedHazards_CaughtLabel".Translate(), "PhobosSealedHazards_CaughtText".Translate(),
            LetterDefOf.NegativeEvent, new TargetInfo(centre, map));
        if (Seen.Wants("plant.hydrogen-caught", null))
            Seen.Note("plant.hydrogen-caught", null, $"reach {reach:0.0} cells", null, new[] { new KeyValuePair<string, double>("reach", reach) });
    }
}

/// <summary>Hydrogen gathering in a sealed room (SP25): presentation only, read from what <see cref="MapComponent_PhobosSealedHazards"/> worked out.</summary>
public class Alert_PhobosHydrogen : Alert_Critical
{
    readonly List<GlobalTargetInfo> places = new();

    public Alert_PhobosHydrogen()
    {
        defaultLabel = "PhobosSealedHazards_Alert".Translate();
    }

    public override AlertReport GetReport()
    {
        places.Clear();
        foreach (Map map in SealedRooms.Maps)
        {
            if (map.Disposed || MapComponent_PhobosSealedHazards.For(map) is not { } hazards) continue;
            (float share, IntVec3 cell) = hazards.Worst;
            if (SealedHazardRule.Level(share) != HydrogenLevel.Clear && cell.IsValid) places.Add(new GlobalTargetInfo(cell, map));
        }
        return places.Count == 0 ? false : AlertReport.CulpritsAre(places);
    }

    public override TaggedString GetExplanation() => "PhobosSealedHazards_AlertDesc".Translate();
}
