using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A loose vehicle's slide, held to the table in docs/development/secured-aboard.md ("How hard a loose vehicle hits").</summary>
public class DeckSlideRuleTests
{
    [Theory]
    [InlineData(2, 1, 5.2)]
    [InlineData(3, 2, 9.7)]
    [InlineData(4.5, 3, 15.1)]
    [InlineData(6, 4, 20.6)]
    public void TheSpeedsAreTheRecords(double g, int cells, double speed) => Assert.Equal(speed, DeckSlideRule.Speed(g, cells), 1);

    [Theory]
    [InlineData(2, 1, 2000, 42)]
    [InlineData(2, 1, 10000, 210)]
    [InlineData(2, 1, 30000, 400)]
    [InlineData(3, 2, 2000, 78)]
    [InlineData(6, 4, 2000, 165)]
    public void TheBlowsAreTheRecords(double g, int cells, double kilograms, double damage) =>
        Assert.Equal(damage, OverrunRule.ImpactDamage(DeckSlideRule.Speed(g, cells), kilograms), 0);

    [Fact]
    public void ParkedAgainstTheWallItTakesTheLeastBlow() => Assert.Equal(OverrunRule.MinDamage, OverrunRule.ImpactDamage(DeckSlideRule.Speed(6, 0), 30000), 6);

    [Fact]
    public void TyresHoldAGentleShove()
    {
        Assert.Equal(0, DeckSlideRule.Cells(0.6, 3));
        Assert.Equal(3, DeckSlideRule.Cells(4.5, 3));
        Assert.Equal(0, DeckSlideRule.Cells(4.5, 0));
    }

    [Fact]
    public void OneSlideNeverBreaksASoundWall()
    {
        Assert.Equal(180, DeckSlideRule.ToBuilding(400, 300), 6);
        Assert.Equal(42, DeckSlideRule.ToBuilding(42, 300), 6);
        Assert.Equal(0, DeckSlideRule.ToBuilding(42, 0), 6);
    }
}
