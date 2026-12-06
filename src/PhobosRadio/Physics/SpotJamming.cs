using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Where a net sits in its band (Radio 0.248.0; docs/development/radio-jammers.md, JAM8): a place across the band from 0 (its low edge) to 1
/// (its high edge), and how many channels wide the net is. <b>Channels stay capacity</b>: the place says only which part of the band they
/// occupy. The default is "not known": a receiver whose net has no place known to us hears a slice's average over the band.
/// </summary>
public readonly record struct BandPlace(bool Known, double Fraction, int Channels)
{
    /// <summary>No place known: heard as the average over the band.</summary>
    public static readonly BandPlace Unknown = default;

    /// <summary>A place known, at this fraction across the band, this many channels wide.</summary>
    public static BandPlace At(double fraction, int channels) => new(true, Math.Clamp(fraction, 0.0, 1.0), Math.Max(1, channels));

    /// <summary>The centre of a place among <paramref name="steps"/> across a band: step 0 is near the low edge, never on it.</summary>
    public static double FractionOf(int step, int steps) => steps <= 0 ? 0.5 : (Math.Clamp(step, 0, steps - 1) + 0.5) / steps;
}

/// <summary>
/// A spot jammer's slice of one band (Radio 0.248.0; docs/development/radio-jammers.md, JAM3 and JAM8): a receiver on a net hears the part
/// of its bandwidth the slice covers, at the slice's full density, and a spill outside it far below. Game-free.
/// <para><b>Simplifications, labelled:</b> the slice's noise is flat across it; the spill is one figure below the slice's density at any
/// distance from its edge (a real exciter's skirts fall away); a net's channels are side by side at its place, and a call may be on any of
/// them, so a receiver hears the slice's share of the whole net.</para>
/// </summary>
public static class SpotJamming
{
    /// <summary>
    /// The width, in Hz, of the jammer's noise a receiver hears at the slice's density: put into <see cref="Jamming.AtAntennaDbm"/> as the
    /// receiver's bandwidth, against the jammer's whole span, it gives the power that reaches it. 0 when nothing does.
    /// </summary>
    /// <param name="bandwidthHz">The receiver's own bandwidth (its mode's).</param>
    /// <param name="bandLowMHz">The band's low edge.</param>
    /// <param name="bandHighMHz">The band's high edge.</param>
    /// <param name="sliceLowMHz">The slice's low edge.</param>
    /// <param name="sliceHighMHz">The slice's high edge.</param>
    /// <param name="place">Where the receiver's net sits; <see cref="BandPlace.Unknown"/> for the average over the band.</param>
    /// <param name="channelWidthHz">One channel's width on this band.</param>
    /// <param name="spillDb">How far below the slice's density its spill outside it lies, in dB (positive).</param>
    public static double HeardWidthHz(double bandwidthHz, double bandLowMHz, double bandHighMHz, double sliceLowMHz, double sliceHighMHz,
        in BandPlace place, double channelWidthHz, double spillDb)
    {
        if (bandwidthHz <= 0 || bandHighMHz <= bandLowMHz || sliceHighMHz <= sliceLowMHz) return 0.0;
        double covered = Covered(bandLowMHz, bandHighMHz, sliceLowMHz, sliceHighMHz, place, bandwidthHz, channelWidthHz);
        double spill = Math.Pow(10.0, -Math.Max(0.0, spillDb) / 10.0);
        return bandwidthHz * (covered + (1.0 - covered) * spill);
    }

    /// <summary>
    /// The share of the receiver's net the slice covers, from 0 to 1: the overlap of the net with the slice, as a fraction of the net; for a
    /// net with no place known, the slice's share of the band.
    /// </summary>
    public static double Covered(double bandLowMHz, double bandHighMHz, double sliceLowMHz, double sliceHighMHz, in BandPlace place,
        double bandwidthHz, double channelWidthHz)
    {
        double bandHz = (bandHighMHz - bandLowMHz) * 1e6;
        if (bandHz <= 0) return 0.0;
        double sliceLow = Math.Max(sliceLowMHz, bandLowMHz), sliceHigh = Math.Min(sliceHighMHz, bandHighMHz);
        if (sliceHigh <= sliceLow) return 0.0;
        if (!place.Known) return Math.Min(1.0, (sliceHigh - sliceLow) * 1e6 / bandHz);
        double netHz = Math.Max(bandwidthHz, place.Channels * Math.Max(0.0, channelWidthHz));
        double centre = bandLowMHz + place.Fraction * (bandHighMHz - bandLowMHz);
        double netLow = centre - netHz / 2e6, netHigh = centre + netHz / 2e6;
        double overlap = Math.Min(netHigh, sliceHigh) - Math.Max(netLow, sliceLow);
        return overlap <= 0 ? 0.0 : Math.Min(1.0, overlap * 1e6 / netHz);
    }

    /// <summary>A slice of a band, centred at a place and this wide, kept inside the band, in MHz.</summary>
    public static (double Low, double High) SliceAt(double bandLowMHz, double bandHighMHz, double fraction, double widthHz)
    {
        double bandMHz = bandHighMHz - bandLowMHz;
        double width = Math.Min(Math.Max(0.0, widthHz) / 1e6, bandMHz);
        double centre = bandLowMHz + Math.Clamp(fraction, 0.0, 1.0) * bandMHz;
        double low = Math.Clamp(centre - width / 2.0, bandLowMHz, bandHighMHz - width);
        return (low, low + width);
    }

    /// <summary>
    /// Whether a range of frequencies is a slice of this band rather than the whole of it: it lies inside the band and is narrower than it
    /// (by more than a thousandth of the band, so a whole band read back through single-precision numbers stays whole).
    /// </summary>
    public static bool IsSliceOf(double lowMHz, double highMHz, double bandLowMHz, double bandHighMHz)
    {
        double bandMHz = bandHighMHz - bandLowMHz;
        if (bandMHz <= 0 || highMHz <= lowMHz) return false;
        double slack = bandMHz * 1e-3;
        return lowMHz >= bandLowMHz - slack && highMHz <= bandHighMHz + slack && highMHz - lowMHz < bandMHz - slack;
    }
}
