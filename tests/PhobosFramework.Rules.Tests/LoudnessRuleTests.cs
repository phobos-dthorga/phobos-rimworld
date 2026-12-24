using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How loud a machine is where somebody is (Framework 0.618.0; the wood chipper, GZ22).</summary>
public class LoudnessRuleTests
{
    [Fact]
    public void AGeneratorWithNoFigureOfItsOwnIsAsLoudAsWhatItMakes()
    {
        Assert.Equal(100, LoudnessRule.GeneratorLevel(5000), 6);
        Assert.Equal(93.01, LoudnessRule.GeneratorLevel(1000), 2);
        Assert.Equal(103.8, LoudnessRule.GeneratorLevel(12000), 1);
        Assert.True(double.IsNegativeInfinity(LoudnessRule.GeneratorLevel(0)));
    }

    [Fact]
    public void SoundFallsSixDecibelsEachTimeTheDistanceDoubles()
    {
        Assert.Equal(105, LoudnessRule.Level(105, 1, 0), 6);
        Assert.Equal(105 - 6.02, LoudnessRule.Level(105, 2, 0), 2);
        Assert.Equal(105 - 20, LoudnessRule.Level(105, 10, 0), 6);
        // Nobody stands inside the machine: nearer than a metre counts as a metre.
        Assert.Equal(105, LoudnessRule.Level(105, 0.2, 0), 6);
    }

    [Fact]
    public void AWallTakesOffItsShare()
    {
        Assert.Equal(LoudnessRule.Level(105, 10, 0) - LoudnessRule.WallLoss, LoudnessRule.Level(105, 10, 1), 6);
    }

    [Fact]
    public void ReachIsWhereTheLevelMeetsTheLimit()
    {
        double metres = LoudnessRule.Reach(105, 1, LoudnessRule.SleepLimit);
        Assert.Equal(LoudnessRule.SleepLimit, LoudnessRule.Level(105, metres, 1), 6);
        // A chipper beyond a bedroom wall keeps a sleeper awake out to about thirty metres.
        Assert.InRange(metres, 30, 33);
        // Ears need protecting within ten metres of it in the open, and never through a wall.
        Assert.Equal(10, LoudnessRule.Reach(105, 0, LoudnessRule.HarmLimit), 6);
        Assert.False(LoudnessRule.Deafening(LoudnessRule.Level(105, 1, 1)));
    }

    [Fact]
    public void HalfTheHearingHearsSixDecibelsLess()
    {
        Assert.Equal(60 - 6.02, LoudnessRule.Heard(60, 0.5), 2);
        Assert.Equal(60, LoudnessRule.Heard(60, 1), 6);
    }

    [Fact]
    public void TheLimitsDecide()
    {
        Assert.True(LoudnessRule.WakesSleeper(LoudnessRule.SleepLimit));
        Assert.False(LoudnessRule.WakesSleeper(LoudnessRule.SleepLimit - 0.1));
        Assert.True(LoudnessRule.Deafening(LoudnessRule.HarmLimit));
        Assert.False(LoudnessRule.Deafening(LoudnessRule.HarmLimit - 0.1));
    }
}
