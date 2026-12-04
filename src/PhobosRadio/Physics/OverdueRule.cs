using System;

namespace Phobos.Radio.Physics;

/// <summary>How long a silence may last before somebody at home asks what has become of them, in game hours (Radio 0.189.0; docs/development/radio-mail.md, ML15).</summary>
public sealed class OverdueFigures
{
    /// <summary>A silence shorter than this is never asked about, wherever they ought to be.</summary>
    public float silentHours = 6f;
    /// <summary>After the hour they gave for getting there.</summary>
    public float graceHours = 12f;
    /// <summary>With no such hour: last heard on the move, and last heard standing still.</summary>
    public float movingHours = 24f;
    public float haltedHours = 72f;
}

/// <summary>
/// Whether a vehicle or a caravan is overdue (Radio 0.189.0). Only one that has been heard can be missed: whoever never had a radio that got home is never overdue. Game-free.
/// </summary>
public static class OverdueRule
{
    /// <summary>
    /// The tick from which it is overdue, were nothing more heard of it, or null where it was never heard. <paramref name="heardAt"/> is nought for never, and
    /// <paramref name="expectedAt"/> is when it said it would be there, nought where it gave no hour.
    /// </summary>
    public static long? From(long heardAt, long expectedAt, bool moving, OverdueFigures figures, int ticksPerHour)
    {
        if (heardAt <= 0) return null;
        long least = heardAt + (long)(figures.silentHours * ticksPerHour);
        long from = expectedAt > 0 ? expectedAt + (long)(figures.graceHours * ticksPerHour) : heardAt + (long)((moving ? figures.movingHours : figures.haltedHours) * ticksPerHour);
        return Math.Max(least, from);
    }

    public static bool Overdue(long now, long heardAt, long expectedAt, bool moving, OverdueFigures figures, int ticksPerHour) =>
        From(heardAt, expectedAt, moving, figures, ticksPerHour) is { } from && now >= from;
}
