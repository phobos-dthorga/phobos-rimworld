using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Who carries a radio licence (Radio 0.228.0, ID13).</summary>
public class LicenceRuleTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void NobodyBeforeIndustryHoldsOne(int tech) => Assert.DoesNotContain(Enumerable.Range(0, 500), id => LicenceRule.StrangerHolds(id, tech));

    [Fact]
    public void TheSamePersonAlwaysHasTheSameAnswer()
    {
        for (int id = 0; id < 200; id++) Assert.Equal(LicenceRule.StrangerHolds(id, 4), LicenceRule.StrangerHolds(id, 4));
    }

    [Fact]
    public void AboutAQuarterOfAnIndustrialPeopleHoldOne()
    {
        int holders = Enumerable.Range(0, 4000).Count(id => LicenceRule.StrangerHolds(id, 4));
        Assert.InRange(holders / 4000f, 0.2f, 0.3f);
    }

    [Fact]
    public void MoreHoldOneWhereRadiosAreEverywhere() => Assert.True(LicenceRule.StrangerShare(5) > LicenceRule.StrangerShare(4));

    [Fact]
    public void TheRollStaysBetweenNoughtAndOne() => Assert.All(Enumerable.Range(-1000, 2000), id => Assert.InRange(LicenceRule.Roll(id), 0f, 0.9999f));
}
