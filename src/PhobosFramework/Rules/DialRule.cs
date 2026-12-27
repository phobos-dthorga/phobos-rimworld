using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a dial (Framework 0.910.0; first for the parts window, docs/development/ui-kit-2026-12-06.md): a ring of short strokes open at
/// its foot, lit clockwise from its lower left. Game-free, with tests; angles are in degrees clockwise from three o'clock, as a screen's y runs down.
/// </summary>
public static class DialRule
{
    /// <summary>Where the ring starts: its lower left [A].</summary>
    public const double StartDegrees = 135;
    /// <summary>How far round it goes, leaving a quarter open at the foot for the name [A].</summary>
    public const double SweepDegrees = 270;
    /// <summary>How many strokes the ring is cut into [A: each is two and a half per cent].</summary>
    public const int Strokes = 40;

    /// <summary>
    /// How many strokes light at a share of the ring. A share above nought always lights one, and the last lights only when it is full, so
    /// "nearly" never looks like "none" or "all". A figure that is no number lights none.
    /// </summary>
    public static int Lit(double share, int strokes = Strokes)
    {
        if (double.IsNaN(share) || share <= 0 || strokes <= 0) return 0;
        if (share >= 1) return strokes;
        return Math.Max(1, Math.Min(strokes - 1, (int)Math.Round(share * strokes)));
    }

    /// <summary>The angle a share of the ring stands at, in degrees clockwise from three o'clock.</summary>
    public static double DegreesAt(double share) => StartDegrees + SweepDegrees * Math.Max(0, Math.Min(1, share));

    /// <summary>
    /// The stroke an angle falls in, and how far it is from that stroke's middle in strokes (0 at the middle, half at its edge); -1 in the gap
    /// at the ring's foot.
    /// </summary>
    public static (int Stroke, double FromMiddle) StrokeAt(double degrees, int strokes = Strokes)
    {
        double along = (degrees - StartDegrees) % 360;
        if (along < 0) along += 360;
        if (along >= SweepDegrees) return (-1, 0);
        double at = along / SweepDegrees * strokes;
        int stroke = Math.Min(strokes - 1, (int)at);
        return (stroke, Math.Abs(at - stroke - 0.5));
    }
}
