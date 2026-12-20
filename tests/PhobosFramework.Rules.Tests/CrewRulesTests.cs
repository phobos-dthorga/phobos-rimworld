using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Her people's game-free rules (PE1 to PE12, PE17 to PE24, PE33 of docs/development/strategic-submarine-people.md).</summary>
public class CrewRulesTests
{
    static WatchHand Hand(int id, double fitness, params PostKind[] kinds) =>
        new(id, kinds.ToDictionary(k => k, _ => fitness));

    static readonly PostKind[] Every = { PostKind.Helm, PostKind.Ballast, PostKind.Sonar, PostKind.Plot, PostKind.FireControl, PostKind.Signals, PostKind.Plant };

    static List<WatchHand> Crew(int count, double fitness = 1) => Enumerable.Range(0, count).Select(i => Hand(i, fitness, Every)).ToList();

    // ---- Posts by rung (PE2, PE12) ----

    [Fact]
    public void EachStateNeedsTheRecordsCountOfPosts()
    {
        Assert.Equal(2, CrewPostRule.Count(CrewPostRule.Default(WatchState.Berth)));
        Assert.Equal(4, CrewPostRule.Count(CrewPostRule.Default(WatchState.Surfaced)));
        Assert.Equal(5, CrewPostRule.Count(CrewPostRule.Default(WatchState.Periscope)));
        Assert.Equal(4, CrewPostRule.Count(CrewPostRule.Default(WatchState.Deep)));
    }

    [Fact]
    public void TheLaddersRungsReadAsStates()
    {
        Assert.Equal(WatchState.Berth, CrewPostRule.StateOf(true, new LadderRung(200, true)));
        Assert.Equal(WatchState.Surfaced, CrewPostRule.StateOf(false, new LadderRung(0, false, masts: true)));
        Assert.Equal(WatchState.Periscope, CrewPostRule.StateOf(false, new LadderRung(18, true, masts: true)));
        Assert.Equal(WatchState.Deep, CrewPostRule.StateOf(false, new LadderRung(50, true, launch: true)));
    }

    [Fact]
    public void ALaunchAddsTwoAtFireControl()
    {
        List<PostNeed> needs = CrewPostRule.Needed(CrewPostRule.Default(WatchState.Deep), underWay: true, launching: true);
        Assert.Equal(6, CrewPostRule.Count(needs));
        Assert.Equal(2, needs.Single(n => n.Kind == PostKind.FireControl).Count);
    }

    [Fact]
    public void AMergeCutsAPostButNeverBelowTwoUnderWay()
    {
        PostMerge ballastToHelm = new(PostKind.Ballast, PostKind.Helm);
        Assert.Equal(3, CrewPostRule.Count(CrewPostRule.Needed(CrewPostRule.Default(WatchState.Deep), true, false, new[] { ballastToHelm })));
        PostNeed[] two = { new(PostKind.Helm, 1), new(PostKind.Ballast, 1) };
        Assert.Equal(2, CrewPostRule.Count(CrewPostRule.Needed(two, true, false, new[] { ballastToHelm })));
        // At her berth the floor does not hold.
        Assert.Equal(1, CrewPostRule.Count(CrewPostRule.Needed(two, false, false, new[] { ballastToHelm })));
    }

    [Fact]
    public void AMergeIntoAPostNotNeededDoesNothing()
    {
        PostMerge plotToSonar = new(PostKind.Plot, PostKind.Sonar);
        Assert.Equal(4, CrewPostRule.Count(CrewPostRule.Needed(CrewPostRule.Default(WatchState.Surfaced), true, false, new[] { plotToSonar })));
    }

