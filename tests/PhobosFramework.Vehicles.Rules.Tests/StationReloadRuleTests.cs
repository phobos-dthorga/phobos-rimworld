using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class StationReloadRuleTests
{
    const int Each = 1200;

    [Fact]
    public void TheFirstTakesItsWholeTimeAndTheNextFollowsAtOnce()
    {
        (int due, bool loaded) = StationReloadRule.Look(-1, 1000, true, Each);
        Assert.Equal((2200, false), (due, loaded));
        Assert.Equal((2200, false), StationReloadRule.Look(due, 2199, true, Each));
        Assert.Equal((3400, true), StationReloadRule.Look(due, 2200, true, Each));
    }

    [Fact]
    public void OneBrokenOffIsBegunAgain()
    {
        Assert.Equal((-1, false), StationReloadRule.Look(2200, 2199, false, Each));
        // Even one that would have been in by now.
        Assert.Equal((-1, false), StationReloadRule.Look(2200, 2300, false, Each));
        Assert.Equal((3500, false), StationReloadRule.Look(-1, 2300, true, Each));
    }

    [Fact]
    public void TenTubesTakeTenTimesAsLong()
    {
        int due = -1, inTubes = 0, now = 0;
        while (inTubes < 10)
        {
            (due, bool loaded) = StationReloadRule.Look(due, now, true, Each);
            if (loaded) inTubes++;
            now += 60;
        }
        Assert.Equal(10 * Each, now - 60);
    }
}
