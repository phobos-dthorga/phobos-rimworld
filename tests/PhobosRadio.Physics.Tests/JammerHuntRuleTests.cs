using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Other factions finding our jammer (Radio 0.327.0): docs/development/radio-jammers.md, "Slice 21 as built".</summary>
public class JammerHuntRuleTests
{
    [Fact]
    public void FourTimesTheWattsIsFoundTwiceAsFast()
    {
        Assert.Equal(1.0, JammerHuntRule.Loudness(400, 400, 0.5, 3), 6);
        Assert.Equal(2.0, JammerHuntRule.Loudness(1600, 400, 0.5, 3), 6);
    }

    [Fact]
    public void LoudnessStaysBetweenItsLimits()
    {
        Assert.Equal(0.5, JammerHuntRule.Loudness(10, 400, 0.5, 3), 6);
        Assert.Equal(3.0, JammerHuntRule.Loudness(100000, 400, 0.5, 3), 6);
        Assert.Equal(0.0, JammerHuntRule.Loudness(0, 400, 0.5, 3), 6);
    }

    [Fact]
    public void SilenceCoolsTheTrailButNeverBelowNothing()
    {
        Assert.Equal(5.0, JammerHuntRule.Step(4, true, 1, 0.5), 6);
        Assert.Equal(3.5, JammerHuntRule.Step(4, false, 1, 0.5), 6);
        Assert.Equal(0.0, JammerHuntRule.Step(0.2, false, 1, 0.5), 6);
    }

    [Fact]
    public void ABearingComesBeforeAFix()
    {
        Assert.Equal(JammerHunt.Listening, JammerHuntRule.Stage(5, 6, 18));
        Assert.Equal(JammerHunt.Bearing, JammerHuntRule.Stage(6, 6, 18));
        Assert.Equal(JammerHunt.Fixed, JammerHuntRule.Stage(18, 6, 18));
    }
}
