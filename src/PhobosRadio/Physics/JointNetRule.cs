using System;

namespace Phobos.Radio.Physics;

/// <summary>How one station comes in at another: not at all, with part of it lost in the noise, or clearly.</summary>
public enum NetHeard { No, Faint, Clear }

/// <summary>
/// The research net's sums (Radio 0.176.0; docs/development/radio-data-links.md, DL77): which evening it is on, how a station comes in by the decibels its signal has
/// to spare, and how far a season's work has come. Game-free.
/// </summary>
public static class JointNetRule
{
    /// <summary>The days from this one to the net's next evening, 0 on the evening itself. Each world has an evening of its own.</summary>
    public static int DaysTo(long day, int seed, int everyDays)
    {
        int every = Math.Max(1, everyDays);
        int past = (int)((day + (uint)seed % every) % every);
        return past == 0 ? 0 : every - past;
    }

    public static NetHeard Heard(double marginDb, double workableDb, double cleanDb) =>
        marginDb >= cleanDb ? NetHeard.Clear : marginDb >= workableDb ? NetHeard.Faint : NetHeard.No;

    /// <summary>Whether a season's work has begun (0), is well under way (1) or is nearly done (2), by the part of the season that has passed.</summary>
    public static int Along(double part) => part < 1.0 / 3 ? 0 : part < 2.0 / 3 ? 1 : 2;
}
