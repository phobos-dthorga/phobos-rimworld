using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A raid beaten back weakens the town it came from, for a while (Framework 0.477.0; docs/development/location-matters-lessons.md, LM3, the idea from
/// Location Matters by Black Phoenix; the owner's go, 6 Dec 2026). A raid with a home town (<see cref="RaidHomes"/>) has its people noted as it
/// arrives. Each one the game counts as lost violently (downed, killed or taken prisoner: the game's own count, <c>Lord.numPawnsLostViolently</c>)
/// is a loss for that town; one who leaves the map got home. Since Framework 0.498.0 (LM4) so are raiders the colony's air defence shoots down on
/// their way in (<see cref="ShotDown"/>), and the Radio Framework reads <see cref="Weakened"/> for its news (LM5). The losses fade over <see cref="TownLossRule.RecoverDays"/>, worked out from the time,
/// never ticked. While they last, the town's pane says so, and a town whose map is made in that time (the player attacks or visits) has fewer
/// defenders (<see cref="ThinDefenders"/>). Others hear of each loss through <see cref="Lost"/>: the Radio Framework takes a share of the town's
/// radio savings. Behind the setting "Beaten raids weaken their town", on by default.
/// <para>It changes nothing about a raid: the storyteller chose it, and this deals with what follows (src/AGENTS.md). Saved in the Framework's part
/// store by world object and thing ID, so a save keeps no reference to a raider long gone.</para>
/// <para>Cost: once per raid, one note per raider; once per raider lost or gone, one look along a short list; when a town's map is made, one sum.
/// Nothing per tick.</para>
/// </summary>
public static class TownLosses
{
    /// <summary>A town lost this many of its people to a beaten raid, just now.</summary>
    public static event Action<Settlement, int>? Lost;

    const string RecordKey = "PhobosFramework.TownLosses";
    const string RaiderIds = "raiders", RaiderTowns = "raiderTowns", RaiderTicks = "raiderTicks";
    const string TownIds = "towns", TownHundredths = "hundredths", TownTicks = "ticks";

    static readonly ConditionalWeakTable<PawnGroupMakerParms, object> thinned = new();

    static bool On => FrameworkMod.Settings.beatenRaidsWeaken;

    static double DaysSince(int tick) => (Find.TickManager.TicksGame - tick) / (double)GenDate.TicksPerDay;

    sealed class Lists
    {
        public List<int> raiders = null!, raiderTowns = null!, raiderTicks = null!, towns = null!, hundredths = null!, ticks = null!;
    }

    /// <summary>The six lists, kept in step; null before a game exists.</summary>
    static Lists? Read()
    {
        if (GameComponent_PhobosPartStore.Record(RecordKey) is not { } record) return null;
        var lists = new Lists
        {
            raiders = record.Ints(RaiderIds), raiderTowns = record.Ints(RaiderTowns), raiderTicks = record.Ints(RaiderTicks),
            towns = record.Ints(TownIds), hundredths = record.Ints(TownHundredths), ticks = record.Ints(TownTicks),
        };
        Trim(lists.raiders, lists.raiderTowns, lists.raiderTicks);
        Trim(lists.towns, lists.hundredths, lists.ticks);
        return lists;
    }

    static void Trim(List<int> a, List<int> b, List<int> c)
    {
        int count = Math.Min(a.Count, Math.Min(b.Count, c.Count));
        if (a.Count > count) a.RemoveRange(count, a.Count - count);
        if (b.Count > count) b.RemoveRange(count, b.Count - count);
        if (c.Count > count) c.RemoveRange(count, c.Count - count);
    }

    static void RemoveAt(List<int> a, List<int> b, List<int> c, int at)
    {
        a.RemoveAt(at);
        b.RemoveAt(at);
        c.RemoveAt(at);
    }

    // ---- A raid comes, and its people are lost or go home ----

    /// <summary>A raid has arrived: its people are noted against its home town. Nothing for a raid with no home.</summary>
    public static void Arrived(IncidentParms parms, List<Pawn>? pawns)
    {
        if (!On || pawns == null || pawns.Count == 0 || RaidHomes.For(parms) is not { } home || Read() is not { } lists) return;
        int now = Find.TickManager.TicksGame;
        // Those who came too long ago to count any more are let go.
        for (int i = lists.raiders.Count - 1; i >= 0; i--)
            if (!TownLossRule.StillCounts(DaysSince(lists.raiderTicks[i]))) RemoveAt(lists.raiders, lists.raiderTowns, lists.raiderTicks, i);
        int noted = 0;
        foreach (Pawn pawn in pawns)
        {
            if (pawn == null || pawn.Faction != home.Faction || !pawn.RaceProps.Humanlike || lists.raiders.Contains(pawn.thingIDNumber)) continue;
            lists.raiders.Add(pawn.thingIDNumber);
            lists.raiderTowns.Add(home.ID);
            lists.raiderTicks.Add(now);
            noted++;
        }
        if (noted > 0 && Seen.Wants("world.raid-watched", null)) Seen.Note("world.raid-watched", null, noted + " from " + home.LabelCap);
    }

    /// <summary>One of a raid's people left its group: lost violently, a loss for its town; gone off the map, home; else nothing yet.</summary>
    public static void Left(Pawn pawn, PawnLostCondition how)
    {
        bool lost = how is PawnLostCondition.Incapped or PawnLostCondition.Killed or PawnLostCondition.MadePrisoner;
        if (!lost && how != PawnLostCondition.ExitedMap || pawn == null || Read() is not { raiders.Count: > 0 } lists) return;
        int at = lists.raiders.IndexOf(pawn.thingIDNumber);
        if (at < 0) return;
        int townId = lists.raiderTowns[at], came = lists.raiderTicks[at];
        RemoveAt(lists.raiders, lists.raiderTowns, lists.raiderTicks, at);
        if (!lost || !On || !TownLossRule.StillCounts(DaysSince(came)) || TownOf(townId) is not { } town) return;
        Add(lists, town, 1);
        if (Seen.Wants("world.town-losses", null, how.ToString()))
            Seen.Note("world.town-losses", null, town.LabelCap + ": " + pawn.LabelShort, how.ToString(),
                new[] { new KeyValuePair<string, double>("felt", Felt(town)) });
        Lost?.Invoke(town, 1);
    }

    /// <summary>
    /// Raiders shot down on their way in, before they could land (Framework 0.498.0, LM4): a loss for their home town, as those who fall on the
    /// colony's ground are. Others hear of it through <see cref="Lost"/>. The town, or null when the raid has none or the setting is off.
    /// </summary>
    public static Settlement? ShotDown(IncidentParms? parms, int count)
    {
        if (!On || count <= 0 || RaidHomes.For(parms) is not { } home || Read() is not { } lists) return null;
        Add(lists, home, count);
        if (Seen.Wants("world.town-losses-shot-down", null))
            Seen.Note("world.town-losses-shot-down", null, home.LabelCap + ": " + count, null,
                new[] { new KeyValuePair<string, double>("count", count), new KeyValuePair<string, double>("felt", Felt(home)) });
        Lost?.Invoke(home, count);
        return home;
    }

    /// <summary>
    /// The home town of a raid, from its people (Framework 0.543.0, for VehicleRaid's vehicles, VR13 and VR15): the town the first of them still watched was noted against,
    /// else the latest raid of this faction still watched. Null with none.
    /// </summary>
    public static Settlement? HomeOfRaid(IEnumerable<Pawn>? people, Faction faction)
    {
        if (!On || Read() is not { raiders.Count: > 0 } lists) return null;
        if (people != null)
            foreach (Pawn pawn in people)
            {
                int at = pawn == null ? -1 : lists.raiders.IndexOf(pawn.thingIDNumber);
                if (at >= 0 && TownOf(lists.raiderTowns[at]) is { } town) return town;
            }
        for (int i = lists.raiders.Count - 1; i >= 0; i--)
            if (TownLossRule.StillCounts(DaysSince(lists.raiderTicks[i])) && TownOf(lists.raiderTowns[i]) is { } town && town.Faction == faction) return town;
        return null;
    }

    /// <summary>
    /// A raid vehicle of VehicleRaid's was destroyed, downed or taken (Framework 0.543.0, VR13): its crew's worth of fighters (<see cref="TownVehicleRule.FightersPerVehicle"/>)
    /// lost to its home town, as raiders are. Nothing for any other vehicle or pawn.
    /// </summary>
    internal static void VehicleLeft(Pawn pawn, Lord lord, PawnLostCondition how)
    {
        // Only its raid vehicles' own group is asked about (TownVehicles.HomeOf reads the group's kind); crew are people, counted as raiders already.
        if (!On || pawn == null || lord == null || pawn.RaceProps.Humanlike) return;
        bool lost = how is PawnLostCondition.Incapped or PawnLostCondition.Killed or PawnLostCondition.MadePrisoner or PawnLostCondition.ChangedFaction;
        if (!lost || TownVehicles.HomeOf(pawn, lord, lord.faction) is not { } town || Read() is not { } lists) return;
        Add(lists, town, TownVehicleRule.FightersPerVehicle);
        if (Seen.Wants("world.town-losses-vehicle", null, how.ToString()))
            Seen.Note("world.town-losses-vehicle", null, town.LabelCap + ": " + pawn.LabelShort, how.ToString(),
                new[] { new KeyValuePair<string, double>("felt", Felt(town)) });
        Lost?.Invoke(town, TownVehicleRule.FightersPerVehicle);
    }

    static void Add(Lists lists, Settlement town, int more)
    {
        int at = lists.towns.IndexOf(town.ID);
        double felt = at < 0 ? more : TownLossRule.Added(lists.hundredths[at] / 100.0, DaysSince(lists.ticks[at]), more);
        if (at >= 0) RemoveAt(lists.towns, lists.hundredths, lists.ticks, at);
        lists.towns.Add(town.ID);
        lists.hundredths.Add((int)Math.Round(felt * 100.0));
        lists.ticks.Add(Find.TickManager.TicksGame);
    }

    static Settlement? TownOf(int id)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == id) return town.Destroyed ? null : town;
        return null;
    }

    // ---- What a town still feels ----

    /// <summary>The losses a town still feels, and days since the last; (0, 0) with none.</summary>
    static (double Felt, double DaysSince) Of(Settlement town)
    {
        if (Read() is not { towns.Count: > 0 } lists) return (0.0, 0.0);
        int at = lists.towns.IndexOf(town.ID);
        if (at < 0) return (0.0, 0.0);
        double since = DaysSince(lists.ticks[at]);
        double felt = TownLossRule.Remaining(lists.hundredths[at] / 100.0, since);
        // Forgotten once it is over, so the list holds only towns still weakened.
        if (felt <= 0.0) RemoveAt(lists.towns, lists.hundredths, lists.ticks, at);
        return (felt, since);
    }

    /// <summary>
    /// Every town still weakened, with what it feels, when it last lost anyone and the days until it is whole (Framework 0.498.0, for the Radio
    /// Framework's news, LM5). Towns that are over it, or gone, are forgotten on the way. Empty with the setting off. Cost: one pass over a short list.
    /// </summary>
    public static void Weakened(List<TownLoss> into)
    {
        into.Clear();
        if (!On || Read() is not { towns.Count: > 0 } lists) return;
        for (int i = lists.towns.Count - 1; i >= 0; i--)
        {
            double since = DaysSince(lists.ticks[i]);
            double felt = TownLossRule.Remaining(lists.hundredths[i] / 100.0, since);
            if (felt <= 0.0 || TownOf(lists.towns[i]) is not { } town)
            {
                RemoveAt(lists.towns, lists.hundredths, lists.ticks, i);
                continue;
            }
            into.Add(new TownLoss(town, felt, lists.ticks[i], TownLossRule.DaysToFull(since)));
        }
    }

    /// <summary>The losses a town still feels; 0 with none, or with the setting off.</summary>
    public static double Felt(Settlement town) => On ? Of(town).Felt : 0.0;

    /// <summary>The share of its usual defenders a town has now, 1 at full strength.</summary>
    public static double DefenderShare(Settlement town) =>
        Felt(town) is var felt && felt > 0.0 ? TownLossRule.DefenderShare(felt, TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople) : 1.0;

    /// <summary>A town's line on its pane while it is weakened; empty when it is not.</summary>
    public static string PaneLine(Settlement town)
    {
        if (!On) return "";
        (double felt, double since) = Of(town);
        if (felt < 0.5) return "";
        int count = (int)Math.Round(felt), days = TownLossRule.DaysToFull(since);
        string line = (count == 1 ? "PhobosTownLosses_PaneOne".Translate(days.Named("DAYS")) : "PhobosTownLosses_Pane".Translate(count.Named("COUNT"), days.Named("DAYS"))).Resolve();
        if (Seen.Wants("world.town-losses-pane", null)) Seen.Note("world.town-losses-pane", null, town.LabelCap + ": " + line);
        return line;
    }

    /// <summary>
    /// The town's map is being made and its own people are about to be: fewer of them while it is weakened. Lowers the points they are made
    /// from, once for each request, so each mod that builds towns still picks its own kinds and arms. Only for the town's own faction at its
    /// own tile, and only for those who live there.
    /// </summary>
    internal static void ThinDefenders(Settlement town, PawnGroupMakerParms parms)
    {
        if (!On || !parms.inhabitants || parms.faction == null || parms.faction != town.Faction || town.Faction.IsPlayer || parms.tile != town.Tile
            || parms.points <= 0f || thinned.TryGetValue(parms, out _)) return;
        double share = DefenderShare(town);
        if (share >= 1.0) return;
        thinned.Add(parms, town);
        float before = parms.points;
        parms.points = (float)(before * share);
        if (Seen.Wants("world.town-defenders-thinned", null))
            Seen.Note("world.town-defenders-thinned", null, town.LabelCap + ": " + before.ToString("0") + " to " + parms.points.ToString("0") + " points", null,
                new[] { new KeyValuePair<string, double>("share", share) });
    }
}

/// <summary>A weakened town (Framework 0.498.0): the losses it still feels, the tick of its last, and the days until it is at full strength.</summary>
public readonly record struct TownLoss(Settlement Town, double Felt, int LastTick, int DaysToFull);

public class WorldObjectCompProperties_PhobosTownLosses : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosTownLosses() => compClass = typeof(WorldObjectComp_PhobosTownLosses);
}

/// <summary>A town's line on its pane while a beaten raid has weakened it (Framework 0.477.0, LM3). Saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosTownLosses : WorldObjectComp
{
    public override string CompInspectStringExtra() => parent is Settlement { Faction.IsPlayer: false } town ? TownLosses.PaneLine(town) : "";
}

/// <summary>Puts the losses' line on every kind of town. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class TownLossesStartup
{
    static TownLossesStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass)
                && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosTownLosses))
                def.comps.Add(new WorldObjectCompProperties_PhobosTownLosses());
    }
}
