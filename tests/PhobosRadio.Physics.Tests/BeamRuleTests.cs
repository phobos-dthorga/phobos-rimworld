using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The Yagi's pattern and rotator (Radio 0.109.0; docs/development/radio-hf-upgrades.md, slice F).</summary>
public class BeamRuleTests
{
    [Theory]
    [InlineData(0, 7)]       // on its axis, the forward gain
    [InlineData(33, 4)]      // half-power: 3 dB down at the edge of its 66-degree width
    [InlineData(90, -13)]    // to the side, down at the front-to-back floor already
    [InlineData(180, -13)]   // behind: 20 dB below the forward gain
    public void ItFallsOffItsAxisToTheFrontToBackFloor(double off, double gain) =>
        Assert.Equal(gain, BeamRule.GainDbi(7, 0, off, 66, 20), 6);

    [Fact]
    public void TheAngleOffTheAxisIsTheShortWayRound()
    {
        Assert.Equal(20, BeamRule.OffAxis(350, 10), 9);
        Assert.Equal(180, BeamRule.OffAxis(0, 180), 9);
        Assert.Equal(BeamRule.GainDbi(7, 350, 10, 66, 20), BeamRule.GainDbi(7, 10, 350, 66, 20), 9);
    }

    [Fact]
    public void TheRotatorTurnsTheShortWayAtItsPace()
    {
        Assert.Equal(25, BeamRule.TurnToward(0, 90, 25), 9);
        Assert.Equal(335, BeamRule.TurnToward(0, 270, 25), 9);   // the short way, anticlockwise
        Assert.Equal(90, BeamRule.TurnToward(80, 90, 25), 9);    // arrives, no overshoot
        Assert.Equal(5, BeamRule.TurnToward(355, 20, 10), 9);    // across north
    }
}
