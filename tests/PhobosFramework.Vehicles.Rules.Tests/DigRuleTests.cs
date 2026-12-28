using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class DigRuleTests
{
    [Fact]
    public void AMachineDigsAtABuildersRateTimesItsGround()
    {
        // One tick, rate 1, an ordinary hand, full power and a sharp tool: exactly what a builder adds.
        Assert.Equal(DigRule.BuilderWorkPerTick, DigRule.Work(1, 1, 1, 1, 1), 9);
        // A bucket in soil (12) for 60 ticks: twelve builders' worth.
        Assert.Equal(1.7 * 60 * 12, DigRule.Work(60, 12, 1, 1, 1), 9);
        // Half power, half sharp: a quarter.
        Assert.Equal(1.7 * 60 * 12 * 0.25, DigRule.Work(60, 12, 1, 0.5, 0.5), 9);
        // More than full power or sharpness never digs faster.
        Assert.Equal(DigRule.Work(60, 12, 1, 1, 1), DigRule.Work(60, 12, 1, 3, 2), 9);
    }

    [Fact]
    public void NoTicksRatePaceOrPowerIsNoWork()
    {
        Assert.Equal(0, DigRule.Work(0, 12, 1, 1, 1));
        Assert.Equal(0, DigRule.Work(60, 0, 1, 1, 1));
        Assert.Equal(0, DigRule.Work(60, 12, 0, 1, 1));
        Assert.Equal(0, DigRule.Work(60, 12, 1, 0, 1));
        Assert.Equal(0, DigRule.Work(60, 12, 1, 1, -1));
    }

    [Fact]
    public void GradeControlLiftsAPoorDriverToAnOrdinaryHand()
    {
        Assert.Equal(0.4, DigRule.DriverPace(0.4, false), 9);
        Assert.Equal(1.0, DigRule.DriverPace(0.4, true), 9);
        Assert.Equal(1.6, DigRule.DriverPace(1.6, true), 9);
        Assert.Equal(0, DigRule.DriverPace(-1, false), 9);
    }

    [Fact]
    public void ReachAndPoseFollowTheDistance()
    {
        Assert.True(DigRule.InReach(3, 4, 5));
        Assert.False(DigRule.InReach(3, 4.1, 5));
        Assert.False(DigRule.InReach(0, 0, 0));
        Assert.Equal(ArmPose.Tucked, DigRule.Pose(2, 2, 3.5));
        Assert.Equal(ArmPose.Working, DigRule.Pose(3, 2, 3.5));
        Assert.Equal(ArmPose.Stretched, DigRule.Pose(4, 2, 3.5));
        Assert.Equal(5, DigRule.ToolDistance(ArmPose.Stretched, 2, 3.5, 5), 9);
    }

    [Fact]
    public void HeadingsAreClockwiseFromNorth()
    {
        Assert.Equal(0, DigRule.Heading(0, 1), 9);
        Assert.Equal(90, DigRule.Heading(1, 0), 9);
        Assert.Equal(180, DigRule.Heading(0, -1), 9);
        Assert.Equal(270, DigRule.Heading(-1, 0), 9);
        Assert.Equal(350, DigRule.Normalise(-10), 9);
    }

    [Fact]
    public void TheHouseTurnsTheShorterWayAndStopsOnTarget()
    {
        Assert.Equal(-20, DigRule.Difference(10, 350), 9);
        Assert.Equal(5, DigRule.TurnToward(10, 350, 1, 5), 9);
        Assert.Equal(350, DigRule.TurnToward(10, 350, 1, 60), 9);
        Assert.True(DigRule.Aimed(355, 359));
        Assert.False(DigRule.Aimed(0, 90));
    }

    [Fact]
    public void ProgressStaysBetweenNoneAndAll()
    {
        Assert.Equal(0.25, DigRule.Progress(250, 1000), 9);
        Assert.Equal(1, DigRule.Progress(2000, 1000), 9);
        Assert.Equal(1, DigRule.Progress(5, 0), 9);
    }

    [Fact]
    public void HarderGroundWearsATool()
    {
        // A bucket made for soil (1) in hard stone (10) wears ten times as fast; unknown figures change nothing.
        Assert.Equal(10, ToolWearRule.GroundFactor(10, 1), 9);
        Assert.Equal(0.2, ToolWearRule.GroundFactor(1, 5), 9);
        Assert.Equal(1, ToolWearRule.GroundFactor(0, 5), 9);
        Assert.Equal(1, ToolWearRule.GroundFactor(5, 0), 9);
    }

    [Fact]
    public void ADeconstructionTakesTheGamesOwnWork()
    {
        Assert.Equal(20, DigRule.DeconstructWork(5));
        Assert.Equal(1350, DigRule.DeconstructWork(1350));
        Assert.Equal(3000, DigRule.DeconstructWork(90000));
        Assert.Equal(200, DigRule.FloorRemovalWork);
    }

    [Fact]
    public void AMachineChangesToolOnlyForAToolThatCanOrIsTwiceAsFast()
    {
        // The tool on the arm cannot work it, the racked one can.
        Assert.True(DigRule.BetterTool(0, 1));
        // Twice as fast or more: change. Less: keep working.
        Assert.True(DigRule.BetterTool(1, 5));
        Assert.True(DigRule.BetterTool(2, 4));
        Assert.False(DigRule.BetterTool(2, 3.9));
        // Neither, or only the arm's: never.
        Assert.False(DigRule.BetterTool(0, 0));
        Assert.False(DigRule.BetterTool(5, 0));
    }

    [Fact]
    public void AChangeFromTheSeatIsDoneAfterItsTicks()
    {
        Assert.False(DigRule.QuickSwapDone(-1, 1000, 250));
        Assert.False(DigRule.QuickSwapDone(1000, 1249, 250));
        Assert.True(DigRule.QuickSwapDone(1000, 1250, 250));
    }

    [Fact]
    public void The_slew_is_heard_on_a_real_swing_and_until_it_points_at_its_work()
    {
        Assert.False(DigRule.SlewHeard(false, 10)); // a nudge along a trench
        Assert.True(DigRule.SlewHeard(false, 90));
        Assert.True(DigRule.SlewHeard(true, 10));   // the same swing, nearly there
        Assert.False(DigRule.SlewHeard(true, DigRule.AimTolerance));
        Assert.False(DigRule.SlewHeard(true, 0));
    }
}
