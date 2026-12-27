using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// What kind of radio noise a machine makes (Radio 0.115.0; docs/development/radio-machine-noise.md). Each kind has its own slope by band, a
/// noise blanker cuts clicks alone (Radio 0.117.0), and a software radio tunes round whistles (Radio 0.158.0).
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

/// <summary>
/// A noise source: a cell, its power in milliwatts at one metre, its reach in cells (0 for one worked out from its level once merged) and its
/// kind. <see cref="Machine"/> is the caller's number for the machine it is, and after a merge the loudest of those in it (Radio 0.158.0).
/// </summary>
public readonly struct NoisePoint
{
    public readonly int X;
    public readonly int Z;
    public readonly double Milliwatts;
    public readonly int RadiusCells;
    public readonly NoiseKind Kind;
    public readonly int Machine;

    public NoisePoint(int x, int z, double milliwatts, int radiusCells, NoiseKind kind, int machine = -1)
    {
        Machine = machine;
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

    /// <summary>What a kind is multiplied by for a receiver on this frequency with these cures (Radio 0.164.0): its slope, less its own cure.</summary>
    public double Weight(NoiseKind kind, double mhz, in NoiseCuts cuts) => Math.Pow(10.0, (ShiftDb(kind, mhz) - cuts.Of(kind)) / 10.0);
}

/// <summary>
/// What a receiver's own gear spares it of machine noise, in dB (Radio 0.164.0; docs/development/radio-upgrades-review.md, RU15 and RU16): a noise
/// blanker's cut of the clicks, a notch filter's or a software radio's of the whistles, and a noise canceller's of the loudest source alone. Each
/// is authored in its Def.
/// </summary>
public readonly record struct NoiseCuts(double ClicksDb = 0, double WhistlesDb = 0, double LoudestDb = 0)
{
    /// <summary>The cure for one kind. A steady hiss has none of its own.</summary>
    public double Of(NoiseKind kind) => kind switch
    {
        NoiseKind.Clicks => Math.Max(ClicksDb, 0),
        NoiseKind.Whistles => Math.Max(WhistlesDb, 0),
        _ => 0,
    };

    /// <summary>The share of the loudest source left after a canceller: 1 without one.</summary>
    public double LoudestKept => LoudestDb > 0 ? Math.Pow(10.0, -LoudestDb / 10.0) : 1.0;
}

/// <summary>
/// Sources being merged (<see cref="MachineNoise.Merge"/>): where they stand by weight, their power, the largest reach among them (0 as soon as
/// one of them is to be worked out from its level) and the loudest.
/// </summary>
public readonly record struct NoiseMerge(double X, double Z, double Milliwatts, int RadiusCells, double LoudestMilliwatts, int Machine);

/// <summary>
/// The colony's machine noise at one place, by kind, in milliwatts in 12.5 kHz at the reference frequency (Radio 0.117.0, rows MN4 and MN5):
/// kept apart so each band can shift each kind by its own slope, and a noise blanker can cut the clicks alone. Since Radio 0.164.0 it also keeps
/// the loudest one source of each kind, for a noise canceller: which of the three is loudest depends on the band, as their slopes differ.
/// </summary>
public readonly struct LocalNoise
{
    public readonly double HashMw;
    public readonly double ClicksMw;
    public readonly double WhistlesMw;
    public readonly double LoudestHashMw;
    public readonly double LoudestClicksMw;
    public readonly double LoudestWhistlesMw;

    private LocalNoise(double hashMw, double clicksMw, double whistlesMw, double loudestHashMw, double loudestClicksMw, double loudestWhistlesMw)
    {
        HashMw = hashMw;
        ClicksMw = clicksMw;
        WhistlesMw = whistlesMw;
        LoudestHashMw = loudestHashMw;
        LoudestClicksMw = loudestClicksMw;
        LoudestWhistlesMw = loudestWhistlesMw;
    }

    public static LocalNoise None => default;

    /// <summary>With one more source: each call is one source, which is how the loudest is known.</summary>
    public LocalNoise Plus(NoiseKind kind, double milliwatts) => kind switch
    {
        NoiseKind.Clicks => new(HashMw, ClicksMw + milliwatts, WhistlesMw, LoudestHashMw, Math.Max(LoudestClicksMw, milliwatts), LoudestWhistlesMw),
        NoiseKind.Whistles => new(HashMw, ClicksMw, WhistlesMw + milliwatts, LoudestHashMw, LoudestClicksMw, Math.Max(LoudestWhistlesMw, milliwatts)),
        _ => new(HashMw + milliwatts, ClicksMw, WhistlesMw, Math.Max(LoudestHashMw, milliwatts), LoudestClicksMw, LoudestWhistlesMw),
    };

    /// <summary>
    /// What it is as one number, each figure rounded to <paramref name="stepDb"/> (fault-read 16 Dec 2026, F1): equal for the same noise, and for
    /// noise that swung by less than a step, so the radio net keeps a link while the machines near its ends hum on as they were.
    /// </summary>
    public int Print(double stepDb)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(HashMw), stepDb);
            hash = hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(ClicksMw), stepDb);
            hash = hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(WhistlesMw), stepDb);
            hash = hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(LoudestHashMw), stepDb);
            hash = hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(LoudestClicksMw), stepDb);
            return hash * 31 + MachineNoise.Step(Decibels.MilliwattsToDbm(LoudestWhistlesMw), stepDb);
        }
    }

    /// <summary>All of it at the reference frequency, in dBm; −∞ for none.</summary>
    public double TotalDbm => Decibels.MilliwattsToDbm(HashMw + ClicksMw + WhistlesMw);

    /// <summary>
    /// What a receiver on this frequency hears of it, in dBm: each kind shifted by its slope, its antenna's extra pick-up added
    /// (<paramref name="extraDb"/>), and what its gear spares it taken off (<paramref name="cuts"/>). A noise blanker's cut is from the clicks
    /// alone (row MN4: it gates out impulses, and does nothing against a steady hiss or a whistle). A software radio's, and a notch filter's, is
    /// from the whistles alone: a whistle stands on one frequency, and is tuned beside or notched out. A noise canceller's is from the one source
    /// loudest to this receiver, after the others: a second antenna's signal is turned against the first's for one direction only, so one loud
    /// neighbour goes and many equal ones stay. −∞ for none.
    /// </summary>
    public double HeardDbm(in NoiseSlopes slopes, double mhz, double extraDb, in NoiseCuts cuts = default)
    {
        double hash = slopes.Weight(NoiseKind.SteadyHash, mhz, cuts), clicks = slopes.Weight(NoiseKind.Clicks, mhz, cuts),
            whistles = slopes.Weight(NoiseKind.Whistles, mhz, cuts);
        double sum = HashMw * hash + ClicksMw * clicks + WhistlesMw * whistles;
        if (cuts.LoudestDb > 0)
            sum -= (1.0 - cuts.LoudestKept) * Math.Max(LoudestHashMw * hash, Math.Max(LoudestClicksMw * clicks, LoudestWhistlesMw * whistles));
        double total = Decibels.MilliwattsToDbm(sum);
        return double.IsNegativeInfinity(total) ? total : total + extraDb;
    }
}

