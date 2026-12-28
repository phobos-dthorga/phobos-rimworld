using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>
/// What some measurements did, and the line through them: a + b·t + c·t², where t runs from 0 at the least measured to 1 at the most, and so do the heights. <see cref="Fits"/> is the
/// part of their scatter that the line accounts for, 0 to 1.
/// </summary>
public readonly record struct FigureFit(JointShape Shape, double A, double B, double C, double Fits)
{
    public double At(double along) => A + B * along + C * along * along;
}

/// <summary>
/// Reads what a paper's real measurements show (Radio 0.586.0; docs/development/research-letters-and-payback.md, RW19), so that its words say what the figures did and nothing more. A
/// straight line and a curve are fitted by least squares, and either counts only where a slope that size would come up by chance less than about once in twenty times (Student's t, two-sided, 5%).
/// Few points must therefore agree closely, and many may scatter. <b>Where nothing passes, the paper says so</b>: <see cref="JointShape.NoRule"/>. Game-free.
/// </summary>
public static class FigureFitRule
{
    /// <summary>The fewest measurements a figure is made of: with fewer, hardly anything could pass the test above.</summary>
    public const int Least = 5;
    /// <summary>The most a paper prints.</summary>
    public const int Most = 24;
    /// <summary>A top or a bottom counts as one only in the middle third of the figure: nearer an end, the shorter side moves less than a quarter as much as the longer, and it is a climb that levels
    /// off, or a fall that does.</summary>
    const double Inside = 1 / 3.0;
    /// <summary>A climb has levelled off once its end is this much less steep than its start.</summary>
    const double Levelled = 0.4;

    /// <summary>What was measured, thinned to what a paper prints: in order along the foot, evenly from one end to the other, both ends kept.</summary>
    public static List<(float Along, float Height)> Thin(IEnumerable<(float Along, float Height)> measured)
    {
        List<(float Along, float Height)> all = measured.Where(static each => float.IsFinite(each.Along) && float.IsFinite(each.Height)).OrderBy(static each => each.Along).ThenBy(static each => each.Height).ToList();
        if (all.Count <= Most) return all;
        var kept = new List<(float, float)>(Most);
        for (int i = 0; i < Most; i++) kept.Add(all[(int)Math.Round(i * (all.Count - 1) / (double)(Most - 1))]);
        return kept;
    }

    /// <summary>Whether they make a figure at all: enough of them, and not all taken at one place along the foot.</summary>
    public static bool Enough(IReadOnlyList<(float Along, float Height)> points, int least = Least) =>
        points.Count >= Math.Max(3, least) && points.Max(static each => each.Along) > points.Min(static each => each.Along);

    /// <summary>What they show.</summary>
    public static FigureFit Fit(IReadOnlyList<(float Along, float Height)> points)
    {
        double[] t = Scaled(points.Select(static each => (double)each.Along).ToArray()), y = Scaled(points.Select(static each => (double)each.Height).ToArray());
        int n = points.Count;
        double mean = y.Average(), all = y.Sum(each => (each - mean) * (each - mean));
        var none = new FigureFit(JointShape.NoRule, mean, 0, 0, 0);
        if (n < 3 || all <= 1e-12) return none;

        // The straight line.
        double tm = t.Average(), stt = t.Sum(each => (each - tm) * (each - tm)), sty = 0;
        for (int i = 0; i < n; i++) sty += (t[i] - tm) * (y[i] - mean);
        if (stt <= 1e-12) return none;
        double slope = sty / stt, straight = slope * sty / all;
        var line = new FigureFit(slope >= 0 ? JointShape.Climbs : JointShape.Falls, mean - slope * tm, slope, 0, straight);
        bool lineHolds = Holds(straight, 1 - straight, n - 2);

        // The curve, by its own part: what is left of t² and of the heights once the line is taken out.
        FigureFit curve = none;
        bool curveHolds = false;
        if (n > 3)
        {
            double[] square = t.Select(static each => each * each).ToArray();
            double sm = square.Average(), sts = 0;
            for (int i = 0; i < n; i++) sts += (t[i] - tm) * (square[i] - sm);
            double lean = sts / stt, sss = 0, ssy = 0;
            for (int i = 0; i < n; i++)
            {
                double left = square[i] - sm - lean * (t[i] - tm);
                sss += left * left;
                ssy += left * (y[i] - mean);
            }
            if (sss > 1e-9)
            {
                double c = ssy / sss, more = c * ssy / all, b = slope - c * lean, a = mean - b * tm - c * sm;
                curve = new FigureFit(JointShape.NoRule, a, b, c, Math.Min(1, straight + more));
                curveHolds = Holds(more, 1 - straight - more, n - 3);
            }
        }
        if (curveHolds) return curve with { Shape = Bent(curve) };
        return lineHolds ? line : none;
    }

    /// <summary>What a curve did between its two ends.</summary>
    static JointShape Bent(FigureFit curve)
    {
        double turn = -curve.B / (2 * curve.C), start = curve.B, end = curve.B + 2 * curve.C;
        if (turn is > Inside and < 1 - Inside) return curve.C < 0 ? JointShape.Peaks : JointShape.Dips;
        bool up = curve.At(1) > curve.At(0);
        if (!up) return JointShape.Falls;
        return curve.C < 0 && end < start * Levelled ? JointShape.Levels : JointShape.Climbs;
    }

    /// <summary>Whether a part of the scatter this large is more than chance: t = √(explained · degrees ÷ left) against its 5% point.</summary>
    static bool Holds(double explained, double left, int degrees)
    {
        if (degrees < 1 || explained <= 0) return false;
        if (left <= 1e-12) return true;
        return Math.Sqrt(explained * degrees / left) >= Critical(degrees);
    }

    /// <summary>The two-sided 5% point of Student's t. Within 3% of the printed tables from 3 degrees of freedom up; 1 and 2 are the tables' own.</summary>
    public static double Critical(int degrees) => degrees switch { <= 1 => 12.706, 2 => 4.303, _ => 1.96 + 2.6 / degrees + 3.1 / (degrees * degrees) };

    /// <summary>From 0 at the least to 1 at the most; all alike lie half-way up.</summary>
    public static double[] Scaled(double[] values)
    {
        double low = values.Min(), high = values.Max();
        return values.Select(each => high > low ? (each - low) / (high - low) : 0.5).ToArray();
    }
}
