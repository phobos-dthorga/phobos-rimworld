using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Radio.Recon;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Launch control's one timeline (LC21 in docs/development/launch-control.md, Radio 0.538.0): lanes over one stretch of time from now. <b>Missions</b>,
/// each at its time with its hold limit as a tail and each hold hatched with its reason; <b>the chosen place's cover</b> by all our satellites, with the
/// trial's beside it in pale; <b>a lane for each satellite of ours</b>, its passes over that place and its worn-by day; and <b>others' recon satellites
/// known to the colony</b>, in red, with their passes over it; of the satellites, those <see cref="LaunchControlFilter"/> shows. A service: it reads and builds, the window draws on <see cref="KitTimeLanes"/>.
/// <para>Passes over more than a day repeat the kept day (<see cref="LaunchControlRule.Repeat"/>): every lap the settings offer divides a day, so a
/// longer span costs no more sums.</para>
/// <para>Since Radio 0.547.0 (LC60, LC68) the lanes come in two sets, so the window keeps the first in view above the second, which scrolls:
/// <see cref="Fixed"/>, the launches and the place's cover, and <see cref="Passes"/>, a lane for each satellite. The launch being planned has a
/// pale mark on the launches' lane, with the word "new"; and <see cref="Key"/> says what each colour drawn means.</para>
/// <para>Since Radio 0.550.0 (LC76) each satellite's lane opens with its kind's mark, a shape with a letter in it, so no lane is told by its colour alone.</para>
/// <para>Cost: nothing while launch control is shut. Open, every <see cref="ReadEvery"/> ticks and on each change of the trial, the place or the span:
/// each satellite's kept day of passes over one place (a few passes each), as the planner's Cover view did for every place.</para>
/// </summary>
public sealed class LaunchTimeline
{
    public const int ReadEvery = WorldComponent_PhobosMissions.LookTicks;

    /// <summary>Others' satellites, in red, as the world map's warnings are.</summary>
    static readonly Color Theirs = new(0.85f, 0.30f, 0.28f);

    readonly List<KitLane> fixedLanes = new(), passes = new();
    readonly List<KitKeyEntry> key = new();
    readonly List<(int From, int To)> day = new(), repeated = new();
    int filterRead = -1, trialRead = -1, daysRead = -1;
    long newRead = -1;

    /// <summary>The lanes kept in view: the launches', and the chosen place's cover where a place is chosen.</summary>
    public IReadOnlyList<KitLane> Fixed => fixedLanes;

    /// <summary>A lane for each satellite the filter shows, with its passes over the chosen place; these scroll.</summary>
    public IReadOnlyList<KitLane> Passes => passes;

    /// <summary>What each colour on the lanes means, for those drawn now (LC68).</summary>
    public IReadOnlyList<KitKeyEntry> Key => key;

    /// <summary>The share of the next day any satellite of ours is over the chosen place, from 0 to 1; -1 with no place.</summary>
    public float Covered { get; private set; } = -1f;

    /// <summary>The missions in the order the first lane shows them, so a click on one can choose it.</summary>
    public List<PhobosMission> Missions { get; } = new();

    /// <summary>The satellite each lane of <see cref="Passes"/> shows, by lane.</summary>
    public List<WorldObject_PhobosSpaceThing> LaneThings { get; } = new();

    /// <summary>The tick the lanes start at, in the game's ticks: now, as last read.</summary>
    public int FromTick { get; private set; }

    public void Stale() => filterRead = -1;

