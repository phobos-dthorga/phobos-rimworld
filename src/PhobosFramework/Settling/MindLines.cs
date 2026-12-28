using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mood;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>
/// What a room's host says of its people's days while closed (slice sub-pe-s3): which mind lines it settles, and the watch bill's sections, or
/// <see cref="MindLines.NoBill"/> when nobody stands watches there and people sleep a night each day.
/// </summary>
public readonly record struct MindPlan(SettleLines Lines, int Sections);

/// <summary>
/// A room that holds its people and things off any map while it is closed, as the settling lines read it (Framework 0.954.0, slice fh-s2.2). The
/// vehicle part's room ledger is one, so the core settles a closed room without naming that part; whatever it holds is its
/// <see cref="IThingHolder.GetDirectlyHeldThings"/>, and its host its <see cref="IThingHolder.ParentHolder"/>.
/// </summary>
public interface IPhobosHeldRoom : IThingHolder
{
    /// <summary>Whether it is closed now: nobody held in it ticks.</summary>
    bool Closed { get; }

    /// <summary>The tick it closed at, or below nought.</summary>
    int ClosedAt { get; }

    /// <summary>What it is called in the log ("main of Thing_Osprey123").</summary>
    string LogName { get; }

    /// <summary>Its air when it closed, degrees, or null where it kept none.</summary>
    float? AirAtClosing { get; }
}

/// <summary>What the mind lines did, for the log and a seen-in-play note.</summary>
public sealed class MindReport
{
    public int people, rested, recreated, outdoors, memories, kinds, daylightPlaces;
    public int sections = MindLines.NoBill;
    public double sleepHours;
}

