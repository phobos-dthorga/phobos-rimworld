using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>A pit's sums (D'thorga Industry 0.12.0; HM370 to HM375 in docs/development/world/open-cut.md).</summary>
public class PitRuleTests
{
    static readonly PitFigures F = new() { field = "PhobosPit_BrownCoal" };

    static readonly PitTile Valley = new(RainMm: 1200, HeightM: 80, Hills: 1, Rocks: true, Field: 0.7, PressField: 0.6);

    // ---- Where it lies ----

    [Fact]
    public void ALowWetValleyOfTheRightRockHoldsASeam()
    {
        Assert.Equal(1.0, PitRule.Country(Valley, F), 9);
        PitSeam seam = PitRule.Seam(Valley, F);
        Assert.True(seam.Any && seam.Presses);
        Assert.InRange(seam.Kilograms, F.leastYears * 60 * F.yearsAtPerDay, F.mostYears * 60 * F.yearsAtPerDay);
    }

    [Theory]
    [InlineData(300, 80, 1, true)]
    [InlineData(1200, 1300, 1, true)]
    [InlineData(1200, 80, 4, true)]
    [InlineData(800, 80, 3, false)]
    public void DryHighMountainousOrWrongRockHoldsNone(double rain, double height, int hills, bool rocks) =>
        Assert.False(PitRule.Seam(Valley with { RainMm = rain, HeightM = height, Hills = hills, Rocks = rocks }, F).Any);

    [Fact]
    public void TheSeedDecidesWhetherThereIsOneHowThickItIsAndWhetherItPresses()
    {
        Assert.False(PitRule.Seam(Valley with { Field = 0.59 }, F).Any);
        Assert.InRange(PitRule.Seam(Valley with { Field = 0.6001 }, F).Kilograms, 8 * 60 * 1500, 8 * 60 * 1500 + 1000);
        Assert.Equal(20 * 60 * 1500.0, PitRule.Seam(Valley with { Field = 0.9 }, F).Kilograms, 0);
        Assert.False(PitRule.Seam(Valley with { PressField = 0.44 }, F).Presses);
    }

    /// <summary>Over a whole world's directions, seams are neither everywhere nor nowhere, and most but not all of them press.</summary>
    [Fact]
    public void SomeLowWetTilesHoldCoalAndMostOfItPresses()
    {
        int looked = 0, seams = 0, press = 0;
        for (int seed = 1; seed <= 4; seed++)
            for (int lat = -60; lat <= 60; lat += 4)
                for (int lon = 0; lon < 360; lon += 6)
                {
                    double la = lat * System.Math.PI / 180, lo = lon * System.Math.PI / 180;
                    float x = (float)(100 * System.Math.Cos(la) * System.Math.Cos(lo)), y = (float)(100 * System.Math.Sin(la)), z = (float)(100 * System.Math.Cos(la) * System.Math.Sin(lo));
                    PitSeam seam = PitRule.Seam(Valley with { Field = OreFieldRule.Value(seed, F.field, x, y, z), PressField = OreFieldRule.Value(seed, F.field + "/press", x, y, z) }, F);
                    looked++;
                    if (!seam.Any) continue;
                    seams++;
                    if (seam.Presses) press++;
                }
        Assert.InRange(seams / (double)looked, 0.05, 0.4);
        Assert.InRange(press / (double)seams, 0.45, 0.9);
    }

    // ---- Digging ----

    [Fact]
    public void FourPeopleByHandDigAboutFourHundredKilogramsADay() => Assert.Equal(400, PitRule.Dig(PitRule.Hands(new[] { new PitCrew(4, 1) }, 0, F), 1, 40000, 1e6, F), 6);

    [Fact]
    public void MachinesHelpEverybodyThereButOnlySoMany()
    {
        // Six people and an excavator that makes digging four times as fast.
        Assert.Equal(24, PitRule.Hands(new[] { new PitCrew(6, 4) }, 0, F), 9);
        // Those who live there gain by it too, up to eight in all.
        Assert.Equal(12 + 8 * 3, PitRule.Hands(new[] { new PitCrew(2, 4) }, 10, F), 9);
        // A second caravan's machines have only those the first left over, the better machines first, in whatever order they came.
        double two = PitRule.Hands(new[] { new PitCrew(5, 2), new PitCrew(5, 4) }, 0, F);
        Assert.Equal(10 + 8 * 3 + 2 * 1, two, 9);
        Assert.Equal(two, PitRule.Hands(new[] { new PitCrew(5, 4), new PitCrew(5, 2) }, 0, F), 9);
    }

