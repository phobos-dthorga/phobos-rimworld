using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class HydraulicsRuleTests
{
    [Fact]
    public void TheFiguresHalveKeepOrDouble()
    {
        Assert.Equal(0.5, HydraulicsRule.Pace(HydraulicFigures.Gentler), 9);
        Assert.Equal(1.0, HydraulicsRule.Pace(HydraulicFigures.AsBuilt), 9);
        Assert.Equal(2.0, HydraulicsRule.Pace(HydraulicFigures.Harsher), 9);
    }

    [Fact]
    public void JobsAtOnceShareThePumpsFlow()
    {
        // One job, or none counted, goes at full speed; two at once each at half, three each at a third: together no faster than one.
        Assert.Equal(1.0, HydraulicsRule.FlowShare(0), 9);
        Assert.Equal(1.0, HydraulicsRule.FlowShare(1), 9);
        Assert.Equal(0.5, HydraulicsRule.FlowShare(2), 9);
        Assert.Equal(1.0, 3 * HydraulicsRule.FlowShare(3), 9);
    }
}
