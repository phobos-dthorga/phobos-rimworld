using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// The station's lifelike extras that change what a mode needs or whether it works (Radio 0.89.0; docs/development/radio-hf-upgrades.md,
/// the owner's cards of 30 Nov 2026): the operator's ear, time sync for weak-signal digital, and RF in the radio room. Game-free; the
/// figures are the rules Def's, authored.
/// </summary>
public static class StationExtrasRule
{
    /// <summary>
    /// How much the operator's practice shifts what Morse and SSB voice need by ear, in dB: <paramref name="mostDb"/> more for a newcomer
    /// (practice share 0), none half way, <paramref name="mostDb"/> less for the most practised (share 1). Digital is decoded by the computer,
    /// so the caller applies this only to modes copied by ear.
    /// </summary>
    public static double EarShiftDb(double practiceShare, double mostDb)
    {
        double share = practiceShare < 0 ? 0 : practiceShare > 1 ? 1 : practiceShare;
        return mostDb * (1 - 2 * share);
    }

    /// <summary>What weak-signal digital needs more without its clock synced, in dB: <paramref name="unsyncedDb"/>, or none when synced.</summary>
    public static double TimeSyncShiftDb(bool synced, double unsyncedDb) => synced ? 0 : Math.Max(0, unsyncedDb);

    /// <summary>
    /// Whether RF comes back into the radio room: a station sending at least <paramref name="thresholdWatts"/> into an antenna whose feed is
    /// within <paramref name="nearCells"/> of it, with no ferrite chokes on its cables. Its computer locks up while it sends.
    /// </summary>
    public static bool RfInShack(double sendWatts, double antennaCells, bool chokes, double thresholdWatts, double nearCells) =>
        !chokes && sendWatts >= thresholdWatts && antennaCells <= nearCells;

    /// <summary>The bands at least two of a station's antennas work, in the order they are met (Radio 0.186.0, RU20): the ones it can hear on two at once.</summary>
    public static List<T> HeardTwice<T>(IEnumerable<IEnumerable<T>> antennas) where T : notnull
    {
        var once = new HashSet<T>();
        var twice = new List<T>();
        foreach (IEnumerable<T> bands in antennas)
            foreach (T band in new HashSet<T>(bands))
                if (!once.Add(band) && !twice.Contains(band)) twice.Add(band);
        return twice;
    }
}
