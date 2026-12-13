using System;

namespace Phobos.Framework.Computing;

/// <summary>How far a job has come: work units done, and the tick they were last settled at (as a transfer's, DL2).</summary>
public record struct JobProgress(double Done, long At);

/// <summary>
/// A computer's jobs (Framework 0.649.0; docs/development/computers-kit.md, CK4, CK10 and CK29): how fast one runs, how far it has come, and what research
/// help gives. Nothing a tick: a job is settled when it starts, ends, or its machine's speed changes, and at the machine's look. Game-free.
/// </summary>
public static class ComputerJobRule
{
    /// <summary>The share of speed a job keeps without its memory free (CK4 [authored]): a quarter, and the queue says why.</summary>
    public const double MemoryShortShare = 0.25;

    /// <summary>Research points a hundred work units make (the owner's card of 13 Dec 2026, "Up to a quarter": 100 units make 5 points).</summary>
    public const double PointsPerUnit = 0.05;

    /// <summary>The most of any one project machines may do (the owner's card of 13 Dec 2026): a quarter; the rest is for researchers.</summary>
    public const double MachinesMostShare = 0.25;

    public const double TicksPerHour = 2500;

    /// <summary>The share of its own speed each extra machine sharing a job adds (CK11 [authored]: nine tenths, the rest lost to splitting the work).</summary>
    public const double SharedShare = 0.9;

    /// <summary>A shared job's speed (Framework 0.659.0, CK11): its own machine's, and <see cref="SharedShare"/> of the speeds the machines sharing it would
    /// each run it at alone.</summary>
    public static double Shared(double ownRate, double helpersRate) => Math.Max(0, ownRate) + SharedShare * Math.Max(0, helpersRate);

    /// <summary>Whether a job needs more memory than the machine has.</summary>
    public static bool Short(double needGb, double haveGb) => needGb > haveGb + 1e-9;

    /// <summary>
    /// Work units an hour a job runs at: the machine's work an hour, times its graphics' multiplier for a wide job and its mind's for a job a mind helps
    /// (Framework 0.653.0), a quarter without its memory, and the share of full speed the machine runs at now (nought while stopped).
    /// </summary>
    public static double UnitsPerHour(double workPerHour, double wideMultiplier, bool wide, double needGb, double haveGb, double speedFactor, bool mind = false,
        double mindMultiplier = 1)
    {
        if (workPerHour <= 0 || speedFactor <= 0) return 0;
        double rate = workPerHour * (wide ? Math.Max(1, wideMultiplier) : 1) * (mind ? Math.Max(1, mindMultiplier) : 1) * Math.Min(1, speedFactor);
        return Short(needGb, haveGb) ? rate * MemoryShortShare : rate;
    }

    /// <summary>Brings a job up to <paramref name="now"/> at a speed; whether it is whole. A job not started yet starts now.</summary>
    public static bool Settle(ref JobProgress progress, double work, long now, double unitsPerHour)
    {
        if (progress.At <= 0 || now < progress.At) progress.At = now;
        double hours = (now - progress.At) / TicksPerHour;
        if (hours > 0 && unitsPerHour > 0) progress.Done = Math.Min(work, progress.Done + hours * unitsPerHour);
        progress.At = now;
        return progress.Done >= work - 1e-9;
    }

    /// <summary>Hours until a job is whole at this speed; infinity at none.</summary>
    public static double HoursLeft(double work, double done, double unitsPerHour) =>
        unitsPerHour <= 0 ? double.PositiveInfinity : Math.Max(0, work - done) / unitsPerHour;

    /// <summary>The share of a job done, 0 to 1.</summary>
    public static double Share(double work, double done) => work <= 0 ? 1 : Math.Clamp(done / work, 0, 1);

    /// <summary>
    /// Research points work units make, as the game's research does: the storyteller's research speed, the project's cost factor for the colony's tech level,
    /// and the dev setting for fast research.
    /// </summary>
    public static double Points(double units, double difficultyFactor, double costFactor, bool fastResearch, double fastFactor = 500)
    {
        if (units <= 0 || costFactor <= 0) return 0;
        return units * PointsPerUnit * difficultyFactor / costFactor * (fastResearch ? fastFactor : 1);
    }

    /// <summary>Points machines may still put into a project of this cost, having put in so many.</summary>
    public static double ResearchRoom(double cost, double byMachines) => Math.Max(0, cost * MachinesMostShare - Math.Max(0, byMachines));

    /// <summary>The share of the time a running computer works (its draw between its idle third and its whole, CK9): all of it while a job runs.</summary>
    public static double BusyShare(bool working) => working ? 1 : 0;
}
