using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A kind of vessel the world's factions keep (Framework 0.804.0; docs/development/strategic-submarine-other-boats.md, slice sub-s11): which vehicle,
/// who keeps one, how long one lost takes to replace, and how her maker's yard grades her. A mod adds a kind in XML; D'thorga Submarines ships one,
/// the strategic submarine's sister. Every figure is authored [A].
/// </summary>
public class PhobosFactionVesselDef : Def
{
    /// <summary>The vehicle a faction keeps.</summary>
    public VehicleDef vehicle = null!;
    /// <summary>The least tech a faction needs to keep one: industrial by the owner's answer to card sh-sister-sails, so never tribes.</summary>
    public TechLevel leastTechLevel = TechLevel.Industrial;
    /// <summary>Days for a faction to build another once one is lost or taken.</summary>
    public float buildDays = 120f;
    /// <summary>Decibels of quiet for each tech step of her maker above the least, up to <see cref="mostTechSteps"/>.</summary>
    public float quietPerTechStep = 2f;
    public int mostTechSteps = 2;
    /// <summary>Decibels of quiet she gains when every town of her maker is in a boom, and loses when every one is in hard times.</summary>
    public float quietForFortune = 3f;
    /// <summary>Cells of open water she keeps round her at her berth.</summary>
    public int berthMargin = 1;

    public int BuildTicks => (int)(buildDays * GenDate.TicksPerDay);
    public VesselGradeFigures Grade => new(quietPerTechStep, mostTechSteps, quietForFortune);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (vehicle == null) yield return "names no vehicle";
        else if (HullRooms.HasRooms(vehicle) is false) yield return $"vehicle {vehicle.defName} has no hull rooms, so her yard's grade would reach nothing";
        if (buildDays < 0) yield return "buildDays is below 0";
    }
}

/// <summary>
/// Where a faction's vessel is: at her home town, taken by another faction, lost, or sold (Submarines 0.42.0; SO23 in
/// docs/development/strategic-submarine-order.md). Saved by name: add at the end only. Any but <see cref="Home"/> has her faction build another.
/// </summary>
public enum FactionVesselState
{
    Home,
    Taken,
    Lost,
    Sold,
}

/// <summary>
/// One faction's vessel of one kind, as a ledger on the world map (SB7): never a map until someone comes to her town. Saved by Def names and IDs, so
/// a kind, a vehicle or a town that is gone leaves nothing to resolve. Keys are stable: never rename them.
/// </summary>
public sealed class PhobosFactionVessel : IExposable
{
    public string kind = "";
    public Faction faction = null!;
    /// <summary>The world-object ID of her home town; -1 while the faction has no coast town.</summary>
    public int town = -1;
    public int built;
    /// <summary>Her maker's yard's grade, in decibels of quiet against her class (positive is quieter), fixed when she was built.</summary>
    public float quietDecibels;
    public FactionVesselState state;
    /// <summary>The tick she was lost or taken; -1 while she is home.</summary>
    public int endedAt = -1;

    public PhobosFactionVesselDef? Kind => DefDatabase<PhobosFactionVesselDef>.GetNamedSilentFail(kind);

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosVesselKind", "");
        Scribe_References.Look(ref faction, "PhobosVesselFaction");
        Scribe_Values.Look(ref town, "PhobosVesselTown", -1);
        Scribe_Values.Look(ref built, "PhobosVesselBuilt");
        Scribe_Values.Look(ref quietDecibels, "PhobosVesselQuiet");
        Scribe_Values.Look(ref state, "PhobosVesselState");
        Scribe_Values.Look(ref endedAt, "PhobosVesselEndedAt", -1);
    }
}

/// <summary>
/// The world's factions' vessels (Framework 0.804.0; docs/development/strategic-submarine-other-boats.md, slice sub-s11). Once a day, and when a game
/// loads: every faction that keeps a kind (<see cref="FactionVesselRule.Keeps"/>) has one, berthed at its largest coast town, built with her maker's
/// grade (<see cref="FactionVesselRule.QuietDecibels"/>) from its tech and its towns' fortunes; one lost or taken is replaced once the kind's build
/// days have passed. A faction that no longer keeps one (its last coast town gone) keeps her ledger with no town until it has one again.
/// <para>Cost: one pass a day over the factions and their towns; nothing per tick.</para>
/// </summary>
public class WorldComponent_PhobosFactionVessels : WorldComponent
{
    List<PhobosFactionVessel> vessels = new();

