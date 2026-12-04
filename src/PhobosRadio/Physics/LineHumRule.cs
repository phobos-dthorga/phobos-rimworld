using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The noise an old power line makes on HF (Radio 0.207.0; docs/development/remote-power.md, RP8). Real ones spark where insulators are cracked or hardware is loose, and the noise is strongest on the lowest bands and
/// fades as the frequency rises. How fast it grows, the most it comes to, and how it falls off over the bands are authored. Game-free.
/// </summary>
public static class LineHumRule
{
    /// <summary>
    /// How far it raises a band's noise, in dB, at a place the line ends at or passes: so many years since anybody saw to it. <paramref name="quietYears"/>: how long a line seen to stays silent.
    /// <paramref name="wholeBelowMHz"/>: whole up to there, and half as much for each doubling of the frequency above it.
    /// </summary>
    public static double Db(double years, double mhz, double quietYears, double dbPerYear, double mostDb, double wholeBelowMHz)
    {
        if (years <= quietYears || mhz <= 0) return 0.0;
        double whole = Math.Min(mostDb, (years - quietYears) * dbPerYear);
        double db = mhz <= wholeBelowMHz ? whole : whole * Math.Pow(0.5, Math.Log(mhz / wholeBelowMHz, 2));
        // Less than half a decibel is nothing anybody would notice.
        return db < 0.5 ? 0.0 : db;
    }
}
