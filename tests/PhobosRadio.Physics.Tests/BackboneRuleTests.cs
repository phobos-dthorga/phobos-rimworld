using System;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Microwave links: dishes, rain and the best way along them (Radio 0.151.0; docs/development/radio-data-links.md, DL22 to DL28).</summary>
public class BackboneRuleTests
{
    [Fact]
    public void ADishGainsWithItsSizeAndWithFrequency()
    {
        // The record's own figures for a 0.6 m dish: about 29 dBi at 6 GHz and 41 dBi at 24 GHz.
        Assert.Equal(29.0, BackboneRule.DishGainDbi(0.6, 6000), 0);
        Assert.Equal(41.0, BackboneRule.DishGainDbi(0.6, 24000), 0);
        Assert.Equal(6.02, BackboneRule.DishGainDbi(1.2, 6000) - BackboneRule.DishGainDbi(0.6, 6000), 2);
        Assert.Equal(0, BackboneRule.DishGainDbi(0, 6000));
    }

    [Fact]
    public void RainCostsTheHighBandsMostAndOnlyOverOneShower()
    {
        double At(double mhz, double mm, double hop = 30_000) => BackboneRule.RainFadeDb(mhz, mm, hop, 10_000);
        // ITU-R P.838-3 at 50 mm an hour: 0.35, 1.66 and 7.41 dB a kilometre (the record's S16), over ten kilometres.
        Assert.InRange(At(6000, 50), 3, 4);
        Assert.InRange(At(10000, 50), 15.5, 17.5);
        Assert.InRange(At(24000, 50), 70, 78);
        Assert.Equal(At(24000, 50), At(24000, 50, 100_000), 9);
        Assert.Equal(At(24000, 50) / 2, At(24000, 50, 5_000), 6);
        Assert.Equal(0, At(24000, 0));
    }

    [Fact]
    public void WetPlacesHaveRainMoreOftenAndDesertsHardlyEver()
    {
        Assert.Equal(0, BackboneRule.RainElsewhere(0, 0));
        Assert.Equal(0, BackboneRule.RainElsewhere(800, 0.11));
        Assert.Equal(BackboneRule.LightRain, BackboneRule.RainElsewhere(800, 0.04));
        Assert.Equal(BackboneRule.SteadyRain, BackboneRule.RainElsewhere(800, 0.07));
        Assert.Equal(BackboneRule.Downpour, BackboneRule.RainElsewhere(800, 0.09));
        // However wet, never more than about a third of the time.
        Assert.Equal(0, BackboneRule.RainElsewhere(90_000, BackboneRule.MostRain));
        Assert.True(BackboneRule.RainElsewhere(90_000, BackboneRule.MostRain - 0.001) > 0);
    }

    [Fact]
    public void AWayIsAsGoodAsItsWeakestHop()
    {
        // 0 - 1 - 2 - 3, and a weak straight hop 0 - 3.
        var hops = new[] { new BackboneHop(0, 1, 60), new BackboneHop(2, 1, 20), new BackboneHop(2, 3, 40), new BackboneHop(0, 3, 10) };
        BackboneWay?[] ways = BackboneRule.From(5, hops, 0, 12);
        Assert.Null(ways[0]);
        Assert.Equal(60, ways[1]!.Worth);
        Assert.Equal(20, ways[3]!.Worth);
        Assert.Equal(new[] { 0, 1, 2, 3 }, ways[3]!.Path);
        Assert.Equal(3, ways[3]!.Hops);
        // Nothing leads to place 4.
        Assert.Null(ways[4]);
        // With fewer hops allowed, the weak one is all there is.
        Assert.Equal(10, BackboneRule.From(5, hops, 0, 2)[3]!.Worth);
    }

    [Fact]
    public void BetweenEqualsTheShorterWayIsUsed()
    {
        var hops = new[] { new BackboneHop(0, 1, 20), new BackboneHop(1, 2, 20), new BackboneHop(0, 2, 20) };
        Assert.Equal(new[] { 0, 2 }, BackboneRule.From(3, hops, 0, 12)[2]!.Path);
    }

    [Fact]
    public void ALongChainHoldsOnlyToItsLimit()
    {
        BackboneHop[] hops = Enumerable.Range(0, 13).Select(i => new BackboneHop(i, i + 1, 30.0 + i)).ToArray();
        BackboneWay?[] ways = BackboneRule.From(14, hops, 0, 12);
        Assert.Equal(12, ways[12]!.Hops);
        Assert.Equal(30, ways[12]!.Worth);
        Assert.Null(ways[13]);
    }

    [Fact]
    public void ARingIsWalkedTheBetterWayRound()
    {
        var hops = new[] { new BackboneHop(0, 1, 50), new BackboneHop(1, 2, 50), new BackboneHop(2, 3, 50), new BackboneHop(3, 0, 5) };
        BackboneWay three = BackboneRule.From(4, hops, 0, 12)[3]!;
        Assert.Equal(new[] { 0, 1, 2, 3 }, three.Path);
        Assert.Empty(BackboneRule.From(0, hops, 0, 12));
    }

    /// <summary>
    /// The shipped kit's figures, so a change to them is seen: 0.1 W, a 6 dB receiver, 30 km, dry and in rain. 6 GHz shrugs rain off; 10 GHz holds; 24 GHz on
    /// the standard dish is cut by steady rain, and the large dish holds it until a downpour (the owner's card of 3 Dec 2026, "Three bands, real rain").
    /// </summary>
    [Theory]
    [InlineData(6000, 10e6, 0.6, 50, true)]
    [InlineData(10000, 28e6, 0.6, 50, true)]
    [InlineData(24000, 56e6, 0.6, 0, true)]
    [InlineData(24000, 56e6, 0.6, 10, true)]
    [InlineData(24000, 56e6, 0.6, 25, false)]
    [InlineData(24000, 56e6, 1.2, 25, true)]
    [InlineData(24000, 56e6, 1.2, 50, false)]
    public void RainDecidesByBandAndDish(double megahertz, double widthHz, double dishMetres, double rain, bool holds)
    {
        double gain = BackboneRule.DishGainDbi(dishMetres, megahertz);
        double received = Decibels.FromWatts(0.1) + 2 * gain - Propagation.FreeSpacePathLossDb(30_000, megahertz)
            - BackboneRule.RainFadeDb(megahertz, rain, 30_000, 10_000);
        double snr = received - NoiseFloor.TotalDbm(widthHz, 6, double.NegativeInfinity);
        Assert.Equal(holds, snr >= 8);
    }
}
