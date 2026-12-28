using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class HullPlanRuleTests
{
    // # her wall, = a bulkhead, D a watertight door, T a tube; H the hatch to her berth, P the trunk to another room.
    static readonly Dictionary<char, bool> Pieces = new() { ['#'] = false, ['='] = false, ['D'] = true, ['T'] = false };
    static readonly Dictionary<char, string> Hatches = new() { ['H'] = HullPlanRule.Outside, ['P'] = "plant" };

    // Two compartments, bow and stern, joined by a door; the hatch aft, the trunk forward.
    static readonly string[] Small =
    {
        "#####",
        "#TP.#",
        "#...#",
        "##D##",
        "#...#",
        "#.H.#",
        "#####",
    };

    static readonly HullCompartmentInput[] SmallCompartments =
    {
        new("bow", "1-3", "1-2", "PressureHull"),
        new("stern", "1-3", "4-5", "Engine"),
    };

    static HullPlan Read(string[] rows, IReadOnlyList<HullCompartmentInput>? compartments = null, IReadOnlyList<HullPlaceInput>? places = null) =>
        HullPlanRule.Parse(rows, Pieces, Hatches, compartments ?? SmallCompartments, places);

    [Fact]
    public void ASoundPlanReadsWithItsCompartmentsHatchesAndDoors()
    {
        HullPlan plan = Read(Small);
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(5, plan.Width);
        Assert.Equal(7, plan.Length);
        Assert.Equal(9, plan.FloorCells);
        Assert.Equal((2, 5), plan.Hatches[HullPlanRule.Outside]);
        Assert.Equal((2, 1), plan.Hatches["plant"]);
        HullCompartment bow = plan.Compartments[0];
        Assert.Equal(4, bow.Floor.Count);
        // The bow's ways: the trunk and the door.
        Assert.Contains((2, 1), bow.Ways);
        Assert.Contains((2, 3), bow.Ways);
        Assert.Equal("Engine", plan.CompartmentAt(1, 4)!.OutsidePart);
    }

    [Fact]
    public void AMarkTheDefNamesNotIsAProblem()
    {
        string[] rows = (string[])Small.Clone();
        rows[4] = "#.X.#";
        Assert.Contains(Read(rows).Problems, p => p.Contains("'X'"));
    }

    [Fact]
    public void RowsOfDifferentWidthsAreAProblem()
    {
        string[] rows = (string[])Small.Clone();
        rows[2] = "#...##";
        Assert.Contains(Read(rows).Problems, p => p.Contains("row 3 is 6 wide"));
    }

    [Fact]
    public void AHatchMustStandOnce()
    {
        string[] rows = (string[])Small.Clone();
        rows[4] = "#.H.#";
        Assert.Contains(Read(rows).Problems, p => p.Contains("2 times"));
        rows[4] = "#...#";
        rows[5] = "#...#";
        Assert.Contains(Read(rows).Problems, p => p.Contains("0 times"));
    }

    [Fact]
    public void FloorInNoCompartmentIsAProblem()
    {
        HullPlan plan = Read(Small, new[] { new HullCompartmentInput("bow", "1-3", "1-2", "PressureHull") });
        Assert.Contains(plan.Problems, p => p.Contains("in no compartment"));
    }

    [Fact]
    public void CompartmentsMayNotLieOverEachOther()
    {
        HullPlan plan = Read(Small, new[] { new HullCompartmentInput("a", "1-3", "1-4", ""), new HullCompartmentInput("b", "1-3", "4-5", "") });
        Assert.Contains(plan.Problems, p => p.Contains("lies over"));
    }

    [Fact]
    public void ACompartmentOffThePlanIsAProblem()
    {
        HullPlan plan = Read(Small, new[] { new HullCompartmentInput("a", "1-9", "1-5", "") });
        Assert.Contains(plan.Problems, p => p.Contains("runs off the plan"));
    }

    [Fact]
    public void FloorBehindAWallWithNoDoorCannotBeWalkedTo()
    {
        string[] rows = (string[])Small.Clone();
        rows[3] = "#####";
        HullPlan plan = Read(rows);
        Assert.Contains(plan.Problems, p => p.Contains("nobody can walk to"));
    }

    [Fact]
    public void ACompartmentWithNoDoorOrHatchIsAProblem()
    {
        // The trunk moved into the wall: the bow keeps its door, so make the door a wall too and give the bow no hatch.
        string[] rows =
        {
            "#####",
            "#...#",
            "#####",
            "#.H.#",
            "#.P.#",
            "#####",
        };
        HullPlan plan = Read(rows, new[] { new HullCompartmentInput("bow", "1-3", "1", ""), new HullCompartmentInput("stern", "1-3", "3-4", "") });
        Assert.Contains(plan.Problems, p => p.Contains("'bow' has no door or hatch"));
    }

    [Fact]
    public void PlacesAreReadAsAdvice()
    {
        HullPlan plan = Read(Small, places: new[] { new HullPlaceInput("crew berths", HullPlaceKind.Living, "1-3", "4-5") });
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(HullPlaceKind.Living, plan.Places[0].Kind);
        Assert.Equal(6, plan.Places[0].Span.Cells);
    }

    [Theory]
    [InlineData("1-7", true, 1, 7)]
    [InlineData("4", true, 4, 4)]
    [InlineData(" 2 - 3 ", true, 2, 3)]
    [InlineData("7-1", false, 7, 1)]
    [InlineData("", false, -1, -1)]
    [InlineData("a-b", false, -1, -1)]
    public void SpansReadAsFirstAndLast(string text, bool ok, int from, int to)
    {
        Assert.Equal(ok, HullPlanRule.TryRange(text, out int f, out int t));
        if (ok) Assert.Equal((from, to), (f, t));
    }

    // Her plan is 64 rows inside a hull 45 cells long: her bow row answers to her hull's bow cell, her last row to its stern.
    [Theory]
    [InlineData(0, 44)]
    [InlineData(63, 0)]
    [InlineData(31, 22)]
    public void APlanRowAnswersToACellOfTheHullOutside(int row, int cell) => Assert.Equal(cell, HullPlanRule.OutsideCell(row, 64, 45));
}

