using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// One data link set's figures, as its Def gives them: what it sends, how its antenna gathers it toward the set it talks to and lets it out to everybody
/// else, where it works, and how clean a signal it needs.
/// </summary>
public readonly record struct DataLinkFigures(double Watts, double GainDbi, double AsideDbi, double Megahertz, double BandwidthHz, double NoiseFigureDb, double NeededDb);

/// <summary>
/// Data links between aircraft, and home (Framework 0.941.0; JS14 in docs/development/vehicle-f35b-signature-sensors.md): whether two sets reach each other, how far
/// off anybody else hears one, and who shares what they see with whom. Every radio of ours starts from the same sums (<see cref="PathLossRule"/>,
/// <see cref="RadarRule"/>); what stands between two places is the caller's to ask. Game-free arithmetic.
/// </summary>
public static class DataLinkRule
{
    /// <summary>Another side's listening station [authored]: an antenna that gathers 10 dB and a receiver that reads a signal of −90 dBm.</summary>
    public const double ListenerGainDbi = 10.0, ListenerFloorDbm = -90.0;

    /// <summary>How far apart two sets' frequencies may lie for them to be the same kind of link, as a share of the higher [authored].</summary>
    const double SameBandShare = 0.1;

    /// <summary>The noise in a set's band, in dBm: 174 dB under a milliwatt in each hertz at room temperature, and its own.</summary>
    public static double FloorDbm(double bandwidthHz, double noiseFigureDb) => -174.0 + 10.0 * Math.Log10(Math.Max(1.0, bandwidthHz)) + noiseFigureDb;

    /// <summary>Whether two sets work in one band.</summary>
    public static bool SameBand(DataLinkFigures a, DataLinkFigures b) => Math.Abs(a.Megahertz - b.Megahertz) <= SameBandShare * Math.Max(a.Megahertz, b.Megahertz);

    /// <summary>What a signal has to spare over what the receiving set needs, in dB, at this distance: below 0 it does not get through.</summary>
    public static double SpareDb(DataLinkFigures from, DataLinkFigures to, double metres) =>
        RadarRule.Dbm(from.Watts) + from.GainDbi + to.GainDbi - PathLossRule.FreeSpaceDb(metres, from.Megahertz) - FloorDbm(to.BandwidthHz, to.NoiseFigureDb) - to.NeededDb;

    /// <summary>The worse of the two ways between two sets, in dB: a link is two-way.</summary>
    public static double BothWaysDb(DataLinkFigures a, DataLinkFigures b, double metres) =>
        SameBand(a, b) ? Math.Min(SpareDb(a, b, metres), SpareDb(b, a, metres)) : double.NegativeInfinity;

    /// <summary>How far one set reaches another of its own kind, in metres: the sum alone, before the horizon and the ground.</summary>
    public static double ReachMetres(DataLinkFigures link) => 1000.0 * Math.Pow(10.0, SpareDb(link, link, 1000.0) / 20.0);

    /// <summary>
    /// How far off another side's station hears a set that does not talk to it, in metres, before the horizon: what the antenna lets out to the side is what it
    /// gets. A beam lets out little, so its owner is hard to hear; a set that sends every way is heard as far as the ground allows.
    /// </summary>
    public static double HeardMetres(DataLinkFigures link) =>
        RadarRule.HeardRangeMetres(RadarRule.Dbm(link.Watts), link.AsideDbi, link.Megahertz, ListenerGainDbi, ListenerFloorDbm);

    /// <summary>
    /// The nets that sets joined two by two make: each one's net, by the lowest number in it. What one of a net sees the others are told, however many it passes
    /// through.
    /// </summary>
    public static int[] Nets(int count, Func<int, int, bool> joined)
    {
        var net = new int[Math.Max(0, count)];
        for (int i = 0; i < net.Length; i++) net[i] = i;
        for (int i = 0; i < net.Length; i++)
            for (int j = i + 1; j < net.Length; j++)
            {
                if (net[i] == net[j] || !joined(i, j)) continue;
                int keep = Math.Min(net[i], net[j]), gone = Math.Max(net[i], net[j]);
                for (int k = 0; k < net.Length; k++)
                    if (net[k] == gone) net[k] = keep;
            }
        return net;
    }
}
