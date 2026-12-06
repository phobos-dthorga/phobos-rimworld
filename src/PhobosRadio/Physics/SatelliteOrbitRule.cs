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

/// <summary>
/// A satellite circling a great circle of the planet (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, step 2). Game-free.
/// Its place is worked out from the clock, never stepped tick by tick.
/// <para>
/// Radio 0.235.0 (SPL1 in docs/development/satellite-planner.md, the owner's card of 6 Dec 2026, "The planet turns"): the planet turns under
/// the orbit once a day, eastward, so its track over the ground moves west by 360° × (lap ÷ day) each lap and repeats each day. The game's globe
/// never turns on screen (the sun goes round it), so the turning is the orbit's: its circle turns the other way about the planet's axis by the
/// time since the turning began. A geostationary satellite's lap is a day, so it keeps its place (SPL2). The orbit's own slow swing (the Earth's
/// bulge turns its plane) is left out [A].
/// </para>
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
        Vec3 east = East(p);
        Vec3 north = p.Cross(east).Normalized;
        return (p, (north * Math.Cos(headingRadians) + east * Math.Sin(headingRadians)).Normalized);
    }

    /// <summary>How far round its circle the satellite has come since launch, in radians.</summary>
    public static double Phase(long ticksSinceLaunch, int lapTicks) =>
        lapTicks <= 0 ? 0.0 : 2.0 * Math.PI * (((ticksSinceLaunch % lapTicks) + lapTicks) % lapTicks) / lapTicks;

    /// <summary>The direction from the planet's centre to the satellite at this phase, as if the planet stood still.</summary>
    public static Vec3 Direction(Vec3 u, Vec3 v, double phaseRadians) => (u * Math.Cos(phaseRadians) + v * Math.Sin(phaseRadians)).Normalized;

    /// <summary>
    /// The same over the turning ground (Radio 0.235.0): the planet has turned this far eastward since the turning began, so the satellite stands
    /// that far west of where a still planet would have it.
    /// </summary>
    public static Vec3 Direction(Vec3 u, Vec3 v, double phaseRadians, double turnedRadians) => Turn(Direction(u, v, phaseRadians), -turnedRadians);

    /// <summary>How far the planet has turned in so many ticks, in radians, once a day.</summary>
    public static double TurnRadians(double ticks, int dayTicks) => dayTicks <= 0 ? 0.0 : 2.0 * Math.PI * ticks / dayTicks;

    /// <summary>A point turned eastward about the planet's axis by an angle: a point on the ground after the planet has turned that far.</summary>
    public static Vec3 Turn(Vec3 p, double radians)
    {
        double c = Math.Cos(radians), s = Math.Sin(radians);
        return new Vec3(p.X * c + p.Z * s, p.Y, p.Z * c - p.X * s);
    }

    /// <summary>
    /// An orbit's inclination, in radians (Radio 0.240.0; SPL12 in docs/development/satellite-planner.md): the angle between its plane and the
    /// equator's, 0 for one going round eastward over the equator, past a right angle for one going westward. An orbit through a place is
    /// never inclined less than that place's latitude, as in life: launched due east, it is inclined exactly that much.
    /// </summary>
    public static double InclinationRadians(Vec3 u, Vec3 v) => Math.Acos(Math.Clamp(u.Cross(v).Normalized.Dot(Axis), -1.0, 1.0));

    /// <summary>The way east at a point on the ground (the way the planet turns it), as <see cref="Plane"/> reckons it.</summary>
    public static Vec3 East(Vec3 p) => Axis.Cross(p.Normalized) is var east && east.Length > 1e-9 ? east.Normalized : new Vec3(1, 0, 0).Cross(p.Normalized).Normalized;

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
