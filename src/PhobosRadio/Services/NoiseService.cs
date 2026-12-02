using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The colony's own electrical noise. A snapshot is taken once per recompute from the map's power nets: every machine the owner's four
/// layers make noisy (<see cref="MachineNoiseProfiles"/>; since Radio 0.115.0, only Defs tagged with <see cref="RadioNoiseExtension"/>
/// before), merged by block; endpoints then sum the few sources in range. Nothing here walks cells, and asking about a cell allocates nothing (the coverage overlay asks for every cell it paints).
/// <para>Since Radio 0.45.0 it holds the map's jammers too (<see cref="RadioJamming"/>; docs/development/electronic-warfare.md, EW1), while the
/// setting "Jamming reaches radios" is on. A jammer has no radius: its noise falls off by free space across the whole map, as a signal does.
/// Cost: one more source per jammer, summed at each end of each link and each painted cell; jammers are few (none to three on a map).</para>
/// </summary>
public sealed class NoiseService
{
    private readonly struct Source
    {
        public readonly IntVec3 Cell;
        public readonly float LevelDbmAt1m;
        public readonly int RadiusCells;
        /// <summary>What kind of noise it is (Radio 0.115.0): kept for the noise blanker and the bands (rows MN4 and MN5).</summary>
        public readonly NoiseKind Kind;

        public Source(IntVec3 cell, float levelDbmAt1m, int radiusCells, NoiseKind kind)
        {
            Cell = cell;
            LevelDbmAt1m = levelDbmAt1m;
            RadiusCells = radiusCells;
            Kind = kind;
        }
    }

    /// <summary>A jammer as the snapshot holds it: its power, the width it spreads that over, and the bands it covers (null: all).</summary>
    private readonly struct Jam
    {
        public readonly IntVec3 Cell;
        public readonly double RadiatedDbm;
        public readonly double SpanHz;
        public readonly HashSet<BandDef>? Bands;

        public Jam(IntVec3 cell, double radiatedDbm, double spanHz, HashSet<BandDef>? bands)
        {
            Cell = cell;
            RadiatedDbm = radiatedDbm;
            SpanHz = spanHz;
            Bands = bands;
        }

        public bool Covers(BandDef band) => Bands == null || Bands.Contains(band);
    }

    private static double allBandsSpanHz = -1;
    private readonly List<Source> sources = new();
    /// <summary>The snapshot's machines before merging, the merged sources and the merge's scratch table, kept so a snapshot allocates nothing.</summary>
    private readonly List<NoisePoint> points = new();
    private readonly List<NoisePoint> merged = new();
    private readonly Dictionary<(int, int, NoiseKind), (double x, double z, double mw, int radius)> mergeWork = new();
    private readonly List<Jam> jams = new();
    private readonly List<RadioJammer> collected = new();
    private float fadeStartFraction = 1f;

    public int SourceCount => sources.Count;

    /// <summary>How many jammers the last snapshot heard.</summary>
    public int JammerCount => jams.Count;

    /// <summary>The width of every band the radio knows, in Hz: what a jammer naming no bands spreads its power over.</summary>
    private static double AllBandsSpanHz
    {
        get
        {
            if (allBandsSpanHz < 0)
            {
                allBandsSpanHz = 0;
                // Radio 0.151.0: a jammer that names no bands jams those people talk on; a dish's narrow beam is not among them.
                foreach (var band in DefDatabase<BandDef>.AllDefsListForReading) if (!band.Microwave) allBandsSpanHz += SpanHz(band);
            }
            return allBandsSpanHz;
        }
    }

    private static double SpanHz(BandDef band) => (band.highMHz - band.lowMHz) * 1e6;

    /// <summary>The width a jammer spreads its power over: its bands' widths together, or every band's for null (Radio 0.75.0: shared with
    /// jammers over a world tile, EW3, so the two sums cannot disagree).</summary>
    internal static double SpanOf(IReadOnlyList<BandDef>? bands)
    {
        if (bands == null) return AllBandsSpanHz;
        double span = 0;
        foreach (var band in bands) span += SpanHz(band);
        return span;
    }

    /// <summary>
    /// Changes whenever the snapshot holds different sources (one switched on or off, built, moved or gone), so a picture drawn from
    /// an earlier snapshot knows to redraw. Equal snapshots give equal signatures.
    /// </summary>
    public int Signature { get; private set; }

