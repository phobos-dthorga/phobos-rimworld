using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WarTensionRuleTests
{
    static readonly WarFigures F = new();
    const int TicksPerDay = 60000;

    [Fact]
    public void TheBorderCountsFacingTownsUpToItsFull()
    {
        Assert.Equal(0.0, WarTensionRule.Border(0, F));
        Assert.Equal(0.5, WarTensionRule.Border(F.borderFull / 2, F), 6);
        Assert.Equal(1.0, WarTensionRule.Border(F.borderFull, F));
        Assert.Equal(1.0, WarTensionRule.Border(F.borderFull * 3, F));
    }

    [Fact]
    public void HungerIsOneSideInHardTimesBesideTheOtherNot()
    {
        Assert.Equal(1.0, WarTensionRule.Hunger(1.0, 0.0));
        Assert.Equal(1.0, WarTensionRule.Hunger(0.0, 1.0));
        Assert.Equal(0.0, WarTensionRule.Hunger(1.0, 1.0));
        Assert.Equal(0.0, WarTensionRule.Hunger(0.0, 0.0));
        Assert.Equal(0.25, WarTensionRule.Hunger(0.5, 0.5), 6);
    }

    [Fact]
    public void ALossFadesEvenlyAndIsForgottenAfterThreeYears()
    {
        int fade = F.lossFadeDays * TicksPerDay;
        Assert.Equal(1.0, WarTensionRule.LossLeft(0, TicksPerDay, F));
        Assert.Equal(0.5, WarTensionRule.LossLeft(fade / 2, TicksPerDay, F), 6);
        Assert.Equal(0.0, WarTensionRule.LossLeft(fade, TicksPerDay, F));
        Assert.False(WarTensionRule.LossForgotten(fade - 1, TicksPerDay, F));
        Assert.True(WarTensionRule.LossForgotten(fade, TicksPerDay, F));
    }

    [Fact]
    public void LossesAreFullAtFourTowns()
    {
        Assert.Equal(0.5, WarTensionRule.Losses(2.0, F), 6);
        Assert.Equal(1.0, WarTensionRule.Losses(4.0, F));
        Assert.Equal(1.0, WarTensionRule.Losses(17.0, F));
    }

    [Fact]
    public void FaithCountsOnlyWithAFaithOfConquest()
    {
        Assert.Equal(1.0, WarTensionRule.Faith(true, true));
        Assert.Equal(0.0, WarTensionRule.Faith(true, false));
        Assert.Equal(0.0, WarTensionRule.Faith(false, true));
    }

    [Fact]
    public void HostileGoodwillAddsAndAlliedTakesAway()
    {
        Assert.Equal(1.0, WarTensionRule.Goodwill(-100));
        Assert.Equal(-1.0, WarTensionRule.Goodwill(100));
        Assert.Equal(0.0, WarTensionRule.Goodwill(0));
    }

    [Fact]
    public void TensionNeverFallsBelowNothing()
    {
        TensionParts parts = WarTensionRule.Parts(0, 0, 0, 0, false, false, 100, F);
        Assert.True(parts.Goodwill < 0);
        Assert.Equal(0.0, parts.Total);
    }

    [Fact]
    public void EveryPartFullIsATensionOfOne() =>
        Assert.Equal(1.0, WarTensionRule.Parts(F.borderFull, 1.0, 0.0, F.lossFull, true, true, -100, F).Total, 6);

    [Fact]
    public void WithTheLandWorkedOutTheBorderIsItsLengthNotTheFacingTowns()
    {
        // TE17: many facing towns but a short shared border gives the border's share; no border edges at all, nothing.
        Assert.Equal(F.borderWeight * 0.5, WarTensionRule.Parts(F.borderFull, 0, 0, 0, false, false, 0, F, borderEdges: F.borderEdgesFull / 2).Border, 6);
        Assert.Equal(0.0, WarTensionRule.Parts(F.borderFull, 0, 0, 0, false, false, 0, F, borderEdges: 0).Border);
        Assert.Equal(F.borderWeight, WarTensionRule.Parts(F.borderFull, 0, 0, 0, false, false, 0, F).Border, 6);
    }

    [Fact]
    public void TheCauseIsTheLargestPart()
    {
        Assert.Equal(TensionCause.Losses, new TensionParts(0.1, 0.0, 0.3, 0.1, 0.0).Cause);
        Assert.Equal(TensionCause.Hunger, new TensionParts(0.1, 0.2, 0.0, 0.1, 0.0).Cause);
        // A tie goes to the border, then to old losses.
        Assert.Equal(TensionCause.Border, new TensionParts(0.3, 0.0, 0.3, 0.1, 0.1).Cause);
    }

    [Fact]
    public void PastHalfIsAtHalf()
    {
        Assert.True(WarTensionRule.PastHalf(0.5, F));
        Assert.False(WarTensionRule.PastHalf(0.49, F));
    }

    // ---- The scratch run on the owner's PG22, 13 Dec 2026 (K:/phobos-rimworld/scratch/tension_run.py, tension_pairs.json) ----
    // Each case gives the run's facts for one pair and its tension; hunger is given as the share that makes the run's hunger part.

    [Theory]
    // Esdio and Moinmoil: 18 facing, 11 lost, faiths at odds, goodwill -80, hunger part 0.02.
    [InlineData(18, 0.1, 11, true, -80, 0.800)]
    // The Cannibal Lineup and the Ryumon Protectorate: 14 facing, 17 lost, goodwill 0, hunger part 0.049.
    [InlineData(14, 0.245, 17, true, 0, 0.749)]
    // Anlium and the colony: 11 facing, 8 lost, goodwill -2, hunger part 0.029.
    [InlineData(11, 0.145, 8, true, -2, 0.706)]
    // Anlium and the Ryumon Protectorate: 9 facing, 3 lost, hunger part 0.033.
    [InlineData(9, 0.165, 3, true, 0, 0.583)]
    // Anlium and Hinistia: 9 facing, 6 lost, no faith of conquest between them.
    [InlineData(9, 0.0, 6, false, 0, 0.525)]
    // The colony and the Red Expanse Pact: 2 facing, 4 lost, goodwill +12 takes a little away.
    [InlineData(2, 0.0, 4, true, 12, 0.438)]
    public void TheRuleGivesTheScratchRunsTension(int facing, double hunger, double lost, bool faith, int goodwill, double tension) =>
        Assert.Equal(tension, WarTensionRule.Parts(facing, hunger, 0.0, lost, faith, faith, goodwill, F).Total, 3);

    // ---- A war begins (WA3, WA13) ----

    [Theory]
    [InlineData(Warlike.Quiet, 0.6)]
    [InlineData(Warlike.Grudges, 0.5)]
    [InlineData(Warlike.Restless, 0.4)]
    public void EachChoiceHasItsLine(Warlike warlike, double line) => Assert.Equal(line, WarTensionRule.Line(warlike, F), 5);

    [Fact]
    public void AnUnknownChoiceTakesTheDefaultLine() => Assert.Equal(0.5, WarTensionRule.Line((Warlike)99, F), 5);

    [Theory]
    // The scratch run's pairs against the three lines: 0.583 passes 0.5 and 0.4 but not 0.6; 0.438 passes only the restless line.
    [InlineData(0.800, true, true, true)]
    [InlineData(0.583, false, true, true)]
    [InlineData(0.525, false, true, true)]
    [InlineData(0.5, false, true, true)]
    [InlineData(0.438, false, false, true)]
    [InlineData(0.39, false, false, false)]
    public void ATensionPassesTheLinesItReaches(double tension, bool quiet, bool grudges, bool restless)
    {
        Assert.Equal(quiet, WarTensionRule.PastLine(tension, Warlike.Quiet, F));
        Assert.Equal(grudges, WarTensionRule.PastLine(tension, Warlike.Grudges, F));
        Assert.Equal(restless, WarTensionRule.PastLine(tension, Warlike.Restless, F));
    }

    [Fact]
    public void HopeIsAQuarterStronger()
    {
        Assert.True(WarTensionRule.Hope(125, 100, truce: false, losing: false, F));
        Assert.False(WarTensionRule.Hope(124, 100, truce: false, losing: false, F));
        // Something against nothing is hope; nothing against nothing is not.
        Assert.True(WarTensionRule.Hope(1, 0, truce: false, losing: false, F));
        Assert.False(WarTensionRule.Hope(0, 0, truce: false, losing: false, F));
    }

    [Fact]
    public void ATruceOrAWarBeingLostTakesHopeAway()
    {
        Assert.False(WarTensionRule.Hope(300, 100, truce: true, losing: false, F));
        Assert.False(WarTensionRule.Hope(300, 100, truce: false, losing: true, F));
    }

    [Fact]
    public void LosingIsAQuarterLost()
    {
        Assert.True(WarTensionRule.Losing(0.25, F));
        Assert.False(WarTensionRule.Losing(0.24, F));
    }

    [Fact]
    public void TheStrongerSideStartsWhenItHasHope()
    {
        Assert.Equal(1, WarTensionRule.Starter(150, 100, false, false, false, F));
        Assert.Equal(2, WarTensionRule.Starter(100, 150, false, false, false, F));
        // An even match starts nothing.
        Assert.Equal(0, WarTensionRule.Starter(110, 100, false, false, false, F));
        // The stronger losing another war starts nothing, and the weaker never starts in its place.
        Assert.Equal(0, WarTensionRule.Starter(150, 100, false, true, false, F));
        Assert.Equal(0, WarTensionRule.Starter(100, 150, true, false, false, F));
    }

    [Theory]
    [InlineData(TensionCause.Border)]
    [InlineData(TensionCause.Losses)]
    [InlineData(TensionCause.Hunger)]
    [InlineData(TensionCause.Faith)]
    [InlineData(TensionCause.Goodwill)]
    [InlineData(TensionCause.Pact)]
    [InlineData(TensionCause.Arms)]
    public void ACausesWordNamesItBack(TensionCause cause) => Assert.Equal(cause, WarTensionRule.CauseOf(WarTensionRule.CauseWord(cause)));

    [Fact]
    public void AWarNotBegunFromTensionHasNoCause()
    {
        Assert.Null(WarTensionRule.CauseOf("carried"));
        Assert.Null(WarTensionRule.CauseOf("truce"));
    }

    // ---- Held back by a deterrent (WM9, WM13) ----

    [Fact]
    public void ADeterredSideBeginsNoWarUnlessItIsTwiceAsStrong()
    {
        Assert.Equal(2, WarTensionRule.Starter(100, 199, false, false, false, F));
        Assert.Equal(0, WarTensionRule.Starter(100, 199, false, false, false, F, deterredB: true));
        Assert.Equal(2, WarTensionRule.Starter(100, 200, false, false, false, F, deterredB: true));
        Assert.Equal(0, WarTensionRule.Starter(199, 100, false, false, false, F, deterredA: true));
        // Only the side that would begin is asked: the weaker one deterred changes nothing.
        Assert.Equal(2, WarTensionRule.Starter(100, 150, false, false, false, F, deterredA: true));
        // Something against nothing is hope still.
        Assert.True(WarTensionRule.Hope(1, 0, truce: false, losing: false, F, deterred: true));
    }

    [Fact]
    public void TheArmsPartIsWorthATenthAtMostAndCanBeTheCause()
    {
        TensionParts parts = WarTensionRule.Parts(0, 0, 0, 0, false, false, 0, F, armsWorry: 1.0);
        Assert.Equal(0.1, parts.Arms, 6);
        Assert.Equal(0.1, parts.Total, 6);
        Assert.Equal(TensionCause.Arms, parts.Cause);
        Assert.Equal(0.05, WarTensionRule.Parts(0, 0, 0, 0, false, false, 0, F, armsWorry: 0.5).Arms, 6);
        Assert.Equal(0.1, WarTensionRule.Parts(0, 0, 0, 0, false, false, 0, F, armsWorry: 5.0).Arms, 6);
        // Any larger part is the cause in its place, and none is the default.
        Assert.Equal(TensionCause.Border, WarTensionRule.Parts(F.borderFull, 0, 0, 0, false, false, 0, F, armsWorry: 1.0).Cause);
        Assert.Equal(0.0, WarTensionRule.Parts(F.borderFull, 0, 0, 0, false, false, 0, F).Arms);
    }

    // ---- Fought by fronts (WA4) ----

    [Fact]
    public void AFactionSplitsItsStrengthByTheTownsEachWarFaces()
    {
        Assert.Equal(0.75, WarTensionRule.Share(3, 4), 5);
        Assert.Equal(0.25, WarTensionRule.Share(1, 4), 5);
        // A faction facing no enemy at all keeps all of it; a war it faces nothing of gets none.
        Assert.Equal(1.0, WarTensionRule.Share(0, 0), 5);
        Assert.Equal(0.0, WarTensionRule.Share(0, 4), 5);
    }

    [Fact]
    public void ATownIsPressedWhenTheAttackMatchesItsDefence()
    {
        Assert.True(WarTensionRule.Pressed(100, 100));
        Assert.False(WarTensionRule.Pressed(99, 100));
        Assert.False(WarTensionRule.Pressed(0, 0));
    }

    [Fact]
    public void ASiegeTakesTwoQuadrumsInARowAndEndsWhenRelieved()
    {
        int run = WarTensionRule.SiegeRunAfter(0, true);
        Assert.False(WarTensionRule.Besieged(run, F));
        run = WarTensionRule.SiegeRunAfter(run, true);
        Assert.True(WarTensionRule.Besieged(run, F));
        Assert.Equal(0.75, WarTensionRule.SiegeStrength(true, F), 5);
        Assert.Equal(0, WarTensionRule.SiegeRunAfter(run, false));
        Assert.Equal(1.0, WarTensionRule.SiegeStrength(false, F), 5);
    }

    [Fact]
    public void TheFrontsListTheTownsThatHeld()
    {
        WorldWarFigures w = new();
        // Two towns a tile apart: 117 against 100 presses the first without taking it (it needs 150); 97.5 against 120 does not press the second.
        var towns = new[] { new FrontTown(1, 1, 100, false), new FrontTown(2, 2, 120, false) };
        var held = new System.Collections.Generic.List<FrontFall>();
        Assert.Empty(WorldWarRule.Fronts(towns, static (a, b) => System.Math.Abs(a - b), static _ => 0f, w, out int fronts, held));
        Assert.Equal(2, fronts);
        Assert.Equal(2, held.Count);
        Assert.All(held, static each => Assert.Equal(-1, each.Taker));
        Assert.True(WarTensionRule.Pressed(held[0].Attack, held[0].Defence));
        Assert.False(WarTensionRule.Pressed(held[1].Attack, held[1].Defence));
    }

    // ---- Ending (WA6) ----

    static WarSide Side(double lost = 0, int hard = 0, double taken = 0, int holds = 5, bool answered = false) =>
        new(new BlocWeariness(lost, hard, taken), holds, answered);

    [Fact]
    public void ACauseOverTheBorderIsAnsweredByAQuarterOfTheFoesFacingTowns()
    {
        Assert.False(WarTensionRule.CauseAnswered(TensionCause.Border, 0.0, 0, 0, 0, F));
        Assert.False(WarTensionRule.CauseAnswered(TensionCause.Border, 0.2, 0, 0, 0, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Border, 0.25, 0, 0, 0, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Hunger, 0.5, 0, 0, 3, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Faith, 1.0, 0, 0, 0, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Goodwill, 0.3, 0, 0, 0, F));
    }

    [Fact]
    public void ACauseOverOldLossesNeedsEveryLostTownBackAndNoneHeld()
    {
        Assert.False(WarTensionRule.CauseAnswered(TensionCause.Losses, 1.0, 3, 2, 0, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Losses, 0.0, 3, 3, 0, F));
        Assert.False(WarTensionRule.CauseAnswered(TensionCause.Losses, 0.0, 3, 3, 1, F));
        // With no lost town still standing, it is answered as any other cause.
        Assert.False(WarTensionRule.CauseAnswered(TensionCause.Losses, 0.1, 0, 0, 0, F));
        Assert.True(WarTensionRule.CauseAnswered(TensionCause.Losses, 0.25, 0, 0, 0, F));
    }

    [Fact]
    public void AWarWithNoCauseOfOursHasNoneToAnswer() => Assert.False(WarTensionRule.CauseAnswered(null, 1.0, 0, 0, 0, F));

    [Fact]
    public void ASideWithNoTownsIsBeaten()
    {
        WorldWarFigures w = new();
        Assert.Equal((WorldWarEnd.FirstWins, PeaceWay.Beaten), WarTensionRule.Ending(Side(), Side(holds: 0), 0, w));
        Assert.Equal((WorldWarEnd.SecondWins, PeaceWay.Beaten), WarTensionRule.Ending(Side(holds: 0), Side(), 0, w));
        Assert.Equal((WorldWarEnd.FirstWins, PeaceWay.Beaten), WarTensionRule.Ending(Side(taken: 0.9), Side(lost: 0.9), 0, w));
    }

    [Fact]
    public void ASidePastItsLineAsksForPeace()
    {
        WorldWarFigures w = new();
        Assert.Equal((WorldWarEnd.SecondWins, PeaceWay.Asked), WarTensionRule.Ending(Side(lost: 0.5), Side(), 0, w));
        Assert.Equal((WorldWarEnd.FirstWins, PeaceWay.Asked), WarTensionRule.Ending(Side(), Side(hard: w.peaceHardQuadrums), 0, w));
        Assert.Equal((WorldWarEnd.None, PeaceWay.None), WarTensionRule.Ending(Side(lost: 0.4), Side(hard: w.peaceHardQuadrums - 1), 0, w));
    }

    [Fact]
    public void AskingComesBeforeACauseAnswered()
    {
        WorldWarFigures w = new();
        // The starter has its border towns but has lost half its own: it asks, and gives back what it took.
        Assert.Equal((WorldWarEnd.SecondWins, PeaceWay.Asked), WarTensionRule.Ending(Side(lost: 0.5, answered: true), Side(), 0, w));
        Assert.Equal((WorldWarEnd.FirstWins, PeaceWay.Offered), WarTensionRule.Ending(Side(answered: true), Side(lost: 0.3), 0, w));
        Assert.Equal((WorldWarEnd.SecondWins, PeaceWay.Offered), WarTensionRule.Ending(Side(), Side(answered: true), 0, w));
    }

    [Fact]
    public void BothWornOutWithStillFrontsStopWhereTheyStand()
    {
        WorldWarFigures w = new();
        Assert.Equal((WorldWarEnd.Ceasefire, PeaceWay.Ceasefire), WarTensionRule.Ending(Side(lost: 0.3), Side(lost: 0.3), w.stillQuadrums, w));
        Assert.Equal((WorldWarEnd.None, PeaceWay.None), WarTensionRule.Ending(Side(lost: 0.3), Side(lost: 0.3), w.stillQuadrums - 1, w));
    }

    [Fact]
    public void TheTruceIsTheOwnersYear() => Assert.Equal(60, F.truceDays);

    // ---- The colony's own wars (WA7 to WA9) ----

    [Fact]
    public void AWrongGivesACauseForAYear()
    {
        Assert.True(WarTensionRule.CauseHolds(0, TicksPerDay, F));
        Assert.True(WarTensionRule.CauseHolds(F.causeDays * TicksPerDay, TicksPerDay, F));
        Assert.False(WarTensionRule.CauseHolds(F.causeDays * TicksPerDay + 1, TicksPerDay, F));
        Assert.False(WarTensionRule.CauseHolds(-1, TicksPerDay, F));
    }

    [Fact]
    public void TheScoreMovesByDeedsAsRimPactsCountedThem()
    {
        Assert.Equal(18, WarTensionRule.Points(ScoreDeed.TownBySide, F));
        Assert.Equal(25, WarTensionRule.Points(ScoreDeed.TownByColony, F));
        Assert.Equal(5, WarTensionRule.Points(ScoreDeed.Repelled, F));
        Assert.Equal(-20, WarTensionRule.Points(ScoreDeed.HeldLost, F));
        Assert.Equal(-25, WarTensionRule.Points(ScoreDeed.ClientLost, F));
    }

    [Fact]
    public void TheTermsComeFromTheScoreBands()
    {
        Assert.Equal(ColonyTerms.Won, WarTensionRule.Terms(F.peaceScore, F));
        Assert.Equal(ColonyTerms.Close, WarTensionRule.Terms(F.peaceScore - 1, F));
        Assert.Equal(ColonyTerms.Close, WarTensionRule.Terms(0, F));
        Assert.Equal(ColonyTerms.Close, WarTensionRule.Terms(1 - F.peaceScore, F));
        Assert.Equal(ColonyTerms.Lost, WarTensionRule.Terms(-F.peaceScore, F));
    }

    [Fact]
    public void TheFoeAcceptsFromFactsNeverARoll()
    {
        Assert.True(WarTensionRule.FoeAccepts(0, foeWorn: true, F));
        Assert.False(WarTensionRule.FoeAccepts(F.peaceScore - 1, foeWorn: false, F));
        Assert.True(WarTensionRule.FoeAccepts(F.peaceScore, foeWorn: false, F));
        Assert.True(WarTensionRule.FoeAccepts(-F.peaceScore, foeWorn: false, F));
        Assert.True(WarTensionRule.FoeOffers(F.peaceScore, F));
        Assert.False(WarTensionRule.FoeOffers(F.peaceScore - 1, F));
        Assert.False(WarTensionRule.FoeOffers(-F.peaceScore, F));
    }

    [Fact]
    public void ReparationsComeFromWhatTheFoeHasAndTheLosingColonyPaysByThePoint()
    {
        Assert.Equal(500, WarTensionRule.Reparations(1000.9, F));
        Assert.Equal(0, WarTensionRule.Reparations(-5, F));
        Assert.Equal(0, WarTensionRule.ColonyPays(10, F));
        Assert.Equal(0, WarTensionRule.ColonyPays(0, F));
        Assert.Equal(40 * F.lostSilverPerPoint, WarTensionRule.ColonyPays(-40, F));
    }
}

