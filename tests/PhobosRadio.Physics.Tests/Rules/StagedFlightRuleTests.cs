using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class StagedFlightRuleTests
{
    [Fact]
    public void ASteadySpeedTakesDistanceOverSpeed()
    {
        Assert.Equal(25.0, StagedFlightRule.StepsLeft(0, 4, 0, new[] { 100.0 }, new[] { 0.0 }, 100)!.Value, 9);
        Assert.Equal(10.0, StagedFlightRule.StepsLeft(60, 4, 0, new[] { 100.0 }, new[] { 0.0 }, 100)!.Value, 9);
    }

    [Fact]
    public void FromRestABoostCoversHalfATSquared()
    {
        // From rest at 2 a step², 100 is covered in 10 steps (100 = ½·2·10²).
        Assert.Equal(10.0, StagedFlightRule.StepsLeft(0, 0, 0, new[] { 100.0 }, new[] { 2.0 }, 100)!.Value, 9);
    }

    [Fact]
    public void StagesAreFlownInTurn()
    {
        // A boost to 100 (10 steps, ending at 20 a step), then a coast of 200 more at 20 (10 steps).
        double? left = StagedFlightRule.StepsLeft(0, 0, 0, new[] { 100.0, 300.0 }, new[] { 2.0, 0.0 }, 300);
        Assert.Equal(20.0, left!.Value, 9);
        // Already in the coast, half way along it.
        Assert.Equal(5.0, StagedFlightRule.StepsLeft(200, 20, 1, new[] { 100.0, 300.0 }, new[] { 2.0, 0.0 }, 300)!.Value, 9);
    }

    [Fact]
    public void AFallSpeedsItUpAndABrakeSlowsIt()
    {
        double coast = StagedFlightRule.StepsLeft(0, 10, 0, new[] { 100.0 }, new[] { 0.0 }, 100)!.Value;
        Assert.True(StagedFlightRule.StepsLeft(0, 10, 0, new[] { 100.0 }, new[] { 1.0 }, 100)!.Value < coast);
        Assert.True(StagedFlightRule.StepsLeft(0, 10, 0, new[] { 100.0 }, new[] { -0.1 }, 100)!.Value > coast);
    }

    [Fact]
    public void AFlightThatStopsShortNeverArrives()
    {
        // Braking from 10 at -1 halts after 50: it never covers 100.
        Assert.Null(StagedFlightRule.StepsLeft(0, 10, 0, new[] { 100.0 }, new[] { -1.0 }, 100));
        // At rest with nothing to push it.
        Assert.Null(StagedFlightRule.StepsLeft(0, 0, 0, new[] { 100.0 }, new[] { 0.0 }, 100));
        // Its stages end before its path does.
        Assert.Null(StagedFlightRule.StepsLeft(0, 10, 0, new[] { 50.0 }, new[] { 0.0 }, 100));
    }

    [Fact]
    public void ArrivedIsNoTimeLeft()
    {
        Assert.Equal(0.0, StagedFlightRule.StepsLeft(100, 0, 3, new[] { 100.0 }, new[] { 0.0 }, 100)!.Value, 9);
        Assert.Equal(0.0, StagedFlightRule.TimeToCover(0, 0, 0)!.Value, 9);
    }
}
