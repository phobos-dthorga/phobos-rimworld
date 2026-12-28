using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TapeRulesTests
{
    // ---- Wear ----

    [Fact]
    public void ATapeGoesStaleWithPlayingAndFreshensWithRest()
    {
        float once = TapeWearRule.AfterPlay(0f);
        Assert.Equal(0.25f, once, 3);
        Assert.Equal(0.75f, TapeWearRule.Worth(once), 3);
        // Half of the staleness is gone after ten days, and nearly all after a season.
        Assert.Equal(0.125f, TapeWearRule.StaleNow(once, 10f), 3);
        Assert.True(TapeWearRule.StaleNow(once, 60f) < 0.01f);
        Assert.Equal(1f, TapeWearRule.Worth(0f));
    }

    [Fact]
    public void ATapeIsNeverWorthUnderAFifthHoweverOftenItIsPlayed()
    {
        float stale = 0f;
        for (int i = 0; i < 20; i++) stale = TapeWearRule.AfterPlay(stale);
        Assert.Equal(1f, stale);
        Assert.Equal(TapeWearRule.LeastWorth, TapeWearRule.Worth(stale));
        Assert.Equal(TapeWearRule.LeastWorth, TapeWearRule.Worth(7f));
    }

    [Fact]
    public void AClockSetBackGivesNoRest()
    {
        Assert.Equal(0.5f, TapeWearRule.StaleNow(0.5f, -30f));
        Assert.Equal(0f, TapeWearRule.StaleNow(0f, 100f));
        Assert.Equal(0f, TapeWearRule.StaleNow(-1f, 0f));
    }

    // ---- One colonist's tape for another ----

    [Fact]
    public void SomebodyNotCaredForSaysNothingWorthHearing()
    {
        Assert.Equal(0f, KinTapeRule.Strength(0, 20));
        Assert.Equal(0f, KinTapeRule.Strength(-40, 20));
        Assert.Equal(0f, KinTapeRule.Mood(0f, KinTapeRule.Pictures, 1f));
        Assert.Equal(0f, KinTapeRule.Breakthrough(0f, KinTapeRule.Pictures, 1f, hard: false));
    }

    [Fact]
    public void OpinionCountsForMoreThanSkill()
    {
        Assert.Equal(1f, KinTapeRule.Strength(100, 20), 3);
        Assert.Equal(0.6f, KinTapeRule.Strength(100, 0), 3);
        Assert.Equal(0.7f, KinTapeRule.Strength(50, 20), 3);
        // Past the ends of either scale changes nothing.
        Assert.Equal(1f, KinTapeRule.Strength(400, 60), 3);
    }

    [Fact]
    public void MoodRunsFromTwoToSixTimesTheKind()
    {
        Assert.Equal(6f * KinTapeRule.Voice, KinTapeRule.Mood(1f, KinTapeRule.Voice, 1f), 3);
        Assert.Equal(6f * KinTapeRule.Pictures, KinTapeRule.Mood(1f, KinTapeRule.Pictures, 1f), 3);
        Assert.True(KinTapeRule.Mood(0.01f, KinTapeRule.Voice, 1f) > 2f);
        // A stale tape gives less.
        Assert.Equal(6f * KinTapeRule.Voice * 0.2f, KinTapeRule.Mood(1f, KinTapeRule.Voice, 0.2f), 3);
    }

    [Fact]
    public void AColonistsTapeNeverEndsABreakdownByMoreThanOneInTen()
    {
        Assert.Equal(0.10f, KinTapeRule.Breakthrough(1f, KinTapeRule.Pictures, 1f, hard: false), 3);
        Assert.Equal(0.10f, KinTapeRule.Breakthrough(1f, KinTapeRule.Voice, 1f, hard: false), 3);
        Assert.Equal(0.05f, KinTapeRule.Breakthrough(1f, KinTapeRule.Voice, 1f, hard: true), 3);
        Assert.Equal(0.05f * 0.2f, KinTapeRule.Breakthrough(1f, KinTapeRule.Voice, 0.2f, hard: true), 4);
        Assert.Equal(0.10f * 0.4f * KinTapeRule.Voice, KinTapeRule.Breakthrough(0.4f, KinTapeRule.Voice, 1f, hard: false), 4);
    }

    [Fact]
    public void AHarmlessComaGetsALittleShorterAndNeverEndsAtOnce()
    {
        Assert.Equal(0f, KinTapeRule.Coma(0f, KinTapeRule.Pictures, 1f));
        Assert.Equal(0.125f * KinTapeRule.Voice, KinTapeRule.Coma(1f, KinTapeRule.Voice, 1f), 4);
        Assert.True(KinTapeRule.Coma(1f, KinTapeRule.Pictures, 1f) < 0.25f);
    }

    [Fact]
    public void PicturesWithNoScreenCountAsAVoice()
    {
        Assert.Equal(KinTapeRule.Voice, KinTapeRule.Kind(pictures: true, screen: false));
        Assert.Equal(KinTapeRule.Pictures, KinTapeRule.Kind(pictures: true, screen: true));
        Assert.Equal(KinTapeRule.Voice, KinTapeRule.Kind(pictures: false, screen: true));
    }

    [Fact]
    public void ByItselfTheFreshestPlays_OneNotHeardBeforeFirst_AndATiredOneRests()
    {
        Assert.True(KinTapeRule.ChosenByItself(0.6f, heardBefore: false) > KinTapeRule.ChosenByItself(1f, heardBefore: true));
        Assert.True(KinTapeRule.ChosenByItself(0.9f, false) > KinTapeRule.ChosenByItself(0.6f, false));
        Assert.Equal(0f, KinTapeRule.ChosenByItself(0.49f, false));
        Assert.True(KinTapeRule.Fresh(KinTapeRule.FreshEnough));
    }

    [Fact]
    public void ADeadPersonsVoiceNeverPlaysByItselfAndLandsByWhoTheyWere()
    {
        Assert.False(KinTapeRule.PlaysByItself(speakerDead: true));
        Assert.True(KinTapeRule.PlaysByItself(speakerDead: false));
        Assert.Equal(DeadVoice.TooSoon, KinTapeRule.Dead(60, 3f));
        Assert.Equal(DeadVoice.Comfort, KinTapeRule.Dead(60, 40f));
        Assert.Equal(DeadVoice.Nothing, KinTapeRule.Dead(5, 40f));
        Assert.Equal(DeadVoice.Unwelcome, KinTapeRule.Dead(-50, 40f));
        Assert.Equal(DeadVoice.Unwelcome, KinTapeRule.Dead(-50, 1f));
    }

    // ---- The way a tape takes ----

    static TapeScene Scene(bool able = false, bool violent = false, bool playerInRoom = false, bool radio = false, bool atStation = false, bool somebody = true, bool playerNear = false,
        bool anyPlayer = true, bool ordered = true) => new(able, violent, playerInRoom, radio, atStation, somebody, playerNear, anyPlayer, ordered);

    [Fact]
    public void SomebodyWellGoesAndHearsItThemself()
    {
        Assert.Equal((TapeRoute.GoesThemself, TapeWhyNot.None), TapeRouteRule.Choose(Scene(able: true)));
        Assert.Equal((TapeRoute.None, TapeWhyNot.NothingToPlayItOn), TapeRouteRule.Choose(Scene(able: true, anyPlayer: false)));
    }

    [Fact]
    public void TheWaysThatKeepPeopleAwayAreTriedFirst()
    {
        Assert.Equal(TapeRoute.PlayerInRoom, TapeRouteRule.Choose(Scene(playerInRoom: true, radio: true, atStation: true, playerNear: true)).Route);
        Assert.Equal(TapeRoute.OwnRadio, TapeRouteRule.Choose(Scene(radio: true, atStation: true, playerNear: true)).Route);
        Assert.Equal(TapeRoute.FetchedThenRadio, TapeRouteRule.Choose(Scene(radio: true, playerNear: true)).Route);
        Assert.Equal(TapeRoute.Brought, TapeRouteRule.Choose(Scene(playerNear: true)).Route);
    }

    [Fact]
    public void NobodyIsSentNearAViolentPersonByItself()
    {
        Assert.Equal((TapeRoute.None, TapeWhyNot.WouldMeanGoingNear), TapeRouteRule.Choose(Scene(violent: true, playerNear: true, ordered: false)));
        // On the player's own order somebody goes.
        Assert.Equal(TapeRoute.Brought, TapeRouteRule.Choose(Scene(violent: true, playerNear: true, ordered: true)).Route);
        // The ways that need nobody near still play by themselves.
        Assert.Equal(TapeRoute.OwnRadio, TapeRouteRule.Choose(Scene(violent: true, radio: true, atStation: true, ordered: false)).Route);
        Assert.Equal(TapeRoute.PlayerInRoom, TapeRouteRule.Choose(Scene(violent: true, playerInRoom: true, ordered: false)).Route);
        foreach (TapeRoute route in System.Enum.GetValues<TapeRoute>()) Assert.Equal(route == TapeRoute.Brought, TapeRouteRule.GoesNear(route));
    }

    [Fact]
    public void EachReasonForNoWayIsItsOwn()
    {
        Assert.Equal((TapeRoute.None, TapeWhyNot.NothingToPlayItOn), TapeRouteRule.Choose(Scene()));
        Assert.Equal((TapeRoute.None, TapeWhyNot.NobodyToBringIt), TapeRouteRule.Choose(Scene(playerNear: true, somebody: false)));
        // A radio out of touch is no radio: with the tape away from the station and nobody to fetch it, nothing can be done.
        Assert.Equal((TapeRoute.None, TapeWhyNot.NobodyToBringIt), TapeRouteRule.Choose(Scene(radio: true, somebody: false)));
    }

    // ---- Screens ----

    [Fact]
    public void AListedKindIsAScreenOnlyWithPowerOn()
    {
        Assert.True(ScreenRule.IsScreen(null, listed: true, hasPower: true, powerOn: true));
        Assert.False(ScreenRule.IsScreen(null, listed: true, hasPower: true, powerOn: false));
        // The simple, unpowered form of a listed kind is no screen.
        Assert.False(ScreenRule.IsScreen(null, listed: true, hasPower: false, powerOn: false));
        Assert.False(ScreenRule.IsScreen(null, listed: false, hasPower: true, powerOn: true));
    }

    [Fact]
    public void WhatAThingSaysForItselfWins()
    {
        Assert.False(ScreenRule.IsScreen(false, listed: true, hasPower: true, powerOn: true));
        Assert.True(ScreenRule.IsScreen(true, listed: false, hasPower: true, powerOn: true));
        Assert.False(ScreenRule.IsScreen(true, listed: false, hasPower: true, powerOn: false));
        // One that says so and has no power connection runs on its own cells.
        Assert.True(ScreenRule.IsScreen(true, listed: false, hasPower: false, powerOn: false));
    }

    // ---- The look at those who have something waiting ----

    [Fact]
    public void WithNothingWaitingNobodyIsAskedAbout()
    {
        var watch = new WatchRule<string>();
        Assert.Equal(0, watch.Look(System.Array.Empty<string>(), _ => throw new System.InvalidOperationException("asked"), _ => throw new System.InvalidOperationException("told")));
    }

    [Fact]
    public void OnlyThoseOnTheListAreAskedAbout_EachOnceALook()
    {
        var watch = new WatchRule<string>();
        var asked = new System.Collections.Generic.List<string>();
        int count = watch.Look(new[] { "Ana", "Bo" }, who => { asked.Add(who); return false; }, _ => { });
        Assert.Equal(2, count);
        Assert.Equal(new[] { "Ana", "Bo" }, asked);
    }

    [Fact]
    public void OneBreakdownIsToldOfOnce_AndTheNextAgain()
    {
        var watch = new WatchRule<string>();
        int told = 0;
        bool down = true;
        void Look() => watch.Look(new[] { "Ana" }, _ => down, _ => told++);
        Look();
        Look();
        Assert.Equal(1, told);
        down = false;
        Look();
        down = true;
        Look();
        Assert.Equal(2, told);
    }
}

