using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Turning on the spot (Framework 0.891.0; docs/development/aircraft-orders.md, AO4): which of the four headings comes next, and how long the turn
/// takes. Angles are degrees clockwise from north. Game-free.
/// </summary>
public static class SpotTurnRule
{
    /// <summary>Ticks any quarter turn takes, whatever the size: the brakes off, the nosewheel over, the brakes on (authored).</summary>
    public const int BaseTicks = 60;

    /// <summary>Ticks a quarter turn takes for each cell of the longest side: a long aircraft's tail has farther to swing (authored).</summary>
    public const int TicksPerCell = 30;

    /// <summary>The heading of four a turn ends at: the next one round, so a quarter turn from one of the four and an eighth from between them.</summary>
    public static int Next(double angle, bool clockwise)
    {
        double quarters = Normal(angle) / 90;
        // A hair's breadth off one of the four is that one.
        double nearest = Math.Round(quarters);
        if (Math.Abs(quarters - nearest) < 0.01) quarters = nearest;
        double next = clockwise ? Math.Floor(quarters) + 1 : Math.Ceiling(quarters) - 1;
        return (int)Normal(next * 90);
    }

    /// <summary>How long a turn of so many degrees takes an aircraft this long, ticks.</summary>
    public static int Ticks(int longestSideCells, double degrees) =>
        Math.Max(1, (int)Math.Round((BaseTicks + TicksPerCell * Math.Max(1, longestSideCells)) * Math.Abs(degrees) / 90));

    static double Normal(double angle)
    {
        double a = angle % 360;
        return a < 0 ? a + 360 : a;
    }
}

/// <summary>
/// Whether an aircraft has fired itself dry (Framework 0.891.0; docs/development/aircraft-orders.md, AO3): its weapons held rounds at some look and
/// hold none at this one. One sent up empty, or with no weapon that counts, never runs dry. Game-free; the caller keeps <c>Held</c> between
/// looks, and clears it once it has acted.
/// </summary>
public static class DryWatchRule
{
    public static (bool Held, bool Dry) Look(bool held, bool armed, bool rounds)
    {
        if (!armed) return (false, false);
        if (rounds) return (true, false);
        return (held, held);
    }
}
