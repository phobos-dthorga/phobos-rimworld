using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorldWarRuleTests
{
    static readonly WorldWarFigures F = new();

    [Fact]
    public void MembersOfOneBlocAreSetFriendly()
    {
        Assert.Equal(F.withinGoodwill, WorldWarRule.Goal(1, 1, F));
        Assert.Equal(F.withinGoodwill, WorldWarRule.Goal(2, 2, F));
    }

    [Fact]
    public void MembersOfOpposingBlocsAreSetHostile()
    {
        Assert.Equal(F.acrossGoodwill, WorldWarRule.Goal(1, 2, F));
        Assert.Equal(F.acrossGoodwill, WorldWarRule.Goal(2, 1, F));
    }

    [Fact]
    public void AFactionInNeitherBlocKeepsItsRelations()
    {
        Assert.Null(WorldWarRule.Goal(0, 1, F));
        Assert.Null(WorldWarRule.Goal(2, 0, F));
        Assert.Null(WorldWarRule.Goal(0, 0, F));
    }

    [Fact]
    public void AGoalBeyondWhatTheGameHoldsIsClamped() =>
        Assert.Equal(WorldWarRule.GoodwillLeast, WorldWarRule.Goal(1, 2, new WorldWarFigures { acrossGoodwill = -250 }));

    [Fact]
    public void OnlyFactionsInBothBlocsAreOpposed()
    {
        Assert.True(WorldWarRule.Opposed(1, 2));
        Assert.False(WorldWarRule.Opposed(1, 1));
        Assert.False(WorldWarRule.Opposed(0, 2));
    }

    [Fact]
    public void APairHasOneKeyWhicheverComesFirst()
    {
        Assert.Equal(WorldWarRule.PairKey(46, 61), WorldWarRule.PairKey(61, 46));
        Assert.NotEqual(WorldWarRule.PairKey(46, 61), WorldWarRule.PairKey(46, 62));
    }

    [Fact]
    public void ATruceHoldsUntilItsEndAndOneNeverMadeDoesNot()
    {
        Assert.True(WorldWarRule.TruceHolds(100, 200));
        Assert.False(WorldWarRule.TruceHolds(200, 200));
        Assert.False(WorldWarRule.TruceHolds(100, -1));
    }

    // ---- Fronts (WW5) ----

    // Towns on a line, a tile apart for each place between them.
    static List<FrontFall> Line(out int fronts, params FrontTown[] towns) =>
        WorldWarRule.Fronts(towns, static (a, b) => System.Math.Abs(a - b), static _ => 0f, F, out fronts);

    static FrontTown T(int side, double strength, int holder = 0, bool fixedHere = false) => new(side, holder == 0 ? side : holder, strength, fixedHere);

    [Fact]
    public void ATownFarFromAnyEnemyIsNoFront()
    {
        var towns = new[] { T(1, 100), T(2, 1000) };
        Assert.Empty(WorldWarRule.Fronts(towns, static (_, _) => F.frontTiles + 1, static _ => 0f, F, out int fronts));
        Assert.Equal(0, fronts);
    }

    [Fact]
    public void AMuchStrongerNeighbourTakesATown()
    {
        // The second town, a tile away, brings 39/40 of its 300 against 100: past half again.
        List<FrontFall> falls = Line(out int fronts, T(1, 100), T(2, 300));
        Assert.Equal(2, fronts);
        Assert.Single(falls);
        Assert.Equal(0, falls[0].Town);
        Assert.Equal(2, falls[0].Taker);
    }

    [Fact]
    public void CloseStrengthsMakeASiegeThatHolds() => Assert.Empty(Line(out _, T(1, 100), T(2, 150)));

    [Fact]
    public void ATownsOwnSideHelpsHoldIt()
    {
        // Alone, 100 falls to 39/40 of 300; with a friend of 200 a tile behind it (39/40 of 200 more) it holds.
        Assert.Single(Line(out _, T(1, 100), T(2, 300)));
        Assert.DoesNotContain(Line(out _, T(1, 200), T(1, 100), T(2, 300)), fall => fall.Town == 1);
    }

    [Fact]
    public void ATownWithItsMapOpenNeverFallsButStillHelps()
    {
        Assert.Empty(Line(out _, T(1, 100, fixedHere: true), T(2, 300)));
        Assert.DoesNotContain(Line(out _, T(1, 1000, fixedHere: true), T(1, 100), T(2, 300)), fall => fall.Town == 1);
    }

    [Fact]
    public void ItFallsToTheHolderThatBroughtMost()
    {
        List<FrontFall> falls = Line(out _, T(1, 100), T(2, 100, holder: 7), T(2, 400, holder: 9));
        Assert.Equal(9, falls[0].Taker);
    }

    [Fact]
    public void DeepWinterWeakensTheAttack()
    {
        var towns = new[] { T(1, 100), T(2, 175) };
        // 39/40 of 175 is about 171, past 150; deep winter takes a quarter of it.
        Assert.Single(WorldWarRule.Fronts(towns, static (a, b) => System.Math.Abs(a - b), static _ => 0f, F, out _), fall => fall.Town == 0);
        Assert.DoesNotContain(WorldWarRule.Fronts(towns, static (a, b) => System.Math.Abs(a - b), static _ => 2f, F, out _), fall => fall.Town == 0);
    }

    [Fact]
    public void TownsOfNeitherBlocTakeNoPart() => Assert.Empty(Line(out int fronts, T(1, 100), T(0, 10000)));

    [Fact]
    public void TechAndTheEconomyWeighATown()
    {
        Assert.Equal(100 * F.techIndustrial, WorldWarRule.TownStrength(100, 4, 0, F), 3);
        Assert.Equal(100 * F.techSpacer * F.boomStrength, WorldWarRule.TownStrength(100, 5, 1, F), 3);
        Assert.Equal(100 * F.techNeolithic * F.hardStrength, WorldWarRule.TownStrength(100, 2, -1, F), 3);
    }

    // ---- Weariness and the end (WW6) ----

    static BlocWeariness W(double lost = 0, int hardRun = 0, double taken = 0) => new(lost, hardRun, taken);

    [Fact]
    public void AWarGoesOnWhileNeitherIsWorn() => Assert.Equal(WorldWarEnd.None, WorldWarRule.End(W(0.2), W(0.1), 10, F));

    [Fact]
    public void TotalVictoryAtNinetyPercent() => Assert.Equal(WorldWarEnd.SecondWins, WorldWarRule.End(W(0.95), W(taken: 0.95), 0, F));

    [Fact]
    public void ABlocThatLostHalfItsTownsAsksForPeace() => Assert.Equal(WorldWarEnd.FirstWins, WorldWarRule.End(W(0.1), W(0.5), 0, F));

    [Fact]
    public void TwoYearsOfHardshipAskForPeace() => Assert.Equal(WorldWarEnd.SecondWins, WorldWarRule.End(W(hardRun: 8), W(), 0, F));

    [Fact]
    public void WhenBothAskTheOneThatLostMoreGivesIn() => Assert.Equal(WorldWarEnd.FirstWins, WorldWarRule.End(W(0.5), W(0.7), 0, F));

    [Fact]
    public void TwoWearyBlocsOnStillFrontsStop()
    {
        Assert.Equal(WorldWarEnd.Ceasefire, WorldWarRule.End(W(0.3), W(hardRun: 4), F.stillQuadrums, F));
        Assert.Equal(WorldWarEnd.None, WorldWarRule.End(W(0.3), W(hardRun: 4), F.stillQuadrums - 1, F));
        Assert.Equal(WorldWarEnd.None, WorldWarRule.End(W(0.3), W(0.1), F.stillQuadrums, F));
    }

    [Fact]
    public void HardshipCountsOnlyQuadrumsInARow()
    {
        Assert.Equal(3, WorldWarRule.HardRunAfter(2, 0.6, F));
        Assert.Equal(0, WorldWarRule.HardRunAfter(5, 0.5, F));
    }

    // ---- Peace (WW7) ----

    [Fact]
    public void WinnersKeepTheirTownsAndLosersGiveTheirsBack()
    {
        Assert.True(WorldWarRule.KeptByOccupier(1, WorldWarEnd.FirstWins));
        Assert.False(WorldWarRule.KeptByOccupier(2, WorldWarEnd.FirstWins));
        Assert.True(WorldWarRule.KeptByOccupier(2, WorldWarEnd.SecondWins));
    }

    [Fact]
    public void ACeasefireKeepsThePresentLines()
    {
        Assert.True(WorldWarRule.KeptByOccupier(1, WorldWarEnd.Ceasefire));
        Assert.True(WorldWarRule.KeptByOccupier(2, WorldWarEnd.Ceasefire));
    }

    // ---- Growth (WW4) ----

    [Fact]
    public void FriendsAndAlliesAreDrawnIn()
    {
        Assert.True(WorldWarRule.Drawn(F.drawnGoodwill, false, F));
        Assert.True(WorldWarRule.Drawn(10, true, F));
        Assert.False(WorldWarRule.Drawn(F.drawnGoodwill - 1, false, F));
    }

    [Fact]
    public void OneTornBetweenFriendsStaysOut()
    {
        Assert.Equal(0, WorldWarRule.DrawnTo(true, true));
        Assert.Equal(0, WorldWarRule.DrawnTo(false, false));
        Assert.Equal(1, WorldWarRule.DrawnTo(true, false));
        Assert.Equal(2, WorldWarRule.DrawnTo(false, true));
    }

    [Fact]
    public void AWarBecomesAWorldWarPastTwoFifthsOfTheWorldsTowns()
    {
        Assert.False(WorldWarRule.Grows(40, 100, F));
        Assert.True(WorldWarRule.Grows(41, 100, F));
        Assert.False(WorldWarRule.Grows(0, 0, F));
    }
}
