using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Machine noise's arithmetic (rows MN2, MN6 and MN8): docs/development/radio-machine-noise.md.</summary>
public class MachineNoiseTests
{
    [Fact]
    public void TwiceThePowerIsThreeDecibelsMoreUpToTheCap()
    {
        // Its arithmetic only: -90 dBm a watt is -60 dBm at 1 kW. The game's own figures are in MachineNoise.xml.
        Assert.Equal(-60.0, MachineNoise.LevelDbm(-90, 1000, -50), 6);
        Assert.Equal(-56.99, MachineNoise.LevelDbm(-90, 2000, -50), 2);
        Assert.Equal(-50.0, MachineNoise.LevelDbm(-90, 1_000_000, -50), 6);
    }

    [Fact]
    public void AMachineAtRestMakesNoNoise()
    {
        Assert.True(double.IsNegativeInfinity(MachineNoise.LevelDbm(-90, 0, -50)));
        Assert.True(double.IsNegativeInfinity(MachineNoise.LevelDbm(double.NaN, 100, -50)));
    }

    [Fact]
    public void AMachineStandsByAtAShareOfItsPowerWhetherItsLevelIsItsOwnOrFromItsWatts()
    {
        // A twentieth of its power is 13 dB less, by either road; wear adds to what is left; a machine with no watts stays silent, worn or not.
        Assert.Equal(-60.0, MachineNoise.LevelNow(double.NaN, -90, -50, 1000, false, 0.05, 0), 6);
        Assert.Equal(-73.01, MachineNoise.LevelNow(double.NaN, -90, -50, 1000, true, 0.05, 0), 2);
        Assert.Equal(-80.0, MachineNoise.LevelNow(-80, -90, -50, 0, false, 0.05, 0), 6);
        Assert.Equal(-93.01, MachineNoise.LevelNow(-80, -90, -50, 1000, true, 0.05, 0), 2);
        Assert.Equal(-54.0, MachineNoise.LevelNow(double.NaN, -90, -50, 1000, false, 0.05, 6), 6);
        Assert.True(double.IsNegativeInfinity(MachineNoise.LevelNow(double.NaN, -90, -50, 0, false, 0.05, 6)));
    }

    [Fact]
    public void ReachScalesWithLevelAndIsHeldInBounds()
    {
        // To where it falls to a hand-held's own -125 dBm: 20 dB for each ten times the distance.
        Assert.Equal(10, MachineNoise.RadiusCells(-105, -125, 1, 3, 60));
        Assert.Equal(20, MachineNoise.RadiusCells(-99, -125, 1, 3, 60));   // 6 dB louder, twice as far
        Assert.Equal(5, MachineNoise.RadiusCells(-105, -125, 2, 3, 60));   // a cell twice as wide, half the cells
        Assert.Equal(3, MachineNoise.RadiusCells(-124, -125, 1, 3, 60));
        Assert.Equal(60, MachineNoise.RadiusCells(-45, -125, 1, 3, 60));
        Assert.Equal(0, MachineNoise.RadiusCells(double.NegativeInfinity, -125, 1, 3, 60));
    }

    [Fact]
    public void AWornMachineArcsMoreTheMoreItIsWorn()
    {
        Assert.Equal(0.0, MachineNoise.WornDb(1.0, 0.5, 12));
        Assert.Equal(0.0, MachineNoise.WornDb(0.5, 0.5, 12));
        Assert.Equal(6.0, MachineNoise.WornDb(0.25, 0.5, 12), 6);
        Assert.Equal(12.0, MachineNoise.WornDb(0.0, 0.5, 12), 6);
        Assert.Equal(0.0, MachineNoise.WornDb(0.1, 0, 12));
    }

    [Fact]
    public void SmallSwingsRoundToTheSameStep()
    {
        Assert.Equal(MachineNoise.Step(-61.0, 3), MachineNoise.Step(-60.0, 3));
        Assert.NotEqual(MachineNoise.Step(-66.0, 3), MachineNoise.Step(-60.0, 3));
    }

    [Fact]
    public void EachDepthAddsALayerAndANamedMachineAlwaysCounts()
    {
        Assert.True(MachineNoise.Allows(NoiseGuessDepth.NamedOnly, NoiseLayer.Named));
        Assert.False(MachineNoise.Allows(NoiseGuessDepth.NamedOnly, NoiseLayer.Function));
        Assert.True(MachineNoise.Allows(NoiseGuessDepth.UpToFunction, NoiseLayer.Function));
        Assert.False(MachineNoise.Allows(NoiseGuessDepth.UpToFunction, NoiseLayer.Group));
        Assert.True(MachineNoise.Allows(NoiseGuessDepth.UpToGroup, NoiseLayer.Group));
        Assert.False(MachineNoise.Allows(NoiseGuessDepth.UpToGroup, NoiseLayer.Stray));
        Assert.True(MachineNoise.Allows(NoiseGuessDepth.Everything, NoiseLayer.Stray));
    }

