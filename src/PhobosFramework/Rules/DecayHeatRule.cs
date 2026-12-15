using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The heat a fission reactor's core goes on making after it is shut down (WR3 in docs/development/walk-in-machines-reactor.md, SB25),
/// which its cooling must carry away for days. Game-free.
/// <para>
/// The Way–Wigner approximation (K. Way and E. P. Wigner, Physical Review 73, 1318, 1948): the share of the running power still made
/// <c>t</c> seconds after shutdown, by a core that ran <c>T</c> seconds at that power, is <c>0.0622 (t^-0.2 - (t + T)^-0.2)</c>. The
/// coefficient is as commonly quoted [unverified: to be checked against the paper before release]. The fit holds from about ten seconds
/// to some months after shutdown; before ten seconds it is held at its ten-second figure, a stated simplification.
/// </para>
/// </summary>
public static class DecayHeatRule
{
    /// <summary>The Way–Wigner coefficient, as commonly quoted.</summary>
    public const double Coefficient = 0.0622;

    /// <summary>The fit's exponent.</summary>
    public const double Exponent = -0.2;

    /// <summary>The earliest time the fit is read at, in seconds: earlier, it is held here.</summary>
    public const double EarliestSeconds = 10.0;

    public const double SecondsPerHour = 3600.0;

    /// <summary>The share of the running power still made, seconds after shutdown, by a core that ran some seconds before it. Nought for nonsense.</summary>
    public static double Share(double secondsAfter, double secondsRun)
    {
        if (!(secondsRun > 0.0) || double.IsInfinity(secondsRun) || double.IsNaN(secondsAfter) || secondsAfter < 0.0) return 0.0;
        double t = Math.Max(secondsAfter, EarliestSeconds);
        if (double.IsInfinity(t)) return 0.0;
        double share = Coefficient * (Math.Pow(t, Exponent) - Math.Pow(t + secondsRun, Exponent));
        return Math.Max(share, 0.0);
    }

    /// <summary>The same, in hours, as the game's clock reads them.</summary>
    public static double ShareAfterHours(double hoursAfter, double hoursRun) => Share(hoursAfter * SecondsPerHour, hoursRun * SecondsPerHour);

    /// <summary>The heat still made, in watts, by a core that ran at some watts.</summary>
    public static double Watts(double runningWatts, double hoursAfter, double hoursRun) =>
        runningWatts > 0.0 ? runningWatts * ShareAfterHours(hoursAfter, hoursRun) : 0.0;

    /// <summary>
    /// The hours after shutdown until the heat falls to a share of the running power: how long cooling must be kept, for example, before
    /// a core may be left to the air. Infinity when the share is never reached within a year; nought when it is already below.
    /// </summary>
    public static double HoursUntilBelow(double share, double hoursRun)
    {
        if (!(share > 0.0)) return double.PositiveInfinity;
        if (ShareAfterHours(0.0, hoursRun) <= share) return 0.0;
        double low = 0.0, high = 24.0 * 365.0;
        if (ShareAfterHours(high, hoursRun) > share) return double.PositiveInfinity;
        for (int i = 0; i < 60; i++)
        {
            double middle = (low + high) / 2.0;
            if (ShareAfterHours(middle, hoursRun) > share) low = middle;
            else high = middle;
        }
        return high;
    }
}