    [Fact]
    public void FitnessIsCapacitiesTimesSkillAndNothingWhenUnable()
    {
        Assert.Equal(1.0, CrewPostRule.Fitness(new[] { 1.0, 1.0 }, 10, false, true), 6);
        Assert.Equal(0.5 * 1.6, CrewPostRule.Fitness(new[] { 0.5 }, 20, false, true), 6);
        Assert.Equal(0, CrewPostRule.Fitness(new[] { 1.0 }, 10, true, true));
        Assert.Equal(0, CrewPostRule.Fitness(new[] { 1.0 }, 10, false, false));
        Assert.Equal(1.5 * 0.4, CrewPostRule.Fitness(new[] { 3.0 }, 0, false, true), 6);
    }

    // ---- The watch bill (PE3, PE9, PE11) ----

    [Fact]
    public void AFullCrewStandsThreeSectionsOfEightHours()
    {
        IReadOnlyList<PostNeed> deep = CrewPostRule.Default(WatchState.Deep);
        Assert.Equal(12, WatchBillRule.CrewNeeded(CrewPostRule.Count(deep)));
        WatchBill bill = WatchBillRule.Bill(Crew(12), deep);
        Assert.True(bill.Full);
        Assert.Equal(8, bill.HoursOn);
        Assert.Equal(12, bill.Slots.Select(s => s.Hand).Distinct().Count());
    }

    [Fact]
    public void TooFewForThreeStandLongerWatchesBeforeAnyPostIsEmpty()
    {
        WatchBill bill = WatchBillRule.Bill(Crew(9), CrewPostRule.Default(WatchState.Deep));
        Assert.Equal(2, bill.Sections);
        Assert.Empty(bill.Empty());
        Assert.Equal(12, bill.HoursOn);
        Assert.Equal(3, bill.WatchesFilled(PostKind.Sonar));
    }

    [Fact]
    public void FewerHandsThanPostsLeaveTheRestEmptyAndSayWhatItCosts()
    {
        // Three people for four posts, only one of whom can work sonar, and nobody the plant.
        List<WatchHand> hands = new()
        {
            Hand(0, 1, PostKind.Helm, PostKind.Ballast),
            Hand(1, 1, PostKind.Helm, PostKind.Ballast),
            Hand(2, 1, PostKind.Sonar),
        };
        WatchBill bill = WatchBillRule.Bill(hands, CrewPostRule.Default(WatchState.Deep));
        Assert.Equal(1, bill.Sections);
        Assert.Equal(new[] { PostKind.Plant }, bill.Empty());
        Assert.Equal(ShortCost.PlantUnwatched, WatchBillRule.Cost(bill.Empty()));
        Assert.Equal(0, bill.WatchesFilled(PostKind.Plant));
    }

    [Fact]
    public void TheMatchingMovesSomeoneToFillAPostOnlyTheyCannotStand()
    {
        // The first hand is fittest at sonar and could stand helm too; the second can only stand sonar. Both posts are filled.
        List<WatchHand> hands = new()
        {
            new WatchHand(0, new Dictionary<PostKind, double> { [PostKind.Sonar] = 1.5, [PostKind.Helm] = 1 }),
            Hand(1, 0.8, PostKind.Sonar),
        };
        WatchBill bill = WatchBillRule.Bill(hands, new[] { new PostNeed(PostKind.Sonar, 1), new PostNeed(PostKind.Helm, 1) });
        Assert.Empty(bill.Empty());
        Assert.Equal(1, bill.Slots.Single(s => s.Kind == PostKind.Sonar).Hand);
    }

    [Fact]
    public void TheSameCrewAlwaysGivesTheSameBill()
    {
        List<WatchHand> crew = Enumerable.Range(0, 13).Select(i => Hand(i, 0.5 + i * 0.05, Every)).ToList();
        WatchBill a = WatchBillRule.Bill(crew, CrewPostRule.Default(WatchState.Periscope));
        WatchBill b = WatchBillRule.Bill(crew, CrewPostRule.Default(WatchState.Periscope));
        Assert.Equal(a.Slots, b.Slots);
    }

