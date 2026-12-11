using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A field's soil: where it starts, what is spread on it, what crops take, and what care adds (docs/development/farming-soil.md).</summary>
public class SoilRuleTests
{
    static readonly SoilFigures F = new();
    /// <summary>As the goods' own files hold them.</summary>
    static readonly SoilGood Urea = new() { nitrogen = 0.466 }, Quicklime = new() { lime = 1.78 }, Potash = new() { potassium = 0.566, lime = 0.724 },
        Biosolids = new() { nitrogen = 0.012, slowNitrogen = 0.034, phosphorus = 0.021, potassium = 0.005, carbon = 0.1 };

    static SoilSite Temperate => SoilRule.Site(F, 1200, 10, limestone: false);
    /// <summary>Six rice of 30 grams, at wheat's figures.</summary>
    static SoilNeed Rice => SoilRule.Need(F, 0.18, 23, 3, 4, legume: false);

    [Fact]
    public void DryLandIsAlkalineAndWetLandSour()
    {
        Assert.Equal(7.6, SoilRule.Site(F, 200, 25, false).Ph, 2);
        Assert.Equal(4.5, Temperate.Ph, 2);
        // Where rain and evaporation balance, the step stands half way.
        Assert.Equal((7.6 + 4.5) / 2, SoilRule.Site(F, 589.3, 10, false).Ph, 2);
    }

    [Fact]
    public void LimestoneSweetensWetLandAndNeverPassesWhatLimestoneHolds()
    {
        Assert.Equal(5.4, SoilRule.Site(F, 1200, 10, true).Ph, 2);
        Assert.Equal(7.6, SoilRule.Site(F, 200, 25, true).Ph, 2);
    }

    [Fact]
    public void ColdWetLandHoldsTheMostHumus()
    {
        Assert.True(SoilRule.Site(F, 1200, 0, false).Carbon > Temperate.Carbon);
        Assert.True(Temperate.Carbon > SoilRule.Site(F, 200, 25, false).Carbon);
    }

    [Fact]
    public void AnUntouchedSourFieldGivesWhatThePlainGameGives()
    {
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(1, SoilRule.Shares(F, Temperate, s, Rice).Factor, 6);
        for (int day = 0; day < 600; day++)
        {
            SoilRule.Pass(F, Temperate, s, 1);
            for (int i = 0; i < 10; i++) SoilRule.Cut(F, s, Rice, 100);
        }
        Assert.Equal(1, SoilRule.Shares(F, Temperate, s, Rice).Factor, 3);
    }

    [Fact]
    public void NoNeglectEverTakesAHarvestBelowThePlainGames()
    {
        SoilState s = SoilState.Found(Temperate);
        var random = new Random(4);
        for (int i = 0; i < 3000; i++)
        {
            SoilRule.Pass(F, Temperate, s, random.NextDouble() * 3);
            SoilGood good = new[] { Urea, Quicklime, Potash, Biosolids }[random.Next(4)];
            if (random.Next(20) == 0) SoilRule.Spread(F, s, good, random.NextDouble() * 400);
            SoilRule.Cut(F, s, Rice, 40);
            if (random.Next(60) == 0) SoilRule.Till(F, s, random.Next(2) == 0);
            SoilShares shares = SoilRule.Shares(F, Temperate, s, Rice);
            Assert.InRange(shares.Factor, 1, 1.3 + 1e-9);
            Assert.InRange(s.ph, F.leastPh, F.mostPh);
            Assert.True(s.nitrogen >= -1e-9 && s.nitrogenLeft >= -1e-9 && s.carbon > 0);
        }
    }

    [Fact]
    public void EveryStepOfCareTogetherAddsThreeTenths()
    {
        SoilState s = SoilState.Found(Temperate);
        SoilRule.Till(F, s, deeply: true);
        s.carbon = Temperate.Carbon + 2;
        s.ph = 6.2;
        SoilRule.Spread(F, s, new SoilGood { nitrogen = 1, phosphorus = 1, potassium = 1 }, 50);
        Assert.Equal(1.3, SoilRule.Shares(F, Temperate, s, Rice).Factor, 6);
    }

