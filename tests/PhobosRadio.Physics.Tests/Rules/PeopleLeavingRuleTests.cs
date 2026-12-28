using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PeopleLeavingRuleTests
{
    static readonly EconomyFigures F = new() { leaveShare = 0.01f, leaveMost = 0.1f, returnShare = 0.25f, recessionRun = 2 };

    /// <summary>A place whose kept outputs end in <paramref name="hard"/> quadrums of hard times, its last output <paramref name="gap"/> below its usual.</summary>
    static EconomyPlace Hard(int hard, double gap = -0.2)
    {
        var place = new EconomyPlace();
        for (int i = 0; i < 4; i++)
        {
            place.outputs.Add(1000);
            place.verdicts.Add(EconomyVerdict.Normal);
        }
        for (int i = 0; i < hard; i++)
        {
            place.outputs.Add(1000 * (1 + gap));
            place.verdicts.Add(EconomyVerdict.Recession);
        }
        place.run = new VerdictRun(hard > 0 ? EconomyVerdict.Recession : EconomyVerdict.Normal, 0, 0);
        return place;
    }

    [Fact]
    public void NobodyLeavesBeforeHardTimesHaveLasted()
    {
        Assert.Equal(0, PeopleLeavingRule.Share(-0.3, 1, F));
        Assert.Equal(0, PeopleLeavingRule.Share(0.1, 5, F));
    }

    [Fact]
    public void TheShareGrowsWithDepthAndLength()
    {
        // 20% below its usual, in its second quadrum of hard times: 1 in 100 for each tenth, once.
        Assert.Equal(0.02, PeopleLeavingRule.Share(-0.2, 2, F), 6);
        Assert.Equal(0.04, PeopleLeavingRule.Share(-0.2, 3, F), 6);
        Assert.Equal(0.04, PeopleLeavingRule.Share(-0.4, 2, F), 6);
        // Never more than the most a quadrum.
        Assert.Equal(0.1, PeopleLeavingRule.Share(-0.9, 9, F), 6);
    }

    [Fact]
    public void LeaversGoByPullAndAreCarriedInFractions()
    {
        EconomyPlace from = Hard(3), near = new(), far = new();
        var places = new Dictionary<int, EconomyPlace> { [1] = from, [2] = near, [3] = far };
        List<PeopleMove> moves = PeopleLeavingRule.Leave(1, from, 100, new[] { new LeavingDestination(2, 3), new LeavingDestination(3, 1), new LeavingDestination(PeopleLeavingRule.Colony, 0) }, places, F);
        double gap = from.Gap(F);
        double leaving = 100 * PeopleLeavingRule.Share(gap, 3, F);
        Assert.Equal(leaving, from.away, 6);
        Assert.Equal(leaving * 0.75, near.guests[1], 6);
        Assert.Equal(leaving * 0.25, far.guests[1], 6);
        Assert.Equal(2, moves.Count);
        Assert.Equal(100 - (int)System.Math.Round(leaving), PeopleLeavingRule.People(from, 100));
    }

    [Fact]
    public void WithNowhereToGoTheyWanderAndNeverReturn()
    {
        EconomyPlace from = Hard(3);
        var places = new Dictionary<int, EconomyPlace> { [1] = from };
        Assert.Empty(PeopleLeavingRule.Leave(1, from, 100, new List<LeavingDestination>(), places, F));
        Assert.True(from.away > 0);
        from.run = new VerdictRun(EconomyVerdict.Normal, 0, 0);
        Assert.Equal(0, PeopleLeavingRule.Return(1, from, places, F));
    }

    [Fact]
    public void ARecoveredTownGetsBackAShareOfThoseHostedElsewhere()
    {
        EconomyPlace home = Hard(0), host = new();
        home.away = 10;
        host.guests[1] = 8;
        var places = new Dictionary<int, EconomyPlace> { [1] = home, [2] = host };
        // Still in hard times: nobody comes back.
        home.run = new VerdictRun(EconomyVerdict.Recession, 0, 0);
        Assert.Equal(0, PeopleLeavingRule.Return(1, home, places, F));
        home.run = new VerdictRun(EconomyVerdict.Normal, 0, 0);
        Assert.Equal(2, PeopleLeavingRule.Return(1, home, places, F), 6);
        Assert.Equal(8, home.away, 6);
        Assert.Equal(6, host.guests[1], 6);
        // The last tenth of a person comes back whole.
        host.guests[1] = 0.05;
        PeopleLeavingRule.Return(1, home, places, F);
        Assert.False(host.guests.ContainsKey(1));
    }

    [Fact]
    public void APlacesHistoryIsRebasedToItsNewSize()
    {
        EconomyPlace place = Hard(2);
        double gapBefore = place.Gap(F);
        PeopleLeavingRule.Rebase(place, 100, 90);
        Assert.Equal(900, place.outputs[0], 6);
        // The gap reads per head: a town that shrank is not deeper in hard times for it.
        Assert.Equal(gapBefore, place.Gap(F), 6);
    }

    [Fact]
    public void ThePlacesLineKeepsWhoIsAwayAndWhoIsHosted()
    {
        var place = new EconomyPlace { key = "t7", away = 3.25 };
        place.guests[4] = 1.5;
        place.guests[9] = 0.125;
        EconomyPlace back = EconomyPlace.Parse(place.ToLine())!;
        Assert.Equal(3.25, back.away, 6);
        Assert.Equal(1.5, back.guests[4], 6);
        Assert.Equal(0.125, back.guests[9], 6);
    }
}
