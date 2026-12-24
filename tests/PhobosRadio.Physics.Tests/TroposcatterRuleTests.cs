using System;
using System.Linq;
using System.Xml.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Links past the horizon by the air (Radio 0.187.0; docs/development/radio-upgrades-review.md, RU13), and the dishes' other upgrades (RU12, RU2).</summary>
public class TroposcatterRuleTests
{
    static readonly double[] Flat = Array.Empty<double>();

    static ScatterGeometry? Between(double metres, double heightA, double heightB, double[]? ground = null) =>
        TroposcatterRule.Crossing(metres, heightA, heightB, TroposcatterRule.HorizonMrad(ground ?? Flat, metres, heightA),
            TroposcatterRule.HorizonMrad(ground ?? Flat, metres, heightB, fromFarEnd: true));

    [Fact]
    public void TheLossIsTheRecommendationsSum()
    {
        // P.617-6, by hand: F = 0.18 x 315 - 0.23 x 39.25 = 47.67; 22 log 4700 = 80.79; 17.5 log(400 + 140 + 4) = 47.87; 17 log 200 = 39.12;
        // coupling 0.07 exp(0.055 x 66) = 2.64. Half the time there is nothing to add.
        var path = new ScatterGeometry(20.0, 100_000, 1000, 1000);
        Assert.Equal(218.09, TroposcatterRule.LossDb(4700, 200_000, path, 0, 33, 33, 50.0), 1);
        // For 90 hours of a hundred it is worse: 0.035 x 315 x exp(-1 / 7.35) x 0.699^0.67 = 7.57 dB.
        Assert.Equal(218.09 + 7.57, TroposcatterRule.LossDb(4700, 200_000, path, 0, 33, 33, 90.0), 1);
        Assert.Equal(-TroposcatterRule.VariationDb(90, 500), TroposcatterRule.VariationDb(10, 500), 6);
    }

    [Fact]
    public void EndsThatSeeEachOtherHaveNothingToTurnRound()
    {
        double horizon = Propagation.RadioHorizonMetres(20, 20);
        Assert.Null(Between(horizon * 0.98, 20, 20));
        Assert.NotNull(Between(horizon * 1.02, 20, 20));
        Assert.Null(Between(0, 20, 20));
    }

    [Fact]
    public void AlikeEndsMeetInTheMiddleHighOverTheGround()
    {
        ScatterGeometry path = Between(130_000, 8, 8)!.Value;
        Assert.Equal(65_000, path.FromAMetres, 0);
        // The smooth planet's own angle, d / ka, less what each end's height lets it look down.
        double expected = (130_000 / TerrainRule.EffectiveEarthRadiusMetres - 2 * Math.Sqrt(16 / TerrainRule.EffectiveEarthRadiusMetres)) * 1000;
        Assert.Equal(expected, path.AngleMrad, 6);
        Assert.InRange(path.HeightMetres, 150, 350);
        // Whichever end it is worked from, it is the same path.
        ScatterGeometry there = Between(130_000, 8, 60)!.Value, back = Between(130_000, 60, 8)!.Value;
        Assert.Equal(there.AngleMrad, back.AngleMrad, 9);
        Assert.Equal(130_000 - there.FromAMetres, back.FromAMetres, 3);
    }

    [Fact]
    public void HillsRaiseTheHorizonAndCostButDoNotStopIt()
    {
        // A 500 m range ten kilometres out from one end.
        double[] ground = Enumerable.Range(1, 129).Select(km => km == 10 ? 500.0 : 0.0).ToArray();
        ScatterGeometry plain = Between(130_000, 8, 8)!.Value, hilly = Between(130_000, 8, 8, ground)!.Value;
        Assert.True(hilly.AngleMrad > plain.AngleMrad + 40);
        double more = Loss(130_000, hilly) - Loss(130_000, plain);
        Assert.InRange(more, 10, 30);
        // From the other end it is the same ground.
        Assert.Equal(hilly.AngleMrad, Between(130_000, 8, 8, ground.Reverse().ToArray())!.Value.AngleMrad, 9);
    }

