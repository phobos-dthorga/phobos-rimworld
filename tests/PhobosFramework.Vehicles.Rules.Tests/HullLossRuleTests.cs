using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>How a hull is lost and what is left dry (LS1 to LS7).</summary>
public class HullLossRuleTests
{
    static readonly HullLossFigures F = HullLossRule.Default;

    [Fact]
    public void AHealthyHullLiesWholeOnTheDeepestSeaInTheGame()
    {
        // Test depth 400 m, whole: 600 m, below the game's 500 m of sea (LS2).
        double collapse = HullLossRule.CollapseDepth(DepthLadderRule.HullLimit(400, 1), F.CollapseFactor);
        Assert.Equal(600, collapse, 6);
        Assert.True(HullLossRule.LiesWhole(500, 200, collapse));
    }

    [Fact]
    public void ADamagedHullBreaksUpOnItsWayToADeepFloorOnly()
    {
        double collapse = HullLossRule.CollapseDepth(DepthLadderRule.HullLimit(400, 0.5), F.CollapseFactor);
        Assert.Equal(300, collapse, 6);
        Assert.False(HullLossRule.LiesWhole(450, 200, collapse));
        Assert.True(HullLossRule.LiesWhole(300, 200, collapse));
        // A hull with nothing left holds nowhere below the surface.
        Assert.False(HullLossRule.LiesWhole(30, 18, HullLossRule.CollapseDepth(0, F.CollapseFactor)));
    }

    [Fact]
    public void WithNoFloorKnownSheLiesWhereSheWasLost()
    {
        Assert.Equal(50, HullLossRule.LiesAt(DepthLadderRule.NoFloor, 50));
        Assert.True(HullLossRule.LiesWhole(DepthLadderRule.NoFloor, 50, 100));
        Assert.Equal(200, HullLossRule.LiesAt(200, 50));
    }

    [Fact]
    public void AHullWithNoTestDepthNeverCollapses()
    {
        double collapse = HullLossRule.CollapseDepth(DepthLadderRule.HullLimit(0, 0.1), F.CollapseFactor);
        Assert.True(double.IsPositiveInfinity(collapse));
        Assert.True(HullLossRule.LiesWhole(500, 400, collapse));
    }

    [Theory]
    [InlineData(10_000, false)]
    [InlineData(-1, false)]
    [InlineData(-300_000, false)]
    [InlineData(-300_001, true)]
    public void BlownTanksBringHerUpToTheirMargin(double spare, bool lost) => Assert.Equal(lost, HullLossRule.TooHeavyToBlow(spare, 150_000, 2));

    [Fact]
    public void HoursAfloatFallWithHealthAndOpenCompartments()
    {
        Assert.Equal(5, HullLossRule.HoursAfloat(F, 1, 12, 0), 6);
        Assert.Equal(2, HullLossRule.HoursAfloat(F, 0, 12, 0), 6);
        Assert.Equal(2.5, HullLossRule.HoursAfloat(F, 1, 12, 6), 6);
        Assert.Equal(HullLossRule.LeastHoursAfloat, HullLossRule.HoursAfloat(F, 0, 12, 12), 6);
        Assert.Equal(5, HullLossRule.HoursAfloat(F, 1, 0, 0), 6);
    }

    [Fact]
    public void AShutDoorKeepsTheSeaFromTheRest()
    {
        // The bow is holed and shut: only the bow floods. Her plant room is a room of its own.
        var shut = new List<CompartmentState>
        {
            new("deck", 100, 5, 260, Shut: true), new("deck", 0, 0, 260, Shut: false), new("deck", 0, 0, 260, Shut: true), new("plant", 0, 0, 480, Shut: false),
        };
        Assert.Equal(new[] { true, false, false, false }, HullLossRule.Flooded(shut, brokeUp: false));
    }

    [Fact]
    public void ThroughOpenDoorsAHoleFloodsEveryOpenCompartmentOfItsRoom()
    {
        var open = new List<CompartmentState>
        {
            new("deck", 100, 5, 260, Shut: false), new("deck", 0, 0, 260, Shut: false), new("deck", 0, 0, 260, Shut: true), new("plant", 0, 0, 480, Shut: false),
        };
        Assert.Equal(new[] { true, true, false, false }, HullLossRule.Flooded(open, brokeUp: false));
    }

    [Fact]
    public void HalfFullIsFloodedAndADropIsNot()
    {
        var water = new List<CompartmentState> { new("deck", 0, 130, 260, Shut: true), new("deck", 0, 10, 260, Shut: true) };
        Assert.Equal(new[] { true, false }, HullLossRule.Flooded(water, brokeUp: false));
    }

    [Fact]
    public void BrokenUpNothingIsDry()
    {
        var any = new List<CompartmentState> { new("deck", 0, 0, 260, Shut: true), new("plant", 0, 0, 480, Shut: true) };
        Assert.Equal(new[] { true, true }, HullLossRule.Flooded(any, brokeUp: true));
    }

    [Fact]
    public void SheIsShallowerAsSheRises()
    {
        Assert.Equal(200, HullLossRule.DepthBetween(200, 0, 0));
        Assert.Equal(50, HullLossRule.DepthBetween(200, 0, 0.75));
        Assert.Equal(0, HullLossRule.DepthBetween(200, 0, 1.4));
    }
}
