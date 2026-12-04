using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// Works out, every <see cref="PassTicks"/>, which of the map's regions have air people keep out of (<see cref="BadAir"/>): smoke averaged
/// over each region, from Combat Extended's clouds or the game's gas grid, and the room's carbon monoxide. It looks only at rooms that
/// hold carbon monoxide and at the smoke clouds there are, so a map with neither costs two counts. Derived state: nothing is saved.
/// </summary>
public sealed class MapComponent_PhobosBadAir : MapComponent
{
    const int PassTicks = 120;
    /// <summary>A room with less carbon monoxide than this has had no fire worth looking at for the game's smoke.</summary>
    const float TraceCarbonMonoxide = 0.01f;

    static readonly List<MapComponent_PhobosBadAir> withBadAir = new();
    static readonly Dictionary<Region, float> smokeSum = new();
    static readonly List<(Room room, float share)> rooms = new();

    readonly Game? game;
    Dictionary<Region, BadAirReading> here = new();
    readonly List<(Room room, IntVec3 cell)> seenRooms = new();

    public MapComponent_PhobosBadAir(Map map) : base(map)
    {
        game = Current.Game;
        // A game loaded over another never says goodbye to its maps.
        if (withBadAir.RemoveAll(other => other.game != game) > 0) Publish();
    }

    public static MapComponent_PhobosBadAir? For(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosBadAir>(map);

    /// <summary>Whether this map has any bad air now.</summary>
    public bool HasBadAir => here.Count > 0;

    /// <summary>The rooms with bad air the player can see, each with a cell in it, for the alert.</summary>
    public IReadOnlyList<(Room room, IntVec3 cell)> SeenRooms => seenRooms;

    public override void MapComponentTick()
    {
        if ((Find.TickManager.TicksGame + map.uniqueID) % PassTicks == 0) Recompute();
    }

    public override void MapRemoved()
    {
        here = new Dictionary<Region, BadAirReading>();
        seenRooms.Clear();
        if (withBadAir.Remove(this)) Publish();
    }

    void Recompute()
    {
        Dictionary<Region, BadAirReading>? now = FrameworkMod.Settings.keepOutOfBadAir ? Read() : null;
        smokeSum.Clear();
        rooms.Clear();
        if (now == null && here.Count == 0) return;
        now ??= new Dictionary<Region, BadAirReading>();
        bool changed = now.Count != here.Count;
        if (!changed)
        {
            foreach (Region region in now.Keys)
            {
                if (here.ContainsKey(region)) continue;
                changed = true;
                break;
            }
        }
        here = now;
        withBadAir.Remove(this);
        if (here.Count > 0) withBadAir.Add(this);
        NameRooms();
        Publish();
        // The game remembers which places each pawn can get to; that answer has just changed.
        if (changed) map.reachability.ClearCache();
    }

    /// <summary>The regions at or over a limit now, or null when there are none.</summary>
    Dictionary<Region, BadAirReading>? Read()
    {
        PhobosGasRulesDef rules = PhobosGasRulesDef.Current;
        bool ceSmoke = PhobosGases.UsesCombatExtendedSmoke;
        bool smokeHarms = ceSmoke || BadAir.SmokeHarms?.Invoke() == true;
        bool gasHarms = BadAir.CarbonMonoxideHarms?.Invoke() == true;
        if (rules.fireCarbonMonoxideGas is { } gas && (gasHarms || (smokeHarms && !ceSmoke)))
            MapComponent_PhobosRoomGases.For(map)?.RoomsHolding(gas, TraceCarbonMonoxide, rooms);
        if (ceSmoke) SumClouds();
        else if (smokeHarms) SumGrid();
        Dictionary<Region, BadAirReading>? bad = null;
        foreach (KeyValuePair<Region, float> pair in smokeSum)
        {
            float smoke = pair.Value / pair.Key.CellCount;
            if (smoke >= rules.keepOutSmoke) (bad ??= new Dictionary<Region, BadAirReading>())[pair.Key] = new BadAirReading(smoke, 0f);
        }
        if (!gasHarms) return bad;
        foreach ((Room room, float share) in rooms)
        {
            if (share < rules.keepOutCarbonMonoxide) continue;
            bad ??= new Dictionary<Region, BadAirReading>();
            foreach (Region region in room.Regions)
            {
                bad.TryGetValue(region, out BadAirReading reading);
                bad[region] = new BadAirReading(reading.Smoke, share);
            }
        }
        return bad;
    }

    void SumClouds()
    {
        ThingDef? def = CombatExtendedSmokeCarrier.SmokeDef;
        if (def == null) return;
        List<Thing> clouds = map.listerThings.ThingsOfDef(def);
        for (int i = 0; i < clouds.Count; i++)
        {
            Region? region = clouds[i].Spawned ? clouds[i].Position.GetRegion(map) : null;
            if (region == null) continue;
            smokeSum.TryGetValue(region, out float sum);
            smokeSum[region] = sum + CombatExtendedSmokeCarrier.ShareOf(clouds[i]);
        }
    }

    /// <summary>The game's own smoke, only in rooms a fire has put carbon monoxide into: a smoke grenade is cover, not a fire.</summary>
    void SumGrid()
    {
        foreach ((Room room, float _) in rooms)
        {
            foreach (Region region in room.Regions)
            {
                float sum = 0f;
                foreach (IntVec3 cell in region.Cells) sum += PhobosGases.Density(cell, map, GasKind.Smoke);
                if (sum > 0f) smokeSum[region] = sum;
            }
        }
    }

    void NameRooms()
    {
        seenRooms.Clear();
        foreach (Region region in here.Keys)
        {
            if (!region.valid || region.IsDoorway || region.Room is not { } room || seenRooms.Exists(seen => seen.room == room)) continue;
            IntVec3 cell = region.AnyCell;
            if (cell.IsValid && !cell.Fogged(map)) seenRooms.Add((room, cell));
        }
    }

    static void Publish()
    {
        if (withBadAir.Count == 0)
        {
            BadAir.Replace(null);
            return;
        }
        if (withBadAir.Count == 1)
        {
            BadAir.Replace(withBadAir[0].here);
            return;
        }
        var all = new Dictionary<Region, BadAirReading>();
        foreach (MapComponent_PhobosBadAir comp in withBadAir)
        {
            foreach (KeyValuePair<Region, BadAirReading> pair in comp.here) all[pair.Key] = pair.Value;
        }
        BadAir.Replace(all);
    }
}
