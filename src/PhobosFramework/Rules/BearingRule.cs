using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Direction finding's sums (Radio 0.262.0; EW12 in docs/development/electronic-warfare.md; in the Framework since 0.731.0, so sonar's bearings use them too, SF13): a bearing from one place to another, and where
/// two bearings taken from two places cross. Bearings are in degrees clockwise from north, north being +z on a map, as a compass reads.
/// Game-free.
/// <para><b>Simplifications, labelled:</b> a flat plane (a map, or a few world tiles, where the earth's curve changes a bearing by less than
/// a set's own error); a bearing's error is one figure either way [authored], where a real set's grows with a weak signal and with
/// reflections off hills and buildings.</para>
/// </summary>
public static class BearingRule
{
    /// <summary>The bearing from one place to another, in degrees clockwise from north (+z), from 0 to under 360.</summary>
    public static double Bearing(double fromX, double fromZ, double toX, double toZ)
    {
        double degrees = Math.Atan2(toX - fromX, toZ - fromZ) * 180.0 / Math.PI;
        return Normalise(degrees);
    }

    /// <summary>A bearing brought into 0 to under 360 degrees.</summary>
    public static double Normalise(double degrees)
    {
        degrees %= 360.0;
        return degrees < 0.0 ? degrees + 360.0 : degrees;
    }

    /// <summary>The angle between two lines of bearing, from 0 to 90 degrees: two lines at 10 and 190 degrees are the same line, 0 apart.</summary>
    public static double CrossingAngle(double a, double b)
    {
        double d = Math.Abs(Normalise(a) - Normalise(b)) % 180.0;
        return d > 90.0 ? 180.0 - d : d;
    }

    /// <summary>
    /// Where two bearings cross: from (<paramref name="x1"/>, <paramref name="z1"/>) along <paramref name="bearing1"/> and from
    /// (<paramref name="x2"/>, <paramref name="z2"/>) along <paramref name="bearing2"/>. False when they cross at less than
    /// <paramref name="minAngle"/> degrees (too shallow to say where, as an operator would not trust it), or behind either place.
    /// </summary>
    public static bool Cross(double x1, double z1, double bearing1, double x2, double z2, double bearing2, double minAngle, out double x, out double z)
    {
        x = z = 0.0;
        if (CrossingAngle(bearing1, bearing2) < minAngle) return false;
        double r1 = bearing1 * Math.PI / 180.0, r2 = bearing2 * Math.PI / 180.0;
        double dx1 = Math.Sin(r1), dz1 = Math.Cos(r1), dx2 = Math.Sin(r2), dz2 = Math.Cos(r2);
        double det = dx1 * -dz2 - dz1 * -dx2;
        if (Math.Abs(det) < 1e-9) return false;
        double ex = x2 - x1, ez = z2 - z1;
        // Solve x1 + t·d1 = x2 + s·d2 for t and s.
        double t = (ex * -dz2 - ez * -dx2) / det;
        double s = (dx1 * ez - dz1 * ex) / det;
        if (t < 0.0 || s < 0.0) return false;
        x = x1 + t * dx1;
        z = z1 + t * dz1;
        return true;
    }

    /// <summary>
    /// A bearing as a set reads it: the true one, off by up to <paramref name="errorDegrees"/> either way, by <paramref name="unit"/> from
    /// -1 to 1 (a seeded draw, so the same set and emitter read the same within one look).
    /// </summary>
    public static double Read(double trueBearing, double errorDegrees, double unit) => Normalise(trueBearing + Math.Clamp(unit, -1.0, 1.0) * errorDegrees);

    /// <summary>
    /// How far a fix may be from the sender (Radio 0.310.0; docs/development/radio-mail-answers.md, MA30): a bearing <paramref name="errorDegrees"/> out moves its line sideways by
    /// the range times the sine of the error, and where two lines cross at an angle that sideways error spreads along the other line by one over the sine of the angle. A
    /// simplification of the error ellipse: the worse of the two lines, at the longer range. In the units of <paramref name="range"/>.
    /// </summary>
    public static double Spread(double range, double errorDegrees, double crossDegrees)
    {
        double cross = Math.Clamp(crossDegrees, 1.0, 90.0) * Math.PI / 180.0;
        return Math.Abs(range) * Math.Sin(Math.Abs(errorDegrees) * Math.PI / 180.0) / Math.Sin(cross);
    }

    /// <summary>
    /// How sure a fix is, from 0 to 1, by how squarely its two bearings crossed (Framework 0.939.0; JS11 in docs/development/vehicle-f35b-signature-sensors.md):
    /// the sine of the angle, which is the share <see cref="Spread"/> divides by. 1 where they crossed square, a half at 30 degrees.
    /// </summary>
    public static float Sure(double crossDegrees) => (float)Math.Sin(Math.Clamp(Math.Abs(crossDegrees), 0.0, 90.0) * Math.PI / 180.0);
}
