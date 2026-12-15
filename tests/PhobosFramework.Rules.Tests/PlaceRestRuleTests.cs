using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PlaceRestRuleTests
{
    static readonly PlaceFacts Quiet = new(Resting: false, OtherModsMap: false, InView: false, Fires: 0, Hostiles: 0, InMentalBreak: 0, Operations: 0,
        Births: 0, Drafted: 0, CaravanForming: false, SharedJobs: 0, OnTheirWay: 0, PlayersPeople: 0);

    const int ADayAgo = PlaceRestRule.UnvisitedTicks;

    [Fact]
    public void AQuietPlaceRestsByOrderAtOnceAndByItselfAfterADay()
    {
        Assert.Equal(RestWait.None, PlaceRestRule.Wait(Quiet, byOrder: true, ticksUnvisited: 0));
        Assert.Equal(RestWait.RecentlyVisited, PlaceRestRule.Wait(Quiet, byOrder: false, ticksUnvisited: ADayAgo - 1));
        Assert.Equal(RestWait.None, PlaceRestRule.Wait(Quiet, byOrder: false, ticksUnvisited: ADayAgo));
    }

    [Fact]
    public void ThePlayersPeopleStopOnlyARestByItself()
    {
        PlaceFacts peopled = Quiet with { PlayersPeople = 2 };
        Assert.Equal(RestWait.None, PlaceRestRule.Wait(peopled, byOrder: true, ticksUnvisited: 0));
        Assert.Equal(RestWait.PeopleThere, PlaceRestRule.Wait(peopled, byOrder: false, ticksUnvisited: ADayAgo * 5));
    }

    [Fact]
    public void RoomsReasonsToWaitStopARestToo()
    {
        Assert.Equal(RestWait.Fire, PlaceRestRule.Wait(Quiet with { Fires = 1 }, true, 0));
        Assert.Equal(RestWait.Fight, PlaceRestRule.Wait(Quiet with { Hostiles = 3 }, true, 0));
        Assert.Equal(RestWait.MentalBreak, PlaceRestRule.Wait(Quiet with { InMentalBreak = 1 }, true, 0));
        Assert.Equal(RestWait.Operation, PlaceRestRule.Wait(Quiet with { Operations = 1 }, true, 0));
        Assert.Equal(RestWait.Birth, PlaceRestRule.Wait(Quiet with { Births = 1 }, true, 0));
        // The fire is the first reason, as for a room (RL5's order).
        Assert.Equal(RestWait.Fire, PlaceRestRule.Wait(Quiet with { Fires = 1, Hostiles = 1 }, true, 0));
    }

    [Fact]
    public void WhatTheMapIsDoingStopsARestEvenByOrder()
    {
        Assert.Equal(RestWait.Drafted, PlaceRestRule.Wait(Quiet with { Drafted = 1 }, true, 0));
        Assert.Equal(RestWait.CaravanForming, PlaceRestRule.Wait(Quiet with { CaravanForming = true }, true, 0));
        Assert.Equal(RestWait.SharedJob, PlaceRestRule.Wait(Quiet with { SharedJobs = 1 }, true, 0));
        Assert.Equal(RestWait.OnTheirWay, PlaceRestRule.Wait(Quiet with { OnTheirWay = 1 }, true, 0));
    }

    [Fact]
    public void TheFirstReasonsAreWhatThePlaceIs()
    {
        PlaceFacts everything = Quiet with { Resting = true, OtherModsMap = true, InView = true, Fires = 1 };
        Assert.Equal(RestWait.AlreadyResting, PlaceRestRule.Wait(everything, true, 0));
        Assert.Equal(RestWait.OtherModsMap, PlaceRestRule.Wait(everything with { Resting = false }, true, 0));
        Assert.Equal(RestWait.InView, PlaceRestRule.Wait(everything with { Resting = false, OtherModsMap = false }, true, 0));
    }

    [Theory]
    [InlineData(100, 2600, 2500)]
    [InlineData(2600, 2600, 0)]
    [InlineData(5000, 2600, 0)]   // a clock from another save: counted as just visited
    public void TimeUnvisited(int last, int now, int unvisited) => Assert.Equal(unvisited, PlaceRestRule.TicksUnvisited(last, now));

    [Theory]
    [InlineData(true, true, PlaceDepth.Resting)]     // a home never sleeps, even emptied
    [InlineData(true, false, PlaceDepth.Resting)]
    [InlineData(false, false, PlaceDepth.Resting)]   // a site another mod keeps loaded: rest only
    [InlineData(false, true, PlaceDepth.Asleep)]     // a camp the game would remove may sleep
    public void OnlyAPlaceTheGameWouldRemoveMaySleep(bool home, bool removed, PlaceDepth deepest) =>
        Assert.Equal(deepest, PlaceRestRule.Deepest(home, removed));

    [Theory]
    [InlineData(PlaceDepth.Resting, true, true)]
    [InlineData(PlaceDepth.Resting, false, false)]
    [InlineData(PlaceDepth.Awake, true, false)]
    [InlineData(PlaceDepth.Asleep, false, false)]
    public void AfterALoadOnlyARestingPlaceWithItsMapRestsAgain(PlaceDepth depth, bool there, bool again) =>
        Assert.Equal(again, PlaceRestRule.RestAgainAfterLoad(depth, there));
}
