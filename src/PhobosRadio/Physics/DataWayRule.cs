using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Data sent on from relay to relay (Radio 0.174.0; docs/development/radio-data-links.md, DL27 and "Slice 7, part 2, as built"). Game-free. A relay with a
/// modem takes each piece in and sends it on afresh, so a way runs at its slowest hop, whichever way is the slower there; the fastest way is
/// <see cref="RelayRule.Best"/> over <see cref="Hop"/>, and it need not be the clearest. Every figure authored.
/// </summary>
public static class DataWayRule
{
    /// <summary>The slowest a hop may run and still be a way for data, in bits a second: under it even a letter takes most of an hour.</summary>
    public const double LeastBps = 100;

    /// <summary>What a hop is worth to the search: its slower way, or null where that is nothing worth using.</summary>
    public static double? Hop(double there, double back)
    {
        double slower = Math.Min(there, back);
        return slower >= LeastBps ? slower : null;
    }

    /// <summary>
    /// The share of its speed a way has now: the less of what its two ends' calls leave it, as data is served last. Nothing while a relay on it has no
    /// channel left over from calls.
    /// </summary>
    public static double Share(DataRoom first, DataRoom last, bool relaysHaveRoom) =>
        relaysHaveRoom && first.Any && last.Any ? Math.Min(first.Share, last.Share) : 0;

    /// <summary>
    /// Whether a piece goes by radio rather than by satellite: whichever would have it across sooner (both as a tick, null where there is none). With
    /// neither, one that was crossing by radio waits for it to come back, as what is across stays across.
    /// </summary>
    public static bool ByRadio(bool crossing, double? radioAt, double? satelliteAt) =>
        satelliteAt is not { } satellite ? radioAt != null || crossing : radioAt is { } radio && radio <= satellite;
}
