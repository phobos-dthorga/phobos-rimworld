using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A DX expedition's pile-up (Radio 0.117.0).</summary>
public class PileUpRuleTests
{
    [Theory]
    [InlineData(0, 0.08)]
    [InlineData(10, 0.28)]
    [InlineData(20, 0.40)]
    [InlineData(-3, 0.08)]
    public void SocialRaisesEachTrysChanceUpToItsCap(int social, double chance) =>
        Assert.Equal(chance, PileUpRule.ChancePerTry(social), 6);

    [Fact]
    public void ASignalMustStandOutFromTheCallers()
    {
        Assert.False(PileUpRule.StandsOut(5.9));
        Assert.True(PileUpRule.StandsOut(6));
    }

    [Fact]
    public void FourHoursOfTriesGetASkilledOperatorThroughNineTimesInTen()
    {
        // Eight tries, one each half hour.
        Assert.InRange(PileUpRule.WithinTries(10, 8), 0.9, 0.95);
        Assert.InRange(PileUpRule.WithinTries(0, 8), 0.45, 0.55);
    }
}
