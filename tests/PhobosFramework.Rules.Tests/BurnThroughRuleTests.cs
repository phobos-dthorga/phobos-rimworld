using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BurnThroughRuleTests
{
    [Fact]
    public void AReferenceRadarAtTheFieldsEdgeSeesAsFarAsTheFieldIsWide()
    {
        Assert.Equal(44.0, BurnThroughRule.Range(44, 44), 6);
    }

    [Fact]
    public void CloserToTheJammerItSeesLessAsTheSquareRoot()
    {
        // A quarter of the way out: half the range.
        Assert.Equal(22.0, BurnThroughRule.Range(11, 44), 6);
        Assert.Equal(0.0, BurnThroughRule.Range(0, 44), 6);
        Assert.True(BurnThroughRule.SeesThrough(20, 11, 44));
        Assert.False(BurnThroughRule.SeesThrough(23, 11, 44));
    }

    [Fact]
    public void AFieldWithNoRadiusJamsNothing()
    {
        Assert.True(double.IsPositiveInfinity(BurnThroughRule.Range(5, 0)));
    }

    [Fact]
    public void ABiggerRadarResistsByTheFourthRootOfItsPowerAndGain()
    {
        // Sixteen times the power at the same gain: twice the burn-through range.
        Assert.Equal(2.0, BurnThroughRule.PowerGainFactor(160000, 30, 10000, 30), 6);
        // 10 dB more gain at the same power: the fourth root of ten.
        Assert.Equal(1.778, BurnThroughRule.PowerGainFactor(10000, 40, 10000, 30), 3);
        Assert.Equal(1.0, BurnThroughRule.PowerGainFactor(0, 30, 10000, 30));
    }

    /// <summary>Slice 26 (FDP6): one way, the receiver's reach grows in step with the jammer's distance, and is nothing at its centre.</summary>
    [Fact]
    public void AWarningReceiverHearsARadarCloserThanTheJammerByTheFactor()
    {
        Assert.Equal(0.0, BurnThroughRule.HeardRange(0.0, 10.0, 3.0));
        Assert.Equal(30.0, BurnThroughRule.HeardRange(10.0, 10.0, 3.0), 9);
        Assert.Equal(2.0 * BurnThroughRule.HeardRange(4.0, 10.0, 3.0), BurnThroughRule.HeardRange(8.0, 10.0, 3.0), 9);
        Assert.True(double.IsPositiveInfinity(BurnThroughRule.HeardRange(4.0, 0.0, 3.0)));
        Assert.True(BurnThroughRule.HeardThrough(11.0, 4.0, 10.0, 3.0));
        Assert.False(BurnThroughRule.HeardThrough(13.0, 4.0, 10.0, 3.0));
    }

    /// <summary>The pulse goes one way and the echo two: at the field's edge, with a factor above 1, the receiver hears further than the radar sees.</summary>
    [Fact]
    public void AtTheEdgeTheReceiverHearsFurtherThanTheRadarSees() =>
        Assert.True(BurnThroughRule.HeardRange(10.0, 10.0, 3.0) > BurnThroughRule.Range(10.0, 10.0));
}
