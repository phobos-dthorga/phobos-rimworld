using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What an over-the-horizon radar does to HF (docs/development/radio-over-the-horizon.md, OH10 and OH11).</summary>
public class RadarNoiseRuleTests
{
    static readonly int[] Bands = { 1840, 3600, 7100, 10120, 14200, 18100, 21200, 24940, 28500 };

    static RadarNoiseFigures Shipped
    {
        get
        {
            XElement rules = ShippedDefs.Load("OverHorizon", "Defs", "OverHorizonRules.xml").Elements().Single();
            double Figure(string name) => ShippedDefs.Figure(rules, name);
            return new RadarNoiseFigures(Figure("noiseInViewDb"), Figure("noiseElsewhereDb"), Figure("noiseNearDb"), Figure("noiseNearTiles"));
        }
    }

    static RadarSpill On(int band, int used, bool any, double condition) => RadarNoiseRule.On(band, Bands, new[] { used }, any, condition);

    [Theory]
    [InlineData(14200, true, RadarSpill.OnIt)]
    [InlineData(14200, false, RadarSpill.Beside)]
    [InlineData(10120, true, RadarSpill.None)]
    [InlineData(28500, true, RadarSpill.None)]
    public void ASoundOneIsHeardOnlyWhereItSends(int band, bool any, RadarSpill spill) => Assert.Equal(spill, On(band, 14200, any, 1.0));

    [Theory]
    // Just under each step, and just over it.
    [InlineData(10120, 0.61, RadarSpill.None)]
    [InlineData(10120, 0.59, RadarSpill.Leaks)]
    [InlineData(18100, 0.59, RadarSpill.Leaks)]
    [InlineData(14200, 0.59, RadarSpill.Leaks)]
    [InlineData(21200, 0.59, RadarSpill.None)]
    [InlineData(28500, 0.31, RadarSpill.None)]
    [InlineData(28500, 0.29, RadarSpill.Doubled)]
    public void WearSpreadsItEvenWhenItIsPolite(int band, double condition, RadarSpill spill) => Assert.Equal(spill, On(band, 14200, false, condition));

    [Theory]
    // 40 m at twice its frequency is 20 m, 20 m is 10 m, 30 m is near enough to 15 m; nothing is at twice 17 m. Twice 80 m is 40 m, which it leaks into already.
    [InlineData(7100, 14200)]
    [InlineData(14200, 28500)]
    [InlineData(10120, 21200)]
    public void TwiceItsFrequencyIsTheBandItShouldBe(int used, int twice) =>
        Assert.Equal(new[] { twice }, Bands.Where(band => On(band, used, false, 0.2) == RadarSpill.Doubled));

    [Fact]
    public void TwiceSeventeenMetresIsNoBandOfOurs() => Assert.DoesNotContain(Bands, band => On(band, 18100, false, 0.2) == RadarSpill.Doubled);

    [Fact]
    public void ARadarThatWorksByNoBandIsHeardNowhere() => Assert.All(Bands, band => Assert.Equal(RadarSpill.None, RadarNoiseRule.On(band, Bands, new int[0], true, 0.1)));

    [Fact]
    public void TheShippedFiguresAreTheRecords()
    {
        RadarNoiseFigures f = Shipped;
        Assert.Equal(12, RadarNoiseRule.RaisedDb(RadarSpill.OnIt, f, 40, true, true), 6);
        Assert.Equal(4, RadarNoiseRule.RaisedDb(RadarSpill.OnIt, f, 40, false, true), 6);
        Assert.Equal(0, RadarNoiseRule.RaisedDb(RadarSpill.OnIt, f, 40, true, false), 6);
        Assert.Equal(6, RadarNoiseRule.RaisedDb(RadarSpill.Leaks, f, 40, true, true), 6);
        Assert.Equal(2, RadarNoiseRule.RaisedDb(RadarSpill.Doubled, f, 40, false, true), 6);
        Assert.Equal(6, RadarNoiseRule.RaisedDb(RadarSpill.Beside, f, 3, false, false), 6);
        Assert.Equal(0, RadarNoiseRule.RaisedDb(RadarSpill.Beside, f, 3.1, true, true), 6);
        Assert.Equal(0, RadarNoiseRule.RaisedDb(RadarSpill.None, f, 1, true, true), 6);
    }

    [Fact]
    public void CloseByItNeedsNoSky()
    {
        Assert.Equal(12, RadarNoiseRule.RaisedDb(RadarSpill.OnIt, Shipped, 2, false, false), 6);
        Assert.Equal(6, RadarNoiseRule.RaisedDb(RadarSpill.Leaks, Shipped, 2, false, false), 6);
    }
}