    [Fact]
    public void RiceWantsTwiceWhatItTakesOfNitrogen()
    {
        Assert.Equal(0.18 * 23 * 2, Rice.Nitrogen, 6);
        // A thousand squares of it are fed by about twenty kilograms of urea.
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(20.4, SoilRule.FeedWanted(F, s, Rice, Urea), 1);
    }

    [Fact]
    public void AFieldCutPlantByPlantFeedsEachPlantAlike()
    {
        SoilState s = SoilState.Found(Temperate);
        SoilRule.Spread(F, s, Urea, 20);
        double first = SoilRule.Met(s, Rice, SoilNutrient.Nitrogen);
        for (int i = 0; i < 99; i++) SoilRule.Cut(F, s, Rice, 100);
        Assert.Equal(first, SoilRule.Met(s, Rice, SoilNutrient.Nitrogen), 6);
        SoilRule.Cut(F, s, Rice, 100);
        // Whole again, and only what the crop did not want is left.
        Assert.Equal(0, s.cut, 6);
        Assert.Equal(20 * 0.466 - Rice.Nitrogen, s.nitrogen, 6);
    }

    [Fact]
    public void WhatIsSpreadHalfWayThroughAHarvestReachesWhatStillStandsAndWhatIsCut()
    {
        SoilState s = SoilState.Found(Temperate);
        for (int i = 0; i < 50; i++) SoilRule.Cut(F, s, Rice, 100);
        SoilRule.Spread(F, s, Urea, 10);
        Assert.Equal(4.66, s.Under(SoilNutrient.Nitrogen), 6);
        Assert.Equal(4.66, s.All(SoilNutrient.Nitrogen), 6);
    }

    [Fact]
    public void RainWashesUreaOutAndHumusHoldsIt()
    {
        SoilState poor = SoilState.Found(Temperate), rich = SoilState.Found(Temperate);
        rich.carbon = 4;
        SoilRule.Spread(F, poor, Urea, 20);
        SoilRule.Spread(F, rich, Urea, 20);
        double before = poor.nitrogen;
        SoilRule.Pass(F, Temperate, poor, 10);
        SoilRule.Pass(F, Temperate, rich, 10);
        Assert.InRange(poor.nitrogen / before, 0.5, 0.8);
        Assert.True(rich.nitrogen > poor.nitrogen * 1.1);
    }

    [Fact]
    public void BiosolidsFeedSlowlyAndLeavePhosphorusAndHumus()
    {
        // What one square takes of them in Dubs Bad Hygiene: ten of 50 grams.
        SoilState s = SoilState.Found(Temperate);
        double carbon = s.carbon;
        SoilRule.Spread(F, s, Biosolids, 500);
        Assert.Equal(6, s.nitrogen, 6);
        Assert.Equal(17, s.slow, 6);
        Assert.Equal(10.5, s.phosphorus, 6);
        Assert.Equal(1, SoilRule.Met(s, Rice, SoilNutrient.Phosphorus));
        Assert.Equal(0.156, s.carbon - carbon, 3);
        SoilRule.Pass(F, Temperate, s, 20);
        Assert.Equal(8.5, s.slow, 6);
        // Still feeding after twenty days, when urea's own would be half gone.
        Assert.True(s.nitrogen > 6);
    }

    [Fact]
    public void FreeingNitrogenInOneStepOrManyComesToNearlyTheSame()
    {
        SoilState once = SoilState.Found(Temperate), daily = SoilState.Found(Temperate);
        SoilRule.Spread(F, once, Biosolids, 500);
        SoilRule.Spread(F, daily, Biosolids, 500);
        SoilRule.Pass(F, Temperate, once, 15);
        for (int i = 0; i < 150; i++) SoilRule.Pass(F, Temperate, daily, 0.1);
        Assert.InRange(once.nitrogen / daily.nitrogen, 0.98, 1.02);
        Assert.InRange(once.ph - daily.ph, -0.03, 0.03);
    }

    [Fact]
    public void UreaSoursAndItsLimeUndoesIt()
    {
        SoilState s = SoilState.Found(Temperate);
        s.ph = 6.2;
        var site = new SoilSite(6.2, Temperate.Carbon, Temperate.Washing);
        SoilRule.Spread(F, s, Urea, 100);
        SoilRule.Pass(F, site, s, 30);
        Assert.True(s.ph < 5.6);
        // 46.6 grams of nitrogen want 84 of limestone: 47 of quicklime.
        SoilRule.Spread(F, s, Quicklime, 46.6 * 1.8 / 1.78);
        SoilRule.Pass(F, site, s, 40);
        Assert.Equal(6.2, s.ph, 1);
    }

