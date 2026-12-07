using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>MA49 of radio-mail-answers.md: a referral the other way.</summary>
public class ReferralRuleTests
{
    [Fact]
    public void ATownWritesOnlyWhereOurDoctorKnowsClearlyMore()
    {
        Assert.True(ReferralRule.Writes(10, 10 - ReferralRule.LevelsAhead));
        Assert.False(ReferralRule.Writes(10, 10 - ReferralRule.LevelsAhead + 1));
        Assert.False(ReferralRule.Writes(5, 12));
    }

    [Fact]
    public void BetterAdviceSavesMore()
    {
        Assert.True(ReferralRule.Lives(15, 5) > ReferralRule.Lives(8, 5));
        Assert.True(ReferralRule.Lives(10, 8) > ReferralRule.Lives(10, 2));
        Assert.True(ReferralRule.PerOurLevel > ReferralRule.PerTheirLevel);
    }

    [Fact]
    public void TheChanceStaysWithinItsBounds()
    {
        Assert.Equal(ReferralRule.LeastChance, ReferralRule.Lives(-4, -4), 6);
        Assert.Equal(ReferralRule.MostChance, ReferralRule.Lives(20, 20), 6);
    }
}
