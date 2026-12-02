using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How a data link's speed is worked out (Radio 0.142.0; the owner's answer of 3 Dec 2026: "Offer each as a choice to the player?").</summary>
public enum DataSpeedChoice
{
    /// <summary>Shannon's limit, less what the modem falls short of it by, never above its top speed. The default.</summary>
    Shannon,
    /// <summary>A step up every few decibels, as adaptive modems shift.</summary>
    Steps,
    /// <summary>One speed whenever the link closes, as old packet modems ran.</summary>
    Fixed,
}

/// <summary>One step of a modem: the signal over the noise it starts at, in dB, and its speed there.</summary>
public readonly record struct ModemStep(double SnrDb, double BitsPerSecond);

/// <summary>A modem's figures, for every way of working a speed out.</summary>
public sealed record ModemFigures(double BandwidthHz, double NeedDb, double ShortfallDb, double TopBps, double FixedBps, IReadOnlyList<ModemStep> Steps)
{
    /// <summary>The least signal over the noise it carries anything at, in dB: what it needs, or its lowest step where speeds go in steps.</summary>
    public double LeastDb(DataSpeedChoice choice)
    {
        if (choice != DataSpeedChoice.Steps || Steps.Count == 0) return NeedDb;
        double lowest = double.PositiveInfinity;
        foreach (ModemStep step in Steps) lowest = Math.Min(lowest, step.SnrDb);
        return Math.Max(NeedDb, lowest);
    }

    /// <summary>
    /// The same modem held to a narrower channel (Radio 0.150.0): its top speed falls with the width, and all its power goes into less width, which
    /// lifts the signal over the noise by as many decibels as it was narrowed (<paramref name="gainDb"/>). Its own figures where it fits already. The
    /// steps stay as they are: only Shannon's limit narrows a modem.
    /// </summary>
    public ModemFigures Within(double widthHz, out double gainDb)
    {
        gainDb = 0;
        if (widthHz <= 0 || widthHz >= BandwidthHz) return this;
        double share = widthHz / BandwidthHz;
        gainDb = -10.0 * Math.Log10(share);
        return this with { BandwidthHz = widthHz, TopBps = TopBps * share, FixedBps = FixedBps * share };
    }
}

/// <summary>
/// How fast a data link runs (Radio 0.142.0; docs/development/radio-data-links.md, DL1). Game-free. The limit is Shannon's capacity of a
/// channel of a width in noise, width × log2(1 + signal ÷ noise) (C. E. Shannon, "A Mathematical Theory of Communication", Bell System
/// Technical Journal, 1948). A real modem falls short of it: the shortfall is taken off the signal, in dB [authored for each modem].
/// </summary>
public static class DataSpeed
{
    /// <summary>The most any modem could carry through a channel this wide with the signal this far over the noise, in bits a second.</summary>
    public static double LimitBps(double bandwidthHz, double snrDb) =>
        bandwidthHz <= 0 || double.IsNegativeInfinity(snrDb) ? 0.0 : bandwidthHz * Math.Log2(1.0 + Math.Pow(10.0, snrDb / 10.0));

    /// <summary>What a modem carries one way, in bits a second; nothing below the signal it needs.</summary>
    public static double Bps(ModemFigures modem, double snrDb, DataSpeedChoice choice)
    {
        if (!(snrDb >= modem.NeedDb)) return 0.0;
        switch (choice)
        {
            case DataSpeedChoice.Fixed:
                return modem.FixedBps;
            case DataSpeedChoice.Steps:
                double speed = 0.0;
                foreach (ModemStep step in modem.Steps)
                    if (snrDb >= step.SnrDb && step.BitsPerSecond > speed) speed = step.BitsPerSecond;
                return speed;
            default:
                return Math.Min(modem.TopBps, LimitBps(modem.BandwidthHz, snrDb - modem.ShortfallDb));
        }
    }

    /// <summary>The same for a transfer whose far end answers for each piece: the other way must close too, and no more, as its answers are tiny.</summary>
    public static double AcknowledgedBps(ModemFigures modem, double snrDb, double answerSnrDb, DataSpeedChoice choice) =>
        answerSnrDb >= modem.NeedDb ? Bps(modem, snrDb, choice) : 0.0;

    /// <summary>The first figure of a modem that beats the limit at the signal it is given for, or that is missing, in words for a config error; or null.</summary>
    public static string? Fault(ModemFigures modem)
    {
        if (modem.TopBps <= 0 || modem.FixedBps <= 0) return "a modem needs a top speed and a fixed speed";
        if (modem.ShortfallDb < 0) return "a modem cannot beat Shannon's limit: its shortfall must not be below 0 dB";
        if (modem.Steps.Count == 0) return "a modem needs at least one step";
        if (modem.FixedBps > LimitBps(modem.BandwidthHz, modem.NeedDb)) return "its fixed speed beats Shannon's limit at the signal it needs";
        foreach (ModemStep step in modem.Steps)
            if (step.BitsPerSecond > LimitBps(modem.BandwidthHz, step.SnrDb)) return $"its step at {step.SnrDb:0.#} dB beats Shannon's limit there";
        return null;
    }
}
