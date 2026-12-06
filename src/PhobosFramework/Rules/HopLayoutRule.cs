using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// How wide each part of a strip is (Framework 0.512.0; docs/development/radio-mail-answers.md, MA63 and MA66): in proportion to its length, but never narrower than
/// <c>least</c>, so a hop of no time still shows. Where even the least each would not fit, all are alike. Game-free, with tests; the kit's hop strip draws by it.
/// </summary>
public static class HopLayoutRule
{
    /// <summary>The width of each of <paramref name="lengths"/> in <paramref name="total"/>, each at least <paramref name="least"/>; they add up to the total.</summary>
    public static double[] Widths(IReadOnlyList<double> lengths, double total, double least)
    {
        int count = lengths.Count;
        var widths = new double[count];
        if (count == 0) return widths;
        double sum = 0;
        foreach (double length in lengths) sum += Math.Max(0, length);
        double spare = total - count * least;
        if (spare <= 0 || sum <= 0)
        {
            for (int i = 0; i < count; i++) widths[i] = total / count;
            return widths;
        }
        for (int i = 0; i < count; i++) widths[i] = least + spare * Math.Max(0, lengths[i]) / sum;
        return widths;
    }
}