    static readonly Phobos.Framework.Persistence.KeptWorldPart<WorldComponent_PhobosFactionVessels> kept = new();

    /// <summary>The loaded world's, kept once found.</summary>
    public static WorldComponent_PhobosFactionVessels? Current => kept.Get();

    public IReadOnlyList<PhobosFactionVessel> Vessels => vessels;

    public WorldComponent_PhobosFactionVessels(World world) : base(world)
    {
    }

    public override void FinalizeInit(bool fromLoad)
    {
        base.FinalizeInit(fromLoad);
        Pass();
    }

    public override void WorldComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay == 777) Pass();
    }

    /// <summary>The vessel of this kind berthed at this town now, or null.</summary>
    public PhobosFactionVessel? AtHome(Settlement town, PhobosFactionVesselDef kind) =>
        vessels.FirstOrDefault(v => v.kind == kind.defName && v.state == FactionVesselState.Home && v.town == town.ID && v.faction == town.Faction);

    /// <summary>She is lost or taken: her faction starts building another.</summary>
    public void End(PhobosFactionVessel vessel, FactionVesselState how)
    {
        vessel.state = how;
        vessel.endedAt = Find.TickManager.TicksGame;
    }

    /// <summary>The daily pass: every faction that keeps a kind has one, at home or being replaced; homes follow the coast towns it holds.</summary>
    public void Pass()
    {
        if (Find.FactionManager == null || Find.WorldObjects == null) return;
        vessels.RemoveAll(v => v.faction == null || v.Kind == null);
        int now = Find.TickManager.TicksGame;
        List<Settlement> towns = Find.WorldObjects.Settlements;
        foreach (PhobosFactionVesselDef kind in DefDatabase<PhobosFactionVesselDef>.AllDefsListForReading)
        {
            if (kind.vehicle == null) continue;
            foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
            {
                List<Settlement> theirs = towns.Where(t => t.Faction == faction).ToList();
                var coast = theirs.Where(t => Find.World.CoastDirectionAt(t.Tile).IsValid).Select(t => (t.ID, TownKinds.Of(t)?.People ?? 0)).ToList();
                bool keeps = FactionVesselRule.Keeps((int)faction.def.techLevel, (int)kind.leastTechLevel, faction.IsPlayer, faction.Hidden,
                    faction.defeated, faction.def.humanlikeFaction, coast.Count > 0);
                PhobosFactionVessel? vessel = vessels.LastOrDefault(v => v.kind == kind.defName && v.faction == faction);
                if (vessel == null || (vessel.state != FactionVesselState.Home && FactionVesselRule.Rebuilt(vessel.endedAt, now, kind.BuildTicks)))
                {
                    if (!keeps) continue;
                    if (vessel != null) vessels.Remove(vessel);
                    vessel = Build(kind, faction, theirs, now);
                    vessels.Add(vessel);
                }
                if (vessel.state == FactionVesselState.Home) vessel.town = FactionVesselRule.Home(coast, vessel.town);
            }
        }
    }

    static PhobosFactionVessel Build(PhobosFactionVesselDef kind, Faction faction, List<Settlement> towns, int now)
    {
        int boom = 0, hard = 0;
        foreach (Settlement town in towns)
        {
            int verdict = TownFortunes.VerdictOf(town);
            if (verdict > 0) boom++;
            else if (verdict < 0) hard++;
        }
        double fortune = FactionVesselRule.Fortune(boom, hard, towns.Count);
        return new PhobosFactionVessel
        {
            kind = kind.defName,
            faction = faction,
            built = now,
            quietDecibels = (float)FactionVesselRule.QuietDecibels((int)faction.def.techLevel, (int)kind.leastTechLevel, fortune, kind.Grade),
            state = FactionVesselState.Home,
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref vessels, "PhobosFactionVessels", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) vessels ??= new List<PhobosFactionVessel>();
    }

    /// <summary>The ledger as lines, for the dev action.</summary>
    public string Describe()
    {
        var text = new StringBuilder();
        int now = Find.TickManager.TicksGame;
        foreach (PhobosFactionVessel v in vessels)
        {
            string town = Find.WorldObjects.Settlements.FirstOrDefault(t => t.ID == v.town)?.Label ?? "no coast town";
            text.Append($"{v.faction?.Name}: {v.kind}, {v.state}, at {town}, quiet {v.quietDecibels:+0.0;-0.0;0} dB, built {(now - v.built) / (float)GenDate.TicksPerDay:0.#} days ago");
            if (v.endedAt >= 0) text.Append($", ended {(now - v.endedAt) / (float)GenDate.TicksPerDay:0.#} days ago");
            text.AppendLine();
        }
        return text.Length == 0 ? "No faction keeps a vessel." : text.ToString();
    }
}

