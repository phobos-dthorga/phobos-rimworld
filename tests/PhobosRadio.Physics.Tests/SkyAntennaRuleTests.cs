using System;
using Phobos.Radio.Physics;
using Xunit;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

/// <summary>How antennas hear the sky (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG1 to SG4), held to the recommendation's figures and the record's.</summary>
public class SkyAntennaRuleTests
{
    const double Earth = 6_371_000, Low = 400_000;

    [Theory]
    [InlineData(0, 108)]
    [InlineData(3, 54)]
    [InlineData(6, 27)]
    public void AnUprightAntennasPatternIsAsWideAsTheRecommendationSays(double gain, double width) =>
        Assert.Equal(width, SkyAntennaRule.UprightWidthDegrees(gain), 0);

    [Theory]
    [InlineData(0)]
    [InlineData(2.15)]
    [InlineData(3)]
    [InlineData(6)]
    public void ItLosesNothingAtTheHorizonHalfAtHalfItsWidthAndNeverGainsWithHeight(double gain)
    {
        Assert.Equal(gain, SkyAntennaRule.UprightGainDbi(gain, 0), 6);
        double half = SkyAntennaRule.UprightWidthDegrees(gain) / 2;
        Assert.Equal(gain - 3, SkyAntennaRule.UprightGainDbi(gain, half), 6);
        double last = gain;
        for (int degrees = 1; degrees <= 90; degrees++)
        {
            double now = SkyAntennaRule.UprightGainDbi(gain, degrees);
            Assert.True(now <= last + 0.05, $"{gain} dBi rises from {last:0.00} to {now:0.00} at {degrees} degrees");
            last = now;
        }
    }

    [Fact]
    public void AShortWhipHearsMoreOverheadThanATallCollinear()
    {
        double whip = SkyAntennaRule.UprightGainDbi(0, 90), mast = SkyAntennaRule.UprightGainDbi(6, 90);
        Assert.True(whip > mast);
        // The record's table: the mast that is 6 dB better along the ground loses about 15 to 16 dB overhead.
        Assert.InRange(6 - mast, 15, 16.2);
    }

    [Fact]
    public void ASkyAntennaIsWholeOverheadAndWeakerLow()
    {
        Assert.Equal(3, SkyAntennaRule.DomedGainDbi(3, 3, 90), 6);
        Assert.Equal(0, SkyAntennaRule.DomedGainDbi(3, 3, 0), 6);
        Assert.InRange(SkyAntennaRule.DomedGainDbi(3, 3, 45), 2.5, 3);
        Assert.Equal(12, new SkyPattern(SkyShape.Even, 12).GainAt(5), 6);
    }

    /// <summary>The sky is half of all directions, so no antenna can average more than twice (3.01 dBi) over it. The two shipped sky antennas, as SkyGear.xml
    /// has them: the large one is nearly there, and is the stronger at every height.</summary>
    [Fact]
    public void NoSkyAntennaHearsMoreThanHalfOfAllDirectionsAllows()
    {
        static double Average(double gain, double edgeLoss)
        {
            // Equal steps of the sine of the height are equal pieces of the sky.
            double sum = 0;
            for (int i = 0; i < 1000; i++) sum += System.Math.Pow(10, SkyAntennaRule.DomedGainDbi(gain, edgeLoss, System.Math.Asin((i + 0.5) / 1000) * 180 / System.Math.PI) / 10);
            return 10 * System.Math.Log10(sum / 1000);
        }
        Assert.InRange(Average(2, 4), 0, 1.5);
        Assert.InRange(Average(3, 1), 2.3, 3.01);
        for (int height = 0; height <= 90; height += 5)
            Assert.True(SkyAntennaRule.DomedGainDbi(3, 1, height) > SkyAntennaRule.DomedGainDbi(2, 4, height));
    }

