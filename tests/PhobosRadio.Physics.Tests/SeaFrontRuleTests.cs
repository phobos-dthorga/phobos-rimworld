using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The sea in front of an over-the-horizon array (GAT13): the Fresnel sum, checked against figures worked by hand for the record.</summary>
public class SeaFrontRuleTests
{
    [Fact]
    public void ThePerfectGroundsSixDbIsTheCeiling()
    {
        // A ground conducting without limit reflects the whole wave in phase: twice the field, four times the power.
        Assert.Equal(6.02, SeaFrontRule.GroundDb(1, 1e9, 10, 10), 1);
    }

    [Fact]
    public void TheSeaKeepsTheLowAnglesAndDryLandLosesThem()
    {
        // Worked for the record (6 Dec 2026): at 10 MHz and 10 degrees, sea 5.65 dB, medium dry ground -1.70 dB.
        Assert.Equal(5.65, SeaFrontRule.GroundDb(SeaFrontRule.SeaPermittivity, SeaFrontRule.SeaConductivity, 10, 10), 1);
        Assert.Equal(-1.70, SeaFrontRule.GroundDb(SeaFrontRule.LandPermittivity, SeaFrontRule.LandConductivity, 10, 10), 1);
        Assert.Equal(7.35, SeaFrontRule.GainDb(10, 10), 2);
    }

    [Fact]
    public void TheLowerTheLookTheMoreTheSeaGives()
    {
        Assert.True(SeaFrontRule.GainDb(10, 5) > SeaFrontRule.GainDb(10, 10));
        Assert.True(SeaFrontRule.GainDb(10, 10) > SeaFrontRule.GainDb(10, 20));
    }

    [Fact]
    public void NeverWorseThanInland() => Assert.True(SeaFrontRule.GainDb(25, 60) >= 0);
}