/// <summary>
/// A faction's vessel at her berth on its town's map (Framework 0.804.0; docs/development/strategic-submarine-other-boats.md, OB7 and OB8). On the
/// first tick of a young map of a town where one is home, she is set in the nearest water that takes her footprint (<see cref="BerthSpotRule"/>),
/// with no crew, her maker's grade on her. Then, every 250 ticks while she is here: taken by the player (Vehicle Framework's own claim, once no
/// armed enemy is left on the map) or anyone else, she is taken in the ledger; destroyed, she is lost. A town with no water that takes her has her
/// out at sea that day, and nothing is set.
/// <para>Cost: one flag a tick on every map; on a town's map with her, a look every 250 ticks; finding the berth, one pass over the map once.</para>
/// </summary>
public class MapComponent_PhobosVesselBerth : MapComponent
{
    bool looked;
    List<VehiclePawn> berthed = new();
    List<int> ledgerTowns = new();
    List<string> ledgerKinds = new();

    /// <summary>Set her only on a map this young (a save loaded in the middle of an attack never gets one).</summary>
    const int NewMapTicks = 2500;

    public MapComponent_PhobosVesselBerth(Map map) : base(map)
    {
    }

    public override void MapComponentTick()
    {
        if (!looked)
        {
            // The first tick after the map is made: never from a spawn setup (the sling's landing fault).
            looked = true;
            if (Find.TickManager.TicksGame - map.generationTick <= NewMapTicks) Berth();
            return;
        }
        if (berthed.Count == 0 || Find.TickManager.TicksGame % GenTicks.TickRareInterval != 0) return;
        Watch();
    }

    void Berth()
    {
        if (map.Parent is not Settlement { Faction: { } faction } town || faction.IsPlayer || WorldComponent_PhobosFactionVessels.Current is not { } ledger) return;
        foreach (PhobosFactionVesselDef kind in DefDatabase<PhobosFactionVesselDef>.AllDefsListForReading)
        {
            if (kind.vehicle == null || ledger.AtHome(town, kind) is not { } vessel) continue;
            if (Spot(kind) is not { } spot)
            {
                if (VehicleSystemsMod.VesselsLog.DebugEnabled) FactionVessels.Debug($"{faction.Name}'s {kind.vehicle.defName}: no water at {town.Label} takes her, so she is at sea");
                continue;
            }
            VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(kind.vehicle, faction);
            HullRooms.Of(vehicle)?.SetYard(faction, vessel.quietDecibels);
            Rot4 facing = spot.AlongX ? Rot4.East : Rot4.North;
            GenSpawn.Spawn(vehicle, new IntVec3(spot.CentreX, 0, spot.CentreZ), map, facing);
            // Framework 0.935.0 (YD17): she is as worn as a boat her age would be, between her patrols and her refits.
            HullUpkeep.AsKept(vehicle, (Find.TickManager.TicksGame - vessel.built) / (double)GenDate.TicksPerDay);
            berthed.Add(vehicle);
            ledgerTowns.Add(vessel.town);
            ledgerKinds.Add(kind.defName);
            if (Seen.Wants("vehicles.faction-vessel-berthed", vehicle))
                Seen.Note("vehicles.faction-vessel-berthed", vehicle, $"{faction.Name} at {town.Label}", null,
                    new[] { new KeyValuePair<string, double>("quietDecibels", vessel.quietDecibels) });
        }
    }

