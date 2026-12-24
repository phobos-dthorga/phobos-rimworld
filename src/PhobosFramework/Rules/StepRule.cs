namespace Phobos.Framework.Rules;

/// <summary>
/// Work done in steps, one after another (docs/development/machine-systems.md, MS21; slice ms-s11): charge, heat, hold, cool, discharge, clean. One figure
/// holds it all: 0 while nothing runs, else the step's number with how far through its least time it is behind the point, so 2.5 is half-way through the
/// second. Game-free: a game brings the conditions, and what it saves.
/// </summary>
public static class StepRule
{
    /// <summary>The furthest a step stands while it waits for its end: never the next step's number.</summary>
    public const double AlmostDone = 0.999;

    /// <summary>The longest span one move covers, in hours: a long absence is caught up in moves of this, each step following the last.</summary>
    public const double LongestMove = 0.25;

    /// <summary>The step it is in, from 1, or 0 for none.</summary>
    public static int StepOf(double at, int count) => at < 1 ? 0 : at >= count + 1 ? count : (int)at;

    /// <summary>How far through the step's least time it is, 0 to 1.</summary>
    public static double Share(double at) => at < 1 ? 0 : at - System.Math.Floor(at);

    /// <summary>
    /// Where the work stands after a span. While what the step needs does not hold, it stands still. Once its least time is done and what ends it holds, the
    /// next step begins at the next span; after the last, nothing runs.
    /// </summary>
    public static double After(double at, double hours, double least, bool needsHold, bool ends, int count)
    {
        int step = StepOf(at, count);
        if (step == 0) return 0;
        if (!needsHold || hours <= 0) return at;
        double share = least > 0 ? Share(at) + hours / least : 1;
        if (share >= AlmostDone && ends) return step < count ? step + 1 : 0;
        return step + System.Math.Min(share, AlmostDone);
    }
}
