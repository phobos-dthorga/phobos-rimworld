using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A coaster in trouble at sea, the salvage award and the tow: living region LR46, working boats WB13 and WB14.</summary>
public class SeaDistressRuleTests
{
    [Fact]
    public void TheSeaAloneSaysWhichTrouble()
    {
        Assert.Equal(SeaTrouble.None, SeaDistressRule.Trouble(3, 4));
        Assert.Equal(SeaTrouble.None, SeaDistressRule.Trouble(4, 4));
        Assert.Equal(SeaTrouble.PanPan, SeaDistressRule.Trouble(5, 4));
        Assert.Equal(SeaTrouble.Mayday, SeaDistressRule.Trouble(6, 4));
        Assert.Equal(SeaTrouble.None, SeaDistressRule.Trouble(9, 0));
    }

    [Fact]
    public void AWorseSeaSinksHerSooner()
    {
        Assert.Equal(SeaDistressRule.MostHoursAfloat, SeaDistressRule.HoursAfloat(6, 4));
        Assert.True(SeaDistressRule.HoursAfloat(8, 4) < SeaDistressRule.HoursAfloat(7, 4));
        Assert.Equal(SeaDistressRule.LeastHoursAfloat, SeaDistressRule.HoursAfloat(40, 4));
        // Twice the edge of a Mayday: a quarter of the time.
        Assert.Equal(SeaDistressRule.MostHoursAfloat / 4, SeaDistressRule.HoursAfloat(12, 4), 6);
    }

    [Fact]
    public void HerHoursRunDownOnlyInAMaydaysSea()
    {
        Assert.Equal(10, SeaDistressRule.HoursLeftAfter(12, 2, 7, 4));
        Assert.Equal(12, SeaDistressRule.HoursLeftAfter(12, 2, 5, 4));
        Assert.Equal(0, SeaDistressRule.HoursLeftAfter(1, 2, 7, 4));
    }

    [Fact]
    public void TheAwardFollowsTheSeaAndTheHaste()
    {
        Assert.Equal(SalvageAwardRule.LeastShare, SalvageAwardRule.Share(1, 48), 6);
        Assert.Equal(SalvageAwardRule.LeastShare + SalvageAwardRule.QuickShare, SalvageAwardRule.Share(1, 12), 6);
        Assert.Equal(SalvageAwardRule.MostShare, SalvageAwardRule.Share(5, 1), 6);
        // WB14's example: 3,000 silver saved through a rough sea the same day pays about 1,100.
        Assert.InRange(SalvageAwardRule.Award(3000, SalvageAwardRule.Share(1.5, 10)), 1050, 1150);
    }

    [Fact]
    public void NothingSavedPaysNothingAndNeverMoreThanSaved()
    {
        Assert.Equal(0, SalvageAwardRule.Award(0, 0.5));
        Assert.Equal(500, SalvageAwardRule.Award(1000, 3));
    }

    [Fact]
    public void PeoplePayInGoodwillUpToItsMost()
    {
        Assert.Equal(0, SalvageAwardRule.RescueGoodwill(0));
        Assert.Equal(15, SalvageAwardRule.RescueGoodwill(3));
        Assert.Equal(SalvageAwardRule.MostRescueGoodwill, SalvageAwardRule.RescueGoodwill(10));
    }

    [Fact]
    public void TheLinePartsAboveTheWeakerBoatsLimit()
    {
        Assert.Equal(3, SeaTowRule.Limit(3, 5));
        Assert.False(SeaTowRule.Parts(3, 3, 5));
        Assert.True(SeaTowRule.Parts(3.1, 3, 5));
    }
}
