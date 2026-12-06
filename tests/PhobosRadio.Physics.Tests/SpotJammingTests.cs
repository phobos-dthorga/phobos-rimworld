using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A spot jammer's slice and a net's place (Radio 0.248.0): docs/development/radio-jammers.md, JAM3 and JAM8.</summary>
public class SpotJammingTests
{
    // The 2 m band, 144 to 148 MHz, 25 kHz channels; a voice receiver of 12.5 kHz; the spill 40 dB down.
    const double Low = 144, High = 148, Channel = 25000, Voice = 12500, Spill = 40;

    [Fact]
    public void ANetWithNoPlaceHearsTheSlicesShareOfTheBand()
    {
        Assert.Equal(0.25, SpotJamming.Covered(Low, High, 145.5, 146.5, BandPlace.Unknown, Voice, Channel), 6);
    }

    [Fact]
    public void ANetInsideTheSliceHearsAllOfIt()
    {
        var place = BandPlace.At(0.5, 2); // 146 MHz, 50 kHz wide
        Assert.Equal(1.0, SpotJamming.Covered(Low, High, 145.5, 146.5, place, Voice, Channel), 6);
        Assert.Equal(Voice, SpotJamming.HeardWidthHz(Voice, Low, High, 145.5, 146.5, place, Channel, Spill), 3);
    }

    [Fact]
    public void ANetOutsideTheSliceHearsOnlyItsSpill()
    {
        var place = BandPlace.At(0.1, 2); // 144.4 MHz
        Assert.Equal(0.0, SpotJamming.Covered(Low, High, 145.5, 146.5, place, Voice, Channel), 6);
        Assert.Equal(Voice * 1e-4, SpotJamming.HeardWidthHz(Voice, Low, High, 145.5, 146.5, place, Channel, Spill), 6);
    }

    [Fact]
    public void ANetHalfInTheSliceHearsHalf()
    {
        // 146 MHz, 4 channels: 145.95 to 146.05; a slice from 146 up covers its top half.
        var place = BandPlace.At(0.5, 4);
        Assert.Equal(0.5, SpotJamming.Covered(Low, High, 146.0, 147.0, place, Voice, Channel), 6);
    }

    [Fact]
    public void AWholeBandIsNotASliceButANarrowRangeIs()
    {
        Assert.False(SpotJamming.IsSliceOf(144, 148, Low, High));
        Assert.False(SpotJamming.IsSliceOf(143.9999, 148.0001, Low, High));
        Assert.True(SpotJamming.IsSliceOf(145.5, 146.5, Low, High));
        Assert.False(SpotJamming.IsSliceOf(30, 512, Low, High));
    }

    [Fact]
    public void ASliceStaysInsideItsBand()
    {
        var (low, high) = SpotJamming.SliceAt(Low, High, 0.0, 1e6);
        Assert.Equal(144.0, low, 6);
        Assert.Equal(145.0, high, 6);
        (low, high) = SpotJamming.SliceAt(Low, High, 1.0, 1e9);
        Assert.Equal(144.0, low, 6);
        Assert.Equal(148.0, high, 6);
    }

    [Fact]
    public void AOneChannelSpotIsTwentyTwoDecibelsDenserThanTheWholeBand()
    {
        // 1 kW (60 dBm) at 500 m: all in the 2 m band's 4 MHz, or all in one 25 kHz channel over the net.
        double band = Jamming.AtAntennaDbm(60, 4e6, Voice, 500, 146);
        double heard = SpotJamming.HeardWidthHz(Voice, Low, High, 145.9875, 146.0125, BandPlace.At(0.5, 1), Channel, Spill);
        double spot = Jamming.AtAntennaDbm(60, 25000, heard, 500, 146);
        Assert.Equal(22.04, spot - band, 2);
    }

    [Fact]
    public void PlacesSitAcrossTheBandNeverOnItsEdges()
    {
        Assert.Equal(1.0 / 32, BandPlace.FractionOf(0, 16), 9);
        Assert.Equal(31.0 / 32, BandPlace.FractionOf(15, 16), 9);
        Assert.False(BandPlace.Unknown.Known);
    }
}
