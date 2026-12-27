using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WorldRangeRuleTests
{
    // docs/development/vehicle-f35b-stores.md, "Cases for the rules' tests": the F-35B's constant, her 14,700 kg and 150 of pilot and kit.
    const double Constant = 6078, Dry = 14850, Margin = 1.15, Tank = 6125;

    // Stores kg, their loss, kg let go, the loss left on the way back; fuel, distance; then the table's reach, home released, home with them, least fuel.
    [Theory]
    [InlineData(0, 0, 0, 0, 6125, 600, 890, 17217, 17217, 3875)]
    [InlineData(1240, 0, 920, 0, 6125, 600, 833, 17401, 18235, 4250)]
    [InlineData(1240, 0, 920, 0, 6125, 90, 833, 20660, 21567, 625)]
    [InlineData(1240, 0, 920, 0, 2210, 300, 337, 15704, 16580, 2000)]
    [InlineData(580, 0.06, 460, 0.03, 6125, 600, 814, 17121, 17485, 4375)]
    [InlineData(480, 0.12, 0, 0.12, 6125, 600, 774, 17199, 17199, 4625)]
    [InlineData(1860, 0.24, 1380, 0.12, 6125, 600, 651, 16854, 17876, 5625)]
    [InlineData(3690, 0.32, 2300, 0.20, 6125, 450, 560, 18362, 20286, 4875)]
    [InlineData(6010, 0.36, 4620, 0.20, 6125, 450, 491, 18099, 22063, 5625)]
    public void EveryCaseOfTheRecordsTable(double stores, double loss, double released, double lossBack, double fuel, double km,
        double reach, double homeReleased, double homeWith, double least)
    {
        double weight = Dry + stores + fuel;
        Assert.Equal(reach, WorldRangeRule.OutAndBack(weight, fuel, Constant, loss, Margin), 0);
        Assert.InRange(WorldRangeRule.HomeKg(weight, km, Constant, loss, released, lossBack), homeReleased - 1, homeReleased + 1);
        Assert.InRange(WorldRangeRule.HomeKg(weight, km, Constant, loss), homeWith - 1, homeWith + 1);
        Assert.Equal(least, WorldRangeRule.LeastFuel(Dry + stores, km, Constant, loss, Margin, Tank));
    }

    [Fact]
    public void TooFarForAFullTankHasNoLeastFuel()
    {
        Assert.True(double.IsNaN(WorldRangeRule.LeastFuel(Dry, 900, Constant, 0, Margin, Tank)));
        Assert.Equal(0, WorldRangeRule.LeastFuel(Dry, 0, Constant, 0, Margin, Tank));
    }

    [Fact]
    public void BurntTickByTickAtTheWeightOfTheMomentIsTheWholeSum()
    {
        // As the game spends it: a small step at a time, at a factor worked out from what she weighs then.
        const double kgPerUnit = 3.441, unitsPerTile = 30, tiles = 20, steps = 20000;
        double weight = Dry + Tank, burnt = 0;
        for (int i = 0; i < steps; i++)
            burnt += tiles / steps * unitsPerTile * WorldRangeRule.FuelFactor(weight - burnt, 0.06, Constant, kgPerUnit, unitsPerTile) * kgPerUnit;
        Assert.InRange(burnt, WorldRangeRule.Burnt(weight, 600, Constant, 0.06) - 1, WorldRangeRule.Burnt(weight, 600, Constant, 0.06) + 1);
    }

    [Fact]
    public void AStraightLineAnswerIsPutRightBothWays()
    {
        double weight = Dry + Tank, straight = weight * 600 / Constant;
        Assert.Equal(WorldRangeRule.Burnt(weight, 600, Constant), WorldRangeRule.Falling(weight, straight), 6);
        double straightReach = Tank / weight * Constant;
        Assert.Equal(WorldRangeRule.Reach(weight, Tank, Constant), straightReach * WorldRangeRule.Further(weight, Tank), 6);
    }

    [Fact]
    public void NothingToWorkWithChangesNothing()
    {
        Assert.Equal(1, WorldRangeRule.FuelFactor(0, 0, Constant, 3, 30));
        Assert.Equal(1, WorldRangeRule.FuelFactor(20000, 0, 0, 3, 30));
        Assert.Equal(1, WorldRangeRule.Further(0, 0));
        Assert.Equal(0, WorldRangeRule.Falling(20000, 0));
        Assert.Equal(0, WorldRangeRule.Reach(20000, 0, Constant));
    }
}
