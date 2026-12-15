using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class XenonRuleTests
{
    [Fact]
    public void AtShutdownXenonIsAtItsRunningLevel()
    {
        Assert.Equal(1.0, XenonRule.Xenon(0, 8.7), 9);
    }

    [Fact]
    public void AHighFluxCorePeaksAboutTenHoursAfterShutdownAtSeveralTimesItsLevel()
    {
        // With iodine about 8.7 times xenon at shutdown (a high-flux core), the pit is deepest about ten hours on, at about four times.
        (double hours, double xenon) = XenonRule.Peak(8.7);
        Assert.InRange(hours, 9.8, 10.3);
        Assert.InRange(xenon, 4.1, 4.3);
        Assert.Equal(xenon, XenonRule.Xenon(hours, 8.7), 9);
    }

    [Fact]
    public void ALowFluxCoreHasNoPit()
    {
        Assert.Equal((0.0, 1.0), XenonRule.Peak(0.5));
        Assert.True(XenonRule.Xenon(5, 0.5) < 1.0);
    }

    [Fact]
    public void ACoreWithLittleInHandMustWaitOutThePit()
    {
        (double closes, double opens) = XenonRule.RestartWindow(8.7, 1.5);
        Assert.InRange(closes, 0.5, 3.0); // it may start again only in the first hours
        Assert.InRange(opens, 25.0, 45.0); // then not for more than a day
        Assert.True(XenonRule.Xenon(opens + 0.5, 8.7) < 1.5);
        Assert.True(XenonRule.Xenon((closes + opens) / 2, 8.7) > 1.5);
    }

    [Fact]
    public void ACoreWithEnoughInHandMayStartAtAnyTime()
    {
        Assert.Equal((0.0, 0.0), XenonRule.RestartWindow(8.7, 5.0));
        Assert.Equal((0.0, 0.0), XenonRule.RestartWindow(0.5, 1.0));
    }

    [Fact]
    public void MoreInHandMeansAShorterWait()
    {
        (double _, double little) = XenonRule.RestartWindow(8.7, 1.2);
        (double _, double more) = XenonRule.RestartWindow(8.7, 3.0);
        Assert.True(more < little);
    }
}
