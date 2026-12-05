using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Sending a person's effects home (Framework 0.473.0, KS7) and a copy's cracked card (DU3).</summary>
public class KeepsakeRuleTests
{
    static int Count(double share, int goodwill, KeepsakeReception want)
    {
        int n = 0;
        for (int i = 0; i < 1000; i++)
            if (KeepsakeRule.Receive(share, goodwill, i / 1000.0) == want) n++;
        return n;
    }

    [Fact]
    public void AStorytellerAllowingNoTroubleNeverSlaps() => Assert.Equal(0, Count(0, 0, KeepsakeReception.Slap));

    [Fact]
    public void MoreTroubleAllowedMeansMoreSlaps() => Assert.True(Count(1, 0, KeepsakeReception.Slap) > Count(0.3, 0, KeepsakeReception.Slap));

    [Fact]
    public void ADislikingFactionLeansToASlap() => Assert.True(Count(0.5, -80, KeepsakeReception.Slap) > Count(0.5, 40, KeepsakeReception.Slap));

    [Fact]
    public void EveryWayCanHappenAtAnOrdinaryShare()
    {
        Assert.True(Count(0.6, 0, KeepsakeReception.Slap) > 0);
        Assert.True(Count(0.6, 0, KeepsakeReception.Appreciated) > 0);
        Assert.True(Count(0.6, 0, KeepsakeReception.Coldly) > 0);
    }

    [Fact]
    public void ThanksAreNeverEntirelyRuledOut() => Assert.True(Count(1.5, -100, KeepsakeReception.Appreciated) > 0);

    [Fact]
    public void ReceptionsAreWorthASmallAmount()
    {
        Assert.Equal(KeepsakeRule.EnemyEach, KeepsakeRule.GoodwillOf(KeepsakeReception.Appreciated));
        Assert.Equal(-KeepsakeRule.EnemyEach, KeepsakeRule.GoodwillOf(KeepsakeReception.Slap));
        Assert.Equal(0, KeepsakeRule.GoodwillOf(KeepsakeReception.Coldly));
    }

    [Fact]
    public void TheYearlyCapHolds()
    {
        Assert.Equal(3, KeepsakeRule.Allowed(0, 3, KeepsakeRule.ThanksEachYear));
        Assert.Equal(1, KeepsakeRule.Allowed(9, 3, KeepsakeRule.ThanksEachYear));
        Assert.Equal(0, KeepsakeRule.Allowed(10, 3, KeepsakeRule.ThanksEachYear));
        Assert.Equal(-1, KeepsakeRule.Allowed(2, -1, KeepsakeRule.EnemyEachYear));
        Assert.Equal(0, KeepsakeRule.Allowed(3, -1, KeepsakeRule.EnemyEachYear));
    }

    [Fact]
    public void NoFaultMeansNoCracks() => Assert.Empty(CardArtRule.Cracks(7, 0, 256, 176));

    [Fact]
    public void CracksGrowWithTheFault() => Assert.True(CardArtRule.Cracks(7, 1, 256, 176).Count > CardArtRule.Cracks(7, 0.2, 256, 176).Count);

    [Fact]
    public void CracksStayOnThePictureAndRepeat()
    {
        var a = CardArtRule.Cracks(42, 0.7, 256, 176);
        Assert.All(a, p => Assert.True(p.X >= 0 && p.Y >= 0 && p.X < 256 && p.Y < 176));
        Assert.Equal(a, CardArtRule.Cracks(42, 0.7, 256, 176));
    }
}
