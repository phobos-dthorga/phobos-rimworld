using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Defs;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The figures of way-finding (Framework 0.715.0; docs/development/way-finding.md, WF1 to WF5). One Def; the first loaded wins, so another mod
/// may patch these.
/// </summary>
public class PhobosWayFindingRulesDef : PhobosRulesDef
{
    /// <summary>The most pace a step loses: in full dark, on open ground, with nothing to steer by [authored: the aircraft's 15%].</summary>
    public float maxLoss = 0.15f;
    /// <summary>The share of that loss on ground with landmarks, hills and trees, rather than open ground (WF3; the owner's card, "the rest at half").</summary>
    public float landmarkShare = 0.5f;
    /// <summary>Open ground, which takes the whole loss (WF3) [authored].</summary>
    public List<BiomeDef> openGround = new();
    /// <summary>Days ground the colony crossed stays known unvisited (WF5; the owner's card, "fading after a year unvisited"): a game year.</summary>
    public int knownDays = GenDate.DaysPerYear;

    public static PhobosWayFindingRulesDef Current => Current<PhobosWayFindingRulesDef>();
}

/// <summary>
/// Way-finding (Framework 0.715.0; docs/development/way-finding.md, the owner's cards of 15 Dec 2026): a caravan of anyone's that steps across
/// a tile in the dark, with nothing to steer by, takes longer over the step (<see cref="WayRule"/>). Honest data only: the sun's glow at that
/// tile and hour (the game keeps no weather off a map, so darkness is the only poor visibility there), a road or river along the step, ground
/// the colony has crossed, and whatever a mod says makes a caravan sure of its way (<see cref="AddSureSource"/>: the pulsar clock, a beacon).
/// The loss is put on the cost of each step, so the game's arrival estimates count it too.
/// <para>Cost: each step, one sun-glow sum and a look along the tile's roads and rivers; in full day nothing more. A caravan's sure sources are
/// asked once a game hour (<see cref="TickCache{TKey,TValue}"/>).</para>
/// </summary>
public static class WayFinding
{
    static readonly List<Func<Caravan, bool>> sureSources = new();
    static readonly TickCache<int, bool> sure = new(GenDate.TicksPerHour, 256);

    public static bool On => FrameworkMod.Settings.travellersLoseWay;

    /// <summary>
    /// Adds a test that makes a caravan sure of its way wherever it goes (a radio fix, a beacon in reach). Asked at most once a game hour for
    /// each caravan, so it may cost a little. Added once, at start-up.
    /// </summary>
    public static void AddSureSource(Func<Caravan, bool> source)
    {
        if (source != null && !sureSources.Contains(source)) sureSources.Add(source);
    }

    /// <summary>Whether something a mod added makes this caravan sure of its way now.</summary>
    public static bool SureBySources(Caravan caravan) => sureSources.Count > 0 && sure.Get(caravan.ID, _ =>
    {
        foreach (Func<Caravan, bool> source in sureSources)
        {
            try
            {
                if (source(caravan)) return true;
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("A way-finding source failed for " + caravan.LabelCap + ": " + e.Message);
            }
        }
        return false;
    });

    /// <summary>Whether a step from <paramref name="start"/> to <paramref name="end"/> follows a road or a river.</summary>
    public static bool Followed(PlanetTile start, PlanetTile end) => Links(start, end) || Links(end, start);

    static bool Links(PlanetTile from, PlanetTile to)
    {
        if (Find.WorldGrid[from] is not SurfaceTile surface) return false;
        if (surface.Roads is { } roads)
            foreach (SurfaceTile.RoadLink road in roads)
                if (road.neighbor == to) return true;
        if (surface.Rivers is { } rivers)
            foreach (SurfaceTile.RiverLink river in rivers)
                if (river.neighbor == to) return true;
        return false;
    }

    /// <summary>
    /// The share of pace a step loses for not knowing the way: 0 with the setting off, by day, off the surface, along a road or river, on ground
    /// the colony knows (for the player's caravans), or for a caravan sure of its way.
    /// </summary>
    public static double LossShare(Caravan? caravan, Faction? faction, PlanetTile start, PlanetTile end, int ticksAbs)
    {
        if (!On || start == end || !end.Valid || Find.WorldGrid == null || end.LayerDef == null || end.LayerDef.isSpace) return 0;
        float glow = GenCelestial.CelestialSunGlow(end, ticksAbs);
        if (glow >= 1f) return 0;
        if (start.Valid && Followed(start, end)) return 0;
        if (faction != null && faction.IsPlayer && KnownGround.Current is { } known && known.Known(end)) return 0;
        if (caravan != null && SureBySources(caravan)) return 0;
        PhobosWayFindingRulesDef rules = PhobosWayFindingRulesDef.Current;
        BiomeDef? biome = Find.WorldGrid[end]?.PrimaryBiome;
        double ground = biome != null && rules.openGround.Contains(biome) ? 1 : rules.landmarkShare;
        return WayRule.LossShare(glow, 0, ground, rules.maxLoss);
    }

