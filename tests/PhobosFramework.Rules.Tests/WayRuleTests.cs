using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Way-finding (Framework 0.715.0; docs/development/way-finding.md, WF1 to WF5).</summary>
public class WayRuleTests
{
    [Fact]
    public void NothingIsLostByDay() => Assert.Equal(0, WayRule.LossShare(1, 0, 1, 0.15), 9);

    [Fact]
    public void FullDarkOnOpenGroundWithNothingToSteerByLosesTheWhole() => Assert.Equal(0.15, WayRule.LossShare(0, 0, 1, 0.15), 9);

    [Fact]
    public void ATravellerSureOfItsWayLosesNothing() => Assert.Equal(0, WayRule.LossShare(0, 1, 1, 0.15), 9);

    [Fact]
    public void GroundWithLandmarksLosesHalf() => Assert.Equal(0.075, WayRule.LossShare(0, 0, 0.5, 0.15), 9);

    [Fact]
    public void DuskLosesInProportion() => Assert.Equal(0.075, WayRule.LossShare(0.5, 0, 1, 0.15), 9);

    [Fact]
    public void FiguresOutOfRangeAreHeldInIt()
    {
        Assert.Equal(0.15, WayRule.LossShare(-1, -1, 2, 0.15), 9);
        Assert.Equal(0, WayRule.LossShare(0, 0, 1, -0.2), 9);
    }

    [Fact]
    public void AStepTakesLongerByTheLostPace()
    {
        Assert.Equal(1000, WayRule.Ticks(1000, 0));
        Assert.Equal(1177, WayRule.Ticks(1000, 0.15));
        Assert.Equal(0, WayRule.Ticks(0, 0.15));
    }

    [Fact]
    public void AStepNeverTakesForever() => Assert.Equal(10000, WayRule.Ticks(1000, 5));

    [Fact]
    public void GroundStaysKnownForAYearUnvisited()
    {
        Assert.False(WayRule.Known(0, 100, 60));
        Assert.True(WayRule.Known(40, 100, 60));
        Assert.False(WayRule.Known(39, 100, 60));
        Assert.True(WayRule.Known(120, 100, 60));
    }
}
