using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Ice on outdoor wires (Framework 0.730.0; docs/development/submarine-signals.md, VL8).</summary>
public class IcingRuleTests
{
    static readonly IcingFigures F = new();

    [Fact]
    public void FreezingRainBuildsTheMost() => Assert.Equal(4.0, IcingRule.BuildsMm(F, -2, 1, 0), 6);

    [Fact]
    public void WetSnowSticksNearFreezingButDrySnowDoesNot()
    {
        Assert.Equal(2.0, IcingRule.BuildsMm(F, -1, 0, 1), 6);
        Assert.Equal(0.0, IcingRule.BuildsMm(F, -8, 0, 1), 6);
    }

    [Fact]
    public void NothingBuildsInAThawOrInDeepColdRain()
    {
        Assert.Equal(0.0, IcingRule.BuildsMm(F, 5, 1, 0), 6);
        Assert.Equal(0.0, IcingRule.BuildsMm(F, -20, 1, 0), 6);
    }

    [Fact]
    public void AThawMeltsByTheDegree() => Assert.Equal(3.0, IcingRule.Step(F, 6, 4, 0, 0, heated: false), 6); // three degrees above freezing melt 3 mm

    [Fact]
    public void HeatingShedsIceAndKeepsNewIceOff() => Assert.Equal(0.0, IcingRule.Step(F, 5, -2, 1, 0, heated: true), 6);

    [Fact]
    public void TwoHoursOfFreezingRainDetuneAnAerial()
    {
        double ice = IcingRule.Step(F, 0, -2, 1, 0, false);
        Assert.False(IcingRule.OutOfUse(F, ice));
        ice = IcingRule.Step(F, ice, -2, 1, 0, false);
        Assert.True(IcingRule.OutOfUse(F, ice));
        Assert.Equal(2, IcingRule.HoursToShed(F, ice + 4));
    }
}
