using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>
/// The noise kept at antennas' cells from one snapshot to the next (Radio 0.580.0; docs/development/performance-savings.md, round six): a sum
/// that is kept is the sum a fresh pass over the new sources would give, and a cell no changed source reaches is really kept.
/// </summary>
public class KeptNoiseTests
{
    const float Metres = 2f, Fade = 0.7f;

    /// <summary>The sum as the noise service makes it: every source in turn, the carried ones silent on their own cell.</summary>
    static LocalNoise Fresh(IReadOnlyList<NoiseReach> sources, int x, int z, float fade = Fade)
    {
        LocalNoise noise = LocalNoise.None;
        foreach (NoiseReach source in sources)
        {
            double dx = source.X - x, dz = source.Z - z;
            if (source.Carried && dx == 0 && dz == 0) continue;
            double milliwatts = NoiseFloor.ReachingMilliwatts(source.MilliwattsAt1m, dx * dx + dz * dz, Metres, source.RadiusCells, fade);
            if (milliwatts > 0) noise = noise.Plus(source.Kind, milliwatts);
        }
        return noise;
    }

    static void Same(LocalNoise want, LocalNoise got)
    {
        Close(want.HashMw, got.HashMw);
        Close(want.ClicksMw, got.ClicksMw);
        Close(want.WhistlesMw, got.WhistlesMw);
        Assert.Equal(want.LoudestHashMw, got.LoudestHashMw);
        Assert.Equal(want.LoudestClicksMw, got.LoudestClicksMw);
        Assert.Equal(want.LoudestWhistlesMw, got.LoudestWhistlesMw);
    }

    // The order sources are added in may differ from a fresh sum's: the last bits of a double, never more.
    static void Close(double want, double got) => Assert.True(Math.Abs(want - got) <= 1e-12 * Math.Max(Math.Abs(want), 1e-300), $"{want} against {got}");

    static NoiseReach Random(Random random) => new(random.Next(0, 250), random.Next(0, 250), Math.Pow(10, random.NextDouble() * 6 - 9),
        random.Next(3, 40), (NoiseKind)random.Next((int)NoiseKind.SteadyHash, (int)NoiseKind.Whistles + 1), random.NextDouble() < 0.1);

    [Fact]
    public void WhatIsKeptIsWhatAFreshSumGives()
    {
        var random = new Random(11);
        for (int world = 0; world < 20; world++)
        {
            var sources = new List<NoiseReach>();
            for (int i = random.Next(1, 120); i > 0; i--) sources.Add(Random(random));
            var cells = new List<(int X, int Z)>();
            for (int i = random.Next(5, 200); i > 0; i--) cells.Add((random.Next(0, 250), random.Next(0, 250)));
            var kept = new KeptNoise();
            kept.Sources(sources, Fade);
            int keptOver = 0;
            for (int snapshot = 0; snapshot < 12; snapshot++)
            {
                // Every cell is asked, as the radio net asks both ends of every link each round.
                foreach ((int x, int z) in cells)
                    if (!kept.TryGet(x, z, out _)) kept.Set(x, z, Fresh(sources, x, z));
                // A few sources change their load, a few go, a few come, and now and then the whole list is turned about.
                var before = new List<NoiseReach>(sources);
                for (int i = random.Next(0, 4); i > 0 && sources.Count > 0; i--)
                {
                    int at = random.Next(sources.Count);
                    sources[at] = sources[at] with { MilliwattsAt1m = sources[at].MilliwattsAt1m * (1 + random.NextDouble()) };
                }
                for (int i = random.Next(0, 3); i > 0 && sources.Count > 1; i--) sources.RemoveAt(random.Next(sources.Count));
                for (int i = random.Next(0, 3); i > 0; i--) sources.Add(Random(random));
                if (random.NextDouble() < 0.3) sources.Reverse();
                kept.Sources(sources, Fade);
                foreach ((int x, int z) in cells)
                {
                    bool touched = Touched(before, sources, x, z);
                    bool held = kept.TryGet(x, z, out LocalNoise noise);
                    if (held) Same(Fresh(sources, x, z), noise);
                    // What no changed source reaches is kept: the saving is real, not only safe.
                    if (!touched) Assert.True(held, $"a cell no changed source reaches was thrown away, world {world}, snapshot {snapshot}");
                    if (held) keptOver++;
                }
            }
            Assert.True(keptOver > 0);
        }
    }

    /// <summary>Whether a source that is in one list and not, as often, in the other reaches the cell.</summary>
    static bool Touched(List<NoiseReach> before, List<NoiseReach> now, int x, int z)
    {
        var counts = new Dictionary<NoiseReach, int>();
        foreach (NoiseReach one in before) counts[one] = counts.GetValueOrDefault(one) + 1;
        foreach (NoiseReach one in now) counts[one] = counts.GetValueOrDefault(one) - 1;
        foreach (KeyValuePair<NoiseReach, int> one in counts)
            if (one.Value != 0 && one.Key.Reaches(x, z)) return true;
        return false;
    }

    [Fact]
    public void OneOfTwoAlikeGoingIsSeen()
    {
        var twin = new NoiseReach(10, 10, 1e-6, 20, NoiseKind.SteadyHash, false);
        var sources = new List<NoiseReach> { twin, twin };
        var kept = new KeptNoise();
        kept.Sources(sources, Fade);
        kept.Set(12, 10, Fresh(sources, 12, 10));
        sources.RemoveAt(0);
        Assert.Equal(1, kept.Sources(sources, Fade));
        Assert.False(kept.TryGet(12, 10, out _));
    }

    [Fact]
    public void ACellNobodyAsksAboutIsLetGo()
    {
        var sources = new List<NoiseReach> { new(10, 10, 1e-6, 20, NoiseKind.Clicks, false) };
        var kept = new KeptNoise();
        kept.Sources(sources, Fade);
        kept.Set(12, 10, Fresh(sources, 12, 10));
        kept.Set(200, 200, Fresh(sources, 200, 200));
        // The same sources again: both were set in the round just ended, so both stand.
        Assert.Equal(0, kept.Sources(sources, Fade));
        // Only one is asked about in this round; the other goes at the next snapshot, so a walker's old cells never pile up.
        Assert.True(kept.TryGet(12, 10, out _));
        Assert.Equal(1, kept.Sources(sources, Fade));
        Assert.True(kept.TryGet(12, 10, out _));
        Assert.False(kept.TryGet(200, 200, out _));
    }

    [Fact]
    public void ANewFadeLeavesNothingStanding()
    {
        var sources = new List<NoiseReach> { new(10, 10, 1e-6, 20, NoiseKind.Whistles, false) };
        var kept = new KeptNoise();
        kept.Sources(sources, Fade);
        kept.Set(12, 10, Fresh(sources, 12, 10));
        Assert.Equal(1, kept.Sources(sources, 0.5f));
        Assert.Equal(0, kept.Count);
    }

    [Fact]
    public void ASourceReachesOnlyInsideItsRadius()
    {
        var source = new NoiseReach(10, 10, 1e-6, 5, NoiseKind.SteadyHash, false);
        Assert.True(source.Reaches(14, 10));
        Assert.False(source.Reaches(15, 10));
        // The same edge the sum itself has: nothing at the radius or past it.
        Assert.Equal(0, NoiseFloor.ReachingMilliwatts(source.MilliwattsAt1m, 25, Metres, source.RadiusCells, Fade));
        Assert.True(NoiseFloor.ReachingMilliwatts(source.MilliwattsAt1m, 16, Metres, source.RadiusCells, Fade) > 0);
    }
}
