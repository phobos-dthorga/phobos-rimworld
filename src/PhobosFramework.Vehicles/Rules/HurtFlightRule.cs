using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What damage does to an aircraft that still flies, and what its speed does to a shot at it (D'thorga Framework 0.923.0;
/// docs/development/aircraft-attack-runs.md, AR35 and AR39). Sums only, never a roll. Game-free.
/// </summary>
public static class HurtFlightRule
{
    // ---- Off the line (AR39) ----

    /// <summary>How far worn controls let it swing to each side of a line at the least it can still fly with, cells (authored).</summary>
    public const double WornSwing = 2;
    /// <summary>How far a gale swings a sound one (authored: inside the limit of every weapon, so weather alone never holds its fire).</summary>
    public const double GustSwing = 0.6;
    /// <summary>What the two add together: worn controls answer a gust late (authored).</summary>
    public const double BothSwing = 1.5;
    /// <summary>The wind that begins to push it, and the wind that pushes it most, knots: a moderate breeze and a gale (Beaufort 4 and 8).</summary>
    public const double WindFrom = 14, WindFull = 37;
    /// <summary>How long a swing out and back both ways takes, seconds (authored).</summary>
    public const double SwingSeconds = 5;

    /// <summary>How far it swings to each side of a line, cells: by its controls (1 sound), the least it can fly with, and the wind.</summary>
    public static double Swing(double controls, double leastControls, double knots)
    {
        double worn = Clamp01((1 - controls) / Math.Max(0.01, 1 - leastControls));
        double gust = Clamp01((knots - WindFrom) / (WindFull - WindFrom));
        return WornSwing * worn + GustSwing * gust + BothSwing * worn * gust;
    }

    /// <summary>How far to its right of the line it is now (left where negative).</summary>
    public static double Aside(double swing, double seconds) => swing * Math.Sin(2 * Math.PI * seconds / SwingSeconds);

    /// <summary>The share of the time it is within so many cells of the line, so the share of its shots it gets off.</summary>
    public static double ShareOnLine(double swing, double limit) =>
        swing <= Math.Max(0, limit) ? 1 : 2 / Math.PI * Math.Asin(Math.Max(0, limit) / swing);

    // ---- An engine out (AR39) ----

    /// <summary>
    /// What is left of its speed with some engines out, and of its turn, so its circles stay as wide and take longer: the power that holds a speed
    /// goes with the cube of it, so half the power gives four fifths of the speed.
    /// </summary>
    public static double SpeedShare(int working, int engines) => engines <= 0 || working >= engines ? 1 : working <= 0 ? 1 : Math.Pow(working / (double)engines, 1 / 3.0);

    // ---- A shot at it (AR35) ----

    /// <summary>The speed across a shooter's view that halves its chance to hit, cells a second (authored: about the Osprey's over a map).</summary>
    public const double HalvedAt = 8;

    /// <summary>How fast it crosses a shooter's view, cells a second: all of its speed side-on, none of it straight at the gun or away.</summary>
    /// <param name="heading">Where it is going, degrees clockwise from north.</param>
    /// <param name="dx">From the shooter to it, east.</param>
    /// <param name="dz">From the shooter to it, north.</param>
    public static double Across(double speed, double heading, double dx, double dz)
    {
        double far = Math.Sqrt(dx * dx + dz * dz);
        if (far < 1e-6 || speed <= 0) return 0;
        double rad = heading * Math.PI / 180;
        return speed * Math.Abs(Math.Sin(rad) * dz - Math.Cos(rad) * dx) / far;
    }

    /// <summary>What is left of a shot's chance to hit something that crosses its view so fast.</summary>
    public static double HitShare(double across) => HalvedAt / (HalvedAt + Math.Max(0, across));

    static double Clamp01(double value) => double.IsNaN(value) ? 0 : Math.Min(1, Math.Max(0, value));
}
