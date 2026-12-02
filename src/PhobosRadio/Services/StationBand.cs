using System.Collections.Generic;
using Phobos.Radio.Physics;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One radio on a station's channels as its receiver hears it: the level arriving, where its channels' middle lies across the station's
/// band (0 to 1), and how wide its mode is.</summary>
public sealed record BandSignal(NetRow Row, float Centre, float ReceivedDbm, double BandwidthHz);

/// <summary>What a station's receiver hears over its channels: the noise it hears, the level a voice needs, the frequency both are read at, the
/// channels' whole width, and the radios on them.</summary>
public sealed record BandView(NetPage Page, float FloorDbm, float NeededDbm, double MHz, double BandHz, IReadOnlyList<BandSignal> Signals)
{
    public int Channels => Mathf.Max(1, Page.Channels.Channels);
}

/// <summary>
/// What the Waterfall tab draws, gathered here so the tab only reads (Radio 0.145.0, moved out of the tab; docs/development/radio-visuals.md, "The
/// Waterfall tab's new look"). Every figure is the net's own: each radio's level is its link's, and the floor is the one its links are weighed
/// against.
/// <para>Cost: nothing while no Waterfall tab is open. While one is, put together again only after the net's own recompute, about once a
/// second, as the Net tab's page is (<see cref="NetRoster"/>). It works out no link of its own.</para>
/// </summary>
public static class StationBand
{
    private static BandView? kept;

    /// <summary>Forgets what was kept, at a new game or a load.</summary>
    public static void Clear() => kept = null;

    public static BandView Of(CompRadio station)
    {
        RadioNet net = RadioNet.For(station.parent.Map);
        NetPage page = NetRoster.Of(station.parent, net);
        if (kept != null && ReferenceEquals(kept.Page, page)) return kept;
        return kept = Gather(station, net, page);
    }

    private static BandView Gather(CompRadio station, RadioNet net, NetPage page)
    {
        (float floor, float needed, double mhz) = Floor(station, net);
        int count = Mathf.Max(1, page.Channels.Channels);
        float widthHz = page.Channels.WidthHz > 0f ? page.Channels.WidthHz : BandDef.ChannelWidthHzOf(station.Bands);
        var signals = new List<BandSignal>();
        foreach (NetUse use in page.Uses)
            foreach (NetRow row in use.Radios)
                // A wide use is drawn across the middle of the channels it takes (Radio 0.8.0).
                signals.Add(new BandSignal(row, (use.Start + use.Width / 2f) / count, (float)row.Link.Budget.Forward.ReceivedDbm, row.Link.Mode.bandwidthHz));
        return new BandView(page, floor, needed, mhz, count * (double)widthHz, signals);
    }

    /// <summary>The noise the station hears and what its mode needs over it: as its links have them, or worked out the same way while it has none.</summary>
    private static (float floor, float needed, double mhz) Floor(CompRadio station, RadioNet net)
    {
        IReadOnlyList<LinkEvaluation> pairs = net.PairsFor(station.parent);
        if (pairs.Count > 0)
        {
            var inputs = pairs[0].Budget.Forward.Inputs;
            return ((float)inputs.NoiseFloorDbm, (float)(inputs.NoiseFloorDbm + inputs.RequiredSnrDb), pairs[0].Band.centreMHz);
        }
        ModeDef mode = station.Mode;
        // Through its quietest antenna, on that antenna's first band, with its preamplifier, noise blanker and cable, as the net weighs its links
        // (Radio 0.158.0; before, as if the station's own whip were all it had, so a mast in a quiet field showed the workshop's noise).
        float floor = float.PositiveInfinity;
        double mhz = 146.0;
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (end.Bands.Count == 0) continue;
            BandDef band = end.Bands[0];
            double heard = end.HeardNoiseDbm(net.LocalNoiseAt(end.Cell), band, end.Side(band));
            float here = (float)NoiseFloor.TotalDbm(mode.bandwidthHz, end.NoiseFigureOn(band), heard);
            if (here >= floor) continue;
            floor = here;
            mhz = band.centreMHz;
        }
        if (float.IsPositiveInfinity(floor)) floor = (float)NoiseFloor.ThermalDbm(mode.bandwidthHz, station.Props.noiseFigureDb);
        return (floor, floor + mode.requiredSnrDb, mhz);
    }
}