public class HullBudgetRuleTests
{
    static readonly HullBudgetFigures Hull = new(LiftKg: 100_000, TrimReachKgCells: 200_000, ListReachKgCells: 50_000, CoolingWatts: 100_000,
        AirServesPeople: 4, HullQuietDecibels: 30);

    static HullLoad Load(IReadOnlyList<HullMass> masses, double made = 0, double drawn = 0, int breathers = 0, double air = 0, double[]? noise = null, double sea = 4) =>
        new(masses, made, drawn, air, breathers, noise ?? new double[0], sea);

    [Fact]
    public void AnEvenLoadWithinHerLiftDivesFreely()
    {
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new[] { new HullMass(20_000, 5, 0), new HullMass(20_000, -5, 0) }));
        Assert.Equal(40_000, b.MassKg);
        Assert.Equal(0, b.TrimMomentKgCells);
        Assert.Equal(HullDive.Free, b.Dive);
    }

    [Fact]
    public void TooHeavyCannotDive() =>
        Assert.Equal(HullDive.TooHeavy, HullBudgetRule.Work(Hull, Load(new[] { new HullMass(120_000, 0, 0) })).Dive);

    // A heavy workshop in the bow tips her (SH20): 30 t, 10 cells forward, against a reach of 200 t-cells.
    [Fact]
    public void AHeavyBowCannotDiveLevel()
    {
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new[] { new HullMass(30_000, 10, 0) }));
        Assert.Equal(300_000, b.TrimMomentKgCells);
        Assert.Equal(HullDive.NotLevelTrim, b.Dive);
    }

    // A galley and a store both in the port hull heel her to port (SH29); the moment keeps its side.
    [Fact]
    public void BothHeavyInThePortHullHeelsHer()
    {
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new[] { new HullMass(5_000, 0, -6), new HullMass(5_000, 2, -6) }));
        Assert.Equal(-60_000, b.ListMomentKgCells);
        Assert.Equal(HullDive.NotLevelList, b.Dive);
    }

    [Fact]
    public void NearALimitSheDivesSlower() =>
        Assert.Equal(HullDive.Slow, HullBudgetRule.Work(Hull, Load(new[] { new HullMass(90_000, 0, 0) })).Dive);

    [Fact]
    public void WeightIsAskedBeforeTrimAndList() =>
        Assert.Equal(HullDive.TooHeavy, HullBudgetRule.DiveBy(1.2, 3, 3));

    [Fact]
    public void EveryWattDrawnIsHeatAboard()
    {
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new HullMass[0], drawn: 40_000));
        Assert.Equal(40_000, b.HeatWatts);
        Assert.Equal(0.4, b.CoolingShare, 6);
        Assert.Equal(1.0, b.PlantHeldShare, 6);
    }

    [Fact]
    public void HerPlantGivesTwiceWhatItMakesAsHeatAndIsHeldBackPastHerCooling()
    {
        // 50,000 W made at a third efficient is 100,000 W of heat besides; with 40,000 W drawn her 100,000 W of cooling has 60,000 W to spare.
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new HullMass[0], made: 50_000, drawn: 40_000));
        Assert.Equal(140_000, b.HeatWatts, 6);
        Assert.Equal(0.8, b.PowerShare, 6);
        Assert.Equal(1.4, b.CoolingShare, 6);
        Assert.Equal(0.6, b.PlantHeldShare, 6);
        Assert.Equal(1.0, HullBudgetRule.PlantHeldShare(250_000, 40_000, 50_000), 6);
        Assert.Equal(0.0, HullBudgetRule.PlantHeldShare(30_000, 40_000, 50_000), 6);
    }

    [Theory]
    [InlineData(-2, 100_000)]
    [InlineData(4, 100_000)]
    [InlineData(17, 80_000)]
    [InlineData(30, 60_000)]
    [InlineData(40, 60_000)]
    public void HerExchangersTakeLessInWarmSeas(double seaC, double watts) => Assert.Equal(watts, HullBudgetRule.CoolingInSea(100_000, seaC), 6);

    [Fact]
    public void AirCountsHerOwnAndHerMachines()
    {
        HullBudgets b = HullBudgetRule.Work(Hull, Load(new HullMass[0], breathers: 9, air: 6));
        Assert.Equal(10, b.AirServesPeople);
        Assert.Equal(9, b.Breathers);
    }

    // Two machines of 80 dB together are 83 dB (energies add), less her hull's 30 dB of quiet.
    [Fact]
    public void NoiseAddsAsEnergyLessHerQuiet()
    {
        Assert.Equal(53.0103, HullBudgetRule.Noise(new double[] { 80, 80 }, 30), 3);
        Assert.Equal(0, HullBudgetRule.Noise(new double[0], 30));
    }

    [Fact]
    public void ALimitOfNoneIsOverByAnyLoad()
    {
        Assert.True(double.IsPositiveInfinity(HullBudgetRule.Share(1, 0)));
        Assert.Equal(0, HullBudgetRule.Share(0, 0));
    }
}
