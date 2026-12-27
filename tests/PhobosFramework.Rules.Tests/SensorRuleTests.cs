using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>What a sensor that sends nothing sees, and what a radar turned down still does (F-35B, JS7, JS8, JS10).</summary>
public class SensorRuleTests
{
    [Theory]
    [InlineData(60000, 1, 1, 60000)]
    [InlineData(60000, 3, 1, 103923)]
    [InlineData(60000, 0.25, 1, 30000)]
    [InlineData(60000, 1, 0.4, 24000)]
    // Engines stopped: a warm skin, never nothing.
    [InlineData(60000, 0, 1, 18974)]
    [InlineData(60000, 1, 0, 0)]
    [InlineData(0, 3, 1, 0)]
    public void HotterIsSeenFartherByTheSquareRoot(double clear, double heat, double air, double metres) =>
        Assert.Equal(metres, SensorRule.HeatMetres(clear, heat, air), 0);

    [Fact]
    public void AHundredthOfThePowerSeesAThirdAsFarAndIsHeardATenthAsFar()
    {
        Assert.Equal(0.316, SensorRule.QuietSeen(20000, 200), 3);
        Assert.Equal(0.1, SensorRule.QuietHeard(20000, 200), 3);
    }

    [Theory]
    [InlineData(20000, 20000)]
    [InlineData(20000, 0)]
    [InlineData(20000, 90000)]
    [InlineData(0, 200)]
    public void NoQuietModeChangesNothing(double watts, double quiet)
    {
        Assert.Equal(1.0, SensorRule.QuietSeen(watts, quiet));
        Assert.Equal(1.0, SensorRule.QuietHeard(watts, quiet));
    }

    [Fact]
    public void TheShareIsWhatTheRadarSumsGive()
    {
        double open = RadarRule.DetectionRangeMetres(RadarRule.Dbm(20000), 36, 9700, 5, -110, 21.1);
        double quiet = RadarRule.DetectionRangeMetres(RadarRule.Dbm(200), 36, 9700, 5, -110, 21.1);
        Assert.Equal(SensorRule.QuietSeen(20000, 200), quiet / open, 6);
        double heard = RadarRule.HeardRangeMetres(RadarRule.Dbm(20000), 36, 9700, 0, -60), less = RadarRule.HeardRangeMetres(RadarRule.Dbm(200), 36, 9700, 0, -60);
        Assert.Equal(SensorRule.QuietHeard(20000, 200), less / heard, 6);
    }

    [Theory]
    [InlineData(10, 120, 350, true)]
    [InlineData(10, 120, 69, true)]
    [InlineData(10, 120, 71, false)]
    [InlineData(350, 120, 40, true)]
    [InlineData(0, 360, 180, true)]
    [InlineData(0, 40, -19, true)]
    [InlineData(0, 40, -21, false)]
    public void ASensorSeesWhatItsSectorCovers(double heading, double sector, double bearing, bool covers) =>
        Assert.Equal(covers, SensorRule.Covers(heading, sector, bearing));
}
