using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A flare-up when a starved, hot room is opened (Framework 0.405.0; docs/development/fire-smoke-and-bad-air.md).</summary>
public class FlareUpRuleTests
{
    static readonly FlareUpFigures Figures = new(From: 0.65f, HotFrom: 80f, FreshBelow: 0.4f, ChanceAtLeast: 0.4f, ChanceAtMost: 0.9f,
        RadiusAtLeast: 1.9f, RadiusAtMost: 4.9f, CellsForMost: 120, DamageAtLeast: 12, DamageAtMost: 24);

    [Theory]
    [InlineData(0.7f, 120f, true)]
    [InlineData(0.65f, 80f, true)]
    [InlineData(0.6f, 300f, false)]
    [InlineData(1f, 79f, false)]
    public void ARoomMustBeBothStarvedAndHot(float spent, float temperature, bool expected) =>
        Assert.Equal(expected, FlareUpRule.Ready(spent, temperature, Figures));

    [Fact]
    public void AShareOfNothingToStartFromMeansNever() => Assert.False(FlareUpRule.Ready(1f, 500f, Figures with { From = 0f }));

    [Theory]
    [InlineData(0f, 0f, true)]
    [InlineData(0.39f, 0f, true)]
    [InlineData(0.4f, 0f, false)]
    [InlineData(0f, 0.5f, false)]
    public void TheFarSideMustHaveAirToGive(float spent, float vacuum, bool expected) =>
        Assert.Equal(expected, FlareUpRule.Feeds(spent, vacuum, Figures));

    [Theory]
    [InlineData(0.65f, 0.4f, 12)]
    [InlineData(0.825f, 0.65f, 18)]
    [InlineData(1f, 0.9f, 24)]
    [InlineData(1.5f, 0.9f, 24)]
    public void TheLessAirIsLeftTheLikelierAndWorseItIs(float spent, float chance, int damage)
    {
        Assert.Equal(chance, FlareUpRule.Chance(spent, Figures), 3);
        Assert.Equal(damage, FlareUpRule.Damage(spent, Figures));
    }

    [Theory]
    [InlineData(0, 1.9f)]
    [InlineData(60, 3.4f)]
    [InlineData(120, 4.9f)]
    [InlineData(900, 4.9f)]
    public void ABiggerRoomReachesFurtherUpToALimit(int cells, float radius) => Assert.Equal(radius, FlareUpRule.Radius(cells, Figures), 3);

    [Fact]
    public void NoSizeForTheMostMeansAlwaysTheMost() => Assert.Equal(4.9f, FlareUpRule.Radius(1, Figures with { CellsForMost = 0 }), 3);

    [Fact]
    public void StartingOnlyWithNoAirLeftIsTheMildestThere()
    {
        FlareUpFigures late = Figures with { From = 1f };
        Assert.Equal(0.4f, FlareUpRule.Chance(1f, late), 3);
    }
}
