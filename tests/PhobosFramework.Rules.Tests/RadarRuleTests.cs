using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The two-way radar sum against the handbook's own example and the worked example in docs/development/radar-and-air-defence.md.
/// </summary>
public class RadarRuleTests
{
    /// <summary>The worked example's noise floor: thermal noise, −174 dBm a hertz, over 1 MHz with a 5 dB noise figure.</summary>
    private const double WorkedExampleFloorDbm = -174.0 + 60.0 + 5.0;

    /// <summary>
    /// NAWCWD TP 8347, section 4-4: 70 dBm out, 40 dB of antenna each way (45 dB less 5 dB of line loss), 5 GHz, a 9 m² target at 31 km
    /// gives −77.52 dBm. Our constants give −77.53.
    /// </summary>
    [Fact]
    public void TheHandbookExampleEchoIsMinusSeventySevenPointFiveDbm()
    {
        Assert.Equal(-77.52, RadarRule.EchoDbm(70, 40, 5000, 9, 31000), 1);
    }

    [Fact]
    public void DoublingTheRangeCostsTwelveDb()
    {
        var near = RadarRule.EchoDbm(80, 33, 3000, 5, 20000);
        var far = RadarRule.EchoDbm(80, 33, 3000, 5, 40000);
        Assert.Equal(12.04, near - far, 2);
    }

    /// <summary>The worked example: S band, 100 kW (80 dBm), 33 dBi, 1 MHz, noise figure 5 dB, so a floor of −109 dBm.</summary>
    [Theory]
    [InlineData(5.0, true, 50.0)]     // a fighter, fluctuating
    [InlineData(5.0, false, 79.0)]    // the same, were it steady
    [InlineData(100.0, true, 106.0)]  // a cargo aircraft
    [InlineData(0.01, true, 10.0)]    // a mortar bomb
    public void TheWorkedExampleRadarSeesEachTargetAtItsRange(double squareMetres, bool fluctuating, double km)
    {
        var floor = WorkedExampleFloorDbm;
        var metres = RadarRule.DetectionRangeMetres(80, 33, 3000, squareMetres, floor, RadarRule.NeededSnrDb(fluctuating));
        // The record's figures came from exact constants (c and 4π); the handbook's rounded ones differ by under 1 %.
        Assert.InRange(metres / 1000.0, km - 1.0, km + 1.0);
    }

    [Fact]
    public void AtTheDetectionRangeTheEchoStandsTheNeededMarginAboveTheFloor()
    {
        var floor = WorkedExampleFloorDbm;
        var metres = RadarRule.DetectionRangeMetres(80, 33, 3000, 5, floor, RadarRule.FluctuatingTargetSnrDb);
        Assert.Equal(floor + RadarRule.FluctuatingTargetSnrDb, RadarRule.EchoDbm(80, 33, 3000, 5, metres), 6);
    }

    /// <summary>The record's worked example: heavy rain (25 mm/h), 20 km out and back: about 0.3 dB at 3 GHz, about 28 dB at 10 GHz.</summary>
    [Fact]
    public void HeavyRainCostsALowBandLittleAndAHighBandMuch()
    {
        Assert.Equal(0.3, 2 * 20 * RadarRule.RainDbPerKm(3000, 25), 1);
        Assert.Equal(28.0, 2 * 20 * RadarRule.RainDbPerKm(10000, 25), 0);
        Assert.Equal(0.0, RadarRule.RainDbPerKm(3000, 0));
    }

    [Fact]
    public void BetweenTableRowsTheRainFigureLiesBetweenItsNeighbours()
    {
        double at9 = RadarRule.RainDbPerKm(9000, 25), at10 = RadarRule.RainDbPerKm(10000, 25), at94 = RadarRule.RainDbPerKm(9400, 25);
        Assert.InRange(at94, at9, at10);
    }

    [Fact]
    public void RainShortensAHighBandRadarFarMoreThanALowOne()
    {
        double xBand = RadarRule.RangeInRainMetres(14000, 9400, 25, 20000);
        double lBand = RadarRule.RangeInRainMetres(300000, 1300, 25, 20000);
        Assert.InRange(xBand, 1000, 9000);
        Assert.InRange(lBand, 290000, 300000);
        Assert.Equal(14000, RadarRule.RangeInRainMetres(14000, 9400, 0, 20000));
    }

    [Fact]
    public void TheHorizonCutsALowFlyerButNotAHighOne()
    {
        // 10 m mast: 63.5 km to a flyer at 150 m, 239 km to one at 3,000 m.
        Assert.Equal(63.5, RadarRule.SeenRangeMetres(1e6, 10, 150) / 1000.0, 1);
        Assert.Equal(239.0, RadarRule.SeenRangeMetres(1e6, 10, 3000) / 1000.0, 0);
        Assert.Equal(50000.0, RadarRule.SeenRangeMetres(50000, 10, 3000));
    }

    /// <summary>Radio 0.192.0 (RU27): a jammer spread over four times the band, 6 dB, lets a radar see 1.41 times as far through it, which is what moving
    /// the jammer twice as far off would do.</summary>
    [Fact]
    public void AJammerSpreadOverFourTimesTheBandMustComeTwiceAsClose()
    {
        double factor = RadarRule.SeesThroughFactor(6.02);
        Assert.Equal(1.414, factor, 3);
        // The range seen through a jammer grows with the square root of how far off it stands (Framework's BurnThroughRule).
        Assert.Equal(2.0, factor * factor, 2);
    }

    /// <summary>Slice 23 (FDP3): the one-way sum lands on the receiver's floor at the range it gives, and outruns the two-way sum.</summary>
    [Fact]
    public void AWarningReceiverHearsARadarWellBeyondWhereItSees()
    {
        double heard = RadarRule.HeardRangeMetres(70.0, 40.0, 5000.0, 0.0, -60.0);
        Assert.Equal(70.0 + 40.0 + 0.0 - (-60.0), PathLossRule.FreeSpaceDb(heard, 5000.0), 6);
        double seen = RadarRule.DetectionRangeMetres(70.0, 40.0, 5000.0, 9.0, WorkedExampleFloorDbm, RadarRule.NeededSnrDb(true));
        Assert.True(heard > 5.0 * seen, heard + " against " + seen);
    }

    [Fact]
    public void WattsAreDbm()
    {
        Assert.Equal(30.0, RadarRule.Dbm(1.0), 6);
        Assert.Equal(60.0, RadarRule.Dbm(1000.0), 6);
    }
}
