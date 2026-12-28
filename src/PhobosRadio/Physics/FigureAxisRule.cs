using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The ends of a figure's axis (Radio 0.586.0): round numbers just outside what was measured, as anybody ruling a sheet by hand would choose, so that the two numbers printed can be read. Game-free.
/// </summary>
public static class FigureAxisRule
{
    /// <summary>How many steps an axis is ruled in, at the least.</summary>
    const int Steps = 4;

    /// <summary>
    /// The two ends for measurements from <paramref name="low"/> to <paramref name="high"/>. With <paramref name="fromNought"/>, as bars need to be honest, nought is on it. It is on it as well where
    /// all are on one side of nought and the nearest is less than half as far from it as the farthest.
    /// </summary>
    public static (double Low, double High) Ends(double low, double high, bool fromNought = false)
    {
        if (high < low) (low, high) = (high, low);
        if (fromNought || low > 0 && low < high / 2) low = Math.Min(low, 0);
        if (fromNought || high < 0 && high > low / 2) high = Math.Max(high, 0);
        if (high - low < 1e-9) (low, high) = (low - 1, high + 1);
        double step = Step((high - low) / Steps);
        return (Math.Floor(low / step + 1e-9) * step, Math.Ceiling(high / step - 1e-9) * step);
    }

    /// <summary>1, 2 or 5 of some power of ten, and no less than this.</summary>
    static double Step(double least)
    {
        double power = Math.Pow(10, Math.Floor(Math.Log10(least))), part = least / power;
        return (part <= 1.0000001 ? 1 : part <= 2.0000001 ? 2 : part <= 5.0000001 ? 5 : 10) * power;
    }
}