/// <summary>How full a tape shelf looks, and how its loose tapes are packed when it is taken down (Framework 0.468.0).</summary>
public class TapeShelfRuleTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(40, 1)]
    [InlineData(41, 2)]
    [InlineData(200, 5)]
    [InlineData(201, 6)]
    [InlineData(240, 6)]
    [InlineData(500, 6)]
    public void EmptyLooksEmpty_OneShows_AndOnlyTheLastSixthLooksFull(int held, int step) => Assert.Equal(step, TapeShelfRule.Step(held, 240, 6));

    [Fact]
    public void AShelfWithNoPicturesOrNoPlacesHasNoSteps()
    {
        Assert.Equal(0, TapeShelfRule.Step(3, 4, 0));
        Assert.Equal(0, TapeShelfRule.Step(3, 0, 6));
    }

    [Fact]
    public void EveryTapeIsPackedOnce_AndNoWalletIsOverfull()
    {
        var listeners = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 240; i++) listeners.Add("person " + i % 7);
        System.Collections.Generic.List<System.Collections.Generic.List<int>> wallets = TapeShelfRule.Pack(listeners, 24);
        Assert.Equal(10, wallets.Count);
        Assert.All(wallets, wallet => Assert.InRange(wallet.Count, 1, 24));
        var all = new System.Collections.Generic.List<int>();
        foreach (System.Collections.Generic.List<int> wallet in wallets) all.AddRange(wallet);
        all.Sort();
        Assert.Equal(System.Linq.Enumerable.Range(0, 240), all);
        // A wallet that is full of one person's is only theirs.
        Assert.All(wallets.GetRange(0, 7), wallet => Assert.Single(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(wallet, at => listeners[at]))));
    }
}
