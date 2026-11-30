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

    [Fact]
    public void ABlockUnderTwoCellsMergesNothing()
    {
        var points = new List<NoisePoint> { new(0, 0, 1, 5, NoiseKind.Clicks), new(0, 0, 1, 5, NoiseKind.Clicks) };
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, 1, merged, new Dictionary<(int, int, NoiseKind), (double, double, double, int)>());
        Assert.Equal(2, merged.Count);
    }
}
