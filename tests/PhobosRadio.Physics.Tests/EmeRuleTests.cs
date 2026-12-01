using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class EmeRuleTests
{
    [Fact]
    public void TheHandSumHolds()
    {
        // The design record's worked example: 144 MHz, 2,000 m², 1,000 km each way: about 233.6 dB; at 1 kW (+60 dBm) and two 20 dBi
        // antennas, about -133.6 dBm received.
        double loss = EmeRule.LossDb(144, 2000, 1_000_000, 1_000_000);
        Assert.Equal(233.6, loss, 1);
        Assert.Equal(-133.6, 60 + 20 + 20 - loss, 1);
    }

    [Fact]
    public void ASmallSatelliteIsFarWorse()
    {
        // 1 m² against 2,000 m²: 10·log10(2000) = 33 dB more loss.
        Assert.Equal(33.0, EmeRule.LossDb(144, 1, 1e6, 1e6) - EmeRule.LossDb(144, 2000, 1e6, 1e6), 1);
    }

    [Fact]
    public void DoublingOneRangeCostsSixDecibels() =>
        Assert.Equal(6.02, EmeRule.LossDb(432, 1000, 2e6, 1e6) - EmeRule.LossDb(432, 1000, 1e6, 1e6), 2);

    [Fact]
    public void TwoHopsThroughTheEquivalentGainAgree()
    {
        // Free space to the reflector and back, with its equivalent gain each way, is the same sum.
        double mhz = 144, sigma = 1000, r1 = 800_000, r2 = 1_200_000;
        double lambda = EmeRule.WavelengthMetres(mhz);
        double freeSpace(double r) => 20 * System.Math.Log10(4 * System.Math.PI * r / lambda);
        double twoHops = freeSpace(r1) + freeSpace(r2) - 2 * EmeRule.EquivalentGainDbi(mhz, sigma);
        Assert.Equal(EmeRule.LossDb(mhz, sigma, r1, r2), twoHops, 6);
    }

    [Fact]
    public void NothingNoBounce()
    {
        Assert.True(double.IsPositiveInfinity(EmeRule.LossDb(144, 0, 1e6, 1e6)));
        Assert.True(double.IsPositiveInfinity(EmeRule.LossDb(0, 1000, 1e6, 1e6)));
    }
}
