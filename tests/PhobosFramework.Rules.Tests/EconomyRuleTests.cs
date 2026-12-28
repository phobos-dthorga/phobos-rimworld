using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class EconomyRuleTests
{
    static readonly EconomyFigures F = new();

    [Fact]
    public void GrowthFollowsTheGamesDefaultPlant()
    {
        Assert.Equal(0f, EconomyRule.Growth(-5f));
        Assert.Equal(0f, EconomyRule.Growth(0f));
        Assert.Equal(0.5f, EconomyRule.Growth(3f), 5);
        Assert.Equal(1f, EconomyRule.Growth(20f));
        Assert.Equal(0.5f, EconomyRule.Growth(50f), 5);
        Assert.Equal(0f, EconomyRule.Growth(60f));
        Assert.Equal(0f, EconomyRule.Growth(float.NaN));
    }

    [Fact]
    public void AHarvestIsRealGrowthAgainstTheOrdinary()
    {
        Assert.Equal(1f, EconomyRule.HarvestShare(10, 10, 15, 1f, 0f, F), 5);
        Assert.Equal(0.5f, EconomyRule.HarvestShare(5, 10, 15, 1f, 0f, F), 5);
        // A blight and pollution both lower it; the worst pollution halves it.
        Assert.Equal(0.25f, EconomyRule.HarvestShare(10, 10, 15, 0.5f, 1f, F), 5);
        // Nothing grows there in an ordinary quadrum: no harvest to fail.
        Assert.Equal(1f, EconomyRule.HarvestShare(0, 0, 15, 1f, 0f, F));
        // Held to its span.
        Assert.Equal(1.5f, EconomyRule.HarvestShare(30, 10, 15, 1f, 0f, F));
    }

    [Fact]
    public void AFrostKillsAsTheGameDoes()
    {
        // The game's rule: each crop dies below its own line, spread from -10 to -18 C; nights run 7 below the day's mean.
        Assert.Equal(0f, EconomyRule.FrostKill(-3f, F));
        Assert.Equal(0.5f, EconomyRule.FrostKill(-7f, F), 5);
        Assert.Equal(1f, EconomyRule.FrostKill(-11f, F));
        Assert.Equal(0f, EconomyRule.FrostKill(20f, F));
    }

    [Fact]
    public void AKillingFrostTakesTheCropGrownSoFar()
    {
        var q = new EconomyQuadrum();
        for (int i = 0; i < 10; i++) q.Day(20f, 20f, F);
        Assert.Equal(10, q.realGrowth, 5);
        // A night at -14 C kills half the standing crop; the day itself grows nothing.
        q.Day(20f, -7f, F);
        Assert.Equal(5, q.realGrowth, 5);
        Assert.Equal(5, q.frostLost, 5);
        for (int i = 0; i < 4; i++) q.Day(20f, 20f, F);
        Assert.Equal(EconomyCause.Frost, EconomyRule.MainCause(q, 100, 90, F));
        // Kept through a save, and cleared at the quadrum's turn.
        var place = new EconomyPlace { key = "t1" };
        place.now.Day(20f, 20f, F);
        place.now.Day(20f, -11f, F);
        Assert.Equal(1, EconomyPlace.Parse(place.ToLine())!.now.frostLost, 3);
        q.Clear();
        Assert.Equal(0, q.frostLost);
    }

    [Fact]
    public void AFrostThatComesEverySpringIsTheSeason()
    {
        // Each spring the same frost kills half the crop: the first is the town's usual, so neither year loses the half to it.
        var place = new EconomyPlace { key = "t1" };
        for (int year = 0; year < 2; year++)
        {
            for (int i = 0; i < 10; i++) place.now.Day(20f, 20f, F);
            place.now.Day(20f, -7f, F);
            for (int i = 0; i < 4; i++) place.now.Day(20f, 20f, F);
            place.now.blight = place.now.days;
            place.LearnFrost(0, F);
            // Only the frost night's own cold day is short: 14 of 15 days' growth.
            Assert.Equal(14f / 15f, place.now.HarvestShare(F), 3);
            place.now.Clear();
        }
        // A spring with no frost at all is a good one, against that usual.
        for (int i = 0; i < 15; i++) place.now.Day(20f, 20f, F);
        place.now.blight = place.now.days;
        place.LearnFrost(0, F);
        Assert.True(place.now.HarvestShare(F) > 1.2f);
        // Another quadrum of the year has its own usual, and the usual is kept through a save.
        Assert.Equal(1, EconomyPlace.Parse(place.ToLine())!.frostKnown);
        Assert.Equal(place.frostUsual[0], EconomyPlace.Parse(place.ToLine())!.frostUsual[0], 3);
    }

    [Fact]
    public void AHarvestNeedsARealGrowingSeason()
    {
        // Under 3 of a quadrum's 15 full growing days on the seasonal curve: mild weather is no bumper harvest, and a cold snap no failure.
        Assert.Equal(1f, EconomyRule.HarvestShare(4, 2.9, 15, 1f, 0f, F));
        Assert.Equal(1f, EconomyRule.HarvestShare(0, 2.9, 15, 1f, 0f, F));
        Assert.Equal(0.5f, EconomyRule.HarvestShare(1.5, 3, 15, 1f, 0f, F), 5);
        // Part of a quadrum measured: the season is judged by the share of the days there were.
        Assert.Equal(0.5f, EconomyRule.HarvestShare(0.5, 1, 5, 1f, 0f, F), 5);
        Assert.Equal(1f, EconomyRule.HarvestShare(0.4, 0.9, 5, 1f, 0f, F));
        // A blight still counts where the season is too short to judge the weather.
        Assert.Equal(0.5f, EconomyRule.HarvestShare(4, 2.9, 15, 0.5f, 0f, F), 5);
        // The figure decides: with none, any season counts.
        Assert.Equal(1.5f, EconomyRule.HarvestShare(4, 2, 15, 1f, 0f, new EconomyFigures { growingDaysLeast = 0f }));
    }

    [Fact]
    public void OutputIsPeopleAndTradeLessDamage()
    {
        // 100 people at 6 + 4 for an ordinary harvest, and 200 in trade.
        Assert.Equal(1200.0, EconomyRule.Output(100, 1f, 200, 0f, F), 3);
        Assert.Equal(600.0, EconomyRule.Output(100, 1f, 200, 0.5f, F), 3);
        Assert.Equal(1000.0, EconomyRule.Output(100, 0.5f, 200, 0f, F), 3);
        Assert.Equal(0.0, EconomyRule.Output(0, 1f, -50, 0f, F));
    }

    [Fact]
    public void DamageSumsWhatHappenedAndIsHeld()
    {
        Assert.Equal(0f, EconomyRule.Damage(0, false, false, 0, 0, 0, F));
        Assert.Equal(0.1f, EconomyRule.Damage(2, false, false, 0, 0, 0, F), 5);
        Assert.Equal(0.9f, EconomyRule.Damage(0, true, true, 50, 15, 3, F), 5);
        // War days are counted within one quadrum.
        Assert.Equal(EconomyRule.Damage(0, false, false, 0, 15, 0, F), EconomyRule.Damage(0, false, false, 0, 40, 0, F));
    }

    [Fact]
    public void TheTrendAveragesTheLastQuadrums()
    {
        Assert.Equal(0.0, EconomyRule.Trend(new List<double>(), F));
        Assert.Equal(100.0, EconomyRule.Trend(new List<double> { 100 }, F));
        var ten = new List<double> { 1000, 1000, 100, 100, 100, 100, 100, 100, 100, 100 };
        Assert.Equal(100.0, EconomyRule.Trend(ten, F));
        Assert.Equal(-0.1, EconomyRule.Gap(90, 100), 5);
        Assert.Equal(0.0, EconomyRule.Gap(90, 0));
    }

    [Fact]
    public void ARecessionComesFromAFallingOrLowOutput()
    {
        var normal = new VerdictRun(EconomyVerdict.Normal, 0, 0);
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Step(normal, -0.05, true, F).Verdict);
        // One small fall is not a recession; two running are.
        VerdictRun once = EconomyRule.Step(normal, -0.01, true, F);
        Assert.Equal(EconomyVerdict.Normal, once.Verdict);
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Step(once, -0.01, true, F).Verdict);
    }

    [Fact]
    public void AFallCountsOnlyFromALeastSize()
    {
        // Against a trend of 1000 a fall must be 10 or more.
        Assert.False(EconomyRule.Fell(1000, 995, 1000, F));
        Assert.True(EconomyRule.Fell(1000, 990, 1000, F));
        Assert.False(EconomyRule.Fell(1000, 1005, 1000, F));
        Assert.True(EconomyRule.Fell(1000, 999, 1000, new EconomyFigures { fallLeast = 0f }));
        // A sum that barely moves never reads as a recession, however long it drifts down.
        var drift = new EconomyPlace { key = "w" };
        for (int i = 0; i < 12; i++) drift.Close(100000 - i * 100, EconomyCause.None, 40, F);
        Assert.Equal(EconomyVerdict.Normal, drift.run.Verdict);
        // A slow real slide still shows: 1.5% a quadrum, twice running, before the gap is 4% deep.
        var slide = new EconomyPlace { key = "f1" };
        slide.Close(1000, EconomyCause.None, 40, F);
        slide.Close(985, EconomyCause.None, 40, F);
        Assert.Equal(EconomyVerdict.Normal, slide.run.Verdict);
        slide.Close(970, EconomyCause.None, 40, F);
        Assert.Equal(EconomyVerdict.Recession, slide.run.Verdict);
    }

    [Fact]
    public void ABoomNeedsOneHighQuadrum()
    {
        var normal = new VerdictRun(EconomyVerdict.Normal, 0, 0);
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Step(normal, 0.04, false, F).Verdict);
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Step(normal, 0.06, false, F).Verdict);
        // The figure decides: with two asked, one high quadrum is not yet a boom.
        var two = new EconomyFigures { boomRun = 2 };
        VerdictRun once = EconomyRule.Step(normal, 0.06, false, two);
        Assert.Equal(EconomyVerdict.Normal, once.Verdict);
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Step(once, 0.06, false, two).Verdict);
    }

    [Fact]
    public void TheWorldAlsoTurnsByBreadth()
    {
        // Its own output ordinary, but towns making over 7.7 in 100 of it in hard times (the line since Framework 0.783.0): hard times for the world.
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0.078, 0, F));
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0.072, 0, F));
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0.06, 0, F));
        // Once in, it holds while the share stays at half the line.
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Recession, 0.04, 0, F));
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Recession, 0.03, 0, F));
        // Booming likewise; hard times first.
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0, 0.08, F));
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0.08, 0.08, F));
        // The world's own output still decides when it says more.
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Breadth(EconomyVerdict.Recession, EconomyVerdict.Normal, 0, 0, F));
        // A line of 0 turns breadth off.
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Breadth(EconomyVerdict.Normal, EconomyVerdict.Normal, 0.9, 0.9, new EconomyFigures { worldRecessionShare = 0f, worldBoomShare = 0f }));
        // Closed through the world's place: the verdict it keeps and the one it shows agree.
        var world = new EconomyPlace { key = "w" };
        world.CloseWorld(1000, 0, 0, 40, F);
        world.CloseWorld(1000, 0.2, 0, 40, F);
        Assert.Equal(EconomyVerdict.Recession, world.run.Verdict);
        Assert.Equal(EconomyVerdict.Recession, world.verdicts[world.verdicts.Count - 1]);
        world.CloseWorld(1000, 0.05, 0, 40, F);
        Assert.Equal(EconomyVerdict.Recession, world.run.Verdict);
        world.CloseWorld(1000, 0.01, 0, 40, F);
        Assert.Equal(EconomyVerdict.Normal, world.run.Verdict);
    }

    [Fact]
    public void ClimbingBackAfterADisasterIsNotABoom()
    {
        var town = new EconomyPlace { key = "t1" };
        for (int i = 0; i < 8; i++) town.Close(1000, EconomyCause.None, 8, F);
        // A volcanic winter: two lean quadrums, hard times.
        town.Close(700, EconomyCause.PoorHarvest, 8, F);
        town.Close(700, EconomyCause.PoorHarvest, 8, F);
        Assert.Equal(EconomyVerdict.Recession, town.run.Verdict);
        // Back to its ordinary 1000: above the two-year trend the lean quadrums pulled down, but no boom.
        town.Close(1000, EconomyCause.None, 8, F);
        Assert.True(town.Gap(F) > F.boomGap);
        Assert.Equal(EconomyVerdict.Normal, town.run.Verdict);
        for (int i = 0; i < 6; i++)
        {
            town.Close(1000, EconomyCause.None, 8, F);
            Assert.Equal(EconomyVerdict.Normal, town.run.Verdict);
        }
        // A real boom, above its ordinary times, still is one.
        town.Close(1100, EconomyCause.GoodHarvest, 8, F);
        Assert.Equal(EconomyVerdict.Boom, town.run.Verdict);
    }

    [Fact]
    public void ATownsTradeIsAveragedOverTwoQuadrums()
    {
        // A weekly run comes 2 or 3 times a quadrum by the calendar alone: 300 or 450 silver against 500 from 50 people.
        var town = new EconomyPlace { key = "t1" };
        var spill = new Dictionary<int, double>();
        double Quadrum(double trade)
        {
            town.now.realGrowth = town.now.ordinaryGrowth = 10;
            town.now.days = 15;
            town.now.blight = 15;
            town.now.trade = trade;
            return town.Turn(50, F, spill);
        }
        // Two game years of two runs a quadrum, so the trend is settled.
        for (int i = 0; i < 8; i++) Assert.Equal(800.0, Quadrum(300), 3);
        // The third run moves the output by half of itself, and is not named as the quadrum's cause.
        Assert.Equal(875.0, Quadrum(450), 3);
        Assert.Equal(EconomyCause.None, town.causes[town.causes.Count - 1]);
        Assert.Equal(875.0, Quadrum(300), 3);
        Assert.Equal(EconomyCause.None, town.causes[town.causes.Count - 1]);
        Assert.Equal(800.0, Quadrum(300), 3);
        Assert.Equal((300.0, 300.0), (town.lastTrade, town.tradeBefore));
        Assert.Equal(0, town.now.days);
        Assert.Equal(EconomyVerdict.Normal, town.run.Verdict);
        // Trade that truly doubles is still named.
        Quadrum(900);
        Assert.Equal(EconomyCause.TradeUp, town.causes[town.causes.Count - 1]);
        // Counted a quadrum at a time, the third run alone is the whole of itself.
        var one = new EconomyFigures { tradeQuadrums = 1 };
        var single = new EconomyPlace { key = "t2" };
        single.now.trade = 300;
        single.Turn(50, one, spill);
        single.now.trade = 450;
        Assert.Equal(950.0, single.Turn(50, one, spill), 3);
    }

    [Fact]
    public void ATownPassesItsGapToItsPartners()
    {
        var town = new EconomyPlace { key = "t1" };
        var spill = new Dictionary<int, double>();
        town.Turn(100, F, spill);
        Assert.Empty(spill);
        town.partners[7] = 200;
        town.now.hits = 4;
        // 1000 by its people, a fifth lost to four hits: 200 below trend, half of it passed to its one partner.
        Assert.Equal(800.0, town.Turn(100, F, spill), 3);
        Assert.Equal(-100.0, spill[7], 3);
        Assert.Equal(100.0, town.partners[7]);
    }

    [Fact]
    public void LeavingAVerdictNeedsTheGapBackHalfway()
    {
        var recession = new VerdictRun(EconomyVerdict.Recession, 0, 0);
        // -3%: above the -4% line but not back halfway (-2%): it stays.
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Step(recession, -0.03, false, F).Verdict);
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Step(recession, -0.01, false, F).Verdict);
        var boom = new VerdictRun(EconomyVerdict.Boom, 0, 0);
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Step(boom, 0.03, false, F).Verdict);
        Assert.Equal(EconomyVerdict.Normal, EconomyRule.Step(boom, 0.02, false, F).Verdict);
        // Out of a recession straight into a boom, where the gap swings that far.
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Step(recession, 0.06, false, F).Verdict);
        // A boom can end in a recession at once.
        Assert.Equal(EconomyVerdict.Recession, EconomyRule.Step(boom, -0.06, true, F).Verdict);
    }

    [Fact]
    public void HardshipFollowsTheGapAndTheFaction()
    {
        Assert.Equal(1f, EconomyRule.Hardship(0, EconomyVerdict.Normal, F), 5);
        Assert.Equal(1.3f, EconomyRule.Hardship(-0.1, EconomyVerdict.Normal, F), 5);
        Assert.Equal(0.85f, EconomyRule.Hardship(0.1, EconomyVerdict.Normal, F), 5);
        Assert.Equal(1.4f, EconomyRule.Hardship(-0.1, EconomyVerdict.Recession, F), 5);
        // Held to 0.7 to 1.5.
        Assert.Equal(1.5f, EconomyRule.Hardship(-0.9, EconomyVerdict.Recession, F), 5);
        Assert.Equal(0.7f, EconomyRule.Hardship(0.9, EconomyVerdict.Boom, F), 5);
        Assert.Equal(1f, EconomyRule.Hardship(double.NaN, EconomyVerdict.Normal, F), 5);
    }

    [Fact]
    public void SpillPassesASmallerShareAndNeverMoreThanTheTrade()
    {
        // 100 below trend, a partner with half its trade, damping a half: 25 less to that partner.
        Assert.Equal(-25.0, EconomyRule.Spill(900, 1000, 0.5, 200, F), 5);
        Assert.Equal(25.0, EconomyRule.Spill(1100, 1000, 0.5, 200, F), 5);
        Assert.Equal(-10.0, EconomyRule.Spill(0, 1000, 1, 10, F), 5);
        Assert.Equal(0.0, EconomyRule.Spill(900, 0, 0.5, 200, F));
        Assert.Equal(0.0, EconomyRule.Spill(900, 1000, 0, 200, F));
    }

    [Fact]
    public void FalloutIsNamedWhereItTookMostOfWhatIsMissing()
    {
        // A tenth of the harvest left for want of sun, and fallout on the fields for ten days of fifteen.
        var q = new EconomyQuadrum { realGrowth = 9, ordinaryGrowth = 10, days = 15, blight = 5, fallout = 10 };
        Assert.Equal(EconomyCause.Fallout, EconomyRule.MainCause(q, 1000, 700, F));
        // A light fall under a season that failed by itself: the season is the cause.
        var cold = new EconomyQuadrum { realGrowth = 3, ordinaryGrowth = 10, days = 15, blight = 14, fallout = 1 };
        Assert.Equal(EconomyCause.PoorHarvest, EconomyRule.MainCause(cold, 1000, 700, F));
        var place = new EconomyPlace { key = "t7" };
        place.now.fallout = 2.625;
        Assert.Equal(2.625, EconomyPlace.Parse(place.ToLine())!.now.fallout, 6);
        // A line from before fallout was kept reads as none.
        Assert.Equal(0, EconomyPlace.Parse("t7|0;0;0|||5;6;7;7;0;0;0")!.now.fallout);
    }

    [Fact]
    public void BesiegedNeedsWarAHitAndQuietRoads()
    {
        Assert.True(EconomyRule.Besieged(true, 3, 12, true, F));
        Assert.True(EconomyRule.Besieged(true, 3, -1, true, F));
        Assert.False(EconomyRule.Besieged(false, 3, 12, true, F));
        Assert.False(EconomyRule.Besieged(true, 11, 12, true, F));
        Assert.False(EconomyRule.Besieged(true, -1, 12, true, F));
        Assert.False(EconomyRule.Besieged(true, 3, 5, true, F));
        Assert.False(EconomyRule.Besieged(true, 3, 12, false, F));
    }

    [Fact]
    public void TheCauseIsTheWeightiestThingThatHappened()
    {
        var q = new EconomyQuadrum { realGrowth = 5, ordinaryGrowth = 10, days = 15, blight = 15 };
        Assert.Equal(EconomyCause.PoorHarvest, EconomyRule.MainCause(q, 1000, 900, F));
        q.hits = 1;
        Assert.Equal(EconomyCause.Hit, EconomyRule.MainCause(q, 1000, 900, F));
        q.nuclear = true;
        Assert.Equal(EconomyCause.Nuclear, EconomyRule.MainCause(q, 1000, 900, F));
        var trade = new EconomyQuadrum { realGrowth = 10, ordinaryGrowth = 10, days = 15, blight = 15, tradeChange = 200 };
        Assert.Equal(EconomyCause.TradeUp, EconomyRule.MainCause(trade, 1000, 1200, F));
        Assert.Equal(EconomyCause.None, EconomyRule.MainCause(new EconomyQuadrum(), 1000, 1000, F));
    }

    [Fact]
    public void APlaceStartsOnItsOwnTrendAndTurnsByItsGap()
    {
        var place = new EconomyPlace { key = "t1" };
        place.Close(1000, EconomyCause.None, 8, F);
        Assert.Equal(EconomyVerdict.Normal, place.run.Verdict);
        Assert.Equal(0.0, place.Gap(F));
        place.Close(900, EconomyCause.PoorHarvest, 8, F);
        Assert.Equal(EconomyVerdict.Recession, place.run.Verdict);
        Assert.Equal(-0.1, place.Gap(F), 5);
        for (int i = 0; i < 10; i++) place.Close(1000, EconomyCause.None, 8, F);
        Assert.Equal(8, place.outputs.Count);
        Assert.Equal(8, place.causes.Count);
        Assert.Equal(8, place.verdicts.Count);
        Assert.Equal(EconomyVerdict.Normal, place.verdicts[7]);
        Assert.Equal(1000.0, place.Trends(F)[7], 5);
        Assert.Equal(EconomyVerdict.Normal, place.run.Verdict);
    }

    [Fact]
    public void ASavedLineReadsBackAsItWas()
    {
        var place = new EconomyPlace { key = "t42", lastHit = 120, lastArrival = 300, heardTo = 7, firstQuadrum = 2, lastTrade = 55.5, tradeBefore = 20 };
        place.Close(1000, EconomyCause.None, 8, F);
        place.Close(850, EconomyCause.Robbed, 8, F);
        place.now.realGrowth = 7.25;
        place.now.ordinaryGrowth = 9;
        place.now.days = 6;
        place.now.blight = 6;
        place.now.pollution = 0.25f;
        place.now.trade = 120;
        place.now.robbed = 30;
        place.now.spill = -12.5;
        place.now.hits = 2;
        place.now.warDays = 4;
        place.now.newOwner = true;
        place.partners[7] = 80;
        place.partners[9] = 0.2;
        string line = place.ToLine();
        EconomyPlace back = EconomyPlace.Parse(line)!;
        Assert.Equal("t42", back.key);
        Assert.Equal(place.run, back.run);
        Assert.Equal(new List<double> { 1000, 850 }, back.outputs);
        Assert.Equal(new List<EconomyCause> { EconomyCause.None, EconomyCause.Robbed }, back.causes);
        Assert.Equal(new List<EconomyVerdict> { EconomyVerdict.Normal, EconomyVerdict.Recession }, back.verdicts);
        // Growth sums keep three places, so loading a game does not round a town's harvest again.
        Assert.Equal(7.25, back.now.realGrowth, 5);
        Assert.Equal(6, back.now.days);
        Assert.Equal(0.25f, back.now.pollution, 5);
        Assert.Equal(-12.5, back.now.spill, 5);
        Assert.Equal(2, back.now.hits);
        Assert.True(back.now.newOwner);
        Assert.False(back.now.nuclear);
        Assert.Equal((120, 300, 7, 2), (back.lastHit, back.lastArrival, back.heardTo, back.firstQuadrum));
        Assert.Equal(55.5, back.lastTrade, 5);
        Assert.Equal(20.0, back.tradeBefore, 5);
        // Partners under half a silver are not kept.
        Assert.Single(back.partners);
        Assert.Equal(80.0, back.partners[7]);
        Assert.True(line.Length < 160, line);
    }

    [Fact]
    public void AShortOrBadLineStillLoads()
    {
        Assert.Null(EconomyPlace.Parse(""));
        Assert.Null(EconomyPlace.Parse("|1"));
        EconomyPlace old = EconomyPlace.Parse("f3|2;1;0|100;90")!;
        Assert.Equal(EconomyVerdict.Recession, old.run.Verdict);
        Assert.Equal(2, old.causes.Count);
        Assert.Equal(-1, old.lastHit);
        Assert.Equal(2, old.verdicts.Count);
        // A line saved before trade was averaged: the last quadrum's trade stands for the one before it.
        EconomyPlace older = EconomyPlace.Parse("t5|0;0;0|100;90|0;0|1;1;15;15;0|10;0;0;40")!;
        Assert.Equal((40.0, 40.0), (older.lastTrade, older.tradeBefore));
    }
}
