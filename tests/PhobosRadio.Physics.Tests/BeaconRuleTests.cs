using System.Collections.Generic;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The beacon chain (Radio 0.112.0): the power steps heard, and a chain spread round the planet.</summary>
public class BeaconRuleTests
{
    [Theory]
    // 25 dB to spare at 100 W: 15 at 10 W, 5 at 1 W, -5 at 0.1 W, so heard down to 1 W.
    [InlineData(25, 0, 1.0)]
    [InlineData(30, 0, 0.1)]
    [InlineData(9.9, 0, 100.0)]
    [InlineData(10, 0, 10.0)]
    public void TheWeakestDashHeardIsTheLastWithMarginLeft(double margin, double needed, double expected) =>
        Assert.Equal(expected, BeaconRule.WeakestHeardWatts(margin, needed)!.Value, 6);

    [Fact]
    public void ABeaconBelowTheNeedIsNotHeardAtAll() => Assert.Null(BeaconRule.WeakestHeardWatts(-3, 0));

    [Fact]
    public void ANeedBelowZeroLetsAWeakerStepThrough() => Assert.Equal(10.0, BeaconRule.WeakestHeardWatts(7, -3)!.Value, 6);

    static readonly List<(double, double, double)> Octahedron = new()
    {
        (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1),
        (0.99, 0.1, 0), // close to the first
    };

    [Fact]
    public void TheSecondBeaconIsTheFarthestFromTheFirst()
    {
        var chain = BeaconRule.Spread(Octahedron, new int[0], 2, first: 0);
        Assert.Equal(new[] { 0, 1 }, chain);
    }

    [Fact]
    public void APlaceCloseToOneChosenComesLast()
    {
        var chain = BeaconRule.Spread(Octahedron, new int[0], 7, first: 0);
        Assert.Equal(7, chain.Count);
        Assert.Equal(6, chain[6]);
    }

    [Fact]
    public void AChainKeepsWhatItHasAndFillsItsGaps()
    {
        var chain = BeaconRule.Spread(Octahedron, new[] { 4, 5 }, 3, first: 0);
        Assert.Equal(4, chain[0]);
        Assert.Equal(5, chain[1]);
        Assert.Equal(3, chain.Count);
        Assert.DoesNotContain(6, chain);
    }

    [Fact]
    public void FewerPlacesThanTheChainWantsGivesThemAll() =>
        Assert.Equal(7, BeaconRule.Spread(Octahedron, new int[0], 18, first: 2).Count);

    [Fact]
    public void NoPlacesGivesNoChain() => Assert.Empty(BeaconRule.Spread(new List<(double, double, double)>(), new int[0], 18, first: 0));
}