    [Fact]
    public void MachinesWithNobodyToRunThemDigNothing() => Assert.Equal(3, PitRule.Hands(new[] { new PitCrew(0, 5) }, 3, F), 9);

    [Fact]
    public void ADayNeverDigsMoreThanThereIsRoomForOrThanIsLeft()
    {
        Assert.Equal(150, PitRule.Dig(10, 1, 150, 1e6, F), 9);
        Assert.Equal(70, PitRule.Dig(10, 1, 40000, 70, F), 9);
        Assert.Equal(600, PitRule.Dig(10, 0.6, 40000, 1e6, F), 6);
        Assert.Equal(0, PitRule.Dig(10, 1, -5, 1e6, F), 9);
    }

    // ---- Its end ----

    [Fact]
    public void TheEndIsToldAYearAhead()
    {
        Assert.False(PitRule.Ending(61_000, 1000, F));
        Assert.True(PitRule.Ending(60_000, 1000, F));
        Assert.False(PitRule.Ending(0, 1000, F));
        Assert.False(PitRule.Ending(10, 0, F));
        Assert.Null(PitRule.DaysLeft(1000, 0));
    }

    // ---- Hands and pay ----

    [Fact]
    public void WholeSharesAreHandedOutAndTheRestIsKept()
    {
        Assert.Equal(new PitShares(4, 5), PitRule.HandOut(65, 4, 15));
        Assert.Equal(new PitShares(2, 10), PitRule.HandOut(40, 4, 15));
        Assert.Equal(new PitShares(0, 14), PitRule.HandOut(14, 4, 15));
        Assert.Equal(new PitShares(4, 7), PitRule.HandOut(7, 4, 0));
        Assert.Equal(new PitShares(0, 100), PitRule.HandOut(100, 0, 15));
    }

    [Fact]
    public void TownsSendSoManyEachAndNeverMoreThanThereIsWorkFor()
    {
        Assert.Equal(0, PitRule.Hireable(0, 4, 12));
        Assert.Equal(8, PitRule.Hireable(2, 4, 12));
        Assert.Equal(12, PitRule.Hireable(9, 4, 12));
    }

    [Fact]
    public void TheMeanFollowsWhatIsDugWithinAQuadrum()
    {
        double mean = 0;
        for (int day = 0; day < 15; day++) mean = PitRule.Lately(mean, 400, day);
        Assert.Equal(400, mean, 6);
        for (int day = 15; day < 45; day++) mean = PitRule.Lately(mean, 0, day);
        Assert.InRange(mean, 0, 60);
    }

    // ---- What stands beside it ----

    [Fact]
    public void APressLeavesTheStationItsDayAndStopsWhenFull()
    {
        // 3,000 kg in the store, 528 of them the station's: the rest is pressed, 2.6 to 1.
        (double used, double made) = PitRule.Press(3000, 528, 3000, 2.6, 20000);
        Assert.Equal(2472, used, 6);
        Assert.Equal(2472 / 2.6, made, 6);
        // No more than it can take in a day, no more than there is room for, and never below nothing.
        Assert.Equal(3000, PitRule.Press(9000, 0, 3000, 2.6, 20000).Used, 6);
        Assert.Equal(26, PitRule.Press(9000, 0, 3000, 2.6, 10).Used, 6);
        Assert.Equal(0, PitRule.Press(400, 528, 3000, 2.6, 20000).Used, 6);
        Assert.Equal(0, PitRule.Press(400, 0, 3000, 2.6, 0).Made, 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(528)]
    [InlineData(40000)]
    public void AStationNeverPromisesMoreThanLastsUntilTomorrow(double store)
    {
        double watts = PitRule.Promise(store, 24000, 22);
        Assert.InRange(watts, 0, 24000);
        Assert.True(PitRule.Burn(watts, 24, 22) <= store + 1e-6);
        // A store that lasts gives all it can.
        if (store >= 528) Assert.Equal(24000, watts, 6);
    }

    [Fact]
    public void WhatIsBurntFollowsWhatIsTaken()
    {
        Assert.Equal(22, PitRule.Burn(1000, 24, 22), 6);
        Assert.Equal(0, PitRule.Burn(-5, 24, 22), 6);
    }

    [Fact]
    public void TheFiguresShippedAreSound()
    {
        Assert.Empty(F.Errors());
        Assert.NotEmpty(new PitFigures().Errors());
        Assert.NotEmpty(new PitFigures { field = "x", rainFull = 1, rainNone = 2 }.Errors().ToList());
    }
}
