using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Air people keep out of, and fires that run out of it (Framework 0.403.0; docs/development/fire-smoke-and-bad-air.md).</summary>
public class BadAirRuleTests
{
    const float SmokeLimit = 0.2f;
    const float CarbonMonoxideLimit = 0.25f;

    static bool Reaches(float smoke, float smokeFactor, float gas, float gasFactor, float times = 1f) =>
        BadAirRule.Reaches(smoke, smokeFactor, SmokeLimit * times, gas, gasFactor, CarbonMonoxideLimit * times);

    [Theory]
    [InlineData(0f, 0f, false)]
    [InlineData(0.19f, 0.24f, false)]
    [InlineData(0.2f, 0f, true)]
    [InlineData(0f, 0.25f, true)]
    public void EitherGasAtItsLimitKeepsABareFaceOut(float smoke, float gas, bool expected) =>
        Assert.Equal(expected, Reaches(smoke, 1f, gas, 1f));

    [Fact]
    public void AMaskAgainstSmokeDoesNothingForCarbonMonoxide()
    {
        Assert.False(Reaches(1f, 0f, 0f, 1f));
        Assert.True(Reaches(1f, 0f, 0.5f, 1f));
        Assert.False(Reaches(1f, 0f, 1f, 0f));
    }

    [Fact]
    public void LeavingTakesThickerAirThanStayingOut()
    {
        Assert.True(Reaches(0.22f, 1f, 0f, 1f));
        Assert.False(Reaches(0.22f, 1f, 0f, 1f, times: 1.25f));
        Assert.True(Reaches(0.26f, 1f, 0f, 1f, times: 1.25f));
    }

    [Fact]
    public void ALimitOfNothingNeverCounts() => Assert.False(BadAirRule.Reaches(1f, 1f, 0f, 1f, 1f, 0f));

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.6f, 0f)]
    [InlineData(0.8f, 0.5f)]
    [InlineData(1f, 1f)]
    [InlineData(1.4f, 1f)]
    public void AFireStarvesAsTheRoomsAirIsUsedUp(float spent, float expected) =>
        Assert.Equal(expected, FireAirRule.Starved(spent, 0.6f, 1f), 3);

    [Fact]
    public void LimitsTheWrongWayRoundAreASwitch()
    {
        Assert.Equal(0f, FireAirRule.Starved(0.5f, 0.6f, 0.6f));
        Assert.Equal(1f, FireAirRule.Starved(0.7f, 0.6f, 0.6f));
    }
}
