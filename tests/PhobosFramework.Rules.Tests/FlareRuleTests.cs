using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The looks of a salvo (ACM1 to ACM8 in docs/development/aircraft-countermeasures.md): programmes, the fall, the shrink and the chaff bloom.</summary>
public class FlareRuleTests
{
    [Theory]
    [InlineData(4, 0.75, 3)]
    [InlineData(8, 0.75, 6)]
    [InlineData(2, 0.75, 1)]
    [InlineData(1, 0.75, 1)]
    [InlineData(0, 0.75, 0)]
    [InlineData(4, 1.0, 3)]
    public void AProgrammeIsMostlyFlaresWithAtLeastOneChaffBundle(int cartridges, double share, int flares)
    {
        Assert.Equal(flares, FlareRule.Flares(cartridges, share));
    }

    [Fact]
    public void CartridgesLeaveEvenlyOverTheProgramme()
    {
        Assert.Equal(0, FlareRule.ReleaseTick(0, 4, 1.0, 60));
        Assert.Equal(20, FlareRule.ReleaseTick(1, 4, 1.0, 60));
        Assert.Equal(60, FlareRule.ReleaseTick(3, 4, 1.0, 60));
        Assert.Equal(120, FlareRule.ReleaseTick(7, 8, 2.0, 60));
        Assert.Equal(0, FlareRule.ReleaseTick(0, 1, 2.0, 60));
    }

    [Fact]
    public void AFlareFallsSlowlyFirstAndReachesTheGround()
    {
        Assert.Equal(1.0, FlareRule.HeightShare(0, 5));
        Assert.Equal(0.75, FlareRule.HeightShare(2.5, 5), 6);
        Assert.Equal(0.0, FlareRule.HeightShare(5, 5));
        Assert.Equal(0.0, FlareRule.HeightShare(9, 5));
        Assert.True(1.0 - FlareRule.HeightShare(1, 5) < FlareRule.HeightShare(4, 5) - FlareRule.HeightShare(5, 5));
    }

    [Fact]
    public void AFlareShrinksAsItBurns()
    {
        Assert.Equal(1.0, FlareRule.SizeShare(0, 5, 0.4));
        Assert.Equal(0.7, FlareRule.SizeShare(2.5, 5, 0.4), 6);
        Assert.Equal(0.4, FlareRule.SizeShare(5, 5, 0.4), 6);
    }

    [Fact]
    public void ChaffBloomsThenThinsAway()
    {
        Assert.Equal(0.0, FlareRule.ChaffWidthShare(0, 1, 8));
        Assert.Equal(0.75, FlareRule.ChaffWidthShare(0.5, 1, 8), 6);
        Assert.Equal(1.0, FlareRule.ChaffWidthShare(1, 1, 8), 6);
        Assert.Equal(1.5, FlareRule.ChaffWidthShare(8, 1, 8), 6);
        Assert.Equal(1.0, FlareRule.ChaffAlphaShare(1, 1, 8), 6);
        Assert.Equal(0.5, FlareRule.ChaffAlphaShare(4.5, 1, 8), 6);
        Assert.Equal(0.0, FlareRule.ChaffAlphaShare(8, 1, 8));
    }
}