    [Fact]
    public void SourcesInOneBlockOfOneKindMergeAtTheirWeightedCentre()
    {
        var points = new List<NoisePoint>
        {
            new(0, 0, 1.0, 5, NoiseKind.SteadyHash, 7),
            new(6, 0, 3.0, 9, NoiseKind.SteadyHash, 8),
            new(2, 2, 2.0, 4, NoiseKind.Clicks),     // same block, other kind: kept apart
            new(9, 0, 1.0, 5, NoiseKind.SteadyHash), // next block
            new(-1, 0, 1.0, 5, NoiseKind.SteadyHash), // the block left of zero
        };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 8, merged, new Dictionary<(int, int, NoiseKind), NoiseMerge>());
        Assert.Equal(4, merged.Count);
        NoisePoint hash = merged.Find(p => p.Kind == NoiseKind.SteadyHash && p.X >= 0 && p.X < 8);
        Assert.Equal(4.0, hash.Milliwatts, 6);
        Assert.Equal(4, hash.X);                    // (0*1 + 6*3) / 4 = 4.5, rounded to even
        Assert.Equal(9, hash.RadiusCells);
        Assert.Equal(8, hash.Machine);              // the loudest of the two
        Assert.Contains(merged, p => p.Kind == NoiseKind.Clicks && p.Milliwatts == 2.0);
        Assert.Contains(merged, p => p.X == -1);
    }

    [Fact]
    public void AReachToBeWorkedOutStaysSoOnceMerged()
    {
        var points = new List<NoisePoint> { new(0, 0, 1, 9, NoiseKind.Clicks), new(1, 0, 1, 0, NoiseKind.Clicks), new(2, 0, 1, 9, NoiseKind.Clicks) };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 8, merged, new Dictionary<(int, int, NoiseKind), NoiseMerge>());
        Assert.Equal(0, Assert.Single(merged).RadiusCells);
    }

    [Fact]
    public void ASoftwareRadioIsSparedTheWhistlesAlone()
    {
        var noise = LocalNoise.None.Plus(NoiseKind.Whistles, 1).Plus(NoiseKind.Clicks, 1);
        Assert.Equal(0.14, noise.HeardDbm(Measured, 146, 0, new NoiseCuts(WhistlesDb: 15)), 2);             // the clicks left, and a thirtieth of the whistles
        Assert.Equal(-15.0, LocalNoise.None.Plus(NoiseKind.Whistles, 1).HeardDbm(Measured, 146, 0, new NoiseCuts(20, 15)), 6);
    }

    static readonly NoiseSlopes Measured = new(146, 0.3, 250, 27.7, 27.7, 0, 1);

    [Fact]
    public void HashFallsByP372sSlopeAndIsHeldOutsideItsRange()
    {
        // ITU-R P.372-18, eq. 17: Fam = c - 27.7 log f. From 146 MHz to 7.1 MHz (40 m), about 36.4 dB louder (36.37).
        Assert.Equal(36.37, Measured.ShiftDb(NoiseKind.SteadyHash, 7.1), 2);
        Assert.Equal(0.0, Measured.ShiftDb(NoiseKind.SteadyHash, 146), 6);
        // Above 250 MHz the slope's end is held: 70 cm (435 MHz) as 250 MHz.
        Assert.Equal(Measured.ShiftDb(NoiseKind.SteadyHash, 250), Measured.ShiftDb(NoiseKind.SteadyHash, 435), 6);
        Assert.Equal(-6.47, Measured.ShiftDb(NoiseKind.SteadyHash, 435), 2);
    }

    [Fact]
    public void WhistlesAreTheSameOnEveryBandAndGentlerHalvesTheSlope()
    {
        Assert.Equal(0.0, Measured.ShiftDb(NoiseKind.Whistles, 3.6), 6);
        var gentler = new NoiseSlopes(146, 0.3, 250, 27.7, 27.7, 0, 0.5);
        Assert.Equal(Measured.ShiftDb(NoiseKind.Clicks, 7.1) / 2, gentler.ShiftDb(NoiseKind.Clicks, 7.1), 6);
    }

    [Fact]
    public void ABlankerCutsTheClicksAlone()
    {
        // 1 mW each of hash and clicks (0 dBm each, 3 dB together) at the reference: a 20 dB blanker leaves the hash and a hundredth of the clicks.
        var noise = LocalNoise.None.Plus(NoiseKind.SteadyHash, 1).Plus(NoiseKind.Clicks, 1);
        Assert.Equal(3.01, noise.HeardDbm(Measured, 146, 0), 2);
        Assert.Equal(0.04, noise.HeardDbm(Measured, 146, 0, new NoiseCuts(20)), 2);
        var hashOnly = LocalNoise.None.Plus(NoiseKind.SteadyHash, 1);
        Assert.Equal(0.0, hashOnly.HeardDbm(Measured, 146, 0, new NoiseCuts(20)), 6);
    }

    [Fact]
    public void ACancellerTakesTheLoudestSourceAndLeavesTheRest()
    {
        var canceller = new NoiseCuts(LoudestDb: 20);
        // One neighbour alone: all of it, down 20 dB.
        Assert.Equal(-20.0, LocalNoise.None.Plus(NoiseKind.SteadyHash, 1).HeardDbm(Measured, 146, 0, canceller), 6);
        // Ten equal ones: a tenth of it, under half a decibel.
        var many = LocalNoise.None;
        for (int i = 0; i < 10; i++) many = many.Plus(NoiseKind.SteadyHash, 0.1);
        Assert.Equal(-0.45, many.HeardDbm(Measured, 146, 0, canceller), 2);
        // Nine tenths from one and a tenth from another: 0.9 goes to 0.009, so 0.109 is left, whatever order they came in.
        var mostly = LocalNoise.None.Plus(NoiseKind.Clicks, 0.1).Plus(NoiseKind.SteadyHash, 0.9);
        Assert.Equal(10 * Math.Log10(0.109), mostly.HeardDbm(Measured, 146, 0, canceller), 6);
        Assert.True(double.IsNegativeInfinity(LocalNoise.None.HeardDbm(Measured, 146, 0, canceller)));
    }

    [Fact]
    public void WhichSourceIsLoudestDependsOnTheBandAndOnTheOtherCures()
    {
        // At the reference the console is the louder; on 40 m the generator's clicks are about 36 dB up and it is not.
        var noise = LocalNoise.None.Plus(NoiseKind.Whistles, 1).Plus(NoiseKind.Clicks, 0.1);
        var canceller = new NoiseCuts(LoudestDb: 20);
        Assert.Equal(10 * Math.Log10(0.11), noise.HeardDbm(Measured, 146, 0, canceller), 6);
        double clicksOn40 = 0.1 * Math.Pow(10, Measured.ShiftDb(NoiseKind.Clicks, 7.1) / 10);
        Assert.Equal(10 * Math.Log10(1 + clicksOn40 / 100), noise.HeardDbm(Measured, 7.1, 0, canceller), 6);
        // With a notch filter for the console as well, the canceller is free for the clicks.
        Assert.Equal(10 * Math.Log10(Math.Pow(10, -1.5) + 0.001), noise.HeardDbm(Measured, 146, 0, new NoiseCuts(0, 15, 20)), 6);
    }

    [Fact]
    public void AnAntennasExtraPickUpAddsAndNothingStaysNothing()
    {
        var noise = LocalNoise.None.Plus(NoiseKind.Whistles, 1);
        Assert.Equal(4.0, noise.HeardDbm(Measured, 146, 4), 6);
        Assert.True(double.IsNegativeInfinity(LocalNoise.None.HeardDbm(Measured, 7.1, 4, new NoiseCuts(20))));
        Assert.True(double.IsNegativeInfinity(LocalNoise.None.TotalDbm));
    }

    [Fact]
    public void ShieldedGearIsHeardOnlyByWhatItUsesBeyondItsOwn()
    {
        // A dish of 80 W whose electronics are shielded: nothing alone, and a kilowatt's worth with a kilowatt of amplifier on it (MN13).
        Assert.Equal(0.0, MachineNoise.HeardWatts(80, 80));
        Assert.Equal(1000.0, MachineNoise.HeardWatts(1080, 80));
        Assert.Equal(80.0, MachineNoise.HeardWatts(80, 0));
        Assert.True(double.IsNegativeInfinity(MachineNoise.LevelNow(double.NaN, -117, -87, MachineNoise.HeardWatts(80, 80), false, 0.05, 0)));
        Assert.Equal(-87.0, MachineNoise.LevelNow(double.NaN, -117, -87, MachineNoise.HeardWatts(1080, 80), false, 0.05, 0), 6);
    }

    [Fact]
    public void ABlockUnderTwoCellsMergesNothing()
    {
        var points = new List<NoisePoint> { new(0, 0, 1, 5, NoiseKind.Clicks), new(0, 0, 1, 5, NoiseKind.Clicks) };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 1, merged, new Dictionary<(int, int, NoiseKind), NoiseMerge>());
        Assert.Equal(2, merged.Count);
    }
}
