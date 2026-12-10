using System;
using Phobos.Radio.Physics;
using Xunit;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What a satellite's pass carries (Radio 0.144.0; docs/development/radio-data-links.md, DL10), held to the orbit rule and to the record's figures.</summary>
public class SkyPassTests
{
    const double Earth = 6_371_000, Low = 400_000, Geo = 35_786_000;
    const int Lap = 15_000;
    const double Megabyte = 8e6;
    static readonly double Mask = 5 * Math.PI / 180;
    static readonly ModemFigures Narrow = new(12_500, 0, 6, 48_000, 9_600,
        new[] { new ModemStep(0, 2_400), new ModemStep(6, 4_800), new ModemStep(12, 9_600), new ModemStep(18, 19_200), new ModemStep(24, 38_400) });

    /// <summary>The record's own case: 5 W and 2 dBi from a satellite, down on 435 MHz to a base station's 0 dBi antenna and 1.6 dB of cable.</summary>
    static SkyLink Link(bool tracks, double more = 0)
    {
        double loss = Propagation.FreeSpacePathLossDb(Low, 435);
        double down = Decibels.FromWatts(5) + 2 - loss - 1.6 + more - NoiseFloor.TotalDbm(12_500, 6, double.NegativeInfinity);
        double up = Decibels.FromWatts(25) + 2 - loss - 1.6 + more - NoiseFloor.TotalDbm(12_500, 2, double.NegativeInfinity);
        return new SkyLink(new[] { new SkyModem(Narrow, down, up) }, 435, 7_670, 10, tracks);
    }

    /// <summary>A place this many degrees off the track, seen from an orbit launched over the equator.</summary>
    static SkyTrack? Track(double offDegrees, double along = 0)
    {
        double off = offDegrees * Math.PI / 180;
        var place = new Vec3(Math.Cos(off) * Math.Cos(along), Math.Cos(off) * Math.Sin(along), Math.Sin(off));
        return SkyTrack.Circling(place, new Vec3(1, 0, 0), new Vec3(0, 1, 0), Lap, Earth, Low, Mask);
    }

    [Fact]
    public void APassCarriesWhatTheRecordsMockUpFound()
    {
        Assert.InRange(new SkyFigures(Track(0)!, Link(tracks: true), DataSpeedChoice.Shannon).DownBits / Megabyte, 10.0, 11.1);
        Assert.InRange(new SkyFigures(Track(0)!, Link(tracks: false), DataSpeedChoice.Shannon).DownBits / Megabyte, 6.1, 7.1);
        // With a beam: 11.0 MB smoothly, 8.8 in steps, 2.2 at one speed.
        Assert.InRange(new SkyFigures(Track(0)!, Link(tracks: true, more: 12), DataSpeedChoice.Shannon).DownBits / Megabyte, 10.7, 11.3);
        Assert.InRange(new SkyFigures(Track(0)!, Link(tracks: true, more: 12), DataSpeedChoice.Steps).DownBits / Megabyte, 8.5, 9.1);
        Assert.InRange(new SkyFigures(Track(0)!, Link(tracks: true, more: 12), DataSpeedChoice.Fixed).DownBits / Megabyte, 2.1, 2.3);
    }

    [Fact]
    public void AHighPassCarriesMoreThanALowOneAndFarOffNothing()
    {
        double last = double.PositiveInfinity;
        foreach (double off in new[] { 0.0, 4, 8, 12, 14 })
        {
            double bits = new SkyFigures(Track(off)!, Link(tracks: false), DataSpeedChoice.Shannon).DownBits;
            Assert.True(bits < last);
            last = bits;
        }
        Assert.Null(Track(20));
    }

    [Fact]
    public void NoBitIsCarriedTwiceOrMissedHoweverTheTimeIsCut()
    {
        var sky = new SkyFigures(Track(5, along: 0.4)!, Link(tracks: false), DataSpeedChoice.Shannon);
        double whole = sky.Carry(0, Lap * 2, double.PositiveInfinity, down: true).Bits;
        Assert.InRange(whole / sky.DownBits, 1.995, 2.005);
        double pieces = 0;
        for (int tick = 0; tick < Lap * 2; tick += 250) pieces += sky.Carry(tick, tick + 250, double.PositiveInfinity, down: true).Bits;
        Assert.InRange(pieces / whole, 0.998, 1.002);
        // A lap so short that whole passes fall between two looks.
        SkyTrack quick = SkyTrack.Circling(new Vec3(1, 0, 0), new Vec3(1, 0, 0), new Vec3(0, 1, 0), 120, Earth, Low, Mask)!;
        var fast = new SkyFigures(quick, Link(tracks: false), DataSpeedChoice.Shannon);
        Assert.InRange(fast.Carry(60, 60 + 1200, double.PositiveInfinity, down: true).Bits / fast.DownBits, 9.95, 10.05);
    }

    [Fact]
    public void TheFinishWorkedOutIsTheFinishReached()
    {
        var sky = new SkyFigures(Track(3, along: 2)!, Link(tracks: false), DataSpeedChoice.Shannon);
        foreach (double passes in new[] { 0.001, 0.5, 1.0, 2.7, 9.3 })
        {
            double wanted = passes * sky.DownBits, from = 1234;
            double said = sky.FinishAfter(from, wanted, down: true)!.Value;
            SkyCarried walked = sky.Carry(from, from + 20 * Lap, wanted, down: true);
            Assert.Equal(wanted, walked.Bits, 3);
            Assert.InRange(Math.Abs(said - walked.Until), 0, 5);
        }
        Assert.Null(new SkyFigures(Track(0)!, Link(tracks: true, more: -60), DataSpeedChoice.Shannon).FinishAfter(0, 1, down: true));
    }