    /// <summary>The nearest open water to the map's middle (where the town stands) that takes her footprint, with her margin.</summary>
    BerthSpot? Spot(PhobosFactionVesselDef kind)
    {
        int width = map.Size.x, height = map.Size.z;
        var open = new bool[width * height];
        // Whether she may sail each kind of water, by Vehicle Framework's own terrain costs for her Def; asked once a kind.
        var sails = new Dictionary<TerrainDef, bool>();
        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                var cell = new IntVec3(x, 0, z);
                TerrainDef? terrain = cell.GetTerrain(map);
                if (terrain == null || !terrain.IsWater || terrain.bridge || map.terrainGrid.FoundationAt(cell) != null || cell.GetEdifice(map) != null) continue;
                if (!sails.TryGetValue(terrain, out bool may)) sails[terrain] = may = VehiclePathGrid.PassableTerrainCost(kind.vehicle, terrain, out _);
                open[z * width + x] = may;
            }
        }
        IntVec2 size = kind.vehicle.size;
        return BerthSpotRule.Nearest(open, width, height, size.x, size.z, map.Center.x, map.Center.z, kind.berthMargin);
    }

    void Watch()
    {
        if (WorldComponent_PhobosFactionVessels.Current is not { } ledger) return;
        for (int i = berthed.Count - 1; i >= 0; i--)
        {
            VehiclePawn vehicle = berthed[i];
            PhobosFactionVessel? vessel = ledger.Vessels.FirstOrDefault(v => v.state == FactionVesselState.Home && v.town == ledgerTowns[i] && v.kind == ledgerKinds[i]);
            bool gone = vehicle == null || vehicle.Destroyed;
            if (!gone && vessel != null && vehicle!.Faction == vessel.faction) continue;
            if (vessel != null)
            {
                ledger.End(vessel, gone ? FactionVesselState.Lost : FactionVesselState.Taken);
                if (!gone && vehicle!.Faction == Faction.OfPlayer)
                {
                    Messages.Message("PhobosFactionVessels_Taken".Translate(vessel.faction.Named("FACTION"), vehicle.LabelShort.Named("VEHICLE")), vehicle,
                        MessageTypeDefOf.PositiveEvent);
                    if (Seen.Wants("vehicles.faction-vessel-taken", vehicle)) Seen.Note("vehicles.faction-vessel-taken", vehicle, vessel.faction.Name);
                }
            }
            berthed.RemoveAt(i);
            ledgerTowns.RemoveAt(i);
            ledgerKinds.RemoveAt(i);
        }
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref looked, "PhobosVesselBerth_Looked");
        Scribe_Collections.Look(ref berthed, "PhobosVesselBerth_Vehicles", LookMode.Reference);
        Scribe_Collections.Look(ref ledgerTowns, "PhobosVesselBerth_Towns", LookMode.Value);
        Scribe_Collections.Look(ref ledgerKinds, "PhobosVesselBerth_Kinds", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        berthed ??= new List<VehiclePawn>();
        ledgerTowns ??= new List<int>();
        ledgerKinds ??= new List<string>();
        int count = System.Math.Min(berthed.Count, System.Math.Min(ledgerTowns.Count, ledgerKinds.Count));
        if (berthed.Count > count) berthed.RemoveRange(count, berthed.Count - count);
        if (ledgerTowns.Count > count) ledgerTowns.RemoveRange(count, ledgerTowns.Count - count);
        if (ledgerKinds.Count > count) ledgerKinds.RemoveRange(count, ledgerKinds.Count - count);
    }
}

/// <summary>The faction vessels' dev actions.</summary>
public static class FactionVessels
{
    static Phobos.Logging.PhobosLog Logger => VehicleSystemsMod.VesselsLog;

    internal static void Debug(string line) => Logger.Debug(line);

    /// <summary>Writes the ledger to the log after a pass.</summary>
    [DebugAction(DebugCategory.Name, "Faction vessels: list who keeps one", allowedGameStates = AllowedGameStates.Playing)]
    static void List()
    {
        if (WorldComponent_PhobosFactionVessels.Current is not { } ledger) return;
        ledger.Pass();
        Log.Message("[D'thorga Framework] Faction vessels:\n" + ledger.Describe());
    }
}
