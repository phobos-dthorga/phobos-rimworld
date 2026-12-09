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
        Assert.Equal(1f, EconomyRule.HarvestShare(10, 10, 1f, 0f, F), 5);
        Assert.Equal(0.5f, EconomyRule.HarvestShare(5, 10, 1f, 0f, F), 5);
        // A blight and pollution both lower it; the worst pollution halves it.
        Assert.Equal(0.25f, EconomyRule.HarvestShare(10, 10, 0.5f, 1f, F), 5);
        // Nothing grows there in an ordinary quadrum: no harvest to fail.
        Assert.Equal(1f, EconomyRule.HarvestShare(0, 0, 1f, 0f, F));
        // Held to its span.
        Assert.Equal(1.5f, EconomyRule.HarvestShare(30, 10, 1f, 0f, F));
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
    public void ABoomNeedsTwoHighQuadrums()
    {
        var normal = new VerdictRun(EconomyVerdict.Normal, 0, 0);
        VerdictRun once = EconomyRule.Step(normal, 0.06, false, F);
        Assert.Equal(EconomyVerdict.Normal, once.Verdict);
        Assert.Equal(EconomyVerdict.Boom, EconomyRule.Step(once, 0.06, false, F).Verdict);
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
        var place = new EconomyPlace { key = "t42", lastHit = 120, lastArrival = 300, heardTo = 7, firstQuadrum = 2, lastTrade = 55.5 };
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
        Assert.Equal(7.3, back.now.realGrowth, 5);
        Assert.Equal(6, back.now.days);
        Assert.Equal(0.25f, back.now.pollution, 5);
        Assert.Equal(-12.5, back.now.spill, 5);
        Assert.Equal(2, back.now.hits);
        Assert.True(back.now.newOwner);
        Assert.False(back.now.nuclear);
        Assert.Equal((120, 300, 7, 2), (back.lastHit, back.lastArrival, back.heardTo, back.firstQuadrum));
        Assert.Equal(55.5, back.lastTrade, 5);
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
    }
}
