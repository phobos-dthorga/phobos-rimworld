using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Why a shut-down reactor may not start again for a while (WR4 in docs/development/walk-in-machines-reactor.md, SB25's "a wait before it
/// will start again"): the xenon pit. Game-free.
/// <para>
/// While a core runs, iodine-135 from fission decays into xenon-135, which soaks up neutrons, and the flux burns the xenon away as fast
/// as it comes. Shut down, the burning stops but the iodine goes on decaying, so xenon rises for some hours, peaks, then decays away. A
/// core with too little reactivity in hand cannot start again until it has fallen. The decay chain is the physics; the half-lives are
/// standard nuclear data (iodine-135 about 6.57 hours, xenon-135 about 9.14 hours) [unverified here: to be checked against a nuclear
/// data table before release]. A core's iodine-to-xenon ratio at full power, and the reactivity it holds in hand, are authored per
/// reactor [A].
/// </para>
/// <para>
/// Xenon is in multiples of what the core held while running at its power: one at shutdown. After shutdown, with no flux,
/// <c>x(t) = e^(-λX t) + r λI / (λX - λI) (e^(-λI t) - e^(-λX t))</c>, where <c>r</c> is iodine over xenon at shutdown (the Bateman
/// solution for a chain of two).
/// </para>
/// </summary>
public static class XenonRule
{
    public const double IodineHalfLifeHours = 6.57;
    public const double XenonHalfLifeHours = 9.14;

    static readonly double LambdaIodine = Math.Log(2.0) / IodineHalfLifeHours;
    static readonly double LambdaXenon = Math.Log(2.0) / XenonHalfLifeHours;

    /// <summary>The step the restart window is looked for in, and how far it is looked, in hours.</summary>
    const double Step = 0.05, Horizon = 240.0;

    /// <summary>Xenon some hours after shutdown, as a multiple of what the core held while running. <paramref name="ratio"/> is iodine over xenon at shutdown.</summary>
    public static double Xenon(double hoursAfter, double ratio)
    {
        if (double.IsNaN(hoursAfter) || hoursAfter <= 0.0) return 1.0;
        double r = double.IsNaN(ratio) || ratio < 0.0 ? 0.0 : ratio;
        double eI = Math.Exp(-LambdaIodine * hoursAfter), eX = Math.Exp(-LambdaXenon * hoursAfter);
        return eX + r * LambdaIodine / (LambdaXenon - LambdaIodine) * (eI - eX);
    }

    /// <summary>The hour after shutdown when xenon is highest, and how high. With little iodine it never rises: then it is highest at once.</summary>
    public static (double hours, double xenon) Peak(double ratio)
    {
        double r = double.IsNaN(ratio) || ratio < 0.0 ? 0.0 : ratio;
        // dx/dt = 0: λX eX (r λI/(λX-λI) - 1) = r λI²/(λX-λI) eI ... solved for t; none when xenon only falls.
        double a = r * LambdaIodine / (LambdaXenon - LambdaIodine);
        double numerator = LambdaXenon * (a - 1.0), denominator = a * LambdaIodine;
        if (!(numerator / denominator > 0.0)) return (0.0, 1.0);
        double t = Math.Log(numerator / denominator) / (LambdaXenon - LambdaIodine);
        if (!(t > 0.0)) return (0.0, 1.0);
        return (t, Xenon(t, r));
    }

    /// <summary>
    /// When the core may start again, for a core that can overcome xenon up to <paramref name="margin"/> times its running level: at once
    /// until <c>closes</c> hours after shutdown, then not until <c>opens</c>. Both nought when the pit never passes the margin; <c>opens</c>
    /// is infinity when it does not fall back within ten days.
    /// </summary>
    public static (double closes, double opens) RestartWindow(double ratio, double margin)
    {
        if (double.IsNaN(margin) || margin < 1.0) margin = 1.0;
        (double peakHours, double peakXenon) = Peak(ratio);
        if (peakXenon <= margin) return (0.0, 0.0);
        double closes = Edge(ratio, margin, 0.0, peakHours, rising: true);
        double t = peakHours;
        while (t < Horizon && Xenon(t, ratio) > margin) t += Step;
        if (t >= Horizon) return (closes, double.PositiveInfinity);
        return (closes, Edge(ratio, margin, Math.Max(peakHours, t - Step), t, rising: false));
    }

    /// <summary>The hour, between two others, where xenon crosses the margin, by halving.</summary>
    static double Edge(double ratio, double margin, double low, double high, bool rising)
    {
        for (int i = 0; i < 50; i++)
        {
            double middle = (low + high) / 2.0;
            bool above = Xenon(middle, ratio) > margin;
            if (above == rising) high = middle;
            else low = middle;
        }
        return (low + high) / 2.0;
    }
}
