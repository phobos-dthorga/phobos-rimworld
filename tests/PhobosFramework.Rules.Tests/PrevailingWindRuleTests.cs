using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The prevailing wind, and which places lie up and down it (docs/development/radio-mail-answers.md, MA33).</summary>
public class PrevailingWindRuleTests
{
    [Theory]
    [InlineData(0, 90)]
    [InlineData(-20, 90)]
    [InlineData(45, 270)]
    [InlineData(-45, 270)]
    [InlineData(75, 90)]
    public void TheWindComesFromItsBelt(double latitude, double from) => Assert.Equal(from, PrevailingWindRule.PrevailingFrom(latitude));

    [Fact]
    public void StraightUpwindCountsWhole() => Assert.Equal(1, PrevailingWindRule.Upwind(270, 270), 6);

    [Fact]
    public void AcrossTheWindCountsNothing() => Assert.Equal(0, PrevailingWindRule.Upwind(0, 270), 6);

    [Fact]
    public void DownwindIsTheOtherWay()
    {
        Assert.Equal(0, PrevailingWindRule.Upwind(90, 270), 6);
        Assert.Equal(1, PrevailingWindRule.Downwind(90, 270), 6);
    }

    [Fact]
    public void HalfwayRoundCountsByTheCosine() => Assert.Equal(System.Math.Cos(System.Math.PI / 4), PrevailingWindRule.Upwind(225, 270), 6);
}