/// <summary>
/// The arithmetic of machine noise (Radio 0.115.0, rows MN2 and MN6), game-free. <b>Authored simplifications</b>: noise grows with a
/// machine's power by 10 log10 of its watts (twice the power, 3 dB more), capped; it is counted out to where it falls to a quiet receiver's
/// own floor, but no further than a cap; nearby sources are merged so the sum stays cheap.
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

    /// <summary>The watts heard of a machine whose own gear is shielded up to so many (Radio 0.564.0): what it uses beyond them, and none under.</summary>
    public static double HeardWatts(double watts, double shieldedWatts) => shieldedWatts > 0 ? Math.Max(watts - shieldedWatts, 0.0) : watts;

    /// <summary>
    /// A machine's noise at one metre as it is now (Radio 0.158.0; here, game-free, since 0.563.1, so <c>scripts/machine-noise.py colony</c> runs the
    /// very sum the game does): its own level (<paramref name="fixedDbm"/>, NaN for none) or one from its watts, a machine standing by at
    /// <paramref name="restShare"/> of its power, and what its wear adds. −∞ for a machine with no power of its own to make noise with.
    /// </summary>
    public static double LevelNow(double fixedDbm, double perWattDbm, double capDbm, double watts, bool atRest, double restShare, double wornDb)
    {
        double level = double.IsNaN(fixedDbm) ? LevelDbm(perWattDbm, atRest ? watts * restShare : watts, capDbm)
            : atRest ? fixedDbm + 10.0 * Math.Log10(Math.Max(restShare, 1e-6)) : fixedDbm;
        return double.IsNegativeInfinity(level) ? level : level + wornDb;
    }

    /// <summary>
    /// How far a source of this level is counted, in cells (Radio 0.158.0): to where the inverse-square law brings it down to
    /// <paramref name="floorDbm"/>, a quiet receiver's own noise, held between the least and the most. −∞ reaches nothing. Until 0.158.0 it was
    /// scaled from 12 cells at -70 dBm and held to 24, so a loud machine stopped counting while still far over every receiver's floor.
    /// </summary>
    public static int RadiusCells(double levelDbm, double floorDbm, double metresPerCell, int leastCells, int mostCells)
    {
        if (double.IsNegativeInfinity(levelDbm)) return 0;
        double cells = Math.Pow(10.0, (levelDbm - floorDbm) / 20.0) / Math.Max(metresPerCell, 0.01);
        return (int)Math.Round(Math.Clamp(cells, leastCells, mostCells));
    }

    /// <summary>
    /// What a machine's wear adds to its noise, in dB (Radio 0.158.0, row MN11): nothing above <paramref name="soundShare"/> of its hit points,
    /// then evenly more down to <paramref name="mostDb"/> at none, as worn brushes, cracked insulation and loose joints arc. Authored.
    /// </summary>
    public static double WornDb(double share, double soundShare, double mostDb) =>
        soundShare <= 0 || !(share < soundShare) ? 0.0 : mostDb * (1.0 - Math.Max(share, 0.0) / soundShare);

    /// <summary>A level rounded to a step, so small swings (a thermostat, a bench going idle) do not count as a change.</summary>
    public static int Step(double levelDbm, double stepDb) =>
        double.IsNegativeInfinity(levelDbm) || stepDb <= 0 ? int.MinValue : (int)Math.Round(levelDbm / stepDb);

    /// <summary>
    /// Sources merged by block and kind (row MN6): every source of one kind in the same square of <paramref name="blockCells"/> becomes
    /// one, at the power-weighted centre of its members, with their power summed, the largest reach among them (0, to be worked out from the
    /// sum, as soon as one gives none) and the loudest member's number. Fills
    /// <paramref name="into"/> in a fixed order; a block size under 2 merges nothing. <paramref name="work"/> is a scratch table kept by
    /// the caller, so a snapshot allocates nothing once warm.
    /// </summary>
    public static void Merge(IReadOnlyList<NoisePoint> points, int blockCells, List<NoisePoint> into,
                             Dictionary<(int, int, NoiseKind), NoiseMerge> work)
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
            bool first = !work.TryGetValue(key, out NoiseMerge sum), louder = first || point.Milliwatts > sum.LoudestMilliwatts;
            work[key] = new NoiseMerge(sum.X + point.X * point.Milliwatts, sum.Z + point.Z * point.Milliwatts, sum.Milliwatts + point.Milliwatts,
                first ? point.RadiusCells : sum.RadiusCells == 0 || point.RadiusCells == 0 ? 0 : Math.Max(sum.RadiusCells, point.RadiusCells),
                louder ? point.Milliwatts : sum.LoudestMilliwatts, louder ? point.Machine : sum.Machine);
        }
        foreach (var entry in work)
        {
            NoiseMerge sum = entry.Value;
            into.Add(new NoisePoint((int)Math.Round(sum.X / sum.Milliwatts), (int)Math.Round(sum.Z / sum.Milliwatts), sum.Milliwatts, sum.RadiusCells,
                entry.Key.Item3, sum.Machine));
        }
        into.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.Kind.CompareTo(b.Kind));
    }

    static int FloorDiv(int value, int by) => value >= 0 ? value / by : (value - by + 1) / by;
}