    static double Loss(double metres, ScatterGeometry path) => TroposcatterRule.LossDb(4700, metres, path, 0, Gain, Gain, 90);

    static double Gain => BackboneRule.DishGainDbi(1.2, 4700);

    [Fact]
    public void TheShippedSetReachesSeveralTimesAsFarAsSight()
    {
        XElement defs = ShippedDefs.Load("Backbone", "Defs", "Microwave.xml");
        XElement unit = ShippedDefs.Def(defs, "PhobosRadio_Microwave4ScatterUnit"), mode = ShippedDefs.Def(defs, "PhobosRadio_MicrowaveScatter4");
        double sent = 10 * Math.Log10(ShippedDefs.Figure(unit, "transmitPowerWatts") * 1000), needs = ShippedDefs.Figure(mode, "snrDb");
        double floor = NoiseFloor.ThermalDbm(ShippedDefs.Figure(mode, "bandwidthHz"), ShippedDefs.Figure(unit, "noiseFigureDb"));
        double SnrAt(double metres, double height) => sent + 2 * Gain - Loss(metres, Between(metres, height, height)!.Value) - floor;
        double Farthest(double height) => Enumerable.Range(40, 300).Last(km => SnrAt(km * 1000.0, height) >= needs);
        // The guide says about 120 tiles between two large dishes on flat ground, at a kilometre a tile, and 130 with towers; by sight the same two manage
        // about 23 and 37.
        Assert.InRange(Farthest(8), 117, 125);
        Assert.InRange(Farthest(20), 126, 134);
        Assert.InRange(Propagation.RadioHorizonMetres(8, 8) / 1000, 22, 24);
    }

    [Fact]
    public void ATowerAndAStrongerRadioAreWhatTheGuideSays()
    {
        XElement defs = ShippedDefs.Load("Backbone", "Defs", "Microwave.xml");
        double tower = ShippedDefs.Figure(ShippedDefs.Def(defs, "PhobosRadio_UpgradeDishTower"), "value");
        Assert.InRange(Propagation.RadioHorizonMetres(6, 6) / 1000, 19.5, 20.5);
        Assert.InRange(Propagation.RadioHorizonMetres(tower, tower) / 1000, 36, 38);
        double watts = ShippedDefs.Figure(ShippedDefs.Def(defs, "PhobosRadio_UpgradeDishRadio"), "value");
        Assert.Equal(10, 10 * Math.Log10(watts / ShippedDefs.Figure(ShippedDefs.Def(defs, "PhobosRadio_Microwave24Unit"), "transmitPowerWatts")), 6);
    }

    [Fact]
    public void TheLinkBeamGainsOnlyWhereItPoints()
    {
        double beam = ShippedDefs.Figure(ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "AntennaUpgrades.xml"), "PhobosRadio_UpgradeLinkBeam"), "value");
        double At(double off) => Math.Max(3.0, BeamRule.GainDbi(beam, 40, 40 + off, 51, 24));
        Assert.Equal(10.5, At(0), 6);
        Assert.Equal(7.5, At(25.5), 1);
        Assert.Equal(3.0, At(90), 6);
        Assert.Equal(3.0, At(180), 6);
    }

    [Theory]
    [InlineData(300, 0, 300)]
    [InlineData(1150, 0, 1150)]
    [InlineData(1150, 1, 150)]
    [InlineData(2350, 1, 1350)]
    [InlineData(2350, 2, 350)]
    [InlineData(300, 1, 300)]
    [InlineData(-20, 0, 0)]
    public void SetsAtAMastAreFedInTurn(double spareWatts, int setsBefore, double left)
    {
        // A set there is not enough for draws nothing.
        Assert.Equal(left, TroposcatterRule.WattsLeft(spareWatts, System.Linq.Enumerable.Repeat(1000.0, setsBefore)));
    }
}