    [Fact]
    public void TheSkyIsQuietOn70CentimetresAndNotOn2Metres()
    {
        Assert.InRange(SkyAntennaRule.SkyKelvin(435, 21, 45), 60, 72);
        Assert.InRange(SkyAntennaRule.SkyKelvin(146, 21, 45), 370, 430);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2.8)]
    public void WarmGroundAndNoPreamplifierLeaveTheFloorAsItWas(double cable) =>
        Assert.Equal(6, SkyAntennaRule.NoiseFigureDb(6, cable, SkyAntennaRule.GroundKelvin, 0, 1), 6);

    [Fact]
    public void APreamplifierAtTheAntennaPaysOn70CentimetresAndHardlyOn2Metres()
    {
        // What it hears by at the antenna, in dB: the figure, and the cable's loss too where nothing boosts ahead of it.
        static double Pays(double kelvin, double cable) =>
            SkyAntennaRule.NoiseFigureDb(6, cable, kelvin, 0, 1) + cable - SkyAntennaRule.NoiseFigureDb(6, cable, kelvin, 20, 1);
        Assert.InRange(Pays(65, 2.8), 9, 13);
        Assert.InRange(Pays(400, 1.6), 3, 6);
        // With one, the cable's length hardly matters: 20 m more costs a tenth as much as without.
        double near = SkyAntennaRule.NoiseFigureDb(6, 2.8, 65, 20, 1), far = SkyAntennaRule.NoiseFigureDb(6, 5.6, 65, 20, 1);
        Assert.InRange(far - near, 0, 1.2);
    }

    [Fact]
    public void OnAMastAPassIsBetterNearTheHorizonThanOverhead()
    {
        var modem = new ModemFigures(12_500, 0, 6, 48_000, 9_600, new[] { new ModemStep(0, 2_400), new ModemStep(6, 9_600), new ModemStep(18, 19_200) });
        double loss = Propagation.FreeSpacePathLossDb(Low, 435);
        SkyLink Link(double gain, SkyPattern pattern) => new(new[] { new SkyModem(modem,
            Decibels.FromWatts(0.5) + 2 + gain - loss - NoiseFloor.TotalDbm(12_500, 6, double.NegativeInfinity),
            Decibels.FromWatts(25) + 2 + gain - loss - NoiseFloor.TotalDbm(12_500, 6, double.NegativeInfinity)) }, 435, 7_670, 10, true) { Pattern = pattern };
        var mast = new SkyPattern(SkyShape.Upright, 6);
        var beam = new SkyPattern(SkyShape.Even, 12);
        // A link is stated as if the satellite stood overhead, so its figures carry the antenna's gain there.
        SkyLink byMast = Link(mast.GainAt(90), mast), byBeam = Link(12, beam);
        SkyTrack track = SkyTrack.Circling(new Vec3(1, 0, 0), new Vec3(1, 0, 0), new Vec3(0, 1, 0), 15_000, Earth, Low, 5 * Math.PI / 180)!;
        double high = track.HighestTick, lower = high + track.PassTicks * 0.42;
        Assert.True(byMast.SpeedAt(track, lower, DataSpeedChoice.Shannon).Down > byMast.SpeedAt(track, high, DataSpeedChoice.Shannon).Down);
        Assert.True(byBeam.SpeedAt(track, lower, DataSpeedChoice.Shannon).Down <= byBeam.SpeedAt(track, high, DataSpeedChoice.Shannon).Down);
        Assert.True(new SkyFigures(track, byBeam, DataSpeedChoice.Shannon).DownBits > new SkyFigures(track, byMast, DataSpeedChoice.Shannon).DownBits);
    }

    [Fact]
    public void ABoomIsDrawnWholeAtTheHorizonAndShortOverhead()
    {
        Assert.Equal((0.0, 1.0), Rounded(SkyAim.OnScreen(0, 0)));
        Assert.Equal((90.0, 1.0), Rounded(SkyAim.OnScreen(90, 0)));
        Assert.Equal((180.0, 1.0), Rounded(SkyAim.OnScreen(180, 0)));
        // Overhead it stands straight up the screen, whichever way it came.
        Assert.Equal((0.0, 0.55), Rounded(SkyAim.OnScreen(250, 90)));
        static (double, double) Rounded((double Bearing, double Length) at) => (Math.Round(at.Bearing, 3), Math.Round(at.Length, 3));
    }
}
