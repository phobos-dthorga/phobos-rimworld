using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A missile fired at a place in orbit (docs/development/things-in-orbit.md, TO9 and TO10).</summary>
public class OrbitStrikeRuleTests
{
    const double AHit = 1500, Reach = 1_000_000, Radius = 6_371_000, Height = 400_000;

    [Theory]
    [InlineData(200, 1)]
    [InlineData(500, 1)]
    [InlineData(1000, 1)]
    [InlineData(1500, 1)]
    [InlineData(1501, 2)]
    [InlineData(2000, 2)]
    [InlineData(5000, 4)]
    public void OneHitForEach1500SquareMetresOrPartOfIt(double size, int hits) => Assert.Equal(hits, OrbitStrikeRule.HitsNeeded(size, AHit));

    [Fact]
    public void AFigureOfNoughtNeverMakesSomethingThatCannotBeBroken() => Assert.Equal(1, OrbitStrikeRule.HitsNeeded(2000, 0));

    [Fact]
    public void TooFarIsSaidBeforeUnseen()
    {
        Assert.Equal(OrbitAim.TooFar, OrbitStrikeRule.Aim(Reach + 1, Reach, seen: false));
        Assert.Equal(OrbitAim.NotSeen, OrbitStrikeRule.Aim(Reach, Reach, seen: false));
        Assert.Equal(OrbitAim.Now, OrbitStrikeRule.Aim(Reach, Reach, seen: true));
    }

    // The record's figures: 1,000 km of reach is about 8 degrees round overhead for a thing 400 km up.
    [Theory]
    [InlineData(0, true)]
    [InlineData(7.9, true)]
    [InlineData(8.2, false)]
    public void TheReachIsEightDegreesRoundOverhead(double degrees, bool reached) =>
        Assert.Equal(reached, OrbitStrikeRule.Aim(SpaceSightRule.SlantMetres(degrees * System.Math.PI / 180, Radius, Height), Reach, true) == OrbitAim.Now);
}
