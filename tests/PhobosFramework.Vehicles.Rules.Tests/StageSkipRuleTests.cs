using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class StageSkipRuleTests
{
    // Starting power's stages: too weak (a refusal), barely enough (the warning), fine.
    static readonly bool[] StartingPower = { false, true, false };

    [Fact]
    public void FromFineStraightToTooWeakSkipsTheWarning()
    {
        Assert.True(StageSkipRule.SkippedWarning(StartingPower, 2, 0));
        Assert.True(StageSkipRule.SkippedWarning(StartingPower, 0, 2));
    }

    [Fact]
    public void ThroughTheWarningOrFromItIsNoSkip()
    {
        Assert.False(StageSkipRule.SkippedWarning(StartingPower, 1, 0));
        Assert.False(StageSkipRule.SkippedWarning(StartingPower, 2, 1));
        Assert.False(StageSkipRule.SkippedWarning(StartingPower, 0, 0));
    }

    [Fact]
    public void NoStageOrNoWarningBetweenAnswersFalse()
    {
        Assert.False(StageSkipRule.SkippedWarning(StartingPower, -1, 0));
        Assert.False(StageSkipRule.SkippedWarning(StartingPower, 2, 3));
        Assert.False(StageSkipRule.SkippedWarning(new[] { false, false, false }, 2, 0));
    }
}