    [Fact]
    public void EmptyHelmOrBallastHoldsHerAtCreepAndEmptySonarDeafensHer()
    {
        Assert.Equal(ShortCost.Creep | ShortCost.Deaf, WatchBillRule.Cost(new[] { PostKind.Ballast, PostKind.Sonar }));
        Assert.Equal(ShortCost.Idle, WatchBillRule.Cost(new[] { PostKind.Signals }));
    }

    [Fact]
    public void SectionsTakeTheSameHoursEveryDay()
    {
        Assert.Equal(0, WatchBillRule.SectionOnWatch(3, 3));
        Assert.Equal(1, WatchBillRule.SectionOnWatch(8, 3));
        Assert.Equal(2, WatchBillRule.SectionOnWatch(23.9, 3));
        Assert.Equal(1, WatchBillRule.SectionOnWatch(12, 2));
        Assert.Equal((16, 24), WatchBillRule.WatchHours(2, 3));
    }

    // ---- Ears and keys (PE8, PE10) ----

    [Fact]
    public void HerEarsAreHerSonarWatchsFitnessAndAnEmptyPostHearsNothing()
    {
        List<WatchHand> hands = Enumerable.Range(0, 12).Select(i => Hand(i, i < 3 ? 1.2 : 0.9, Every)).ToList();
        WatchBill bill = WatchBillRule.Bill(hands, CrewPostRule.Default(WatchState.Deep));
        Assert.Equal(1.2, WatchBillRule.Ears(bill), 6);
        WatchBill deaf = WatchBillRule.Bill(new List<WatchHand> { Hand(0, 1, PostKind.Helm) }, new[] { new PostNeed(PostKind.Sonar, 1) });
        Assert.Equal(0, WatchBillRule.Ears(deaf));
        WatchBill noSonar = WatchBillRule.Bill(Crew(6), CrewPostRule.Default(WatchState.Berth));
        Assert.Equal(1, WatchBillRule.Ears(noSonar));
    }

    [Fact]
    public void TheKeysGoToThoseOnWatchThenAwakeThenWoken()
    {
        KeyState[] aboard = { KeyState.Asleep, KeyState.Awake, KeyState.Unable, KeyState.OnWatch };
        Assert.Equal(new[] { 3, 1 }, WatchBillRule.KeyHolders(aboard));
        Assert.Equal(new[] { 0 }, WatchBillRule.KeyHolders(new[] { KeyState.Asleep, KeyState.Unable }));
    }

    // ---- Shared air (PE33) ----

    [Fact]
    public void ADayInHerAirWithACarrierCatchesItAndFiltersHalveIt()
    {
        Assert.True(AirSpreadRule.Caught(AirSpreadRule.Gain(24, 1, false, false, false)));
        Assert.False(AirSpreadRule.Caught(AirSpreadRule.Gain(24, 1, true, false, false)));
        Assert.Equal(48, AirSpreadRule.HoursLeft(0, 1, true, false), 6);
        Assert.Equal(0, AirSpreadRule.Gain(24, 1, false, immune: true, isCarrier: false));
        Assert.Equal(0, AirSpreadRule.Gain(24, 1, false, immune: false, isCarrier: true));
        Assert.True(double.IsPositiveInfinity(AirSpreadRule.HoursLeft(0, 0, false, false)));
    }

    // ---- Settling lines (PE21 to PE24) ----

    [Fact]
    public void OutdoorsFallsToCabinFeverUnderHerRoofAndNoLower()
    {
        double after = SettlingLineRule.Outdoors(1.0, 24 * 30, sleepHoursADay: 8, daylightHoursADay: 0);
        Assert.Equal(SettlingLineRule.OutdoorsThinRoofFloor, after, 6);
        // A day awake loses the game's 0.32.
        Assert.Equal(0.68, SettlingLineRule.Outdoors(1.0, 24, 0, 0), 6);
    }