    [Fact]
    public void OneThatNeverSetsCarriesSteadily()
    {
        SkyTrack still = SkyTrack.Fixed(30 * Math.PI / 180, Earth, Geo, Mask)!;
        var sky = new SkyFigures(still, Link(tracks: false), DataSpeedChoice.Shannon);
        Assert.True(still.UpAt(0) && still.UpAt(1e9));
        Assert.Equal(sky.DownBits, sky.Carry(100, 2_600, double.PositiveInfinity, down: true).Bits, 3);
        Assert.Equal(100 + 1_250, sky.FinishAfter(100, sky.DownBits / 2, down: true)!.Value, 6);
        Assert.Null(SkyTrack.Fixed(85 * Math.PI / 180, Earth, Geo, Mask));
    }

    [Fact]
    public void ALinkAHairDifferentIsTheSameLink()
    {
        Assert.True(Link(false).SameAs(Link(false, more: 0.01)));
        Assert.False(Link(false).SameAs(Link(false, more: 1)));
        Assert.False(Link(false).SameAs(Link(true)));
    }

    [Fact]
    public void HowFarShortItIsIsWhatClosesIt()
    {
        SkyTrack track = Track(8)!;
        Assert.Equal(track.Highest, track.ElevationAt(track.HighestTick), 6);
        foreach (DataSpeedChoice choice in Enum.GetValues<DataSpeedChoice>())
        {
            (double down, double up) = Link(tracks: false, more: -60).ShortAt(track, track.HighestTick, choice);
            double worst = Math.Max(down, up);
            Assert.True(worst > 0);
            Assert.Equal(0, Link(tracks: false, more: -60 + worst - 0.1).SpeedAt(track, track.HighestTick, choice).Down);
            Assert.True(Link(tracks: false, more: -60 + worst + 0.1).SpeedAt(track, track.HighestTick, choice).Down > 0);
        }
    }

    [Fact]
    public void NoiseIsBlamedOnlyWhereTheLinkWouldCloseWithoutIt()
    {
        Assert.Equal(SkyFault.None, SkyFaultRule.Judge(-1, -3, 20, 0).Fault);
        // 11 dB to spare in a quiet place and 23 dB of noise on top: 12 dB short, all of it noise.
        Assert.Equal((SkyFault.MachineNoise, 12.0), SkyFaultRule.Judge(12, -10, 23, 0));
        Assert.Equal((SkyFault.Jamming, 12.0), SkyFaultRule.Judge(12, -10, 3, 20));
        // Too weak without the noise as well: what is short is what would still be short in a quiet place.
        Assert.Equal((SkyFault.TooWeak, 2.0), SkyFaultRule.Judge(12, -10, 10, 0));
        // The satellite cannot hear the station: no noise at the station is to blame for that.
        Assert.Equal((SkyFault.TooWeak, 4.0), SkyFaultRule.Judge(12, 4, 23, 0));
    }

    // ---- The planet turns (Radio 0.235.0, SPL1 and SPL3 in docs/development/satellite-planner.md) ----

    const int Day = 60_000;

    static SkyTrack? Turning(Vec3 place, Vec3 u, Vec3 v, int lap, double turnFrom = 0) =>
        SkyTrack.Circling(place, u, v, lap, Earth, Low, Mask, Day, turnFrom);

    [Fact]
    public void TurningADaysPassesAddUpAndMailFinishesDaysLater()
    {
        var silo = new Vec3(0, 0.5, 0.86).Normalized;
        var (u, v) = SatelliteOrbitRule.Plane(silo, 0.4);
        SkyTrack track = Turning(silo, u, v, 3_750)!;
        var figures = new SkyFigures(track, Link(tracks: true), DataSpeedChoice.Shannon);
        double sum = 0, most = 0;
        for (int i = 0; i < track.Passes.Count; i++)
        {
            double bits = figures.PassAt(track.Passes[i].Rises).Down;
            sum += bits;
            most = Math.Max(most, bits);
        }
        Assert.True(most > 0);
        Assert.Equal(most, figures.DownBits, 6);
        Assert.Equal(sum, figures.DayDownBits, 3);
        Assert.Equal(sum, figures.Carry(500, 500 + Day, double.PositiveInfinity, down: true).Bits, sum * 1e-3);
        // Two and a half days' worth takes two days and part of a third.
        double finish = figures.FinishAfter(500, figures.DayDownBits * 2.5, down: true)!.Value;
        Assert.InRange(finish, 500 + 2 * Day, 500 + 3 * Day);
        Assert.Equal(figures.DayDownBits * 2.5, figures.Carry(500, finish, double.PositiveInfinity, down: true).Bits, figures.DayDownBits * 1e-3);
    }

    [Fact]
    public void StandingStillADaysFiguresAreAPassPerLap()
    {
        var figures = new SkyFigures(Track(0)!, Link(tracks: true), DataSpeedChoice.Shannon);
        Assert.Equal(figures.DownBits * Day / Lap, figures.DayDownBits, 3);
    }
}
