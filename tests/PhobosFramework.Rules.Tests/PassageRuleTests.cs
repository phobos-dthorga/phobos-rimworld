using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Passage by sea for a caravan with no boat (Framework 0.599.0; working boats WB18).</summary>
public class PassageRuleTests
{
    [Fact]
    public void TheFareIsByPersonAnimalGoodsAndTile() =>
        // Three people, one animal and 200 kg for 20 tiles: (6 + 1 + 1) × 20.
        Assert.Equal(160, PassageRule.Fare(3, 1, 200, 20));

    [Fact]
    public void AShortHopStillCostsTheLeastFare() => Assert.Equal(PassageRule.LeastFare, PassageRule.Fare(1, 0, 0, 2));

    [Fact]
    public void NoVoyageCostsNothing() => Assert.Equal(0, PassageRule.Fare(4, 2, 500, 0));

    [Fact]
    public void LongerIsDearer() => Assert.True(PassageRule.Fare(2, 0, 0, 60) > PassageRule.Fare(2, 0, 0, 30));

    [Fact]
    public void DaysFollowTheSpeed() => Assert.Equal(2.0, PassageRule.Days(16), 6);

    [Fact]
    public void TheSkipperWaitsOutARoughSea()
    {
        Assert.True(PassageRule.Sails(PassageRule.WaitAboveWaves));
        Assert.False(PassageRule.Sails(PassageRule.WaitAboveWaves + 0.1));
    }

    [Fact]
    public void OnlyVoyagesWithinReachAreTaken()
    {
        Assert.False(PassageRule.Takes(0));
        Assert.True(PassageRule.Takes(1));
        Assert.True(PassageRule.Takes(PassageRule.LongestTiles));
        Assert.False(PassageRule.Takes(PassageRule.LongestTiles + 1));
    }
}
