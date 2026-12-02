using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Calls to hostile factions (Radio 0.138.0, HP4): chances stay in bounds and rise with the negotiator; prices round up and never fall short.</summary>
public class ParleyRuleTests
{
    [Fact]
    public void ABetterNegotiatorHasTheBetterChance()
    {
        double poor = ParleyRule.Chance(0.4, 0.25, 0.35), good = ParleyRule.Chance(1.5, 0.25, 0.35);
        Assert.True(good > poor);
        Assert.Equal(0.6, ParleyRule.Chance(1.0, 0.25, 0.35), 6);
    }

    [Theory]
    [InlineData(-3.0)]
    [InlineData(0.0)]
    [InlineData(50.0)]
    public void NoTalkIsHopelessOrSure(double negotiation) =>
        Assert.InRange(ParleyRule.Chance(negotiation, 0.0, 0.35), ParleyRule.LeastChance, ParleyRule.MostChance);

    [Theory]
    [InlineData(100, 20, 500, 2000)]
    [InlineData(81, 20, 500, 1650)]
    [InlineData(10, 20, 500, 500)]
    [InlineData(-5, 20, 500, 500)]
    public void ThePriceRoundsUpAndKeepsItsLeast(double size, double each, int least, int price) =>
        Assert.Equal(price, ParleyRule.Price(size, each, least));
}
