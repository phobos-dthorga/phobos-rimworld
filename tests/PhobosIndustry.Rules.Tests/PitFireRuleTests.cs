using System.Linq;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

public class PitFireRuleTests
{
    static readonly PitFireFigures F = new();

    static double After(int days, double hottest, double rain, double from = 0)
    {
        double dry = from;
        for (int day = 0; day < days; day++) dry = PitFireRule.Dry(dry, hottest, rain, F);
        return dry;
    }

    [Fact]
    public void AMildSummerNeverLightsIt()
    {
        // A whole summer whose days reach 27 degrees, in country with 900 mm of rain.
        Assert.False(PitFireRule.Warns(After(30, 27, 900), 1.0, F));
    }

    [Fact]
    public void WeeksOfHeatDoAndItIsSaidWellBefore()
    {
        int warned = Enumerable.Range(1, 60).First(day => PitFireRule.Warns(After(day, 34, 900), 1.0, F)), caught = Enumerable.Range(1, 60).First(day => PitFireRule.Catches(After(day, 34, 900), 1.0, F));
        Assert.InRange(warned, 5, 12);
        Assert.InRange(caught - warned, 5, 20);
    }

    [Fact]
    public void VeryWetCountryDoesNotCatch() => Assert.False(PitFireRule.Catches(After(240, 34, 2200), 1.0, F));

    [Fact]
    public void ACoolSpellTakesTheDangerAway() => Assert.Equal(0, After(20, 12, 900, from: 9), 6);

    [Fact]
    public void CoveredFacesNeverCatchAndBarerOnesCatchSooner()
    {
        Assert.Null(PitFireRule.CatchesAt(0.29, F));
        Assert.False(PitFireRule.Catches(1000, 0.29, F));
        Assert.Equal(15, PitFireRule.CatchesAt(F.leastBare, F)!.Value, 3);
        Assert.Equal(10, PitFireRule.CatchesAt(1, F)!.Value, 3);
    }

    [Fact]
    public void CoveringAllTheTimeKeepsUpWithTheDigging()
    {
        // Eight people for two years at 100 kg a day each.
        double open = 0;
        for (int day = 0; day < 120; day++)
        {
            double part = PitFireRule.Covering(PitCover.Always, open, 0, 8, false, F);
            Assert.InRange(part, 0, F.coverShare);
            open = PitFireRule.Open(open, 8 * (1 - part) * 100, 8 * part, F);
        }
        Assert.InRange(PitFireRule.Bare(open, F), 0, 0.02);
    }

    [Fact]
    public void WhenItIsDryEverybodyCoversUntilItIsSafe()
    {
        Assert.Equal(0, PitFireRule.Covering(PitCover.WhenDry, 60000, 4.9, 8, false, F));
        Assert.Equal(1, PitFireRule.Covering(PitCover.WhenDry, 60000, 5, 8, false, F));
        Assert.Equal(0, PitFireRule.Covering(PitCover.WhenDry, 29000, 9, 8, false, F));
        Assert.Equal(0, PitFireRule.Covering(PitCover.Never, 60000, 9, 8, true, F));
        // With nothing else to do they cover anyway.
        Assert.Equal(1, PitFireRule.Covering(PitCover.WhenDry, 60000, 0, 8, true, F));
    }

    [Fact]
    public void AWarnedPitWithHandsIsSafeInTime()
    {
        // Half bare, eight people, and heat that would light it.
        double open = 75000, dry = 0;
        for (int day = 0; day < 60; day++)
        {
            dry = PitFireRule.Dry(dry, 34, 900, F);
            Assert.False(PitFireRule.Catches(dry, PitFireRule.Bare(open, F), F));
            open = PitFireRule.Open(open, 0, 8 * PitFireRule.Covering(PitCover.WhenDry, open, dry, 8, false, F), F);
        }
    }

    [Fact]
    public void ItBurnsForTwentyToSixtyDaysAndWaterHalvesIt()
    {
        double Days(double bare, double hands, bool water) => PitFireRule.Lasts(bare, F) / PitFireRule.Fought(hands, water, F);
        Assert.Equal(60, Days(1, 0, false), 3);
        Assert.Equal(20, Days(F.leastBare, 12, false), 3);
        Assert.Equal(Days(0.7, 5, false) / 2, Days(0.7, 5, true), 3);
        Assert.Equal(Days(0.7, 12, false), Days(0.7, 90, false), 3);
    }

    [Fact]
    public void TheSmokeGoesDownwind()
    {
        Assert.True(PitFireRule.InSmoke(8, 40, F));
        Assert.False(PitFireRule.InSmoke(8, 90, F));
        Assert.False(PitFireRule.InSmoke(9, 0, F));
        Assert.True(PitFireRule.InSmoke(2, 180, F));
    }

    [Fact]
    public void TownsMindAtOnceAndAgainEachQuadrum()
    {
        Assert.Equal(new[] { (2, 3), (17, 5), (32, 5), (47, 5) }, Enumerable.Range(0, 60).Select(day => (day, PitFireRule.Minds(day, F))).Where(one => one.Item2 > 0));
        Assert.Equal(160, PitFireRule.Silver(8, F));
        Assert.Equal(PitFireRule.Medicine(8, false, F) / 2, PitFireRule.Medicine(8, true, F), 6);
    }

    [Fact]
    public void TheFiguresShippedAreSound()
    {
        Assert.Empty(F.Errors());
        Assert.Equal(6, new PitFireFigures { bareAll = 0, hotC = 0, leastBare = 0, leastDays = 0, harvestLost = 2, silverEach = 0 }.Errors().Count());
    }
}
