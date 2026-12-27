using System;

namespace Phobos.Framework.Rules;

/// <summary>Why a loud machine is held off, if it is.</summary>
public enum PlantHold
{
    Runs,
    /// <summary>It burns fuel and there is no air for it.</summary>
    NoAir,
    /// <summary>The boat is rigged for quiet.</summary>
    Quiet,
}

/// <summary>
/// Rig for quiet against a boat's charge, game-free (Framework 0.906.0, slice sub-s14; SF7 in docs/development/submarine-finding-and-depth.md; the
/// owner's answer to card sub-quiet-plant, "Yes, unless her charge is low"): the order stops her generators only while the batteries that take over
/// can well carry what leans on them, so a flat battery never follows from the order.
/// </summary>
/// <remarks>For a next game: a caller gives stored charge, what it holds full, and what it must carry.</remarks>
public static class QuietPlantRule
{
    /// <summary>The share of a full charge under which her charge is low [A]: above the tenth that is kept for what is never shed, and above where
    /// speed is shed (a fifth), so the generators are back before either.</summary>
    public const double LowShare = 0.25;

    /// <summary>The hours the charge must last by itself, whatever its share [A]: a small battery under a heavy draw is flat within an hour.</summary>
    public const double LeastHours = 3.0;

    /// <summary>How many times the least her reserve must reach before the generators stop again [A]: half a charge and six hours.</summary>
    public const double StopAgainAt = 2.0;

    /// <summary>
    /// Her charge as a multiple of the least she may be quiet on: under 1 it is low. The worse of its share and its hours. With no battery it is
    /// nothing while anything leans on it, and unbounded when nothing does.
    /// </summary>
    public static double Reserve(double storedWattDays, double fullWattDays, double drawWatts)
    {
        double stored = Clean(storedWattDays), full = Clean(fullWattDays), draw = Clean(drawWatts);
        if (full <= 0.0) return draw > 0.0 ? 0.0 : double.PositiveInfinity;
        double byShare = stored / full / LowShare;
        return draw > 0.0 ? Math.Min(byShare, stored * 24.0 / draw / LeastHours) : byShare;
    }

    /// <summary>Whether her generators run on through the order: from the moment her reserve is under the least until it is well past it
    /// (<see cref="CutOutRule"/>), so they never start and stop at the edge.</summary>
    public static bool RunsOn(bool was, double reserve) => CutOutRule.CutOff(was, reserve < 1.0, -reserve, -StopAgainAt);

    /// <summary>What a loud machine does now. Air comes first: nothing burns without it. A machine her crew switched on by hand keeps their order.</summary>
    public static PlantHold Hold(bool burnsAir, bool breathes, bool quiet, bool crewsOwn, bool runsOn) =>
        burnsAir && !breathes ? PlantHold.NoAir : quiet && !crewsOwn && !runsOn ? PlantHold.Quiet : PlantHold.Runs;

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}
