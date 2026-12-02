using Phobos.BurnsAndSmoke.Rules;
using Xunit;

namespace Phobos.BurnsAndSmoke.Tests;

/// <summary>Animals and insects in a fire's air (Medical 0.43.0; docs/development/fire-smoke-and-bad-air.md).</summary>
public class CreatureExposureRuleTests
{
    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(0.2f, 1.495f)]
    [InlineData(4f, 0.707f)]
    [InlineData(0.01f, 2f)]
    [InlineData(100f, 0.5f)]
    [InlineData(0f, 2f)]
    public void SmallAnimalsTakeItUpFaster(float bodySize, float expected) =>
        Assert.Equal(expected, CreatureExposureRule.UptakeFactor(bodySize, 0.5f, 2f), 3);

    [Fact]
    public void AnOldDogCountsAsAnOldPerson()
    {
        Assert.Equal(80f, CreatureExposureRule.HumanYears(12f, 12f, 80f), 3);
        Assert.Equal(30f, CreatureExposureRule.HumanYears(30f, 0f, 80f), 3);
    }

    [Theory]
    [InlineData(0.1f, 0.3f, 0f)]
    [InlineData(1f, 0f, 0.4f)]
    [InlineData(0f, 1f, 0.4f)]
    [InlineData(0.55f, 0.3f, 0.2f)]
    [InlineData(0.55f, 1f, 0.4f)]
    public void AnInsectFeelsTheWorseOfSmokeAndUsedUpAir(float smoke, float spentAir, float expected) =>
        Assert.Equal(expected, CreatureExposureRule.InsectBreathed(smoke, 0.1f, spentAir, 0.3f, 0.4f), 3);
}
