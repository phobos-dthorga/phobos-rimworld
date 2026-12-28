using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a sensor that sends nothing sees, and what a radar turned down still does (docs/development/vehicle-f35b-signature-sensors.md, JS7, JS8 and JS10).
/// Game-free, no roll. A radar's own distances are <see cref="RadarRule"/>'s; this holds what follows from its power alone.
/// </summary>
public static class SensorRule
{
    /// <summary>The heat of an aircraft with its engines stopped or idling, against full power without an afterburner: its skin, warmed by the sun and the air
    /// [authored].</summary>
    public const double SkinHeat = 0.1;

    /// <summary>A missile's motor while it burns, on the same scale [authored: small, but far hotter than a jet's pipe].</summary>
    public const double MissileHeat = 2.0;

    /// <summary>
    /// How far a heat sensor sees something this hot, metres. What reaches it falls with the square of the distance, so the distance goes as the square root of
    /// the heat: twice as hot is seen 1.41 times as far. <paramref name="clearMetres"/> is its distance to an aircraft at full power in clear air, and
    /// <paramref name="air"/> the share the weather leaves.
    /// </summary>
    public static double HeatMetres(double clearMetres, double heat, double air) =>
        Math.Max(0.0, clearMetres) * Math.Sqrt(Math.Max(SkinHeat, heat)) * Math.Clamp(air, 0.0, 1.0);

    /// <summary>What a radar turned down still sees, against its own distance at full power: the echo falls with the fourth power of the distance, so a hundredth of
    /// the power sees 0.32 times as far.</summary>
    public static double QuietSeen(double watts, double quietWatts) => Math.Pow(Share(watts, quietWatts), 0.25);

    /// <summary>How far off it is heard then, against full power: a listener is reached once, by the square, so a hundredth of the power is heard 0.1 times as far.
    /// Turning a radar down always loses less sight than it gains in quiet.</summary>
    public static double QuietHeard(double watts, double quietWatts) => Math.Sqrt(Share(watts, quietWatts));

    static double Share(double watts, double quietWatts) => watts <= 0.0 || quietWatts <= 0.0 ? 1.0 : Math.Clamp(quietWatts / watts, 0.0, 1.0);

    /// <summary>Whether a sensor pointed this way, looking this wide, covers that bearing; degrees.</summary>
    public static bool Covers(double headingDegrees, double sectorDegrees, double bearingDegrees)
    {
        if (sectorDegrees >= 360.0) return true;
        double off = Math.Abs((bearingDegrees - headingDegrees) % 360.0);
        if (off > 180.0) off = 360.0 - off;
        return off <= sectorDegrees / 2.0;
    }
}
