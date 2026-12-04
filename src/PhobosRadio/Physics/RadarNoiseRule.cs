using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How a radar comes to be heard on a band.</summary>
public enum RadarSpill
{
    /// <summary>Not at all.</summary>
    None,
    /// <summary>It works beside the band, on clear channels: only a set close by hears it.</summary>
    Beside,
    /// <summary>Its worn metalwork spreads it over this band, which is one it works by or the next to it.</summary>
    Leaks,
    /// <summary>Its worn metalwork sends at twice its frequency too, and that is here.</summary>
    Doubled,
    /// <summary>It sends on the band itself.</summary>
    OnIt,
}

/// <summary>How loud it is, in dB on a band's noise, and what close by is, in tiles.</summary>
public readonly record struct RadarNoiseFigures(double InViewDb, double ElsewhereDb, double NearDb, double NearTiles);

/// <summary>
/// What an over-the-horizon radar does to HF (Radio 0.202.0; docs/development/radio-over-the-horizon.md, OH10 and OH11). By the sum its signal would drown a band that had nothing else in it; but it is
/// one signal in a band hundreds wide, and operators move away from it, so a band's noise is raised by authored steps instead. Corroded joints spread a strong signal over other
/// frequencies: the rusty bolt effect, whose steps are authored too. Game-free.
/// </summary>
public static class RadarNoiseRule
{
    /// <summary>Under this condition it leaks into the bands beside the ones it works by.</summary>
    public const double LeaksBelow = 0.6;
    /// <summary>Under this one it is heard at twice its frequency as well.</summary>
    public const double DoublesBelow = 0.3;
    /// <summary>What leaks is this share of what it does on a band it sends on, in dB.</summary>
    public const double LeakShare = 0.5;
    /// <summary>How near a band's middle twice its frequency must come, as a share of it.</summary>
    const double DoubleWithin = 0.06;

    /// <summary>How it comes to be heard on one of the HF bands, given those it works by now, all in kHz and the bands from the lowest up.</summary>
    public static RadarSpill On(int bandKHz, IReadOnlyList<int> bandsKHz, ICollection<int> usedKHz, bool anyFrequency, double condition)
    {
        if (usedKHz.Count == 0) return RadarSpill.None;
        bool used = usedKHz.Contains(bandKHz);
        if (used && anyFrequency) return RadarSpill.OnIt;
        if (condition < LeaksBelow && (used || NextToOne(bandKHz, bandsKHz, usedKHz))) return RadarSpill.Leaks;
        if (condition < DoublesBelow)
            foreach (int kHz in usedKHz)
                if (Math.Abs(2.0 * kHz - bandKHz) <= DoubleWithin * bandKHz) return RadarSpill.Doubled;
        return used ? RadarSpill.Beside : RadarSpill.None;
    }

    static bool NextToOne(int bandKHz, IReadOnlyList<int> bandsKHz, ICollection<int> usedKHz)
    {
        for (int i = 0; i < bandsKHz.Count; i++)
            if (bandsKHz[i] == bandKHz) return i > 0 && usedKHz.Contains(bandsKHz[i - 1]) || i + 1 < bandsKHz.Count && usedKHz.Contains(bandsKHz[i + 1]);
        return false;
    }

    /// <summary>
    /// How far it raises the band's noise at a place, in dB: so many tiles from its sender, in the quarter it looks at or not, where the sky brings the band down from it or not.
    /// </summary>
    public static double RaisedDb(RadarSpill spill, RadarNoiseFigures figures, double tiles, bool inView, bool skyBrings)
    {
        if (spill == RadarSpill.None) return 0.0;
        bool near = tiles <= figures.NearTiles;
        if (spill == RadarSpill.Beside) return near ? figures.NearDb : 0.0;
        double full = near || skyBrings && inView ? figures.InViewDb : skyBrings ? figures.ElsewhereDb : 0.0;
        double raised = spill == RadarSpill.OnIt ? full : full * LeakShare;
        return near ? Math.Max(raised, figures.NearDb) : raised;
    }
}
