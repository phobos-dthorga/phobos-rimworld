using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class SkyAbsorptionRuleTests
{
    [Fact]
    public void TenMegahertzTakesThePeakOverTheBurst() => Assert.Equal(12.0, SkyAbsorptionRule.Db(12, 10, 0, 400, 0, 2), 9);

    [Fact]
    public void LowerBandsTakeMoreByTheInverseSquare()
    {
        Assert.Equal(4.0, SkyAbsorptionRule.FrequencyFactor(5), 9);
        Assert.Equal(0.25, SkyAbsorptionRule.FrequencyFactor(20), 9);
        Assert.True(SkyAbsorptionRule.Db(12, 3.5, 0, 400, 0, 2) > SkyAbsorptionRule.Db(12, 14.2, 0, 400, 0, 2));
    }

    [Fact]
    public void ItFallsToNothingAtTheEdge()
    {
        Assert.Equal(9.0, SkyAbsorptionRule.Db(12, 10, 200, 400, 0, 2), 9);
        Assert.Equal(0.0, SkyAbsorptionRule.Db(12, 10, 400, 400, 0, 2));
        Assert.Equal(0.0, SkyAbsorptionRule.Db(12, 10, 500, 400, 0, 2));
    }

    [Fact]
    public void ItFadesByAnEFoldEachFadeTime() => Assert.Equal(12.0 / System.Math.E, SkyAbsorptionRule.Db(12, 10, 0, 400, 2, 2), 9);

    [Fact]
    public void NothingBeforeTheBurst() => Assert.Equal(0.0, SkyAbsorptionRule.Db(12, 10, 0, 400, -1, 2));

    [Fact]
    public void TheLowBandComesBackLast()
    {
        double low = SkyAbsorptionRule.HoursUntilUnder(SkyAbsorptionRule.Db(12, 3.5, 0, 400, 0, 2), 3, 2);
        double high = SkyAbsorptionRule.HoursUntilUnder(SkyAbsorptionRule.Db(12, 14.2, 0, 400, 0, 2), 3, 2);
        Assert.InRange(low, 6.5, 7.5);
        Assert.InRange(high, 1.0, 2.0);
    }

    [Fact]
    public void AlreadyUnderNeedsNoWait() => Assert.Equal(0.0, SkyAbsorptionRule.HoursUntilUnder(2, 3, 2));
}