    [Fact]
    public void AQuarterOfTheDayInDaylightHoldsTheNeedSteadyWithoutSleep()
    {
        // The record's arithmetic: +1.0 × 6/24 against −0.32 × 18/24 is +0.01 a day.
        Assert.Equal(0.51, SettlingLineRule.Outdoors(0.5, 24, 0, 6), 6);
        Assert.Equal(4.0, SettlingLineRule.DaylightHoursEach(places: 2, people: 12, awakeOffWatchHours: 8), 6);
        Assert.Equal(8.0, SettlingLineRule.DaylightHoursEach(places: 12, people: 12, awakeOffWatchHours: 8), 6);
    }

    [Fact]
    public void ThreeSectionsComeOutRestedTwoTiredAndNoneExhausted()
    {
        double days = 24 * 20;
        Assert.True(SettlingLineRule.Rest(0.8, days, SettlingLineRule.SleepHoursADay(3)) > 0.6);
        double two = SettlingLineRule.Rest(0.8, days, SettlingLineRule.SleepHoursADay(2));
        Assert.InRange(two, 0.05, 0.3);
        Assert.Equal(0, SettlingLineRule.Rest(0.8, days, SettlingLineRule.SleepHoursADay(1)), 6);
    }

    [Fact]
    public void RecreationSettlesToWhatHerComfortsGive()
    {
        Assert.Equal(0.3, SettlingLineRule.Recreation(1.0, 24 * 30, 0), 6);
        Assert.Equal(0.75, SettlingLineRule.Recreation(0.2, 24 * 30, 3), 6);
        Assert.Equal(1.0, SettlingLineRule.RecreationLevel(10), 6);
        // A short spell only moves it part of the way.
        Assert.Equal(1.0 - SettlingLineRule.RecreationPerHour * 4, SettlingLineRule.Recreation(1.0, 4, 0), 6);
    }

    [Fact]
    public void AMemoryIsGivenWithItsRealAgeOrNotAtAll()
    {
        Assert.Equal(48, SettlingLineRule.MemoryAgeHours(100, 148, 4), 6);
        Assert.Equal(-1, SettlingLineRule.MemoryAgeHours(100, 100 + 24 * 4, 4));
        Assert.Equal(500, SettlingLineRule.MemoryAgeHours(0, 500, 0), 6);
    }

    [Fact]
    public void OutdoorsStepMovesAsTheGamesNeedDoes()
    {
        // A daylight room: +1.0 a day, 400 steps a day, so 0.0025 a step, stopping at 1.
        Assert.Equal(0.5025, SettlingLineRule.OutdoorsStep(0.5, SettlingLineRule.OutdoorsDaylightPerDay, false, 0.2), 9);
        Assert.Equal(1.0, SettlingLineRule.OutdoorsStep(0.999, SettlingLineRule.OutdoorsDaylightPerDay, false, 0.2), 9);
        // Her deck: -0.32 a day, a fifth of it in bed, never below the floor, and never lifting a level already under it.
        Assert.Equal(0.5 - 0.0008, SettlingLineRule.OutdoorsStep(0.5, SettlingLineRule.OutdoorsUnderRoofPerDay, false, 0.2), 9);
        Assert.Equal(0.5 - 0.00016, SettlingLineRule.OutdoorsStep(0.5, SettlingLineRule.OutdoorsUnderRoofPerDay, true, 0.2), 9);
        Assert.Equal(0.2, SettlingLineRule.OutdoorsStep(0.2002, SettlingLineRule.OutdoorsUnderRoofPerDay, false, 0.2), 9);
        Assert.Equal(0.1, SettlingLineRule.OutdoorsStep(0.1, SettlingLineRule.OutdoorsUnderRoofPerDay, false, 0.2), 9);
        // A day of steps at her deck's rate gives the closed line's day.
        double level = 1.0;
        for (int i = 0; i < 400; i++) level = SettlingLineRule.OutdoorsStep(level, SettlingLineRule.OutdoorsUnderRoofPerDay, false, 0.2);
        Assert.Equal(SettlingLineRule.Outdoors(1.0, 24, 0, 0), level, 6);
    }
}
