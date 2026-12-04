using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class OverdueRuleTests
{
    const int Hour = 2500;
    static readonly OverdueFigures Figures = new();

    static bool Overdue(double hoursNow, double heard, double expected = 0, bool moving = true) =>
        OverdueRule.Overdue((long)(hoursNow * Hour), (long)(heard * Hour), (long)(expected * Hour), moving, Figures, Hour);

    [Fact]
    public void WhoeverWasNeverHeardIsNeverMissed() => Assert.False(Overdue(10000, 0));

    [Fact]
    public void AnHourGivenCountsFromThatHour()
    {
        // Heard at 100 h, due at 160 h: silence on the way is as expected.
        Assert.False(Overdue(150, 100, 160));
        Assert.False(Overdue(171, 100, 160));
        Assert.True(Overdue(172, 100, 160));
    }

    [Fact]
    public void NobodyIsOverdueAfterAShortSilence()
    {
        // Due long ago by the hour they gave, but heard just now: late, not lost.
        Assert.False(Overdue(200, 197, 100));
        Assert.True(Overdue(203, 197, 100));
    }

    [Fact]
    public void WithNoHourGivenTheMoversAreMissedSooner()
    {
        Assert.False(Overdue(123, 100, moving: true));
        Assert.True(Overdue(124, 100, moving: true));
        Assert.False(Overdue(171, 100, moving: false));
        Assert.True(Overdue(172, 100, moving: false));
    }
}