    /// <summary>
    /// The colony's machines as noise (Radio 0.115.0; docs/development/radio-machine-noise.md, rows MN2, MN6 and MN8): every machine on a
    /// power net, and the few tagged types noisy without power, each by the owner's four layers and the depth the player chose, then
    /// merged by block and kind. Cost: one pass over the map's power nets (never every building, never GetComp), a dictionary lookup per
    /// machine, and the merge; the per-cell sum then runs over the merged sources only.
    /// </summary>
    public void Snapshot(Map map, RadioRulesDef rules)
    {
        sources.Clear();
        points.Clear();
        fadeStartFraction = rules.noiseFadeStartFraction;
        RadioMachineNoiseDef machines = RadioMachineNoiseDef.Current;
        NoiseGuessDepth depth = RadioMod.Settings.machineNoiseDepth;
        foreach (PowerNet net in map.powerNetManager.AllNetsListForReading)
        {
            foreach (CompPowerTrader trader in net.powerComps) Count(trader.parent, trader, machines, depth);
            foreach (CompPowerBattery battery in net.batteryComps) Count(battery.parent, battery, machines, depth);
        }
        foreach (ThingDef def in MachineNoiseProfiles.AlwaysNoisy)
            foreach (Building building in map.listerBuildings.AllBuildingsColonistOfDef(def)) Count(building, null, machines, depth);

        MachineNoise.Merge(points, machines.mergeBlockCells, merged, mergeWork);
        if (merged.Count < points.Count && Seen.Wants("radio.machine-noise-merged"))
            Seen.Note("radio.machine-noise-merged", null, points.Count + " machines as " + merged.Count + " sources");
        var signature = 17;
        foreach (NoisePoint point in merged)
        {
            double level = Decibels.MilliwattsToDbm(point.Milliwatts);
            sources.Add(new Source(new IntVec3(point.X, 0, point.Z), (float)level, point.RadiusCells, point.Kind));
            signature = unchecked(signature * 31 + Gen.HashCombineInt(Gen.HashCombineInt(point.X, point.Z), point.RadiusCells)
                                  + MachineNoise.Step(level, machines.signatureStepDb) * 7 + (int)point.Kind);
        }
        signature = SnapshotJammers(map, signature);
        Signature = unchecked(signature * 31 + sources.Count * 7 + jams.Count);
    }

    /// <summary>One machine into the snapshot, when its layer counts and it is making noise now.</summary>
    private void Count(ThingWithComps thing, CompPower? power, RadioMachineNoiseDef machines, NoiseGuessDepth depth)
    {
        if (thing is not Building building || building.Faction != Faction.OfPlayer || !building.Spawned) return;
        if (MachineNoiseProfiles.For(building.def) is not { } profile || !MachineNoise.Allows(depth, profile.Layer)) return;
        if ((power == null) != (profile.When == NoiseWhen.Always)) return;  // an always-noisy type is counted by its Def, once
        if (profile.Computer && !RadioMod.Settings.terminalNoise) return;
        if (!IsActive(profile.When, power)) return;
        float watts = power == null ? machines.wattsWithoutTrader : MachineNoiseProfiles.WattsOf(power, machines);
        double level = profile.LevelDbm(watts);
        if (double.IsNegativeInfinity(level)) return;
        points.Add(new NoisePoint(building.Position.x, building.Position.z, Decibels.ToMilliwatts(level), profile.Radius(level, machines),
                                  profile.Kind));
        // Seen in play (Radio 0.115.0, row 902): a machine counted, by the layer that decided it.
        string layer = LayerWord(profile.Layer);
        if (Seen.Wants("radio.machine-noise", building, layer))
            Seen.Note("radio.machine-noise", building, profile.Why + ", " + level.ToString("0") + " dBm at 1 m", layer);
    }

    static string LayerWord(NoiseLayer layer) => layer switch
    {
        NoiseLayer.Named => "named",
        NoiseLayer.Function => "function",
        NoiseLayer.Group => "group",
        _ => "stray",
    };

