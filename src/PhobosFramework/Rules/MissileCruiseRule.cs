using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A cruise missile's flight between two places, by sums (Framework 0.766.0; docs/development/strategic-submarine-tubes.md, TB19). Unlike a
/// ballistic missile it flies low all the way at a steady speed below that of sound, so it takes hours, not minutes, and a radar sees it only once
/// it comes over that radar's horizon: the radar's own sums decide that from the height it flies at. The climb after launch and the dive at the end
/// are left out [a simplification]: they are minutes in a flight of hours. Game-free.
/// </summary>
public static class MissileCruiseRule
{
    /// <summary>The game's ticks in one game hour.</summary>
    public const double TicksPerHour = 2500.0;

    /// <summary>The game hours a flight of this ground distance takes at this speed.</summary>
    public static double FlightHours(double groundKm, double kmh) => kmh <= 0.0 ? 0.0 : Math.Max(0.0, groundKm) / kmh;

    /// <summary>The game ticks a flight of this ground distance takes at this speed, at least one.</summary>
    public static int FlightTicks(double groundKm, double kmh) => Math.Max(1, (int)Math.Round(FlightHours(groundKm, kmh) * TicksPerHour));
}
