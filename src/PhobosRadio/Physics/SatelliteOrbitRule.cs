using System;

namespace Phobos.Radio.Physics;

/// <summary>A direction or a point in the world's space, in doubles (Radio 0.101.0). The planet's axis is +Y, as RimWorld's world is drawn.</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public double Dot(Vec3 o) => X * o.X + Y * o.Y + Z * o.Z;
    public Vec3 Cross(Vec3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
    public double Length => Math.Sqrt(Dot(this));
    public Vec3 Normalized => Length is var l && l > 0 ? new(X / l, Y / l, Z / l) : this;
    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator *(Vec3 a, double k) => new(a.X * k, a.Y * k, a.Z * k);

    /// <summary>The angle between two directions, in radians.</summary>
    public double AngleTo(Vec3 o) => Math.Acos(Math.Clamp(Normalized.Dot(o.Normalized), -1.0, 1.0));
}

/// <summary>When a satellite stands over a place, as the next pass finds it: ticks from now until it rises, and how long it stays up.</summary>
public readonly record struct SatellitePass(int StartsInTicks, int LastsTicks)
{
    public bool Now => StartsInTicks == 0;
}

/// <summary>
/// A satellite circling a great circle of the planet (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, step 2). Game-free.
/// The planet does not turn under it (as the game's world does not), so its path over the ground never changes: a place far from that
/// path never sees it. Its place is worked out from the clock, never stepped tick by tick.
/// </summary>
public static class SatelliteOrbitRule
{
    static readonly Vec3 Axis = new(0, 1, 0);

    /// <summary>
    /// The orbit's two axes for a circle passing straight over <paramref name="over"/>, heading <paramref name="headingRadians"/> from north
    /// towards east there: U is the point overhead at launch, V a quarter turn on along the path.
    /// </summary>
    public static (Vec3 U, Vec3 V) Plane(Vec3 over, double headingRadians)
    {
        Vec3 p = over.Normalized;
        Vec3 east = Axis.Cross(p);
        if (east.Length < 1e-9) east = new Vec3(1, 0, 0).Cross(p);
        east = east.Normalized;
        Vec3 north = p.Cross(east).Normalized;
        return (p, (north * Math.Cos(headingRadians) + east * Math.Sin(headingRadians)).Normalized);
    }

    /// <summary>How far round its circle the satellite has come since launch, in radians.</summary>
    public static double Phase(long ticksSinceLaunch, int lapTicks) =>
        lapTicks <= 0 ? 0.0 : 2.0 * Math.PI * (((ticksSinceLaunch % lapTicks) + lapTicks) % lapTicks) / lapTicks;

    /// <summary>The direction from the planet's centre to the satellite at this phase.</summary>
    public static Vec3 Direction(Vec3 u, Vec3 v, double phaseRadians) => (u * Math.Cos(phaseRadians) + v * Math.Sin(phaseRadians)).Normalized;

    /// <summary>
    /// The next pass over a ground place: now (StartsInTicks 0, LastsTicks what is left), or the next within one lap, or null when the
    /// satellite never stands the minimum elevation over it. One lap is sampled <paramref name="samples"/> times.
    /// </summary>
    public static SatellitePass? NextPass(Vec3 place, Vec3 u, Vec3 v, double phaseNow, int lapTicks, double planetRadiusMetres, double heightMetres,
        double minElevationRadians, int samples = 360)
    {
        if (lapTicks <= 0 || samples <= 0) return null;
        double step = 2.0 * Math.PI / samples;
        bool Up(int k) => OrbitRule.Reaches(place.AngleTo(Direction(u, v, phaseNow + k * step)), planetRadiusMetres, heightMetres, minElevationRadians);
        int start = -1;
        for (int k = 0; k <= samples; k++)
        {
            if (!Up(k)) continue;
            start = k;
            break;
        }
        if (start < 0) return null;
        int end = start;
        while (end - start < samples && Up(end + 1)) end++;
        int ticksPerSample = Math.Max(1, lapTicks / samples);
        return new SatellitePass(start * ticksPerSample, (end - start + 1) * ticksPerSample);
    }

    /// <summary>
    /// The straight-line distance between two things above the planet (radii from its centre, an angle apart), or null when the line
    /// between them dips below <paramref name="grazingRadiusMetres"/> (the planet and its dense air in the way).
    /// </summary>
    public static double? CrosslinkMetres(double angleRadians, double radiusAMetres, double radiusBMetres, double grazingRadiusMetres)
    {
        var p = new Vec3(radiusAMetres, 0, 0);
        var q = new Vec3(radiusBMetres * Math.Cos(angleRadians), radiusBMetres * Math.Sin(angleRadians), 0);
        Vec3 d = q + p * -1;
        double length = d.Length;
        if (length <= 0) return 0;
        double t = Math.Clamp(-p.Dot(d) / (length * length), 0.0, 1.0);
        double closest = (p + d * t).Length;
        return closest < grazingRadiusMetres ? null : length;
    }
}
