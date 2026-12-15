using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The VLF band's sums (Radio 0.496.0; docs/development/submarine-signals.md, VL2 to VL5).</summary>
public class VlfRuleTests
{
    static VlfLink Morse(double watts = 40000, double radiusKm = 6850) => new(watts, 17.2, 50, 3, 150, radiusKm, 70, 2.5);

    [Theory]
    // The record's table: skin depth and loss a metre at 4 S/m.
    [InlineData(76, 28.87, 0.301)]
    [InlineData(17200, 1.92, 4.53)]
    [InlineData(19800, 1.79, 4.86)]
    [InlineData(24000, 1.62, 5.35)]
    public void SeaWaterMatchesTheRecordsTable(double hz, double skinMetres, double dbPerMetre)
    {
        Assert.Equal(skinMetres, VlfRule.SkinDepthMetres(hz, 4), 2);
        Assert.Equal(dbPerMetre, VlfRule.LossDbPerMetre(hz, 4), 2);
    }

    [Fact]
    public void FourTimesThePowerIsSixDecibelsMore() =>
        Assert.Equal(6.02, VlfRule.FieldDbuv(160000, 3000, 6850, 70, 2.5) - VlfRule.FieldDbuv(40000, 3000, 6850, 70, 2.5), 2);

    [Fact]
    public void ADuctSpreadsSlowerThanTheInverseSquare()
    {
        // From 1,000 to 2,000 km the ring grows by about two (sin d/R), so about 3 dB, not 6, plus 2.5 dB of the duct's loss.
        double drop = VlfRule.FieldDbuv(40000, 1000, 6850, 70, 2.5) - VlfRule.FieldDbuv(40000, 2000, 6850, 70, 2.5);
        Assert.InRange(drop, 5.0, 6.0);
    }

    [Fact]
    public void TheFieldGathersAgainTowardsTheFarSide()
    {
        // With no loss along the way, the far point is stronger than the quarter-way point.
        double quarter = VlfRule.FieldDbuv(40000, System.Math.PI * 6850 / 2, 6850, 70, 0);
        double nearFar = VlfRule.FieldDbuv(40000, System.Math.PI * 6850 * 0.98, 6850, 70, 0);
        Assert.True(nearFar > quarter);
    }

    [Fact]
    public void TheFieldStaysFiniteBesideTheStation() => Assert.False(double.IsInfinity(VlfRule.FieldDbuv(40000, 0, 6850, 70, 2.5)));

    [Fact]
    public void NoiseFollowsP372sFormula() =>
        // 150 + 20 log 0.0172 + 10 log 50 - 95.5 = 150 - 35.29 + 16.99 - 95.5
        Assert.Equal(36.2, VlfRule.NoiseDbuv(150, 17.2, 50), 1);

    [Fact]
    public void AWiderModeIsHeardLessFar()
    {
        var narrow = Morse();
        var wide = narrow with { ModeBandwidthHz = 200 };
        Assert.True(VlfRule.ReachKm(wide) < VlfRule.ReachKm(narrow));
    }

    [Fact]
    public void AStationIsHeardEverywhereOnASmallPlanet()
    {
        var link = Morse(radiusKm: 2000);
        Assert.True(VlfRule.Everywhere(VlfRule.ReachKm(link), 2000));
    }

    [Fact]
    public void TheReachIsWhereTheMarginRunsOut()
    {
        var link = Morse();
        double km = VlfRule.ReachKm(link);
        Assert.InRange(km, 1000, System.Math.PI * 6850 - 2);
        Assert.True(VlfRule.MarginDb(link, km) >= 0);
        Assert.True(VlfRule.MarginDb(link, km + 5) < 0);
    }

    [Fact]
    public void ANoSignalStationReachesNowhere() => Assert.Equal(0, VlfRule.ReachKm(Morse() with { RequiredSnrDb = 500 }));

    [Theory]
    [InlineData(50, 75, true)]
    [InlineData(200, 75, false)]
    [InlineData(200, 200, true)]
    public void TheAerialSetsTheModes(double mode, double aerial, bool fits) => Assert.Equal(fits, VlfRule.Fits(mode, aerial));

    [Fact]
    public void EighteenWordsAMinuteIsTwelveBitsASecond() => Assert.Equal(12.0, VlfRule.MorseBitsPerSecond(18), 6);

    [Fact]
    public void FourHundredBytesAtTwoHundredBitsIsSixteenSeconds() => Assert.Equal(16.0, VlfRule.AirSeconds(400, 200), 6);
}

/// <summary>The depth rule (Radio 0.496.0, VL5), against the record's worked table at 19.8 kHz with the sky's noise 80 dB over the receiver's.</summary>
public class SignalDepthRuleTests
{
    const double Loss = 4.86, Excess = 80;

    [Theory]
    [InlineData(40, 24.7)]
    [InlineData(10, 18.5)]
    [InlineData(0, 16.5)]
    public void TheRecordsTable(double margin, double reach) => Assert.Equal(reach, SignalDepthRule.ReachMetres(margin, Excess, Loss), 1);

    [Fact]
    public void DepthCostsNothingDownToTheCrossover() => Assert.Equal(10, SignalDepthRule.MarginAtDb(10, 10, Excess, Loss), 6);

    [Fact]
    public void PastTheCrossoverEachMetreCostsItsLoss() =>
        Assert.Equal(10 - Loss, SignalDepthRule.MarginAtDb(SignalDepthRule.CrossoverMetres(Excess, Loss) + 1, 10, Excess, Loss), 6);

    [Fact]
    public void ASignalNotHeardAtTheSurfaceIsHeardNowhereBelow()
    {
        Assert.Equal(0, SignalDepthRule.ReachMetres(-1, Excess, Loss));
        Assert.False(SignalDepthRule.Hears(0, -1, Excess, Loss));
    }

    [Fact]
    public void TheElfBellOverGraniteRingsToThreeHundredMetres() =>
        // ELF at 0.30 dB a metre, no crossover: a 90 dB budget is 300 m (the owner's card, "About 300 m").
        Assert.Equal(300, SignalDepthRule.ReachMetres(90, 0, 0.30), 6);
}
