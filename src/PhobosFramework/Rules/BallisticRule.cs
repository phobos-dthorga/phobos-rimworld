using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A ballistic missile's flight between two places, by sums (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB11). How long it
/// flies over a minimum-energy path, how high it is part-way, and whether a place is in reach. Every figure is a labelled approximation: the
/// time is fitted to the round figures often given (about 30 minutes for 10,000 km, under 15 for 3,000; unverified), and the height is a
/// parabola whose top is a quarter of the ground distance, near a minimum-energy path's [authored]. Game-free, and in the core because a
/// silo, a submarine's tubes and another mod's missile all fly the same way.
/// </summary>
public static class BallisticRule
{
    /// <summary>The minutes any flight takes however short: the climb and the fall [authored, fitted].</summary>
    public const double BaseMinutes = 7.0;

    /// <summary>The minutes added for each 1,000 km of ground covered [authored, fitted].</summary>
    public const double MinutesPerThousandKm = 2.3;

    /// <summary>The top of the path, as a share of its ground distance [authored, near a minimum-energy path's].</summary>
    public const double ApogeeShare = 0.25;

    /// <summary>The game's ticks in one game minute: an hour is 2,500 ticks.</summary>
    public const double TicksPerMinute = 2500.0 / 60.0;

    /// <summary>The minutes a flight of this ground distance takes.</summary>
    public static double FlightMinutes(double groundKm) => BaseMinutes + MinutesPerThousandKm * Math.Max(0.0, groundKm) / 1000.0;

    /// <summary>The game ticks a flight of this ground distance takes, at least one.</summary>
    public static int FlightTicks(double groundKm) => Math.Max(1, (int)Math.Round(FlightMinutes(groundKm) * TicksPerMinute));

    /// <summary>The top of the path, in km above the ground.</summary>
    public static double ApogeeKm(double groundKm) => ApogeeShare * Math.Max(0.0, groundKm);

    /// <summary>How high it is at a share of its flight (0 at launch, 1 at arrival), in km: a parabola, 0 at both ends.</summary>
    public static double HeightKm(double groundKm, double progress)
    {
        double p = Math.Clamp(progress, 0.0, 1.0);
        return 4.0 * ApogeeKm(groundKm) * p * (1.0 - p);
    }

    /// <summary>Its share of the flight done at a tick, from when it left and when it arrives.</summary>
    public static double Progress(long now, long launched, long arrives) =>
        arrives <= launched ? 1.0 : Math.Clamp((now - launched) / (double)(arrives - launched), 0.0, 1.0);

    /// <summary>Whether a place this far is in reach of a missile of this reach. A place under it (0 km) is never: it would strike its own launcher.</summary>
    public static bool InReach(double groundKm, double reachKm) => groundKm > 0.0 && groundKm <= reachKm;
}
