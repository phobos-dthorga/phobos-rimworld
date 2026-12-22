using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A town's purse for works (IN4, piece 3 of world industry slice 3): a share of output in, less in hard times, none while fallen, up to a most.</summary>
public class PurseRuleTests
{
    static readonly PurseFigures F = PurseFigures.Standard;

    [Fact]
    public void AMiddleTownPutsByTwoInAHundred()
    {
        Assert.Equal(161.02, PurseRule.In(8051, EconomyVerdict.Normal, false, F), 6);
        Assert.Equal(161.02, PurseRule.In(8051, EconomyVerdict.Boom, false, F), 6);
    }

    [Fact]
    public void HardTimesPutByHalfAndAFallenTownNothing()
    {
        Assert.Equal(80.51, PurseRule.In(8051, EconomyVerdict.Recession, false, F), 6);
        Assert.Equal(0, PurseRule.In(8051, EconomyVerdict.Normal, true, F));
        Assert.Equal(0, PurseRule.In(0, EconomyVerdict.Normal, false, F));
        Assert.Equal(0, PurseRule.In(double.NaN, EconomyVerdict.Normal, false, F));
    }

    [Fact]
    public void APurseHoldsAtMostTwoYearsOfPuttingBy()
    {
        double most = PurseRule.Most(1000, F);
        Assert.Equal(160, most, 6);
        Assert.Equal(160, PurseRule.After(150, 1000, EconomyVerdict.Normal, false, F), 6);
        Assert.Equal(20, PurseRule.After(0, 1000, EconomyVerdict.Normal, false, F), 6);
    }

    [Fact]
    public void ATownThatShrankKeepsWhatItHas()
    {
        Assert.Equal(500, PurseRule.After(500, 1000, EconomyVerdict.Normal, false, F), 6);
        Assert.Equal(0, PurseRule.After(-3, 0, EconomyVerdict.Normal, false, F), 6);
    }

    [Fact]
    public void FilledEveryQuadrumItReachesItsMostInTwoYears()
    {
        double purse = 0;
        for (int q = 0; q < 8; q++) purse = PurseRule.After(purse, 8051, EconomyVerdict.Normal, false, F);
        Assert.Equal(PurseRule.Most(8051, F), purse, 6);
        Assert.Equal(purse, PurseRule.After(purse, 8051, EconomyVerdict.Normal, false, F), 6);
    }

    [Fact]
    public void AGiftAddsItsShare()
    {
        Assert.Equal(250, PurseRule.Gift(1000, 0.25), 6);
        Assert.Equal(1000, PurseRule.Gift(1000, 3), 6);
        Assert.Equal(0, PurseRule.Gift(-5, 0.5));
    }

    [Fact]
    public void WhatATownIsShort()
    {
        Assert.Equal(0, PurseRule.ShortBy(900, 800));
        Assert.Equal(640, PurseRule.ShortBy(160, 800));
        Assert.Equal(1, PurseRule.ShortBy(799.2, 800));
        Assert.Equal(800, PurseRule.ShortBy(-10, 800));
        Assert.Equal(0, PurseRule.ShortBy(0, 0));
    }

    [Fact]
    public void ATownsOwnSilverIsSpentBeforeAGift()
    {
        Assert.Equal(300, PurseRule.GivenAfter(500, 300, 200), 6);
        Assert.Equal(100, PurseRule.GivenAfter(500, 300, 400), 6);
        Assert.Equal(0, PurseRule.GivenAfter(500, 300, 500), 6);
        Assert.True(PurseRule.NeedsGift(500, 300, 400));
        Assert.False(PurseRule.NeedsGift(500, 300, 200));
        Assert.False(PurseRule.NeedsGift(500, 300, 600));
        Assert.False(PurseRule.NeedsGift(500, 0, 400));
    }
}