public class ClientWarRuleTests
{
    static readonly WarFigures F = new();

    [Fact]
    public void AClientJoinsOnlyAboveHalfAndWithinReach()
    {
        Assert.Equal(ClientWarAnswer.Joins, WarTensionRule.ClientJoins(51f, facesFoe: true, allTownsHeld: false, defending: false, F));
        Assert.Equal(ClientWarAnswer.Loyalty, WarTensionRule.ClientJoins(50f, facesFoe: true, allTownsHeld: false, defending: false, F));
        Assert.Equal(ClientWarAnswer.NoReach, WarTensionRule.ClientJoins(80f, facesFoe: false, allTownsHeld: false, defending: false, F));
        Assert.Equal(ClientWarAnswer.Loyalty, WarTensionRule.ClientJoins(30f, facesFoe: false, allTownsHeld: false, defending: false, F));
    }

    [Fact]
    public void AClientWithEveryTownHeldOrDefendingItsOwnStandsWithTheColony()
    {
        Assert.Equal(ClientWarAnswer.Occupied, WarTensionRule.ClientJoins(10f, facesFoe: false, allTownsHeld: true, defending: false, F));
        Assert.Equal(ClientWarAnswer.Defending, WarTensionRule.ClientJoins(10f, facesFoe: false, allTownsHeld: false, defending: true, F));
        Assert.True(WarTensionRule.OnColonySide(ClientWarAnswer.Occupied));
        Assert.True(WarTensionRule.OnColonySide(ClientWarAnswer.Defending));
        Assert.True(WarTensionRule.OnColonySide(ClientWarAnswer.Joins));
        Assert.False(WarTensionRule.OnColonySide(ClientWarAnswer.Loyalty));
        Assert.False(WarTensionRule.OnColonySide(ClientWarAnswer.NoReach));
    }

    [Fact]
    public void AQuadrumOfWarCostsATenthOfTheYearsOutput()
    {
        Assert.Equal(400.0, WarTensionRule.ClientWarCost(4000.0, F), 3);
        Assert.Equal(0.0, WarTensionRule.ClientWarCost(-5.0, F));
    }
}
