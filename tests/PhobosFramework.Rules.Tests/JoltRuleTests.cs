using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How hard a jolt of the ship is felt, and how far it throws what is loose (docs/development/secured-aboard.md, SA1 to SA3).</summary>
public class JoltRuleTests
{
    [Fact]
    public void ARammingIsWorstWhereSheWasStruck()
    {
        // Three times the peak at the point struck, twice half way out, and the peak itself from ten cells on.
        Assert.Equal(9, JoltRule.Ramming(3, 0, 10, 3), 6);
        Assert.Equal(6, JoltRule.Ramming(3, 5, 10, 3), 6);
        Assert.Equal(3, JoltRule.Ramming(3, 10, 10, 3), 6);
        Assert.Equal(3, JoltRule.Ramming(3, 60, 10, 3), 6);
    }

    [Fact]
    public void ARammingWithNoReachOrAGentleFactorIsFeltAlikeEverywhere()
    {
        Assert.Equal(4, JoltRule.Ramming(4, 0, 0, 3), 6);
        Assert.Equal(4, JoltRule.Ramming(4, 0, 10, 0.5), 6);
        Assert.Equal(0, JoltRule.Ramming(-1, 0, 10, 3), 6);
    }

    [Fact]
    public void ARoughLandingFallsFromSixToTwoOverTwentyCells()
    {
        Assert.Equal(6, JoltRule.RoughLanding(0), 6);
        Assert.Equal(4, JoltRule.RoughLanding(10), 6);
        Assert.Equal(2, JoltRule.RoughLanding(20), 6);
        Assert.Equal(0, JoltRule.RoughLanding(30), 6);
        Assert.Equal(0, JoltRule.RoughLanding(200), 6);
    }

    [Fact]
    public void ARoughLandingThrowsNothingBeyondTwentyCells()
    {
        Assert.Equal(2, JoltRule.CellsThrownLanding(JoltRule.RoughLanding(0)));
        Assert.Equal(1, JoltRule.CellsThrownLanding(JoltRule.RoughLanding(20)));
        Assert.Equal(0, JoltRule.CellsThrownLanding(JoltRule.RoughLanding(20.5)));
    }

    [Fact]
    public void AHarderBlowThrowsFurtherUpToSix()
    {
        Assert.Equal(0, JoltRule.CellsThrown(0.9));
        Assert.Equal(1, JoltRule.CellsThrown(1));
        Assert.Equal(1, JoltRule.CellsThrown(4.9));
        Assert.Equal(2, JoltRule.CellsThrown(5));
        Assert.Equal(6, JoltRule.CellsThrown(15));
        Assert.Equal(6, JoltRule.CellsThrown(90));
        Assert.Equal(3, JoltRule.CellsThrown(90, 2.5, 3));
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(5, 0, 1, 0)]
    [InlineData(0, -0.2, 0, -1)]
    [InlineData(3, 3, 1, 1)]
    [InlineData(-9, 1, -1, 0)]
    [InlineData(-4, 3, -1, 1)]
    public void ADirectionIsOneCellStraightOrOnTheDiagonal(double x, double z, int stepX, int stepZ) =>
        Assert.Equal((stepX, stepZ), JoltRule.Step(x, z));
}
