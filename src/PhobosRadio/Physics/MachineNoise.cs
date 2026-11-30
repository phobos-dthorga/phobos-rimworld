using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// What kind of radio noise a machine makes (Radio 0.115.0; docs/development/radio-machine-noise.md). Today every kind but
/// <see cref="Quiet"/> is summed alike; the noise blanker reading the kind (only clicks are blankable) and a slope by band are rows MN4
/// and MN5, still to build.
/// </summary>
public enum NoiseKind
{
    /// <summary>Not given here: the next layer down decides.</summary>
    Unset,
    /// <summary>Makes no radio noise worth counting.</summary>
    Quiet,
    /// <summary>A steady broadband hiss: inverters, switching power supplies, LED drivers.</summary>
    SteadyHash,
    /// <summary>Impulses: ignition, brushed motors, thermostats, relays.</summary>
    Clicks,
    /// <summary>Narrow spikes from digital electronics: computers, consoles.</summary>
    Whistles,
}

/// <summary>Which of the owner's four layers decided a machine's noise (row MN2).</summary>
public enum NoiseLayer
{
    /// <summary>Its own tag, written for it by us or a tie-in.</summary>
    Named,
    /// <summary>What it does: its comps or its class.</summary>
    Function,
    /// <summary>Its Architect group.</summary>
    Group,
    /// <summary>Nothing knows it: counted by its power draw at a low figure.</summary>
    Stray,
}

/// <summary>The player's setting "How far the game guesses machine noise" (row MN8): each step adds a layer.</summary>
public enum NoiseGuessDepth
{
    NamedOnly,
    UpToFunction,
    UpToGroup,
    Everything,
}

/// <summary>A noise source before merging: a cell, its power in milliwatts at one metre, its reach and its kind.</summary>
public readonly struct NoisePoint
{
    public readonly int X;
    public readonly int Z;
    public readonly double Milliwatts;
    public readonly int RadiusCells;
    public readonly NoiseKind Kind;

    public NoisePoint(int x, int z, double milliwatts, int radiusCells, NoiseKind kind)
    {
        X = x;
        Z = z;
        Milliwatts = milliwatts;
        RadiusCells = radiusCells;
        Kind = kind;
    }
}

/// <summary>
/// The arithmetic of machine noise (Radio 0.115.0, rows MN2 and MN6), game-free. <b>Authored simplifications</b>: noise grows with a
/// machine's power by 10 log10 of its watts (twice the power, 3 dB more), capped; its reach is scaled from its level rather than taken
/// to the thermal floor, which for a generator would be the whole map; nearby sources are merged so the sum stays cheap.
/// </summary>
public static class MachineNoise
{
    /// <summary>Whether the player's depth lets a layer's guesses count. A named machine always counts.</summary>
    public static bool Allows(NoiseGuessDepth depth, NoiseLayer layer) => layer switch
    {
        NoiseLayer.Named => true,
        NoiseLayer.Function => depth >= NoiseGuessDepth.UpToFunction,
        NoiseLayer.Group => depth >= NoiseGuessDepth.UpToGroup,
        _ => depth >= NoiseGuessDepth.Everything,
    };

    /// <summary>
    /// A machine's noise at one metre, in dBm in 12.5 kHz, from its noise per watt and the watts it uses or makes now, no louder than the
    /// cap; −∞ for a machine at rest (no watts).
    /// </summary>
    public static double LevelDbm(double perWattDbm, double watts, double capDbm)
    {
        if (!(watts > 0) || double.IsNaN(perWattDbm)) return double.NegativeInfinity;
        return Math.Min(perWattDbm + 10.0 * Math.Log10(watts), capDbm);
    }

    /// <summary>
    /// How far a source of this level is counted, in cells: the reference reach at the reference level, scaled by the inverse-square law
    /// (20 dB louder reaches ten times as far), held between the least and the most. −∞ reaches nothing.
    /// </summary>
    public static int RadiusCells(double levelDbm, double referenceDbm, int referenceCells, int leastCells, int mostCells)
    {
        if (double.IsNegativeInfinity(levelDbm)) return 0;
        double cells = referenceCells * Math.Pow(10.0, (levelDbm - referenceDbm) / 20.0);
        return Math.Clamp((int)Math.Round(cells), leastCells, mostCells);
    }

    /// <summary>A level rounded to a step, so small swings (a thermostat, a bench going idle) do not count as a change.</summary>
    public static int Step(double levelDbm, double stepDb) =>
        double.IsNegativeInfinity(levelDbm) || stepDb <= 0 ? int.MinValue : (int)Math.Round(levelDbm / stepDb);

    /// <summary>
    /// Sources merged by block and kind (row MN6): every source of one kind in the same square of <paramref name="blockCells"/> becomes
    /// one, at the power-weighted centre of its members, with their power summed and the largest reach among them. Fills
    /// <paramref name="into"/> in a fixed order; a block size under 2 merges nothing. <paramref name="work"/> is a scratch table kept by
    /// the caller, so a snapshot allocates nothing once warm.
    /// </summary>
    public static void Merge(IReadOnlyList<NoisePoint> points, int blockCells, List<NoisePoint> into,
                             Dictionary<(int, int, NoiseKind), (double x, double z, double mw, int radius)> work)
    {
        into.Clear();
        if (blockCells < 2)
        {
            into.AddRange(points);
            return;
        }
        work.Clear();
        foreach (NoisePoint point in points)
        {
            if (!(point.Milliwatts > 0)) continue;
            var key = (FloorDiv(point.X, blockCells), FloorDiv(point.Z, blockCells), point.Kind);
            work.TryGetValue(key, out var sum);
            work[key] = (sum.x + point.X * point.Milliwatts, sum.z + point.Z * point.Milliwatts, sum.mw + point.Milliwatts,
                         Math.Max(sum.radius, point.RadiusCells));
        }
        foreach (var entry in work)
        {
            var (x, z, mw, radius) = entry.Value;
            into.Add(new NoisePoint((int)Math.Round(x / mw), (int)Math.Round(z / mw), mw, radius, entry.Key.Item3));
        }
        into.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.Kind.CompareTo(b.Kind));
    }

    static int FloorDiv(int value, int by) => value >= 0 ? value / by : (value - by + 1) / by;
}
