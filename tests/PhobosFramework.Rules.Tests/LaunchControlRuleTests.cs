using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LaunchControlRuleTests
{
    [Fact]
    public void APassedCheckIsGoodWhateverHolds() => Assert.Equal(LampState.Good, LaunchControlRule.Lamp(true, true, true));

    [Fact]
    public void AFailedCheckWaitsOnlyWhileAMissionIsHeldThereAndItsLimitRuns()
    {
        Assert.Equal(LampState.Waiting, LaunchControlRule.Lamp(false, true, true));
        Assert.Equal(LampState.Bad, LaunchControlRule.Lamp(false, true, false));
        Assert.Equal(LampState.Bad, LaunchControlRule.Lamp(false, false, true));
    }

    [Fact]
    public void ALimitRunsFromTheHoldForItsLength()
    {
        Assert.True(LaunchControlRule.LimitRuns(1000, 500, 1499));
        Assert.False(LaunchControlRule.LimitRuns(1000, 500, 1500));
        Assert.False(LaunchControlRule.LimitRuns(-1, 500, 0));
        Assert.False(LaunchControlRule.LimitRuns(1000, 0, 1000));
    }

    [Fact]
    public void ADayOfPassesComesBackEachDayOverALongerStrip()
    {
        var day = new List<(int, int)> { (100, 200), (500, 600) };
        var into = new List<(int From, int To)>();
        LaunchControlRule.Repeat(day, 0, 1000, 0, 3000, into);
        Assert.Equal(new List<(int, int)> { (100, 200), (500, 600), (1100, 1200), (1500, 1600), (2100, 2200), (2500, 2600) }, into);
    }

    [Fact]
    public void CopiesAreCutToTheStrip()
    {
        var day = new List<(int, int)> { (900, 1100) };
        var into = new List<(int From, int To)>();
        // A pass across midnight of the kept day shows from the strip's start, and is cut at its end.
        LaunchControlRule.Repeat(day, 0, 1000, 1050, 900, into);
        Assert.Equal(new List<(int, int)> { (1050, 1100), (1900, 1950) }, into);
    }

    [Fact]
    public void NothingWithoutADayOrASpan()
    {
        var into = new List<(int From, int To)> { (1, 2) };
        LaunchControlRule.Repeat(new List<(int, int)> { (0, 10) }, 0, 0, 0, 100, into);
        Assert.Empty(into);
    }

    [Fact]
    public void AStoreFullWithinItsSlackIsFull()
    {
        Assert.Equal(1f, LaunchPropellantRule.Share(new[] { 9.96 }, new[] { 10.0 }));
        Assert.Equal(0.5f, LaunchPropellantRule.Share(new[] { 5.0, 20.0 }, new[] { 10.0, 10.0 }));
        Assert.Equal(1f, LaunchPropellantRule.Share(new double[0], new double[0]));
        Assert.Equal(0f, LaunchPropellantRule.Share(new double[0], new[] { 4.0 }));
    }
}
