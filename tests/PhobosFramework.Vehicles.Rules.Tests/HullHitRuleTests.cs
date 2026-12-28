using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Being hit, inside (SF18 to SF20): where a hit lands, what it reaches, and where the water goes.</summary>
public class HullHitRuleTests
{
    static readonly Dictionary<char, bool> Pieces = new() { ['#'] = false, ['='] = false, ['D'] = true };
    static readonly Dictionary<char, string> Hatches = new() { ['H'] = HullPlanRule.Outside };

    // Three compartments, bow to stern: two answer to the pressure hull, the aft one to the engine.
    static readonly string[] Rows =
    {
        "#####",
        "#...#",
        "#...#",
        "##D##",
        "#...#",
        "#...#",
        "##D##",
        "#.H.#",
        "#####",
    };

    static HullPlan Plan() => HullPlanRule.Parse(Rows, Pieces, Hatches, new HullCompartmentInput[]
    {
        new("bow", "1-3", "1-2", "PressureHull"),
        new("middle", "1-3", "4-5", "PressureHull"),
        new("aft", "1-3", "7-7", "Engine"),
    }, null);

    [Fact]
    public void TheHullOutsideIsStretchedOntoThePlanBowFirst()
    {
        // A 5 by 9 hull outside onto this 5 by 9 plan: her bow (along 8) is row 0, her stern row 8; her port side column 0.
        Assert.Equal((0, 0), HullHitRule.PlanCell(0, 8, 5, 9, 5, 9));
        Assert.Equal((4, 8), HullHitRule.PlanCell(4, 0, 5, 9, 5, 9));
        // Her 9 by 45 hull onto her 23 by 64 plan: amidships lands mid-plan.
        Assert.Equal((11, 32), HullHitRule.PlanCell(4, 22, 9, 45, 23, 64));
    }

    [Fact]
    public void AHitLandsInTheCompartmentItStrikesOfThoseAnsweringToThePart()
    {
        HullPlan plan = HullPlanRule.Parse(Rows, Pieces, Hatches, new HullCompartmentInput[]
        {
            new("bow", "1-3", "1-2", "PressureHull"),
            new("middle", "1-3", "4-5", "PressureHull"),
            new("aft", "1-3", "7-7", "Engine"),
        }, null);
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal("bow", HullHitRule.Landing(plan, "PressureHull", 2, 1)!.Key);
        Assert.Equal("middle", HullHitRule.Landing(plan, "PressureHull", 2, 5)!.Key);
        // A pressure hull hit by the engine room goes to the nearest compartment it answers for; the engine's own lands aft.
        Assert.Equal("middle", HullHitRule.Landing(plan, "PressureHull", 2, 7)!.Key);
        Assert.Equal("aft", HullHitRule.Landing(plan, "Engine", 2, 1)!.Key);
        // Her propeller is over no compartment.
        Assert.Null(HullHitRule.Landing(plan, "Propeller", 2, 7));
    }

    [Fact]
    public void AHitReachesTheFloorRoundWhereItComesIn()
    {
        HullCompartment bow = Plan().Compartments[0];
        // From the wall at the bow's port corner: the corner cell, then those beside it.
        List<(int, int)> reached = HullHitRule.Reached(bow, 0, 0);
        Assert.Equal((1, 1), reached[0]);
        Assert.Contains((2, 1), reached);
        Assert.Contains((1, 2), reached);
        Assert.DoesNotContain((3, 2), reached);
    }

    [Fact]
    public void DeeperIsWorseByTheSquareRoot()
    {
        double at25 = HullHitRule.InflowCubicMetresPerSecond(100, 25);
        double at100 = HullHitRule.InflowCubicMetresPerSecond(100, 100);
        Assert.Equal(2, at100 / at25, 6);
        // A hand-sized hole at 50 m: about 0.19 m³ a second, near 690 tonnes an hour.
        Assert.Equal(0.188, HullHitRule.InflowCubicMetresPerSecond(100, 50), 3);
        Assert.Equal(0, HullHitRule.InflowCubicMetresPerSecond(100, 0));
        Assert.Equal(0, HullHitRule.InflowCubicMetresPerSecond(0, 200));
    }

    [Fact]
    public void AHoleGrowsWithEachHitUpToItsLargest()
    {
        Assert.Equal(100, HullHitRule.Holed(0, 20));
        Assert.Equal(150, HullHitRule.Holed(100, 10));
        Assert.Equal(HullHitRule.LargestHoleCm2, HullHitRule.Holed(9_990, 1_000));
    }

    [Fact]
    public void WaterThroughOpenDoorsSpreadsAndAShutCompartmentKeepsItsOwn()
    {
        double[] volumes = { 10, 10, 20 };
        // Doors open: 8 m³ into the first spreads over all 40, a fifth full each.
        double[] open = HullHitRule.Flood(volumes, new double[3], new[] { false, false, false }, new double[] { 8, 0, 0 });
        Assert.Equal(new[] { 2.0, 2.0, 4.0 }, open);
        // The first shut: it keeps the 8 m³, the others stay dry.
        double[] shut = HullHitRule.Flood(volumes, new double[3], new[] { true, false, false }, new double[] { 8, 0, 0 });
        Assert.Equal(new[] { 8.0, 0.0, 0.0 }, shut);
        // Shut and full: it holds no more than its volume.
        Assert.Equal(10, HullHitRule.Flood(volumes, new double[] { 9, 0, 0 }, new[] { true, false, false }, new double[] { 5, 0, 0 })[0]);
        // The whole boat full: no compartment holds more than its own.
        Assert.Equal(new[] { 10.0, 10.0, 20.0 }, HullHitRule.Flood(volumes, new double[] { 10, 10, 20 }, new[] { false, false, false }, new double[] { 5, 0, 0 }));
    }

    [Fact]
    public void SeaWaterIsHeavy()
    {
        Assert.Equal(1025, HullHitRule.WaterKg(1), 6);
        Assert.Equal(25, HullHitRule.Volume(10), 6);
    }
}
