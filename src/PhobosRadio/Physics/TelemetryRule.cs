using System;

namespace Phobos.Radio.Physics;

/// <summary>What a heard launch's telemetry did at one look: nothing new, first heard, or lost.</summary>
public enum TelemetryChange { None, Heard, Lost }

/// <summary>
/// Where a launched rocket is, seen from its pad, while its telemetry is listened for (Radio 0.442.0; docs/development/launch-kit.md, "Launch
/// telemetry"; the owner's card of 13 Dec 2026: "S/X Dual Feed with the option for UHF Telemetry for those with lesser technology"). Game-free.
/// <para>The flight is a labelled simplification [authored]: its height rises towards <see cref="TopMetres"/> as 1 − e^(−t/τ), with τ =
/// <see cref="RiseSeconds"/>, and it flies downrange at a steady acceleration (<see cref="DownrangeAccel"/>), which puts it below the pad's horizon
/// after about eight and a half minutes, near what a launch site sees of a real one. That flight runs <see cref="FlightSecondsPerTick"/> seconds
/// to each tick, so it takes about two minutes at the game's normal speed. The ground is a sphere of the planet's radius
/// (<see cref="PlanetRadiusMetres"/>); the air bends nothing.</para>
/// </summary>
public static class TelemetryRule
{
    public const double TopMetres = 200_000;
    public const double RiseSeconds = 180;
    public const double DownrangeAccel = 12;
    /// <summary>The pad to the colony's station, metres [authored]: they stand near each other on the same map.</summary>
    public const double PadMetres = 2_000;
    public const double PlanetRadiusMetres = 6_371_000;
    public const double FlightSecondsPerTick = 4.0 / 60.0;
    /// <summary>How often it is listened for, ticks: about four seconds at normal speed.</summary>
    public const int LookEveryTicks = 250;
    /// <summary>The longest it is listened for, ticks, whether heard or not.</summary>
    public const int MostTicks = 9_000;

    public static double FlightSeconds(int ticks) => Math.Max(0, ticks) * FlightSecondsPerTick;

    public static double HeightMetres(double seconds) => TopMetres * (1 - Math.Exp(-Math.Max(0, seconds) / RiseSeconds));

    public static double DownrangeMetres(double seconds) => 0.5 * DownrangeAccel * seconds * seconds;

    /// <summary>The straight-line distance from the station to the rocket, metres, over the curve of the ground.</summary>
    public static double SlantMetres(double seconds)
    {
        double along = DownrangeMetres(seconds) + PadMetres, up = HeightMetres(seconds);
        double angle = along / PlanetRadiusMetres;
        double x = (PlanetRadiusMetres + up) * Math.Sin(angle), z = (PlanetRadiusMetres + up) * Math.Cos(angle) - PlanetRadiusMetres;
        return Math.Sqrt(x * x + z * z);
    }

    /// <summary>The rocket's angle above the station's horizon, degrees; below 0 it is out of sight.</summary>
    public static double ElevationDegrees(double seconds)
    {
        double along = DownrangeMetres(seconds) + PadMetres, up = HeightMetres(seconds);
        double angle = along / PlanetRadiusMetres;
        double x = (PlanetRadiusMetres + up) * Math.Sin(angle), z = (PlanetRadiusMetres + up) * Math.Cos(angle) - PlanetRadiusMetres;
        return Math.Atan2(z, x) * 180.0 / Math.PI;
    }

    /// <summary>What changed at a look: first heard, or lost once heard (out of sight, too faint, or the listening over).</summary>
    public static TelemetryChange Step(bool heardBefore, bool hearsNow, bool over)
    {
        if (!heardBefore) return hearsNow && !over ? TelemetryChange.Heard : TelemetryChange.None;
        return !hearsNow || over ? TelemetryChange.Lost : TelemetryChange.None;
    }
}
