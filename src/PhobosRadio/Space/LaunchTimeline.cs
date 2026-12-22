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
/// known to the colony</b>, in red, with their passes over it. A service: it reads and builds, the window draws on <see cref="KitTimeLanes"/>.
/// <para>Passes over more than a day repeat the kept day (<see cref="LaunchControlRule.Repeat"/>): every lap the settings offer divides a day, so a
/// longer span costs no more sums.</para>
/// <para>Cost: nothing while launch control is shut. Open, every <see cref="ReadEvery"/> ticks and on each change of the trial, the place or the span:
/// each satellite's kept day of passes over one place (a few passes each), as the planner's Cover view did for every place.</para>
/// </summary>
public sealed class LaunchTimeline
{
    public const int ReadEvery = WorldComponent_PhobosMissions.LookTicks;

    /// <summary>Others' satellites, in red, as the world map's warnings are.</summary>
    static readonly Color Theirs = new(0.85f, 0.30f, 0.28f);

    readonly List<KitLane> lanes = new();
    readonly List<(int From, int To)> day = new(), repeated = new();
    int readTick = -99999, trialRead = -1, daysRead = -1;
    PlanetTile placeRead = PlanetTile.Invalid;

    /// <summary>The lanes as drawn; the missions' lane first.</summary>
    public IReadOnlyList<KitLane> Lanes => lanes;

    /// <summary>The missions in the order the first lane shows them, so a click on one can choose it.</summary>
    public List<PhobosMission> Missions { get; } = new();

    /// <summary>The satellite each lane after the place's shows, by lane; null for the missions' and the place's.</summary>
    public List<WorldObject_PhobosSpaceThing?> LaneThings { get; } = new();

    /// <summary>The tick the lanes start at, in the game's ticks: now, as last read.</summary>
    public int FromTick { get; private set; }

    public void Stale() => readTick = -99999;

    /// <summary>Reads the lanes again where due: over <paramref name="days"/> days, the cover over <paramref name="place"/> (none: no cover lanes), with the
    /// trial's beside it.</summary>
    public void Read(int days, PlanetTile place, string placeLabel, TrialSatellite? trial)
    {
        int now = Find.TickManager.TicksGame;
        int trialVersion = trial?.Version ?? -1;
        if (now - readTick < ReadEvery && now >= readTick && trialVersion == trialRead && days == daysRead && place == placeRead) return;
        (readTick, trialRead, daysRead, placeRead) = (now, trialVersion, days, place);
        FromTick = now;
        int span = days * GenDate.TicksPerDay;
        long toGame = now - Find.TickManager.TicksAbs;
        lanes.Clear();
        Missions.Clear();
        LaneThings.Clear();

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
        lanes.Add(new KitLane("PhobosLaunchCtl_LaneMissions".Translate().Resolve(), Marks: marks, Holds: holds));
        LaneThings.Add(null);
        if (!place.Valid) return;

        // The place's cover by all our satellites, and the trial's beside it, pale.
        SpaceCoverPlace cover = SpaceCover.Over(placeLabel, place, trial);
        var all = Stretches(cover.All, now, span, KitColours.Good, null);
        if (cover.Trial != null) all.AddRange(Stretches(cover.Trial, now, span, SpaceGlobe.TrialColour, "PhobosSatPlan_TrialShort".Translate().Resolve()));
        lanes.Add(new KitLane("PhobosLaunchCtl_LaneCover".Translate(placeLabel.Named("PLACE")).Resolve(), Spans: all));
        LaneThings.Add(null);

        // Each satellite of ours: its passes over the place, its worn-by day; the dead dim.
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            List<KitTimeStretch> spans = satellite.Dead || satellite.TrackOver(place) is not { } track ? new List<KitTimeStretch>()
                : Stretches(SpaceCover.SpansOver(track, satellite.Clock, double.NegativeInfinity, SpaceGlobe.ColourOf(satellite)), now, span, SpaceGlobe.ColourOf(satellite), satellite.Label);
            var worn = new List<KitTimeMark>();
            if (!satellite.Dead && satellite.Ages && satellite.WornInDays is var days_ and > 0 and < 10000)
                worn.Add(new KitTimeMark(now + (int)(days_ * GenDate.TicksPerDay), KitColours.Caution, "PhobosLaunchCtl_WornBy".Translate(satellite.Label.Named("SATELLITE")).Resolve()));
            string label = satellite.Dead ? "PhobosLaunchCtl_LaneDead".Translate(satellite.Label.Named("SATELLITE")).Resolve() : satellite.Label;
            lanes.Add(new KitLane(label, Spans: spans, Marks: worn));
            LaneThings.Add(satellite);
        }

        // Others' recon satellites the colony knows of, in red, with their passes over the place (the planner's Globe view listed them).
        foreach (WorldObject_PhobosWatcherSatellite other in Watchers.Known())
        {
            List<KitTimeStretch> spans = other.TrackOver(place) is { } track
                ? Stretches(SpaceCover.SpansOver(track, other.Clock, double.NegativeInfinity, Theirs), now, span, Theirs, other.Label)
                : new List<KitTimeStretch>();
            lanes.Add(new KitLane("PhobosLaunchCtl_LaneTheirs".Translate(other.Label.Named("SATELLITE")).Resolve(), Spans: spans));
            LaneThings.Add(other);
        }
        if (Seen.Wants("radio.launch-control-timeline"))
            Seen.Note("radio.launch-control-timeline", null, lanes.Count + " lanes over " + days + " days", null,
                new[] { new KeyValuePair<string, double>("lanes", lanes.Count), new KeyValuePair<string, double>("days", days) });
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
