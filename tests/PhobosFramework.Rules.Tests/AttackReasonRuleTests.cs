using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AttackReasonRuleTests
{
    const float Nowhere = float.PositiveInfinity;

    static HeldReason Reason(int kind, float strength, int since, int lasts = AttackReasonRule.ForGood, float tiles = Nowhere) =>
        new(kind, strength, since, lasts, tiles);

    [Fact]
    public void AReasonHoldsWithinItsShelfLifeAndOneForGoodAlways()
    {
        HeldReason wrong = Reason(0, 2f, 100, lasts: 1000);
        Assert.False(AttackReasonRule.Holds(wrong, 99));
        Assert.True(AttackReasonRule.Holds(wrong, 100));
        Assert.True(AttackReasonRule.Holds(wrong, 1100));
        Assert.False(AttackReasonRule.Holds(wrong, 1101));
        Assert.True(AttackReasonRule.Holds(Reason(1, 1f, 0), int.MaxValue));
        Assert.False(AttackReasonRule.Holds(Reason(1, 0f, 0), 10));
    }

    [Fact]
    public void AReasonFadesToHalfByItsEndAndOneForGoodNever()
    {
        HeldReason wrong = Reason(0, 4f, 0, lasts: 1000);
        Assert.Equal(4f, AttackReasonRule.Felt(wrong, 0), 4);
        Assert.Equal(3f, AttackReasonRule.Felt(wrong, 500), 4);
        Assert.Equal(2f, AttackReasonRule.Felt(wrong, 1000), 4);
        Assert.Equal(0f, AttackReasonRule.Felt(wrong, 1001));
        Assert.Equal(4f, AttackReasonRule.Felt(Reason(1, 4f, 0), 1_000_000));
    }

    [Fact]
    public void NoReasonNamesNothing()
    {
        Assert.Equal(-1, AttackReasonRule.Pick(new List<HeldReason>(), 0));
        Assert.Equal(-1, AttackReasonRule.Pick(new[] { Reason(0, 2f, 0, lasts: 10) }, 100));
    }

    [Fact]
    public void TheReasonMostStronglyFeltNamesTheRaid()
    {
        var reasons = new[] { Reason(0, 1f, 0), Reason(1, 3f, 50), Reason(2, 2f, 10) };
        Assert.Equal(1, AttackReasonRule.Pick(reasons, 100));
    }

    [Fact]
    public void AFreshWrongOutweighsAnOldOneOfTheSameKind()
    {
        var reasons = new[] { Reason(0, 2f, 0, lasts: 1000), Reason(0, 2f, 900, lasts: 1000) };
        Assert.Equal(1, AttackReasonRule.Pick(reasons, 1000));
    }

    [Fact]
    public void FeltAlikeTheNearerMatterToTheTownComesFirst()
    {
        var reasons = new[] { Reason(0, 2f, 0, tiles: 30f), Reason(1, 2f, 50, tiles: 4f), Reason(2, 2f, 10) };
        Assert.Equal(1, AttackReasonRule.Pick(reasons, 100));
    }

    [Fact]
    public void FeltAlikeAndAsNearTheOldestComesFirstThenTheFirstGiven()
    {
        Assert.Equal(1, AttackReasonRule.Pick(new[] { Reason(0, 2f, 40), Reason(1, 2f, 10), Reason(2, 2f, 30) }, 100));
        Assert.Equal(0, AttackReasonRule.Pick(new[] { Reason(0, 2f, 10), Reason(1, 2f, 10) }, 100));
    }

    [Fact]
    public void TheSameReasonsGiveTheSameAnswerEveryTime()
    {
        var reasons = new[] { Reason(0, 2f, 0, lasts: 600), Reason(1, 1.5f, 300, tiles: 8f), Reason(2, 2.5f, 20, lasts: 2000) };
        int first = AttackReasonRule.Pick(reasons, 400);
        for (int i = 0; i < 20; i++) Assert.Equal(first, AttackReasonRule.Pick(reasons, 400));
    }

    [Fact]
    public void APoorHomeIsNoPrizeAndARichOneIsAWholeOne()
    {
        Assert.Equal(0f, AttackReasonRule.PrizeShare(4999f, 5000f, 40000f));
        Assert.Equal(0.125f, AttackReasonRule.PrizeShare(5000f, 5000f, 40000f), 4);
        Assert.Equal(0.5f, AttackReasonRule.PrizeShare(20000f, 5000f, 40000f), 4);
        Assert.Equal(1f, AttackReasonRule.PrizeShare(90000f, 5000f, 40000f));
        Assert.Equal(0f, AttackReasonRule.PrizeShare(0f, 0f, 40000f));
    }

    [Fact]
    public void AKilnIsNoPrizeAndAGreatWorksIsByItsWorth()
    {
        Assert.Equal(0f, AttackReasonRule.WorksShare(1, 9000f, 3, 2000f, 10000f));
        Assert.Equal(0f, AttackReasonRule.WorksShare(2, 9000f, 3, 2000f, 10000f));
        Assert.Equal(0f, AttackReasonRule.WorksShare(3, 1999f, 3, 2000f, 10000f));
        Assert.Equal(0.25f, AttackReasonRule.WorksShare(3, 2500f, 3, 2000f, 10000f), 4);
        Assert.Equal(1f, AttackReasonRule.WorksShare(12, 14000f, 3, 2000f, 10000f));
    }
}
