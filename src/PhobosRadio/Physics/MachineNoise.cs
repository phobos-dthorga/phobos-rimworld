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
/// How machine noise changes with frequency (Radio 0.117.0, row MN5): each kind's slope in dB per decade, falling as frequency rises,
/// from a reference frequency where the levels are set. <b>Source</b>: ITU-R P.372-18 (09/2026), §6.1.1, eq. 17 and Table 1: the median
/// man-made noise figure Fam = c − d log f (f in MHz), d = 27.7 for city, residential and rural, valid 0.3 to 250 MHz; outside that
/// range the slope's ends are held. P.372 gives the slope for wideband noise only (its "AWGN"); the owner's card of 1 Dec 2026 gives
/// clicks the same slope and whistles none, both <b>authored</b>. <see cref="Scale"/> softens it (the setting "Machine noise on HF").
/// </summary>
public readonly struct NoiseSlopes
{
    public readonly double ReferenceMHz;
    public readonly double LowMHz;
    public readonly double HighMHz;
    public readonly double HashDbPerDecade;
    public readonly double ClicksDbPerDecade;
    public readonly double WhistlesDbPerDecade;
    public readonly double Scale;

    public NoiseSlopes(double referenceMHz, double lowMHz, double highMHz, double hashDbPerDecade, double clicksDbPerDecade,
                       double whistlesDbPerDecade, double scale)
    {
        ReferenceMHz = referenceMHz;
        LowMHz = lowMHz;
        HighMHz = highMHz;
        HashDbPerDecade = hashDbPerDecade;
        ClicksDbPerDecade = clicksDbPerDecade;
        WhistlesDbPerDecade = whistlesDbPerDecade;
        Scale = scale;
    }

    /// <summary>No slope at all: every band hears the levels as set.</summary>
    public static NoiseSlopes Flat => new(146, 0.3, 250, 0, 0, 0, 1);

    /// <summary>How much louder (positive) or quieter a kind is at this frequency than at the reference, in dB.</summary>
    public double ShiftDb(NoiseKind kind, double mhz)
    {
        double slope = kind switch
        {
            NoiseKind.SteadyHash => HashDbPerDecade,
            NoiseKind.Clicks => ClicksDbPerDecade,
            NoiseKind.Whistles => WhistlesDbPerDecade,
            _ => 0,
        };
        if (slope == 0 || !(mhz > 0)) return 0;
        double f = Math.Clamp(mhz, LowMHz, HighMHz), reference = Math.Clamp(ReferenceMHz, LowMHz, HighMHz);
        return -slope * Scale * Math.Log10(f / reference);
    }
}

/// <summary>
/// The colony's machine noise at one place, by kind, in milliwatts in 12.5 kHz at the reference frequency (Radio 0.117.0, rows MN4 and MN5):
/// kept apart so each band can shift each kind by its own slope, and a noise blanker can cut the clicks alone.
/// </summary>
public readonly struct LocalNoise
{
    public readonly double HashMw;
    public readonly double ClicksMw;
    public readonly double WhistlesMw;

    public LocalNoise(double hashMw, double clicksMw, double whistlesMw)
    {
        HashMw = hashMw;
        ClicksMw = clicksMw;
        WhistlesMw = whistlesMw;
    }

    public static LocalNoise None => default;

    public LocalNoise Plus(NoiseKind kind, double milliwatts) => kind switch
    {
        NoiseKind.Clicks => new(HashMw, ClicksMw + milliwatts, WhistlesMw),
        NoiseKind.Whistles => new(HashMw, ClicksMw, WhistlesMw + milliwatts),
        _ => new(HashMw + milliwatts, ClicksMw, WhistlesMw),
    };

    /// <summary>All of it at the reference frequency, in dBm; −∞ for none.</summary>
    public double TotalDbm => Decibels.MilliwattsToDbm(HashMw + ClicksMw + WhistlesMw);

    /// <summary>
    /// What a receiver on this frequency hears of it, in dBm: each kind shifted by its slope, its antenna's extra pick-up added
    /// (<paramref name="extraDb"/>), and its noise blanker's cut taken from the clicks alone (row MN4: a blanker gates out impulses, and
    /// does nothing against a steady hiss or a whistle). −∞ for none.
    /// </summary>
    public double HeardDbm(in NoiseSlopes slopes, double mhz, double extraDb, double clickCutDb)
    {
        double clicks = ClicksMw * Math.Pow(10.0, (slopes.ShiftDb(NoiseKind.Clicks, mhz) - Math.Max(clickCutDb, 0)) / 10.0);
        double hash = HashMw * Math.Pow(10.0, slopes.ShiftDb(NoiseKind.SteadyHash, mhz) / 10.0);
        double whistles = WhistlesMw * Math.Pow(10.0, slopes.ShiftDb(NoiseKind.Whistles, mhz) / 10.0);
        double total = Decibels.MilliwattsToDbm(clicks + hash + whistles);
        return double.IsNegativeInfinity(total) ? total : total + extraDb;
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