    [Fact]
    public void TheLimeWantedBringsTheFieldToWhereItShouldBe()
    {
        SoilState s = SoilState.Found(Temperate);
        double grams = SoilRule.LimeWanted(F, s, Quicklime);
        // About ninety-five grams a square: not quite ten kilograms for a hundred squares.
        Assert.InRange(grams, 80, 110);
        SoilRule.Spread(F, s, Quicklime, grams);
        Assert.Equal(0, SoilRule.LimeWanted(F, s, Quicklime));
        SoilRule.Pass(F, Temperate, s, 20);
        Assert.InRange(s.ph, 6, 6.2);
        Assert.Equal(F.acidityAdds, SoilRule.Shares(F, Temperate, s, Rice).Acidity, 6);
    }

    [Fact]
    public void ThereCanBeTooMuchLime()
    {
        SoilState s = SoilState.Found(Temperate);
        SoilRule.Spread(F, s, Quicklime, 500);
        SoilRule.Pass(F, Temperate, s, 30);
        Assert.Equal(0, SoilRule.PhShare(F, s.ph));
    }

    [Fact]
    public void HumusMakesASoilFirmerBothWays()
    {
        SoilState poor = SoilState.Found(Temperate), rich = SoilState.Found(Temperate);
        rich.carbon = 5;
        Assert.True(SoilRule.LimeWanted(F, rich, Quicklime) > SoilRule.LimeWanted(F, poor, Quicklime) * 1.3);
    }

    [Fact]
    public void PloughingHelpsOneCropAndBurnsHumus()
    {
        SoilState s = SoilState.Found(Temperate);
        double carbon = s.carbon;
        SoilRule.Till(F, s, deeply: true);
        Assert.Equal(carbon * 0.97, s.carbon, 6);
        Assert.Equal(1.04, SoilRule.Shares(F, Temperate, s, Rice).Factor, 6);
        for (int i = 0; i < 100; i++) SoilRule.Cut(F, s, Rice, 100);
        Assert.Equal(1, SoilRule.Shares(F, Temperate, s, Rice).Factor, 6);
    }

    [Fact]
    public void ALegumeNeedsNoNitrogenAndLeavesSome()
    {
        SoilNeed peas = SoilRule.Need(F, 0.2, 35, 4, 8, legume: true);
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(0, SoilRule.FeedWanted(F, s, peas, Urea));
        for (int i = 0; i < 100; i++) SoilRule.Cut(F, s, peas, 100);
        Assert.Equal(3.5, s.nitrogen, 6);
        Assert.InRange(SoilRule.Met(s, Rice, SoilNutrient.Nitrogen), 0.3, 0.6);
    }

    [Fact]
    public void PotashIsSpreadForItsPotassiumAndNotForTheLimeInIt()
    {
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(0, SoilRule.LimeWanted(F, s, Potash));
        Assert.Equal(SoilNutrient.Potassium, SoilRule.MainOf(Potash));
        Assert.Equal(SoilNutrient.Nitrogen, SoilRule.MainOf(Biosolids));
        Assert.True(SoilRule.FeedWanted(F, s, Rice, Potash) > 0);
        SoilRule.Spread(F, s, Potash, SoilRule.FeedWanted(F, s, Rice, Potash));
        Assert.Equal(0, SoilRule.FeedWanted(F, s, Rice, Potash));
    }

    [Fact]
    public void AFieldMadeLargerIsThinnedByTheNewGround()
    {
        SoilState s = SoilState.Found(Temperate);
        SoilRule.Spread(F, s, Urea, 20);
        s.ph = 6.5;
        SoilRule.Grow(Temperate, s, 100, 200);
        Assert.Equal(4.66, s.nitrogen, 6);
        Assert.Equal((6.5 + Temperate.Ph) / 2, s.ph, 6);
        // Smaller: what is left keeps its own.
        SoilRule.Grow(Temperate, s, 200, 50);
        Assert.Equal(4.66, s.nitrogen, 6);
    }

