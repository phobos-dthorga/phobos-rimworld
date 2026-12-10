using System;

namespace Phobos.Framework.Rules;

/// <summary>A direction or a point in the world's space, in doubles (Radio 0.101.0; in the Framework core since 0.593.0, the satellite kit's SK3). The planet's axis is +Y, as RimWorld's world is drawn.</summary>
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
