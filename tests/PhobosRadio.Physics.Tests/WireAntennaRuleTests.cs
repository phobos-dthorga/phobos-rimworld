using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What height, the ground and an upright feed do for wires on the low bands, and how their upgrades are drawn (Radio 0.167.0;
/// docs/development/radio-upgrades-review.md).</summary>
public class WireAntennaRuleTests
{
    const double M160 = 1.85, M80 = 3.65;
    static readonly (double, double) Small = (0.3, 0.3), Tuner = (0.6, 1.4);

    [Fact]
    public void AnUprightWiresResistanceIsTheTextbooksAndStopsAtAQuarterWaves()
    {
        // A tenth of a wavelength: 160 pi squared over a hundred.
        Assert.Equal(15.8, WireAntennaRule.RadiationOhms(29.9792458, 1.0), 1);
        Assert.Equal(WireAntennaRule.QuarterWaveOhms, WireAntennaRule.RadiationOhms(75, 1.0), 6);
    }

    [Theory]
    [InlineData(M160, 15, 1.9)]
    [InlineData(M160, 25, 3.2)]
    public void TallerMastsHelpAnInvertedL(double mhz, double metres, double about)
    {
        Assert.InRange(WireAntennaRule.UprightGainDb(metres, 10, mhz), about - 0.2, about + 0.2);
        Assert.Equal(0, WireAntennaRule.UprightGainDb(10, 10, mhz), 9);
        // On 80 m its ten metres already do most of it.
        Assert.True(WireAntennaRule.UprightGainDb(metres, 10, M80) < WireAntennaRule.UprightGainDb(metres, 10, M160));
    }

    /// <summary>The fault the owner saw: a mast's words said it sent less close by, which is true of the short bands and false of 160 m and 80 m.</summary>
    [Theory]
    [InlineData(M160, 15)]
    [InlineData(M160, 25)]
    [InlineData(M80, 25)]
    public void OnTheLowBandsAHigherWireIsStrongerNearAndFar(double mhz, double metres)
    {
        foreach (double up in new[] { 10.0, 30, 60, 85 })
            Assert.True(Skywave.ElevationDb(true, metres, mhz, up) > Skywave.ElevationDb(true, 10, mhz, up), $"{metres} m on {mhz} MHz at {up} degrees");
    }

    [Fact]
    public void OnTwentyMetresATowerIsStrongerFarAndWeakerInTheMiddleDistance()
    {
        Assert.True(Skywave.ElevationDb(true, 25, 14.1, 10) > Skywave.ElevationDb(true, 10, 14.1, 10));
        Assert.True(Skywave.ElevationDb(true, 25, 14.1, 30) < Skywave.ElevationDb(true, 10, 14.1, 30));
    }

    [Fact]
    public void ReflectorWiresHelpMostOverPoorGroundAndStraightUp()
    {
        Assert.Equal(0.2, WireAntennaRule.ReflectorDb(HfGround.Sea), 6);
        Assert.True(WireAntennaRule.ReflectorDb(HfGround.Wet) < WireAntennaRule.ReflectorDb(HfGround.Medium));
        Assert.True(WireAntennaRule.ReflectorDb(HfGround.Medium) < WireAntennaRule.ReflectorDb(HfGround.Dry));
        Assert.Equal(1.9, WireAntennaRule.TowardDb(1.9, 90), 6);
        Assert.Equal(0, WireAntennaRule.TowardDb(1.9, 0), 6);
        var plain = new SkyPattern(SkyShape.HfFlat, 2.15, HeightMetres: 10, MHz: M80);
        Assert.Equal(1.9, (plain with { OverheadDb = 1.9 }).GainAt(90) - plain.GainAt(90), 6);
    }

    /// <summary>Why a preamplifier belongs at the antenna (RU1): 6 dB of cable before the receiver all but vanishes from what is heard.</summary>
    [Fact]
    public void APreamplifierAtTheAntennaTakesTheCableOutOfWhatIsHeard()
    {
        const double Receiver = 6, Cable = 6;
        double with = SkyAntennaRule.NoiseFigureDb(Receiver, Cable, SkyAntennaRule.GroundKelvin, 20, 1);
        // Without one the cable comes off the signal as well as the receiver's own figure standing.
        double without = SkyAntennaRule.NoiseFigureDb(Receiver, Cable, SkyAntennaRule.GroundKelvin, 0, 0) + Cable;
        Assert.Equal(Receiver + Cable, without, 6);
        Assert.InRange(with, 1, 2);
        // It still helps with no cable at all, by the receiver's own figure; a long cable then costs a fraction of a decibel more.
        Assert.InRange(with - SkyAntennaRule.NoiseFigureDb(Receiver, 0, SkyAntennaRule.GroundKelvin, 20, 1), 0, 0.5);
    }

    static System.Collections.Generic.List<DipolePiece> Lay(DipoleShape shape, DipoleExtras extras, bool alongZ = false, int length = 21) =>
        DipoleLayout.Pieces(shape, length, 4.5, 1.5, DipoleLayout.Foot, alongZ, Small, Small, Small, Small, null, Tuner, extras);

    [Theory]
    [InlineData(DipoleShape.Flat)]
    [InlineData(DipoleShape.Vee)]
    public void AnUprightFeedBringsATunerAndWiresInTheGroundInPlaceOfTheCable(DipoleShape shape)
    {
        var plain = Lay(shape, default);
        var fed = Lay(shape, new DipoleExtras(UprightFeed: true));
        Assert.Single(plain, p => p.Part == "coax");
        Assert.DoesNotContain(fed, p => p.Part == "coax");
        Assert.Single(fed, p => p.Part == "tuner");
        Assert.Equal(12, fed.Count(p => p.Part == "ground"));
        Assert.Equal(plain.Count(p => p.Part == "mast"), fed.Count(p => p.Part == "mast"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReflectorWiresLieUnderEverythingAndInsideItsLength(bool alongZ)
    {
        var laid = Lay(DipoleShape.Flat, new DipoleExtras(Reflector: true), alongZ).Where(p => p.Part == "ground").ToList();
        Assert.Equal(7, laid.Count);
        Assert.All(laid, p => Assert.True(p.Order < 0 && p.Width < 21));
        Assert.All(laid, p => Assert.Equal(alongZ ? 90 : 0, System.Math.Abs(p.AngleDegrees), 3));
    }

    [Fact]
    public void EachOfTheOtherUpgradesIsDrawnWhereItGoes()
    {
        Assert.Equal(Lay(DipoleShape.Short, default).Count(p => p.Part == "wire") + 6, Lay(DipoleShape.Short, new DipoleExtras(Hats: true)).Count(p => p.Part == "wire"));
        Assert.Equal(24, Lay(DipoleShape.InvertedL, new DipoleExtras(Radials: true)).Count(p => p.Part == "ground"));
        Assert.Equal(3, Lay(DipoleShape.LongWire, new DipoleExtras(Counterpoise: true)).Count(p => p.Part == "ground"));
        foreach (DipoleShape shape in System.Enum.GetValues<DipoleShape>()) Assert.DoesNotContain(Lay(shape, default), p => p.Part == "ground");
    }
}