    /// <summary>Wood chips, as Farming's Def gives them: all of them lie as a cover, a twentieth of their weight ends as humus, and each gram takes up a
    /// thousandth of a gram of nitrogen while it rots.</summary>
    static readonly SoilGood Chips = new() { cover = 1, carbon = 0.05, holdsNitrogen = 0.001 };

    [Fact]
    public void ACoverIsSpreadWhenLessThanHalfIsLeftAndBroughtBackToFull()
    {
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(F.coverFull, SoilRule.CoverWanted(F, s, Chips), 6);
        SoilRule.Spread(F, s, Chips, SoilRule.CoverWanted(F, s, Chips));
        Assert.Equal(1, SoilRule.CoverShare(F, s), 6);
        Assert.Equal(0, SoilRule.CoverWanted(F, s, Chips));
        // Nothing that is not a cover is ever spread as one.
        Assert.Equal(0, SoilRule.CoverWanted(F, SoilState.Found(Temperate), Urea));
    }

    [Fact]
    public void ACoverRotsAwayAndGivesItsCarbonAsHumus()
    {
        SoilState s = SoilState.Found(Temperate);
        double carbonBefore = s.carbon;
        SoilRule.Spread(F, s, Chips, F.coverFull);
        // Its carbon is on top, not yet in the soil.
        Assert.Equal(carbonBefore, s.carbon, 9);
        SoilState bare = SoilState.Found(Temperate);
        SoilRule.Pass(F, Temperate, s, F.coverHalfDays);
        SoilRule.Pass(F, Temperate, bare, F.coverHalfDays);
        Assert.Equal(0.5, SoilRule.CoverShare(F, s), 6);
        // Half of its carbon has reached the soil, beside a field that had none.
        double half = Chips.carbon * F.coverFull / 2 / (F.soilKilograms * 1000) * 100;
        Assert.InRange(s.carbon - bare.carbon, half * 0.8, half * 1.001);
        Assert.Equal(Chips.carbon * F.coverFull / 2, s.coverCarbon, 6);
    }

    [Fact]
    public void TheNitrogenACoverTakesIsLentAndComesBack()
    {
        SoilState s = SoilState.Found(Temperate);
        SoilRule.Spread(F, s, Urea, 10);
        double before = s.nitrogen;
        SoilRule.Spread(F, s, Chips, F.coverFull);
        Assert.Equal(before - Chips.holdsNitrogen * F.coverFull, s.nitrogen, 9);
        Assert.Equal(Chips.holdsNitrogen * F.coverFull, s.held, 9);
        // It takes only what is there.
        SoilState bare = SoilState.Found(Temperate);
        SoilRule.Spread(F, bare, Chips, F.coverFull);
        Assert.Equal(0, bare.held, 9);
        Assert.Equal(0, bare.nitrogen, 9);
        // In a dry land nothing washes away, so all of it comes back as the cover rots.
        SoilSite dry = SoilRule.Site(F, 200, 25, false);
        SoilState d = SoilState.Found(dry);
        SoilRule.Spread(F, d, Urea, 10);
        SoilRule.Spread(F, d, Chips, F.coverFull);
        double lent = d.held;
        SoilRule.Pass(F, dry, d, 1000);
        Assert.True(d.held < lent * 0.001);
    }

    [Fact]
    public void ACoverHelpsMostWhereWaterIsShort()
    {
        SoilSite dry = SoilRule.Site(F, 200, 25, false);
        SoilState d = SoilState.Found(dry), w = SoilState.Found(Temperate);
        SoilRule.Spread(F, d, Chips, F.coverFull);
        SoilRule.Spread(F, w, Chips, F.coverFull);
        Assert.Equal(F.coverDryAdds, SoilRule.Shares(F, dry, d, Rice).Cover, 6);
        Assert.Equal(0, SoilRule.Shares(F, Temperate, w, Rice).Cover, 6);
    }

    [Fact]
    public void WithTheSoilRulesOffAFullCoverAddsItsWholeShare()
    {
        SoilState s = SoilState.Found(Temperate);
        Assert.Equal(1, SoilRule.PlainFactor(F, s), 9);
        SoilRule.Spread(F, s, Chips, F.coverFull);
        Assert.Equal(1 + F.coverPlainAdds, SoilRule.PlainFactor(F, s), 6);
    }
}
