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
        // The chemfuel generator's own tag is -60 dBm at 1 kW, which is -90 dBm a watt.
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
    public void ReachScalesWithLevelAndIsHeldInBounds()
    {
        Assert.Equal(12, MachineNoise.RadiusCells(-70, -70, 12, 3, 24));
        Assert.Equal(24, MachineNoise.RadiusCells(-64, -70, 12, 3, 24));   // 6 dB louder, twice as far
        Assert.Equal(6, MachineNoise.RadiusCells(-76, -70, 12, 3, 24));
        Assert.Equal(3, MachineNoise.RadiusCells(-100, -70, 12, 3, 24));
        Assert.Equal(24, MachineNoise.RadiusCells(-30, -70, 12, 3, 24));
        Assert.Equal(0, MachineNoise.RadiusCells(double.NegativeInfinity, -70, 12, 3, 24));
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
            new(0, 0, 1.0, 5, NoiseKind.SteadyHash),
            new(6, 0, 3.0, 9, NoiseKind.SteadyHash),
            new(2, 2, 2.0, 4, NoiseKind.Clicks),     // same block, other kind: kept apart
            new(9, 0, 1.0, 5, NoiseKind.SteadyHash), // next block
            new(-1, 0, 1.0, 5, NoiseKind.SteadyHash), // the block left of zero
        };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 8, merged, new Dictionary<(int, int, NoiseKind), (double, double, double, int)>());
        Assert.Equal(4, merged.Count);
        NoisePoint hash = merged.Find(p => p.Kind == NoiseKind.SteadyHash && p.X >= 0 && p.X < 8);
        Assert.Equal(4.0, hash.Milliwatts, 6);
        Assert.Equal(4, hash.X);                    // (0*1 + 6*3) / 4 = 4.5, rounded to even
        Assert.Equal(9, hash.RadiusCells);
        Assert.Contains(merged, p => p.Kind == NoiseKind.Clicks && p.Milliwatts == 2.0);
        Assert.Contains(merged, p => p.X == -1);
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
        Assert.Equal(3.01, noise.HeardDbm(Measured, 146, 0, 0), 2);
        Assert.Equal(0.04, noise.HeardDbm(Measured, 146, 0, 20), 2);
        var hashOnly = LocalNoise.None.Plus(NoiseKind.SteadyHash, 1);
        Assert.Equal(0.0, hashOnly.HeardDbm(Measured, 146, 0, 20), 6);
    }

    [Fact]
    public void AnAntennasExtraPickUpAddsAndNothingStaysNothing()
    {
        var noise = LocalNoise.None.Plus(NoiseKind.Whistles, 1);
        Assert.Equal(4.0, noise.HeardDbm(Measured, 146, 4, 0), 6);
        Assert.True(double.IsNegativeInfinity(LocalNoise.None.HeardDbm(Measured, 7.1, 4, 20)));
        Assert.True(double.IsNegativeInfinity(LocalNoise.None.TotalDbm));
    }

    [Fact]
    public void ABlockUnderTwoCellsMergesNothing()
    {
        var points = new List<NoisePoint> { new(0, 0, 1, 5, NoiseKind.Clicks), new(0, 0, 1, 5, NoiseKind.Clicks) };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 1, merged, new Dictionary<(int, int, NoiseKind), (double, double, double, int)>());
        Assert.Equal(2, merged.Count);
    }
}
