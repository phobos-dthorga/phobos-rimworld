using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The arithmetic of the timed sections a recording reads (Framework 0.898.0, slice ms-s6; MS15 of docs/development/machine-systems.md), game-free:
/// how many sections get a line of their own, and what the timing itself cost, which the shared rule asks every measuring tool to say apart.
/// </summary>
public static class SectionMeterRule
{
    /// <summary>The most sections with a line of their own in one recording (an agent's figure, for the owner to revise). There were about 40 on
    /// 24 Dec 2026; a tool that reads counters keeps about a thousand lines in all, and each section takes three.</summary>
    public const int MostSections = 150;

    /// <summary>The line every section past <see cref="MostSections"/> is added into, so nothing is dropped unsaid.</summary>
    public const string TheRest = "every other section";

    /// <summary>The line of the timing's own cost, worked out as <see cref="OwnMs"/>.</summary>
    public const string Own = "the timing itself";

    /// <summary>How many empty sections are timed to learn what one costs, after <see cref="WarmUpRuns"/> that are thrown away.</summary>
    public const int CalibrationRuns = 1000, WarmUpRuns = 200;

    /// <summary>What one timed section costs, in clock ticks, from a run of empty ones; never below nothing.</summary>
    public static double CostOfOne(long elapsed, int runs) => runs > 0 && elapsed > 0 ? (double)elapsed / runs : 0.0;

    /// <summary>What the timing itself has cost so far: every section timed, at the cost of an empty one, in milliseconds.</summary>
    public static double OwnMs(long calls, double ticksForOne, long frequency) =>
        calls > 0 && ticksForOne > 0 && frequency > 0 ? calls * ticksForOne * 1000.0 / frequency : 0.0;

    /// <summary>A sum since the last reset. The sums themselves only ever grow, since a counter a tool reads must never step back.</summary>
    public static long Since(long now, long atReset) => Math.Max(0, now - atReset);
}