    /// <summary>The map's jammers, while the setting lets them reach radios (Radio 0.45.0, EW1).</summary>
    private int SnapshotJammers(Map map, int signature)
    {
        jams.Clear();
        if (!RadioMod.Settings.jammingReachesRadios || !RadioJamming.Any) return signature;
        collected.Clear();
        RadioJamming.Collect(map, collected);
        foreach (var jammer in collected)
        {
            HashSet<BandDef>? bands = jammer.Bands == null ? null : new HashSet<BandDef>(jammer.Bands);
            var span = SpanOf(jammer.Bands);
            if (span <= 0) continue;
            jams.Add(new Jam(jammer.Cell, Decibels.FromWatts(jammer.RadiatedWatts), span, bands));
            signature = unchecked(signature * 31 + Gen.HashCombineInt(jammer.Cell.GetHashCode(), (int)jammer.RadiatedWatts) + (bands?.Count ?? -1));
            // Seen in play (Radio 0.45.0, row 707): a jammer heard by the radio, and whose.
            var whose = jammer.Source?.Faction == Faction.OfPlayer ? "ours" : "theirs";
            if (jammer.Source != null && Seen.Wants("radio.jamming", jammer.Source, whose))
                Seen.Note("radio.jamming", jammer.Source, jammer.RadiatedWatts.ToString("0") + " W sent out", whose);
        }
        collected.Clear();
        return signature;
    }

    /// <summary>Whether a machine is making noise now, from the power comp the net handed over (no GetComp).</summary>
    private static bool IsActive(NoiseWhen when, CompPower? power)
    {
        switch (when)
        {
            case NoiseWhen.Always:
                return true;
            case NoiseWhen.Connected:
                return power?.PowerNet != null;
            default:
                if (power is not CompPowerTrader trader) return power is CompPowerBattery { PowerNet: not null };
                if (!trader.PowerOn) return false;
                // A generator out of fuel stays "on" and simply produces nothing.
                return trader is not CompPowerPlant plant || plant.PowerOutput > 0f;
        }
    }

    /// <summary>
    /// Local noise at a cell in dBm in the reference bandwidth (12.5 kHz; <see cref="NoiseFloor.TotalDbm"/> scales it to a mode's), at the
    /// reference frequency, all kinds together, or −∞ when no source reaches it. A link's receiver hears it by band and through its noise
    /// blanker with <see cref="LocalNoiseAt"/> instead (Radio 0.117.0).
    /// </summary>
    public double LocalNoiseDbm(IntVec3 cell, float metresPerCell) => LocalNoiseAt(cell, metresPerCell).TotalDbm;

    /// <summary>
    /// Local noise at a cell by kind (Radio 0.117.0, rows MN4 and MN5), at the reference frequency: each source by the inverse-square law,
    /// faded to nothing towards its radius (<see cref="NoiseFloor.FadeDb"/>), power-summed by kind, so each band can shift each kind by its
    /// slope and a blanker can cut the clicks alone (<see cref="LocalNoise.HeardDbm"/>). One pass over the merged sources whatever the
    /// band: a source's reach is the same on every band, only its loudness shifts (a simplification, for the cost). Jammers are not in it:
    /// they are asked for by band, <see cref="JammingDbm"/>. Allocates nothing.
    /// </summary>
    public LocalNoise LocalNoiseAt(IntVec3 cell, float metresPerCell)
    {
        var noise = LocalNoise.None;
        foreach (var source in sources)
        {
            var distanceCells = source.Cell.DistanceTo(cell);
            var fade = NoiseFloor.FadeDb(distanceCells, source.RadiusCells, fadeStartFraction);
            if (double.IsNegativeInfinity(fade)) continue;
            noise = noise.Plus(source.Kind, Decibels.ToMilliwatts(NoiseFloor.AtDistanceDbm(source.LevelDbmAt1m, distanceCells * metresPerCell) + fade));
        }
        return noise;
    }

    /// <summary>Each kind's slope by band now, with the player's setting (Radio 0.117.0, row MN5).</summary>
    public static NoiseSlopes Slopes => RadioMachineNoiseDef.Current.Slopes(RadioMod.Settings.gentlerMachineNoiseOnHf);

    /// <summary>
    /// Jamming reaching a 0 dBi antenna at a cell, in dBm within a receiver's bandwidth on one band, or −∞ when no jammer covers that
    /// band (Radio 0.45.0, EW1): each jammer by free space (<see cref="Jamming.AtAntennaDbm"/>), power-summed. Allocates nothing.
    /// </summary>
    public double JammingDbm(IntVec3 cell, float metresPerCell, double bandwidthHz, BandDef band)
    {
        if (jams.Count == 0) return double.NegativeInfinity;
        double milliwatts = 0;
        foreach (var jam in jams)
        {
            if (!jam.Covers(band)) continue;
            var metres = jam.Cell.DistanceTo(cell) * metresPerCell;
            milliwatts += Decibels.ToMilliwatts(Jamming.AtAntennaDbm(jam.RadiatedDbm, jam.SpanHz, bandwidthHz, metres, band.centreMHz));
        }
        return Decibels.MilliwattsToDbm(milliwatts);
    }
}
