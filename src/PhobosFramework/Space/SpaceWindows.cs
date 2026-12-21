using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// Something a place may need from what is in orbit (Framework 0.605.0, SK10 in docs/development/satellite-kit.md): a name, and which things in
/// orbit serve it. The Radio registers talk and data; a mod adds its own (a camera's view, a weather eye) with <see cref="SpaceNeeds.Register"/>.
/// </summary>
public sealed class SpaceNeed
{
    /// <summary>Its name, stable: code finds it by this, never by words players read.</summary>
    public readonly string Key;
    /// <summary>Whether a thing in orbit serves it now. A dead one never does, whatever this says.</summary>
    public readonly Func<WorldObject_PhobosSpaceThing, bool> Serves;
    /// <summary>Its name as a player reads it, for a planner's column (Framework 0.606.0); none: a planner shows it in its own way, or not at all.</summary>
    public readonly Func<string>? Label;

    public SpaceNeed(string key, Func<WorldObject_PhobosSpaceThing, bool> serves, Func<string>? label = null)
    {
        Key = key;
        Serves = serves;
        Label = label;
    }
}

/// <summary>The needs a planner can plan for (Framework 0.605.0, SK10): each mod registers its own once, at start-up.</summary>
public static class SpaceNeeds
{
    static readonly List<SpaceNeed> needs = new();

    /// <summary>Every need registered, in the order they were.</summary>
    public static IReadOnlyList<SpaceNeed> All => needs;

    /// <summary>Registers a need, or gives back the one of that name already registered. With a <paramref name="label"/>, a planner shows it as a
    /// column of its own beside every place (Framework 0.606.0, SK10): how many hours a day it is served there, and its longest gap.</summary>
    public static SpaceNeed Register(string key, Func<WorldObject_PhobosSpaceThing, bool> serves, Func<string>? label = null)
    {
        if (Named(key) is { } known) return known;
        var need = new SpaceNeed(key, serves, label);
        needs.Add(need);
        return need;
    }

    /// <summary>The need of that name, or null.</summary>
    public static SpaceNeed? Named(string key)
    {
        foreach (SpaceNeed need in needs)
            if (need.Key == key) return need;
        return null;
    }

    /// <summary>Everything in orbit that serves a need now, in the world's order: alive, and served by the need's own test.</summary>
    public static IEnumerable<WorldObject_PhobosSpaceThing> Serving(SpaceNeed need)
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing is WorldObject_PhobosSpaceThing { Ours: true } up && !up.Dead && need.Serves(up)) yield return up;
    }
}

/// <summary>
/// Launch windows for a trial over a place (SPL9; the satellite kit's since Framework 0.605.0, SK10): what already covers the place for a need, and
/// the best times over the next day to launch. The sums are <see cref="LaunchWindowRule"/>'s; this reads the world for them.
/// <para>Cost: when asked only. One track for the heading tried (a day's passes), then one walk of its passes for each step through the day (96 at 15
/// minutes); the best heading tries 24 headings. All of it in the one frame: a screen that must stay smooth takes <see cref="SpaceWindowSearch"/>.</para>
/// </summary>
public static class SpaceWindows
{
    /// <summary>What already covers a place, before any launch (Radio 0.316.0): the hours a day the things serving the need cover it, and those of
    /// them that never set there.</summary>
    public readonly record struct Before(float CoveredHours, IReadOnlyList<string> NeverSet)
    {
        /// <summary>Whether it is covered all day already, so a launch can add no hours there.</summary>
        public bool AllDay => CoveredHours >= 24f - 0.05f;
    }

    /// <summary>What already covers a place for a need, before any launch.</summary>
    public static Before Already(PlanetTile place, SpaceNeed need)
    {
        var never = new List<string>();
        foreach (WorldObject_PhobosSpaceThing thing in SpaceNeeds.Serving(need))
            if (thing.TrackOver(place) is { Always: true }) never.Add(thing.Label);
        return new Before((float)SpanRule.Covered(OthersOver(place, need)) * 24f, never);
    }

    /// <summary>The best times over the next day to launch the trial for a place and need, best first, at least an hour apart, tried every
    /// <paramref name="stepMinutes"/> game minutes.</summary>
    public static List<LaunchWindow> For(SpaceTrial trial, PlanetTile place, SpaceNeed need, int stepMinutes, int most = 3)
    {
        if (trial.Track(place) is not { } track) return new List<LaunchWindow>();
        int step = StepTicks(stepMinutes);
        return LaunchWindowRule.Best(OthersOver(place, need), track, Find.TickManager.TicksAbs, GenDate.TicksPerDay, step, GenDate.TicksPerHour, most);
    }

    /// <summary>The heading, in steps of the trial's, that covers the place most, with its best window; the trial is left at that heading.</summary>
    public static float BestHeading(SpaceTrial trial, PlanetTile place, SpaceNeed need, int stepMinutes)
    {
        float best = LaunchWindowRule.BestHeading(trial.HeadingDegrees, SpaceTrial.HeadingStep, heading =>
        {
            trial.SetHeading(heading);
            return For(trial, place, need, stepMinutes, 1) is { Count: > 0 } found ? found[0] : null;
        });
        trial.SetHeading(best);
        return best;
    }

    internal static int StepTicks(int stepMinutes) => Math.Max(1, stepMinutes) * GenDate.TicksPerHour / 60;