/// <summary>
/// The settling lines of people's minds (Framework 0.835.0; PE21 to PE24 of docs/development/strategic-submarine-people.md, slice sub-pe-s3; the
/// owner's card pe-closed-moods, "Outdoors, rest and recreation"), for a closed room when it opens or is set ashore, and for a place that rests.
/// The sums are <see cref="SettlingLineRule"/>'s; this reads each person's needs and writes the answers. Mental breaks are never settled: they come
/// after, by the game's own rules, from what is settled here.
/// <para><b>Rest</b> (PE22): by the watch bill's sections, which its host tells (<see cref="RegisterRoomPlan"/>); with no bill, a night of
/// <see cref="SleepWithoutBill"/> hours each day [A]. <b>Recreation</b> (PE23, PE14): by the kinds of recreation among the things there, ours or
/// any mod's, counted by the kind each building gives [C: <c>BuildingProperties.joyKind</c>]. <b>Outdoors</b> (PE21): a closed room's only, under
/// her thin roof, eased by her daylight panels, each giving <see cref="DaylightPlacesPerPanel"/> places shared by the crew in turn [A].
/// <b>Memories</b> (PE24): those <see cref="HeldMemories"/> kept, each with its real age.</para>
/// <para>Cost: once, when a room opens or a place wakes: a few figures a person, and one pass over the room's things.</para>
/// </summary>
public static class MindLines
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Settling");

    /// <summary>The sections figure for a room with no watch bill: people sleep a night each day.</summary>
    public const int NoBill = -1;

    /// <summary>Hours a day people sleep where nobody stands watches [A: the game's colonists sleep about a third of the day].</summary>
    public const double SleepWithoutBill = 8;

    /// <summary>How many people one daylight panel lights at a time [A]: about a table's worth under its glow.</summary>
    public const int DaylightPlacesPerPanel = 4;

    static readonly List<Func<IPhobosHeldRoom, MindPlan, MindPlan>> shapers = new();

    /// <summary>
    /// A mod tells the core what its rooms' days were: a watch bill's sections, or a setting that leaves a line out. Each shaper is given the plan
    /// so far and gives it back changed or not; registered once, from its mod's start.
    /// </summary>
    public static void RegisterRoomPlan(Func<IPhobosHeldRoom, MindPlan, MindPlan> shaper) => shapers.Add(shaper);

    /// <summary>The plan for a closed room: every mind line of a room and no watch bill, then each mod's word on it.</summary>
    public static MindPlan PlanFor(IPhobosHeldRoom ledger)
    {
        var plan = new MindPlan(SettleLines.Room & SettleLines.Minds, NoBill);
        foreach (Func<IPhobosHeldRoom, MindPlan, MindPlan> shaper in shapers)
        {
            try { plan = shaper(ledger, plan); }
            catch (Exception error) { Logger.Error($"a room plan for {ledger.LogName} failed; its lines stand as they were", error); }
        }
        return plan;
    }

    /// <summary>A day's hours asleep and on watch for a bill of these sections, or a night's sleep with no bill.</summary>
    public static (double Sleep, double OnWatch) Day(int sections) =>
        sections < 0 ? (SleepWithoutBill, 0) : (SettlingLineRule.SleepHoursADay(sections), WatchBillRule.HoursOn(sections));

    /// <summary>What a closed room holds that its people's minds need, read before its things are set down: its people, recreation kinds and panels.</summary>
    public readonly record struct RoomMinds(List<Pawn> People, int Kinds, int Panels, int ClosedAt, MindPlan Plan, List<Thing>? Stores = null);

    /// <summary>
    /// What a held line is given at opening (slice sub-pe-s7): the room's people, the hours it was closed, and the things it held besides
    /// them, read before opening set them down (the same things, now on the map or ashore), from which a line may take what its people used.
    /// </summary>
    public readonly record struct HeldDays(IReadOnlyList<Pawn> People, double Hours, IReadOnlyList<Thing> Stores);

    static readonly List<Action<HeldDays>> heldLines = new();

    /// <summary>
    /// A mod's own line for a closed room's people, worked once at opening after the mind lines (slice sub-pe-s7: D'thorga Medical's vitamin
    /// D): registered once, from its mod's start; a line that fails is named in the log and the others still run.
    /// </summary>
    public static void RegisterHeldLine(Action<HeldDays> line) => heldLines.Add(line);

    /// <summary>Reads a closed room's people and comforts, before opening empties it.</summary>
    public static RoomMinds Read(IPhobosHeldRoom ledger)
    {
        var people = new List<Pawn>();
        var things = new List<Thing>();
        foreach (Thing thing in ledger.GetDirectlyHeldThings())
        {
            if (thing is Pawn pawn)
            {
                if (!pawn.Dead && pawn.RaceProps.Humanlike) people.Add(pawn);
            }
            else things.Add(thing);
        }
        return new RoomMinds(people, RecreationKinds(things), things.Count(static t => t.TryGetComp<CompPhobosDaylight>() != null), ledger.ClosedAt,
            people.Count == 0 ? default : PlanFor(ledger), things);
    }

    /// <summary>The kinds of recreation among these things, by the kind each building gives: another mod's chess table counts as ours does (PE14).</summary>
    public static int RecreationKinds(IEnumerable<Thing> things)
    {
        var kinds = new HashSet<JoyKindDef>();
        foreach (Thing thing in things)
        {
            Thing inner = thing is MinifiedThing packed ? packed.InnerThing : thing;
            if (inner?.def.building?.joyKind is { } kind) kinds.Add(kind);
        }
        return kinds.Count;
    }

    /// <summary>Settles a room's people once it has opened, from what <see cref="Read"/> found before. Nothing when nobody was held.</summary>
    public static MindReport? Room(RoomMinds minds, int now)
    {
        if (minds.People.Count == 0 || minds.ClosedAt < 0) return null;
        double hours = SettleUpRule.Hours(minds.ClosedAt, now);
        MindReport report = Settle(minds.People, hours, now, minds.Plan, minds.Kinds, minds.Panels);
        if (hours > 0) RunHeldLines(new HeldDays(minds.People, hours, (IReadOnlyList<Thing>?)minds.Stores ?? Array.Empty<Thing>()));
        return report;
    }

    static void RunHeldLines(HeldDays days)
    {
        foreach (Action<HeldDays> line in heldLines)
        {
            try { line(days); }
            catch (Exception error) { Logger.Error("a held line failed at a room's opening; the others still run", error); }
        }
    }

    /// <summary>
    /// Settles these people's minds for <paramref name="hours"/> by the plan's lines: rest, recreation, the outdoors and memories kept. A person
    /// without a need (a mechanoid, a gene's or an ideology's lack of one) is left in it.
    /// </summary>
    public static MindReport Settle(IReadOnlyList<Pawn> people, double hours, int now, MindPlan plan, int kinds, int panels)
    {
        (double sleep, double onWatch) = Day(plan.Sections);
        var report = new MindReport { people = people.Count, kinds = kinds, sections = plan.Sections, sleepHours = sleep };
        if (hours <= 0 || people.Count == 0) return report;
        report.daylightPlaces = panels * DaylightPlacesPerPanel;
        double awakeOff = Math.Max(0, 24 - sleep - onWatch);
        double light = SettlingLineRule.DaylightHoursEach(report.daylightPlaces, people.Count, awakeOff);
        foreach (Pawn pawn in people)
        {
            if (pawn.Dead || pawn.needs == null) continue;
            if ((plan.Lines & SettleLines.Rest) != 0 && pawn.needs.rest is { } rest)
            {
                rest.CurLevel = (float)SettlingLineRule.Rest(rest.CurLevel, hours, sleep);
                report.rested++;
            }
            if ((plan.Lines & SettleLines.Recreation) != 0 && pawn.needs.joy is { } joy)
            {
                joy.CurLevel = (float)SettlingLineRule.Recreation(joy.CurLevel, hours, kinds);
                report.recreated++;
            }
            if ((plan.Lines & SettleLines.Outdoors) != 0 && pawn.needs.outdoors is { } outdoors)
            {
                outdoors.CurLevel = (float)SettlingLineRule.Outdoors(outdoors.CurLevel, hours, sleep, light);
                report.outdoors++;
            }
            if ((plan.Lines & SettleLines.Memories) != 0 && GameComponent_PhobosHeldMemories.Current is { } store) report.memories += store.GiveHeld(pawn, now);
        }
        return report;
    }

    public static string Describe(MindReport report) =>
        $"{report.people} people over {(report.sections < 0 ? "no watch bill" : report.sections + " sections")} ({report.sleepHours:0.#} h asleep a day): "
        + $"{report.rested} rested, {report.recreated} recreation by {report.kinds} kinds, {report.outdoors} outdoors with {report.daylightPlaces} daylight places, "
        + $"{report.memories} memories given";
}
