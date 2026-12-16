using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DepthLadderRuleTests
{
    // The record's strategic ladder (SF2, authored): surfaced, periscope depth 18 m, launch depth 50 m, deep 200 m; test depth 400 m.
    static readonly LadderRung[] Patrol =
    {
        new(0, hidden: false, masts: true),
        new(18, hidden: true, masts: true),
        new(50, hidden: true, launch: true),
        new(200, hidden: true),
    };

    static readonly LadderRung[] TwoRungs = { new(0, hidden: false), new(10, hidden: true) };

    [Fact]
    public void SeaDepthIsTheElevationsSize() => Assert.Equal(320, DepthLadderRule.FloorFromElevation(-320));

    [Fact]
    public void LandHasNoDepth() => Assert.Equal(0, DepthLadderRule.FloorFromElevation(150));

    [Fact]
    public void ACoastTakesItsDeepestNeighbouringSea() => Assert.Equal(120, DepthLadderRule.CoastFloor(new[] { 12.0, 120.0, 40.0 }, 30));

    [Fact]
    public void InlandWithNoSeaBesideItTakesTheLakeFigure() => Assert.Equal(30, DepthLadderRule.CoastFloor(System.Array.Empty<double>(), 30));

    [Fact]
    public void ADamagedHullHasAShorterLadder() => Assert.Equal(200, DepthLadderRule.HullLimit(400, 0.5));

    [Fact]
    public void NoTestDepthMeansNoLimitOfItsOwn() => Assert.True(double.IsPositiveInfinity(DepthLadderRule.HullLimit(0, 0.1)));

    [Fact]
    public void TheSurfaceIsAlwaysUsable() => Assert.True(DepthLadderRule.Usable(0, 0, 20, 0));

    [Fact]
    public void ARungNeedsTheKeelClearanceBelowIt()
    {
        Assert.True(DepthLadderRule.Usable(200, 220, 20, 400));
        Assert.False(DepthLadderRule.Usable(200, 219, 20, 400));
    }

    [Fact]
    public void TheFloorIsNamedBeforeTheHull() => Assert.Equal(RungBar.Floor, DepthLadderRule.Bar(200, 100, 20, 50));

    [Fact]
    public void TheHullIsNamedWhenTheSeaIsDeepEnough() => Assert.Equal(RungBar.Hull, DepthLadderRule.Bar(200, 500, 20, 150));

    [Fact]
    public void ShallowSeaAllowsOnlyTheUpperRungs() => Assert.Equal(2, DepthLadderRule.DeepestUsable(Patrol, 100, 20, 400));

    [Fact]
    public void DeepSeaAllowsTheWorkingDepth() => Assert.Equal(3, DepthLadderRule.DeepestUsable(Patrol, 480, 20, 400));

    [Fact]
    public void AHullIsHeldToTheDeepestRungShallowerThanItWants()
    {
        Assert.Equal(2, DepthLadderRule.HeldTo(Patrol, 3, 480, 20, 120));
        Assert.Equal(0, DepthLadderRule.HeldTo(Patrol, 3, 30, 20, 400));
    }

    [Fact]
    public void AMoveTakesItsMetresOverTheRate() => Assert.Equal(75, DepthLadderRule.MoveSeconds(50, 200, 2), 6);

    [Fact]
    public void AnOlderHullsDivingTimeBecomesARate() => Assert.Equal(10.0 / 15, DepthLadderRule.RateFor(10, 15), 6);

    [Fact]
    public void TheTwoRungDefaultHidesAsBefore()
    {
        // Diving and surfacing were never hidden; under was.
        Assert.False(DepthLadderRule.Hidden(TwoRungs[0], TwoRungs[1], moving: true));
        Assert.False(DepthLadderRule.Hidden(TwoRungs[1], TwoRungs[0], moving: true));
        Assert.True(DepthLadderRule.Hidden(TwoRungs[1], TwoRungs[1], moving: false));
        Assert.False(DepthLadderRule.Hidden(TwoRungs[0], TwoRungs[0], moving: false));
    }

    [Fact]
    public void MovingBetweenTwoHiddenRungsStaysHidden() => Assert.True(DepthLadderRule.Hidden(Patrol[2], Patrol[3], moving: true));

    [Fact]
    public void MovingBetweenRungsUnderTheSurfaceIsUnder()
    {
        Assert.True(DepthLadderRule.Under(Patrol[1], Patrol[3], moving: true));
        Assert.False(DepthLadderRule.Under(Patrol[0], Patrol[1], moving: true));
    }

    [Fact]
    public void TheBottomIsInReachOnlyWithinTheLimit()
    {
        Assert.True(DepthLadderRule.BottomInReach(300, 400));
        Assert.False(DepthLadderRule.BottomInReach(480, 400));
        Assert.False(DepthLadderRule.BottomInReach(DepthLadderRule.NoFloor, 400));
    }

    [Fact]
    public void AStepStaysOnTheLadder()
    {
        Assert.Equal(0, DepthLadderRule.Step(0, -1, 4));
        Assert.Equal(3, DepthLadderRule.Step(3, 1, 4));
        Assert.Equal(2, DepthLadderRule.Step(1, 1, 4));
    }
}