    /// <summary>The passes over the next day of everything serving the need over a place, as shares of the day.</summary>
    static List<(double, double)> OthersOver(PlanetTile place, SpaceNeed need)
    {
        var spans = new List<(double, double)>();
        double day = GenDate.TicksPerDay;
        foreach (WorldObject_PhobosSpaceThing thing in SpaceNeeds.Serving(need))
        {
            if (thing.TrackOver(place) is not { } track) continue;
            LaunchWindowRule.AddPasses(spans, track, thing.Clock, day);
        }
        return spans;
    }
}

/// <summary>
/// A window search done in spare time (Framework 0.844.0; LC43 in docs/development/launch-control.md): the same windows as <see cref="SpaceWindows.For"/>
/// or the same heading as <see cref="SpaceWindows.BestHeading"/>, found a little each frame, with the best so far to show as it goes. The trial is only
/// read, never turned, so what is shown never jumps about. Its day begins at the moment it is made. On trial until launch control uses it
/// (docs/modding/stability.md).
/// <para><b>How to use it</b>: make one, call <see cref="Run"/> from your drawing on repaint, and make another when <see cref="Stale"/> says the trial has
/// changed since.</para>
/// <para>Cost: at most the budget's milliseconds a frame (<see cref="KitBudget"/>); nothing while it is not run, or once it is done. A step is one thing's
/// passes, one heading's track, or one launch time.</para>
/// </summary>
public sealed class SpaceWindowSearch
{
    readonly SpaceTrial trial;
    readonly PlanetTile place;
    readonly int version, stepTicks, most;
    readonly bool headings;
    readonly float startHeading;
    readonly long now;
    /// <summary>What already serves the place, with each one's clock as the search was made: a day later begun would be another day.</summary>
    readonly List<(WorldObject_PhobosSpaceThing Thing, double Clock)> serving = new();
    readonly List<(double, double)> others = new();
    readonly KitBudget budget = new();
    int looked;
    LaunchWindowSteps? day;
    LaunchHeadingSteps? round;

    SpaceWindowSearch(SpaceTrial trial, PlanetTile place, SpaceNeed need, int stepMinutes, int most, bool headings)
    {
        (this.trial, this.place, this.most, this.headings) = (trial, place, most, headings);
        (version, startHeading, now, stepTicks) = (trial.Version, trial.HeadingDegrees, Find.TickManager.TicksAbs, SpaceWindows.StepTicks(stepMinutes));
        foreach (WorldObject_PhobosSpaceThing thing in SpaceNeeds.Serving(need)) serving.Add((thing, thing.Clock));
        budget.Begin(Step, () => Done);
    }

    /// <summary>The best times over the next day to launch the trial as it stands (<see cref="SpaceWindows.For"/>).</summary>
    public static SpaceWindowSearch ForWindows(SpaceTrial trial, PlanetTile place, SpaceNeed need, int stepMinutes, int most = 3) =>
        new(trial, place, need, stepMinutes, most, headings: false);

    /// <summary>The heading that covers the place most (<see cref="SpaceWindows.BestHeading"/>). The trial is left as it is: turn it to
    /// <see cref="Heading"/> yourself, once it is done.</summary>
    public static SpaceWindowSearch ForHeading(SpaceTrial trial, PlanetTile place, SpaceNeed need, int stepMinutes) =>
        new(trial, place, need, stepMinutes, 1, headings: true);

    /// <summary>Whether the trial has changed since the search was made, so that its answer is another trial's.</summary>
    public bool Stale => trial.Version != version;

    /// <summary>Whether it is still looking.</summary>
    public bool Working => budget.Working;

    /// <summary>Whether it is slow, for a box or a line that says so (<see cref="KitSlowBox"/>).</summary>
    public bool Slow => budget.Working && budget.Slow;

    /// <summary>How much is done, from 0 to 1.</summary>
    public float Done => round?.Done ?? day?.Done ?? 0f;

    /// <summary>The best windows found so far, best first: of the trial's own heading, or the one best of <see cref="Heading"/>.</summary>
    public IReadOnlyList<LaunchWindow> Found => day != null ? day.Best : round?.Window is { } window ? new[] { window } : Array.Empty<LaunchWindow>();

    /// <summary>The best heading so far, in degrees; the trial's own where only its windows are looked for.</summary>
    public float Heading => round?.Heading ?? startHeading;

    /// <summary>Looks for this frame's share of time. True in the one call that finishes the search.</summary>
    public bool Run() => budget.Run();

    bool Step()
    {
        if (looked < serving.Count)
        {
            (WorldObject_PhobosSpaceThing thing, double clock) = serving[looked++];
            if (thing.TrackOver(place) is { } over) LaunchWindowRule.AddPasses(others, over, clock, GenDate.TicksPerDay);
            return true;
        }
        if (headings)
        {
            round ??= new LaunchHeadingSteps(startHeading, SpaceTrial.HeadingStep, heading => trial.TrackAt(heading, place), DayOf);
            return round.Step();
        }
        if (day == null)
        {
            if (trial.TrackAt(startHeading, place) is not { } track) return false;
            day = DayOf(track);
        }
        return day.Step();
    }

    LaunchWindowSteps DayOf(SkyTrack track) => new(others, track, now, GenDate.TicksPerDay, stepTicks, GenDate.TicksPerHour, most);
}