    /// <summary>Reads the lanes again where due: over <paramref name="days"/> days, the cover over <paramref name="place"/> (none: no cover lanes), with the
    /// trial's beside it, and a lane for each satellite the filter shows. Due with each reading of the filter: every 250 ticks, and where it changed.
    /// <paramref name="newLaunchTick"/> is when the launch being planned would go, in absolute ticks, for its mark; -1 with none.</summary>
    public void Read(int days, PlanetTile place, string placeLabel, TrialSatellite? trial, LaunchControlFilter filter, long newLaunchTick = -1)
    {
        filter.Read(place);
        int now = Find.TickManager.TicksGame;
        int trialVersion = trial?.Version ?? -1;
        if (filter.Version == filterRead && trialVersion == trialRead && days == daysRead && newLaunchTick == newRead) return;
        (filterRead, trialRead, daysRead, newRead) = (filter.Version, trialVersion, days, newLaunchTick);
        FromTick = now;
        int span = days * GenDate.TicksPerDay;
        long toGame = now - Find.TickManager.TicksAbs;
        fixedLanes.Clear();
        passes.Clear();
        key.Clear();
        Missions.Clear();
        LaneThings.Clear();
        Covered = -1f;

        // Missions: each at its time, the limit as a tail, each hold hatched with its reason.
        var marks = new List<KitTimeMark>();
        var holds = new List<KitTimeHold>();
        foreach (PhobosMission mission in WorldComponent_PhobosMissions.Current?.Missions.OrderBy(static mission => mission.tick) ?? Enumerable.Empty<PhobosMission>())
        {
            int limit = mission.kind?.Worker.HoldHours(mission) ?? mission.holdLimitHours;
            int at = (int)(mission.tick + toGame), tail = limit > 0 ? at + limit * GenDate.TicksPerHour : -1;
            string what = SiloLines.Goes(mission).CapitalizeFirst() + ", " + mission.Place;
            marks.Add(new KitTimeMark(at, mission.order ? KitColours.Good : KitColours.Quiet, what, tail));
            if (mission.heldSince >= 0 && mission.kind != null)
            {
                int held = (int)(mission.heldSince + toGame);
                holds.Add(new KitTimeHold(held, held + limit * GenDate.TicksPerHour, mission.kind.Worker.Look(mission).Says));
            }
            Missions.Add(mission);
        }
        if (Missions.Count > 0) key.Add(new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyPlanned".Translate().Resolve(), KitKeyShape.Mark));
        // The launch being planned: a pale mark at its time, so the steps below are seen to feed this lane (LC60).
        if (newLaunchTick >= 0)
        {
            string what = "PhobosLaunchCtl_NewMarkTip".Translate().Resolve();
            marks.Add(new KitTimeMark((int)(System.Math.Max(newLaunchTick, Find.TickManager.TicksAbs) + toGame), SpaceGlobe.TrialColour, what) { Label = "PhobosLaunchCtl_NewMark".Translate().Resolve() });
            key.Add(new KitKeyEntry(SpaceGlobe.TrialColour, LaunchTerms.ThisLaunch, KitKeyShape.Mark));
        }
        fixedLanes.Add(new KitLane("PhobosLaunchCtl_LaneMissions".Translate().Resolve(), Marks: marks, Holds: holds));
        if (!place.Valid) return;

        // The place's cover by all our satellites, and the trial's beside it, pale.
        SpaceCoverPlace cover = SpaceCover.Over(placeLabel, place, trial);
        var all = Stretches(cover.All, now, span, KitColours.Good, null);
        if (cover.Trial != null) all.AddRange(Stretches(cover.Trial, now, span, SpaceGlobe.TrialColour, LaunchTerms.ThisLaunch));
        fixedLanes.Add(new KitLane("PhobosLaunchCtl_LaneCover".Translate(placeLabel.Named("PLACE")).Resolve(), Spans: all));
        Covered = cover.Covered;
        key.Insert(0, new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyCover".Translate().Resolve()));
        bool anyWorn = false, anyTheirs = false;
        KindMarkFace? theirMark = null;

        // Each satellite the filter shows, ours first (LC49): its passes over the place, and the worn-by day of ours; the dead dim, and others' that the
        // colony knows of in red. One the filter dims never rises here, so its lane is empty and its name faint (LC54).
        foreach ((WorldObject_PhobosSpaceThing thing, OrbitShow show) in filter.Shown)
        {
            Color colour = thing.Ours ? SpaceGlobe.ColourOf(thing) : Theirs;
            List<KitTimeStretch> spans = thing.Dead || thing.TrackOver(place) is not { } track ? new List<KitTimeStretch>()
                : Stretches(SpaceCover.SpansOver(track, thing.Clock, double.NegativeInfinity, colour), now, span, colour, thing.Label);
            var worn = new List<KitTimeMark>();
            if (thing.Ours && !thing.Dead && thing.Ages && thing.WornInDays is var days_ and > 0 and < 10000)
                worn.Add(new KitTimeMark(now + (int)(days_ * GenDate.TicksPerDay), KitColours.Caution, "PhobosLaunchCtl_WornBy".Translate(thing.Label.Named("SATELLITE")).Resolve()));
            string label = thing.Dead ? "PhobosLaunchCtl_LaneDead".Translate(thing.Label.Named("SATELLITE")).Resolve()
                : thing.Ours ? thing.Label : "PhobosLaunchCtl_LaneTheirs".Translate(thing.Label.Named("SATELLITE")).Resolve();
            passes.Add(new KitLane(label, Spans: spans, Marks: worn) { Faint = show == OrbitShow.Faint, Face = thing.Kind?.Mark, FaceColour = colour });
            LaneThings.Add(thing);
            anyWorn |= worn.Count > 0;
            anyTheirs |= !thing.Ours;
            if (!thing.Ours) theirMark ??= thing.Kind?.Mark;
        }
        // The key: each kind of ours that has a lane, with the mark at its head (LC76) in the colour its passes are drawn in, then others', then the worn-by day.
        if (filter.Is(OrbitSwitch.Ours))
            foreach ((PhobosSpaceKindDef kind, int _) in filter.Kinds)
                if (filter.ShowsKind(kind)) key.Add(new KitKeyEntry(kind.plannerColour, kind.label) { Face = kind.Mark });
        if (anyTheirs) key.Add(new KitKeyEntry(Theirs, "PhobosLaunchCtl_KeyTheirs".Translate().Resolve()) { Face = theirMark });
        if (anyWorn) key.Add(new KitKeyEntry(KitColours.Caution, "PhobosLaunchCtl_KeyWorn".Translate().Resolve(), KitKeyShape.Mark));
        if (Seen.Wants("radio.launch-control-marks", null, "lanes") && LaneThings.Select(static thing => thing.Kind).Where(static kind => kind != null).Distinct().Count() is > 0 and var marked)
            Seen.Note("radio.launch-control-marks", null, marked + " kinds marked on the lanes", "lanes", new[] { new KeyValuePair<string, double>("kinds", marked) });
        int lanes = fixedLanes.Count + passes.Count;
        if (Seen.Wants("radio.launch-control-timeline"))
            Seen.Note("radio.launch-control-timeline", null, lanes + " lanes over " + days + " days", null,
                new[] { new KeyValuePair<string, double>("lanes", lanes), new KeyValuePair<string, double>("days", days) });
    }

    /// <summary>A kept day of spans, as shares of the day from now, laid over the whole span in the game's ticks: the day again each day after.</summary>
    List<KitTimeStretch> Stretches(IEnumerable<KitSpan> spans, int now, int span, Color colour, string? tip)
    {
        day.Clear();
        foreach (KitSpan one in spans) day.Add((now + (int)(one.From * GenDate.TicksPerDay), now + (int)(one.To * GenDate.TicksPerDay)));
        LaunchControlRule.Repeat(day, now, GenDate.TicksPerDay, now, span, repeated);
        return repeated.Select(stretch => new KitTimeStretch(stretch.From, stretch.To, colour, tip)).ToList();
    }
}