    /// <summary>A step's ticks with the loss put on; the same ticks when nothing is lost.</summary>
    public static int Ticks(int ticks, Caravan? caravan, Faction? faction, PlanetTile start, PlanetTile end, int? ticksAbs)
    {
        if (ticks <= 0 || !On) return ticks;
        double loss = LossShare(caravan, faction, start, end, ticksAbs ?? GenTicks.TicksAbs);
        if (loss <= 0) return ticks;
        if (caravan != null && caravan.Faction == Faction.OfPlayer && Seen.Wants("world.lost-way"))
            Seen.Note("world.lost-way", null, caravan.LabelCap + ", " + ((float)loss).ToStringPercent(), null, new[] { new KeyValuePair<string, double>("loss", loss) });
        return WayRule.Ticks(ticks, loss);
    }

    /// <summary>The inspect line for a moving caravan losing pace on the step it is on now; null when it loses none.</summary>
    public static string? InspectLine(Caravan caravan, PlanetTile next)
    {
        if (!On || !next.Valid) return null;
        double loss = LossShare(caravan, caravan.Faction, caravan.Tile, next, GenTicks.TicksAbs);
        return loss <= 0 ? null : "PhobosWayFinding_LostLine".Translate(((float)loss).ToStringPercent().Named("SHARE")).Resolve();
    }
}

/// <summary>
/// Ground the colony has crossed (Framework 0.715.0; way-finding WF5; the owner's card: fading after a year unvisited). The day each surface
/// tile was last entered by a caravan of the colony's, or held by one of its homes, two bytes a tile (about 600 KB for a large world). Saved.
/// <para>Cost: every 250 ticks, one write per player caravan and home.</para>
/// </summary>
public class KnownGround : WorldComponent
{
    const int CheckTicks = 250;

    /// <summary>Each surface tile's last day crossed, plus one (0: never), two bytes little-endian a tile. Saved.</summary>
    byte[]? days;

    public KnownGround(World world) : base(world)
    {
    }

    static readonly KeptWorldPart<KnownGround> kept = new();

    public static KnownGround? Current => kept.Get();

    static int Today => GenDate.DaysPassed + 1;

    bool Ready(PlanetTile tile, out int index)
    {
        index = tile.tileId;
        PlanetLayer? surface = Find.WorldGrid?.Surface;
        if (surface == null || tile.Layer != surface || index < 0 || index >= surface.TilesCount) return false;
        int size = surface.TilesCount * 2;
        if (days == null || days.Length != size) days = new byte[size];
        return true;
    }

    /// <summary>Whether the colony knows this ground: crossed within the rules' days. Off the surface, never.</summary>
    public bool Known(PlanetTile tile)
    {
        if (days == null || !Ready(tile, out int index)) return false;
        int last = days[index * 2] | (days[index * 2 + 1] << 8);
        return WayRule.Known(last, Today, PhobosWayFindingRulesDef.Current.knownDays);
    }

    /// <summary>
    /// A caravan of the colony's has just entered <paramref name="tile"/> and starts its next step (fault-read of 16 Dec 2026, G14): the ground is marked
    /// crossed then, so a fast caravan or convoy that crosses more than one tile between the 250-tick looks leaves none of them unknown. Called from the
    /// game's step and Vehicle Framework's.
    /// </summary>
    public static void Entered(Caravan? caravan, PlanetTile tile)
    {
        if (!WayFinding.On || caravan == null || caravan.Faction != Faction.OfPlayer || Current is not { } known) return;
        known.Mark(tile);
    }

    /// <summary>Marks this ground crossed today.</summary>
    public void Mark(PlanetTile tile)
    {
        if (!Ready(tile, out int index)) return;
        int today = Math.Min(ushort.MaxValue, Today);
        days![index * 2] = (byte)(today & 0xFF);
        days[index * 2 + 1] = (byte)(today >> 8);
    }

    public override void WorldComponentTick()
    {
        base.WorldComponentTick();
        if (Find.TickManager.TicksGame % CheckTicks != 0 || !WayFinding.On) return;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.Faction == Faction.OfPlayer && caravan.Spawned) Mark(caravan.Tile);
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome) Mark(map.Tile);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        DataExposeUtility.LookByteArray(ref days, "PhobosWayFinding_KnownDays");
    }
}

