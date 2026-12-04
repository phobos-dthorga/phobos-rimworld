using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Who writes to whom, and the storyteller's kindness (Framework 0.467.0; docs/development/radio-care-mail.md, CL6 to CL8 and CL26).</summary>
public class CorrespondenceRuleTests
{
    [Fact]
    public void AnHoursLookTouchesNoMoreThanItsFew_HoweverManyThereAre()
    {
        int next = 0;
        foreach (int count in new[] { 5, 40, 4000 })
            Assert.Equal(CorrespondenceRule.EachLook, CorrespondenceRule.Turn(count, ref next).Count);
        Assert.Empty(CorrespondenceRule.Turn(0, ref next));
        Assert.Equal(0, next);
    }

    [Fact]
    public void EverybodyHasTheirTurn_AndNobodyTwiceInOneLook()
    {
        int next = 0;
        var seen = new List<int>();
        for (int i = 0; i < 5; i++) seen.AddRange(CorrespondenceRule.Turn(10, ref next));
        Assert.Equal(20, seen.Count);
        Assert.All(Enumerable.Range(0, 10), index => Assert.Equal(2, seen.Count(each => each == index)));
        next = 0;
        Assert.Equal(new[] { 0, 1 }, CorrespondenceRule.Turn(2, ref next));
    }

    [Fact]
    public void ByThemselves_OnlyWhereItIsOnAndChosen()
    {
        Assert.True(CorrespondenceRule.MayByThemselves(true, WritersChoice.Follow, outsider: true));
        Assert.True(CorrespondenceRule.MayByThemselves(true, WritersChoice.OwnPeople, outsider: false));
        Assert.False(CorrespondenceRule.MayByThemselves(true, WritersChoice.OwnPeople, outsider: true));
        Assert.False(CorrespondenceRule.MayByThemselves(true, WritersChoice.Never, outsider: false));
        foreach (WritersChoice choice in System.Enum.GetValues<WritersChoice>()) Assert.False(CorrespondenceRule.MayByThemselves(false, choice, outsider: false));
    }

    [Fact]
    public void FewerThanBeforeBeginsAgain()
    {
        int next = 38;
        Assert.Equal(new[] { 0, 1, 2 }, CorrespondenceRule.Turn(3, ref next));
    }

    [Fact]
    public void TrustStaysWithinItsScale_AndStagesFollowIt()
    {
        Assert.Equal(1f, CorrespondenceRule.Trust(0.95f, 0.1f));
        Assert.Equal(0f, CorrespondenceRule.Trust(0.1f, -0.5f));
        Assert.Equal(0.4f, CorrespondenceRule.Trust(0.4f, float.NaN));
        float[] from = { 0f, 0.3f, 0.7f };
        Assert.Equal(0, CorrespondenceRule.Stage(0.29f, from));
        Assert.Equal(1, CorrespondenceRule.Stage(0.3f, from));
        Assert.Equal(2, CorrespondenceRule.Stage(1f, from));
        Assert.Equal(0, CorrespondenceRule.Stage(1f, System.Array.Empty<float>()));
    }

    [Fact]
    public void NoTwoBeginTwice_AndTheLimitsHoldForEachAndForAll()
    {
        Assert.False(CorrespondenceRule.MayBegin(true, 0, 0, 0, 0));
        Assert.True(CorrespondenceRule.MayBegin(false, 99, 0, 99, 0));
        Assert.False(CorrespondenceRule.MayBegin(false, 2, 2, 5, 40));
        Assert.True(CorrespondenceRule.MayBegin(false, 1, 2, 39, 40));
        Assert.False(CorrespondenceRule.MayBegin(false, 1, 2, 40, 40));
    }

    // ---- The storyteller's kindness: the game's own curve runs from 0.4 at the worst to 0.8 for a colony that has neither lost nor prospered ----

    static double Kind(double now, double untouched = 0.8, double lowest = 0.4, double effect = 1, double since = double.PositiveInfinity, double spacing = 4) =>
        StoryKindnessRule.Share(untouched, lowest, now, effect, since, spacing);

    [Fact]
    public void ANewGameHasEarnedNone_AndNorHasAThrivingOne()
    {
        Assert.Equal(0.0, Kind(0.8));
        Assert.Equal(0.0, Kind(1.6));
    }

    [Fact]
    public void ItGrowsWithWhatWasLost()
    {
        Assert.Equal(0.5, Kind(0.6), 6);
        Assert.Equal(1.0, Kind(0.4), 6);
        Assert.Equal(0.25, Kind(0.6, effect: 0.5), 6);
    }

    [Fact]
    public void NeverSeveralInARow() => Assert.Equal(0.0, Kind(0.4, since: 3));

    [Fact]
    public void OneWhoNeverEasesOff_OrOfWhomNothingIsKnown_IsNoKinder()
    {
        Assert.Equal(0.0, Kind(0.8, untouched: 0.8, lowest: 0.8));
        Assert.Equal(0.0, Kind(0.4, spacing: 0));
    }

    // ---- How much writing there is (Framework 0.470.0) ----

    [Theory]
    [InlineData(2, 0.5f, 1)]
    [InlineData(3, 0.5f, 2)]
    [InlineData(1, 0.5f, 1)]
    [InlineData(40, 2f, 80)]
    [InlineData(1, 0.1f, 1)]
    [InlineData(0, 2f, 0)]
    public void ThereAreAsManyAsTheShareSays_NeverFewerThanOne_AndNoLimitStaysNone(int most, float share, int expected) => Assert.Equal(expected, CorrespondenceRule.Most(most, share));
}
