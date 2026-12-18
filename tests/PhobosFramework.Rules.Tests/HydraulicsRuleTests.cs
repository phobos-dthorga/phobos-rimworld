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
}