/// <summary>
/// A caravan's step costs more where it cannot find its way (way-finding), and on another's land without passage (<see cref="Crossing"/>). A postfix
/// on the one place the game works a caravan's step out with the caravan in hand; its arrival estimates call it too. Vehicle Framework's own
/// convoys are patched in its tie-in.
/// </summary>
[HarmonyPatch(typeof(Caravan_PathFollower), nameof(Caravan_PathFollower.CostToMove), typeof(Caravan), typeof(PlanetTile), typeof(PlanetTile), typeof(int?))]
internal static class WayFindingCaravanStep
{
    static void Postfix(Caravan caravan, PlanetTile start, PlanetTile end, int? ticksAbs, ref int __result)
    {
        if (caravan == null) return;
        if (WayFinding.On) __result = WayFinding.Ticks(__result, caravan, caravan.Faction, start, end, ticksAbs);
        __result = Crossing.Ticks(__result, caravan.Faction, start, end);
    }
}

/// <summary>
/// The game's arrival estimate for a caravan works each step out without the caravan in hand, through the other overload of the step's cost (the
/// fault-read of 16 Dec 2026, G2): so a caravan on foot showed an arrival time without its loss of pace at night, and came late. While an estimate
/// is made for a caravan, the caravan is held here, and the step's cost through that overload takes the same loss as the step itself. A prefix and
/// a finalizer that only hold the caravan; nothing about the estimate is skipped.
/// </summary>
[HarmonyPatch]
internal static class WayFindingArrivalEstimate
{
    // The caravan an estimate is being made for, on this thread; null otherwise. Never saved.
    [ThreadStatic] internal static Caravan? estimating;

    static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(CaravanArrivalTimeEstimator), nameof(CaravanArrivalTimeEstimator.EstimatedTicksToArrive), new[] { typeof(Caravan), typeof(bool) });
        yield return AccessTools.Method(typeof(CaravanArrivalTimeEstimator), nameof(CaravanArrivalTimeEstimator.EstimatedTicksToArrive),
            new[] { typeof(PlanetTile), typeof(PlanetTile), typeof(Caravan) });
    }

    static void Prefix(Caravan caravan, out Caravan? __state)
    {
        __state = estimating;
        if (caravan != null) estimating = caravan;
    }

    static void Finalizer(Caravan? __state) => estimating = __state;
}

/// <summary>The step's cost as the arrival estimate asks it, with the caravan's loss of pace put on while an estimate is made for one (G2).</summary>
[HarmonyPatch(typeof(Caravan_PathFollower), nameof(Caravan_PathFollower.CostToMove), typeof(int), typeof(PlanetTile), typeof(PlanetTile), typeof(int?), typeof(bool),
    typeof(StringBuilder), typeof(string), typeof(bool))]
internal static class WayFindingEstimatedStep
{
    static void Postfix(PlanetTile start, PlanetTile end, int? ticksAbs, bool perceivedStatic, ref int __result)
    {
        if (WayFindingArrivalEstimate.estimating is not { } caravan || perceivedStatic || __result <= 0) return;
        // The loss alone, as an estimate is no step: the seen-in-play note stays with the step itself (WayFinding.Ticks).
        double loss = WayFinding.On ? WayFinding.LossShare(caravan, caravan.Faction, start, end, ticksAbs ?? GenTicks.TicksAbs) : 0;
        if (loss > 0) __result = WayRule.Ticks(__result, loss);
        // And the crossing of another's land, as the step itself takes it.
        __result = Crossing.Ticks(__result, caravan.Faction, start, end);
    }
}

/// <summary>
/// A caravan on foot of the colony's marks the ground it has just entered as it starts each step (G14), so no tile crossed between the 250-tick looks
/// stays unknown. A postfix on the game's start of a step, which has no extension point; it reads the step and changes nothing.
/// </summary>
[HarmonyPatch(typeof(Caravan_PathFollower), "SetupMoveIntoNextTile")]
internal static class WayFindingCaravanEntered
{
    static readonly AccessTools.FieldRef<Caravan_PathFollower, Caravan> CaravanOf = AccessTools.FieldRefAccess<Caravan_PathFollower, Caravan>("caravan");

    static void Postfix(Caravan_PathFollower __instance)
    {
        if (CaravanOf(__instance) is { } caravan) KnownGround.Entered(caravan, caravan.Tile);
    }
}

/// <summary>A moving caravan's pane says when it is losing pace for not knowing its way (way-finding), or for crossing another's land (<see cref="Crossing"/>).</summary>
[HarmonyPatch(typeof(Caravan), nameof(Caravan.GetInspectString))]
internal static class WayFindingCaravanInspect
{
    static void Postfix(Caravan __instance, ref string __result)
    {
        if (__instance.pather is not { Moving: true } pather) return;
        if (WayFinding.InspectLine(__instance, pather.nextTile) is { } line) __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
        if (Crossing.InspectLine(__instance, pather.nextTile) is { } crossing) __result = __result.NullOrEmpty() ? crossing : __result + "\n" + crossing;
    }
}
