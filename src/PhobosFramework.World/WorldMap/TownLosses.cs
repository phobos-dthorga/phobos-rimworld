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
/// radio savings. The setting "Towns feel the losses of their raids and battles", on by default, decides whether raids and battles are counted; what is
/// already counted, and every missile's dead, are felt whatever it says.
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
    const string HeldIds = "held", HeldTowns = "heldTowns", HeldTicks = "heldTicks";

    static readonly ConditionalWeakTable<PawnGroupMakerParms, object> thinned = new();

    static bool On => FrameworkMod.Settings.beatenRaidsWeaken;

    static double DaysSince(int tick) => (Find.TickManager.TicksGame - tick) / (double)GenDate.TicksPerDay;

    sealed class Lists
    {
        public List<int> raiders = null!, raiderTowns = null!, raiderTicks = null!, towns = null!, hundredths = null!, ticks = null!;
        /// <summary>Those counted as lost who are alive (downed or taken), and may yet go home (Framework 0.546.0).</summary>
        public List<int> held = null!, heldTowns = null!, heldTicks = null!;
    }

    /// <summary>The six lists, kept in step; null before a game exists.</summary>
    static Lists? Read()
    {
        if (GameComponent_PhobosPartStore.Record(RecordKey) is not { } record) return null;
        var lists = new Lists
        {
            raiders = record.Ints(RaiderIds), raiderTowns = record.Ints(RaiderTowns), raiderTicks = record.Ints(RaiderTicks),
            towns = record.Ints(TownIds), hundredths = record.Ints(TownHundredths), ticks = record.Ints(TownTicks),
            held = record.Ints(HeldIds), heldTowns = record.Ints(HeldTowns), heldTicks = record.Ints(HeldTicks),
        };
        Trim(lists.raiders, lists.raiderTowns, lists.raiderTicks);
        Trim(lists.towns, lists.hundredths, lists.ticks);
        Trim(lists.held, lists.heldTowns, lists.heldTicks);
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
            if (pawn == null || pawn.Faction != home.Faction || !pawn.RaceProps.Humanlike || lists.raiders.Contains(Identity.Persons.SettledOf(pawn))) continue;
            lists.raiders.Add(Identity.Persons.SettledOf(pawn));
            lists.raiderTowns.Add(home.ID);
            lists.raiderTicks.Add(now);
            noted++;
        }
        if (noted > 0 && Seen.Wants("world.raid-watched", null)) Seen.Note("world.raid-watched", null, noted + " from " + home.LabelCap);
    }

    /// <summary>
    /// One of a raid's people left its group: lost violently, a loss for its town; gone off the map, home; else nothing yet. Since Framework 0.546.0 the crew of
    /// VehicleRaid's raid vehicles count too, each for themself and only when they themself are lost (the owner, 8 Dec 2026): they came in a vehicle, not with the
    /// raid's people, so their town is the one their group's raid is from (<see cref="TownVehicles.HomeOfGroup"/>). One downed or taken is kept, so that going home
    /// gives the town its fighter back (<see cref="Returned"/>).
    /// </summary>
    public static void Left(Pawn pawn, PawnLostCondition how, Lord? group = null)
    {
        // Framework 0.799.0 (FA37): a town's vehicle destroyed or taken is lost from its kept pool.
        MotorPools.LeftGroup(pawn, how, group);
        bool lost = how is PawnLostCondition.Incapped or PawnLostCondition.Killed or PawnLostCondition.MadePrisoner;
        if (!lost && how != PawnLostCondition.ExitedMap || pawn == null || Read() is not { } lists) return;
        int at = lists.raiders.IndexOf(Identity.Persons.SettledOf(pawn));
        Settlement? town;
        if (at >= 0)
        {
            int townId = lists.raiderTowns[at], came = lists.raiderTicks[at];
            RemoveAt(lists.raiders, lists.raiderTowns, lists.raiderTicks, at);
            if (!lost || !On || !TownLossRule.StillCounts(DaysSince(came)) || TownOf(townId) is not { } noted) return;
            town = noted;
        }
        else
        {
            // Not one of the raid's own people: a vehicle's crew, by its group; since Framework 0.802.0 (FA29, slice fa-s4 step 4; LM3) a town's own
            // people lost on its own map, defending it; else nothing.
            if (!lost || !On || !pawn.RaceProps.Humanlike || group == null || pawn.Faction is not { IsPlayer: false } faction) return;
            if (TownVehicles.HomeOfGroup(group, faction) is { } home)
            {
                town = home;
                if (Seen.Wants("world.town-losses-crew", null, how.ToString()))
                    Seen.Note("world.town-losses-crew", null, town.LabelCap + ": " + pawn.LabelShort, how.ToString(),
                        new[] { new KeyValuePair<string, double>("felt", Felt(town) + 1) });
            }
            else if (group.Map?.Parent is Settlement own && own.Faction == faction)
            {
                town = own;
                if (Seen.Wants("world.town-losses-defender", null, how.ToString()))
                    Seen.Note("world.town-losses-defender", null, town.LabelCap + ": " + pawn.LabelShort, how.ToString(),
                        new[] { new KeyValuePair<string, double>("felt", Felt(town) + 1) });
            }
            else return;
        }
        Add(lists, town, 1);
        if (how != PawnLostCondition.Killed && !lists.held.Contains(Identity.Persons.SettledOf(pawn)))
        {
            lists.held.Add(Identity.Persons.SettledOf(pawn));
            lists.heldTowns.Add(town.ID);
            lists.heldTicks.Add(Find.TickManager.TicksGame);
        }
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
    /// A town struck by a missile while no map of it is open, settled by sums (Framework 0.747.0; docs/development/strategic-submarine-tubes.md,
    /// TB7): the people its warhead's figures say, lost as a beaten raid's are. Others hear of it through <see cref="Lost"/>. It counts whatever
    /// the setting says (Framework 0.1038.0, the owner's card of 31 Dec 2026): that one is about raids and battles. The town, or null with nobody lost.
    /// </summary>
    public static Settlement? Struck(Settlement town, int count)
    {
        if (count <= 0 || town == null || Read() is not { } lists) return null;
        Add(lists, town, count);
        if (Seen.Wants("world.town-losses-struck", null))
            Seen.Note("world.town-losses-struck", null, town.LabelCap + ": " + count, null,
                new[] { new KeyValuePair<string, double>("count", count), new KeyValuePair<string, double>("felt", Felt(town)) });
        Lost?.Invoke(town, count);
        return town;
    }

    /// <summary>
    /// The home town of a raid, from its people (Framework 0.543.0, for VehicleRaid's vehicles, VR13 and VR15): the town the first of them still watched was noted against,
    /// else the latest raid of this faction still watched. Null with none.
    /// </summary>
    public static Settlement? HomeOfRaid(IEnumerable<Pawn>? people, Faction faction, bool latestToo = true)
    {
        if (!On || Read() is not { raiders.Count: > 0 } lists) return null;
        if (people != null)
            foreach (Pawn pawn in people)
            {
                int at = pawn == null ? -1 : lists.raiders.IndexOf(Identity.Persons.SettledOf(pawn));
                if (at >= 0 && TownOf(lists.raiderTowns[at]) is { } town) return town;
            }
        if (!latestToo) return null;
        for (int i = lists.raiders.Count - 1; i >= 0; i--)
            if (TownLossRule.StillCounts(DaysSince(lists.raiderTicks[i])) && TownOf(lists.raiderTowns[i]) is { } town && town.Faction == faction) return town;
        return null;
    }

    /// <summary>
    /// Someone counted as lost, downed or taken, has gone back to the world alive and with their own people (Framework 0.546.0; the owner, 8 Dec 2026: "they could be
    /// sent back in a prisoner exchange"): carried off by their friends, released, ransomed or exchanged. Their town has its fighter back, as much as is still felt.
    /// One who joined the colony or another faction stays lost. Cost: one look along a short list for each person passed to the world.
    /// </summary>
    internal static void Returned(Pawn pawn)
    {
        if (!On || pawn == null || pawn.Dead || Read() is not { held.Count: > 0 } lists) return;
        int at = lists.held.IndexOf(Identity.Persons.SettledOf(pawn));
        if (at < 0) return;
        int townId = lists.heldTowns[at];
        RemoveAt(lists.held, lists.heldTowns, lists.heldTicks, at);
        if (TownOf(townId) is not { } town || pawn.Faction != town.Faction) return;
        int felt = lists.towns.IndexOf(town.ID);
        if (felt < 0) return;
        double now = TownLossRule.Returned(lists.hundredths[felt] / 100.0, DaysSince(lists.ticks[felt]), 1);
        lists.hundredths[felt] = (int)Math.Round(now * 100.0);
        lists.ticks[felt] = Find.TickManager.TicksGame;
        if (Seen.Wants("world.town-losses-returned", null))
            Seen.Note("world.town-losses-returned", null, town.LabelCap + ": " + pawn.LabelShort, null, new[] { new KeyValuePair<string, double>("felt", now) });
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
    /// Framework's news, LM5). Towns that are over it, or gone, are forgotten on the way. Cost: one pass over a short list.
    /// </summary>
    public static void Weakened(List<TownLoss> into)
    {
        into.Clear();
        if (Read() is not { towns.Count: > 0 } lists) return;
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

    /// <summary>The losses a town still feels; 0 with none.</summary>
    public static double Felt(Settlement town) => Of(town).Felt;

    /// <summary>The share of its usual defenders a town has now, 1 at full strength.</summary>
    public static double DefenderShare(Settlement town) =>
        Felt(town) is var felt && felt > 0.0 ? TownLossRule.DefenderShare(felt, TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople) : 1.0;

    /// <summary>A town's line on its pane while it is weakened; empty when it is not.</summary>
    public static string PaneLine(Settlement town)
    {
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
        if (!parms.inhabitants || parms.faction == null || parms.faction != town.Faction || town.Faction.IsPlayer || parms.tile != town.Tile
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
