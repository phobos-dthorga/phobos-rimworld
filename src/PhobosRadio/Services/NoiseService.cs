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
        public readonly int X;
        public readonly int Z;
        public readonly double MilliwattsAt1m;
        public readonly int RadiusCells;
        /// <summary>What kind of noise it is (Radio 0.115.0): kept for the noise blanker and the bands (rows MN4 and MN5).</summary>
        public readonly NoiseKind Kind;
        /// <summary>The loudest machine in it (Radio 0.158.0, row MN12), to say who is to blame.</summary>
        public readonly Thing? Loudest;
        /// <summary>One that is not a building's (Radio 0.564.0, <see cref="CarriedNoise"/>): not heard by a radio on the very cell it is made at, as that is its
        /// own vehicle's.</summary>
        public readonly bool Carried;
        /// <summary>On the move, and so left out of the coverage picture, which would otherwise be painted again all the way it goes.</summary>
        public readonly bool Moving;

        public Source(in NoisePoint point, int radiusCells, Thing? loudest, bool carried = false, bool moving = false)
        {
            Carried = carried;
            Moving = moving;
            X = point.X;
            Z = point.Z;
            MilliwattsAt1m = point.Milliwatts;
            RadiusCells = radiusCells;
            Kind = point.Kind;
            Loudest = loudest;
        }

        /// <summary>What decides its part of a sum at any cell (Radio 0.580.0): two sources equal in this add the same everywhere, so a sum
        /// kept from the snapshot before still holds where no source that differs reaches (<see cref="KeptNoise"/>).</summary>
        public NoiseReach Reach => new(X, Z, MilliwattsAt1m, RadiusCells, Kind, Carried);

        /// <summary>What it adds at a cell, in milliwatts: 0 past its reach.</summary>
        public double At(IntVec3 cell, float metresPerCell, float fadeStartFraction)
        {
            double x = X - cell.x, z = Z - cell.z;
            if (Carried && x == 0 && z == 0) return 0;
            return NoiseFloor.ReachingMilliwatts(MilliwattsAt1m, x * x + z * z, metresPerCell, RadiusCells, fadeStartFraction);
        }
    }

    /// <summary>A jammer as the snapshot holds it: its power, the width it spreads that over, and the bands it covers (null: all).</summary>
    private readonly struct Jam
    {
        public readonly IntVec3 Cell;
        public readonly double RadiatedDbm;
        public readonly double SpanHz;
        public readonly HashSet<BandDef>? Bands;
        /// <summary>A spot jammer's slices (Radio 0.248.0, JAM3): empty for every other jammer.</summary>
        public readonly IReadOnlyList<JamSlice> Slices;
        /// <summary>Radio 0.325.0 (JAM6): an aimed array's beam (bearing, forward gain, half-power width, front-to-back); a forward gain of 0 for none.</summary>
        public readonly float Bearing, BeamDbi, BeamWidth, FrontToBack;
        /// <summary>Radio 0.325.0 (JAM5): the places its protected gap notches out, one bit a place, and the notch's depth.</summary>
        public readonly ulong GapSteps;
        public readonly float NotchDb;

        public Jam(IntVec3 cell, double radiatedDbm, double spanHz, HashSet<BandDef>? bands, IReadOnlyList<JamSlice> slices, CompJammer? building = null)
        {
            Cell = cell;
            RadiatedDbm = radiatedDbm;
            SpanHz = spanHz;
            Bands = bands;
            Slices = slices;
            if (building == null) return;
            BeamDbi = building.BeamDbi;
            Bearing = building.BeamBearing;
            BeamWidth = building.BeamWidth;
            FrontToBack = building.FrontToBack;
            GapSteps = building.GapSteps;
            NotchDb = GapSteps == 0 ? 0f : building.GapNotchDb;
        }

        /// <summary>What its beam and its gap add toward a receiver at this cell on a net at this place, in dB (0 for a plain jammer).</summary>
        public double ShapeDb(IntVec3 cell, in BandPlace place)
        {
            double db = 0;
            if (BeamDbi > 0f && cell != Cell) db += BeamRule.GainDbi(BeamDbi, Bearing, Jammers.BearingTo(Cell, cell), BeamWidth, FrontToBack);
            if (NotchDb > 0f && place.Known && (GapSteps & (1UL << StepOf(place))) != 0) db -= NotchDb;
            return db;
        }

        static int StepOf(in BandPlace place) => System.Math.Min(63, System.Math.Max(0, (int)(place.Fraction * BandPlaces.Count)));

        public bool Covers(BandDef band) => Bands == null || Bands.Contains(band);
    }

    private static double allBandsSpanHz = -1;
    private readonly List<Source> sources = new();
    /// <summary>The snapshot's machines before merging, the merged sources and the merge's scratch table, kept so a snapshot allocates nothing.</summary>
    private readonly List<NoisePoint> points = new();
    private readonly List<NoisePoint> merged = new();
    private readonly Dictionary<(int, int, NoiseKind), NoiseMerge> mergeWork = new();
    /// <summary>The machines counted, by their number in <see cref="points"/>. Each in a struct of its own (Radio 0.580.0): a list of
    /// buildings checks the type of every one put into it, a workbench or a turret being more than a Building, and with as many kinds of
    /// building as a large mod list has that check was most of what counting a machine cost.</summary>
    private readonly List<Counted> counted = new();

    private readonly struct Counted
    {
        public readonly Building Machine;
        public Counted(Building machine) => Machine = machine;
    }
    /// <summary>Running engines and the like, as the last snapshot was told of them (Radio 0.564.0).</summary>
    private readonly List<CarriedNoise> carried = new();
    private readonly List<Jam> jams = new();
    private readonly List<Phobos.Framework.Emitters.Emitter> collected = new();
    private float fadeStartFraction = 1f;
    /// <summary>The noise at each antenna's cell asked about, and the scale it was worked out at (Radio 0.189.1). Since Radio 0.580.0 a new
    /// snapshot throws away only the cells a changed source reaches, and those nobody asked about since the one before (<see cref="KeptNoise"/>).</summary>
    private readonly KeptNoise atAntenna = new();
    /// <summary>This snapshot's sources as the kept sums see them: scratch, filled at the end of each snapshot.</summary>
    private readonly List<NoiseReach> reaches = new();
    private float antennaScale = -1f;
    private const int MostCellsKept = 2048;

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
                foreach (var band in DefDatabase<BandDef>.AllDefsListForReading) if (band.Talked) allBandsSpanHz += SpanHz(band);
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

    /// <summary>The width a jammer covering these frequencies spreads its power over: its whole bands' and its slices' together (Radio 0.248.0).</summary>
    internal static double SpanOfRanges(IReadOnlyList<FloatRange>? rangesMHz)
    {
        double span = SpanOf(RadioJamming.BandsIn(rangesMHz));
        foreach (var slice in RadioJamming.SlicesIn(rangesMHz)) span += slice.WidthHz;
        return span;
    }

    /// <summary>
    /// Changes whenever the snapshot holds different sources (one switched on or off, built, moved or gone), so a picture drawn from
    /// an earlier snapshot knows to redraw. Equal snapshots give equal signatures.
    /// </summary>
    public int Signature { get; private set; }

    /// <summary>
    /// The same for the jammers alone (fault-read 16 Dec 2026, F1): the radio net reads the machines' noise at each link's own ends
    /// (<see cref="Physics.LocalNoise.Print"/>), and the jammers for the whole map, as few maps have one.
    /// </summary>
    public int JamSignature { get; private set; }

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
        counted.Clear();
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
            // Radio 0.158.0: from the merged level, so thirty small machines in one room reach as far as one large one.
            int radius = point.RadiusCells > 0 ? point.RadiusCells
                : MachineNoise.RadiusCells(level, machines.reachFloorDbm, RadioMod.Settings.metresPerCell, machines.radiusLeastCells, machines.radiusMostCells);
            sources.Add(new Source(point, radius, point.Machine >= 0 ? counted[point.Machine].Machine : null));
            // Not the exact place or reach, which shift a little with every machine's load: the step of the level stands for both.
            signature = unchecked(signature * 31 + Gen.HashCombineInt(point.X / System.Math.Max(machines.mergeBlockCells, 1), point.Z / System.Math.Max(machines.mergeBlockCells, 1))
                                  + MachineNoise.Step(level, machines.signatureStepDb) * 7 + (int)point.Kind);
        }
        counted.Clear();
        signature = SnapshotCarried(map, machines, depth, signature);
        // Radio 0.580.0: every source is in now, the carried ones too. The sums kept at antennas' cells stand where none that changed reaches;
        // jammers are no part of them (they are asked by band, JammingDbm).
        reaches.Clear();
        foreach (Source source in sources) reaches.Add(source.Reach);
        atAntenna.Sources(reaches, fadeStartFraction);
        int jamSignature = SnapshotJammers(map, 17);
        JamSignature = unchecked(jamSignature * 31 + jams.Count);
        Signature = unchecked((signature * 31 + jamSignature) * 31 + merged.Count * 7 + jams.Count);
    }

    /// <summary>
    /// What makes noise and is no building (Radio 0.564.0, row EW25): each a source of its own, never merged, as it moves about. One standing still
    /// changes the picture's signature; one on the move does not. Cost: what each registered source costs, and one more source for each.
    /// </summary>
    private int SnapshotCarried(Map map, RadioMachineNoiseDef machines, NoiseGuessDepth depth, int signature)
    {
        carried.Clear();
        if (!MachineNoise.Allows(depth, NoiseLayer.Function)) return signature;
        CarriedNoises.Collect(map, carried);
        foreach (CarriedNoise one in carried)
        {
            int radius = MachineNoise.RadiusCells(one.DbmAt1m, machines.reachFloorDbm, RadioMod.Settings.metresPerCell, machines.radiusLeastCells, machines.radiusMostCells);
            // One hidden in the fog is heard and not named: its noise says that something is there, and not what.
            Thing? named = one.Source is { Spawned: true } source && !source.Position.Fogged(map) ? source : null;
            sources.Add(new Source(new NoisePoint(one.Cell.x, one.Cell.z, Decibels.ToMilliwatts(one.DbmAt1m), radius, one.Kind), radius, named, carried: true, one.Moving));
            if (!one.Moving) signature = unchecked(signature * 31 + Gen.HashCombineInt(one.Cell.x, one.Cell.z));
        }
        carried.Clear();
        return signature;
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
        bool atRest = profile.AtRest(building);
        double level = profile.LevelNow(building, watts, atRest, machines);
        if (double.IsNegativeInfinity(level)) return;
        points.Add(new NoisePoint(building.Position.x, building.Position.z, Decibels.ToMilliwatts(level), profile.RadiusCells, profile.Kind, counted.Count));
        counted.Add(new Counted(building));
        // Radio 0.580.0: nothing of the notes below is worked out with seen-in-play off (the first made a word of the machine's rest for
        // every machine standing by, before it asked whether a note was wanted).
        if (!Seen.On) return;
        // Seen in play (Radio 0.158.0, row 1064): a machine standing by, and a worn one arcing.
        if (atRest && Seen.Wants("radio.machine-standby", building, RestWord(profile.Rest)))
            Seen.Note("radio.machine-standby", building, building.def.label + ", " + level.ToString("0") + " dBm at 1 m", RestWord(profile.Rest));
        if (profile.SoundHitPoints > 0 && building.HitPoints < profile.SoundHitPoints * machines.wornBelowShare && Seen.Wants("radio.machine-worn", building))
            Seen.Note("radio.machine-worn", building, building.def.label + ", " + profile.WornDb(building, machines).ToString("0") + " dB louder for its wear");
        // Seen in play (Radio 0.115.0, row 902): a machine counted, by the layer that decided it.
        string layer = LayerWord(profile.Layer);
        if (Seen.Wants("radio.machine-noise", building, layer))
            Seen.Note("radio.machine-noise", building, profile.Why + ", " + level.ToString("0") + " dBm at 1 m", layer);
        // A radar counted has a note of its own (Radio 0.580.1, row 931; the owner's answer to card seen-radar-note, 29 Dec 2026: "A note
        // of its own for the radar"). The note above is sampled, the first ten machines of each layer a session, so one radar among
        // hundreds of machines might never be among them; this one is never sampled, and is asked only of a radar.
        if (profile.Radar && Seen.Wants("radio.radar-noise", building, layer))
            Seen.Note("radio.radar-noise", building, building.def.label + ": " + profile.Why + ", " + level.ToString("0") + " dBm at 1 m", layer);
    }

    /// <summary>The case of the standing-by note, by the names the test list knows them by (row 1064): the rest's own name, kept, not made at each ask.</summary>
    static string RestWord(NoiseRest rest) => rest switch
    {
        NoiseRest.Never => nameof(NoiseRest.Never),
        NoiseRest.Mostly => nameof(NoiseRest.Mostly),
        NoiseRest.Unattended => nameof(NoiseRest.Unattended),
        NoiseRest.NoTarget => nameof(NoiseRest.NoTarget),
        _ => rest.ToString(),
    };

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
            // Slice 8 (GAT7): the one jammer shape; heard from the cell under it, over the bands its frequencies cover.
            IReadOnlyList<BandDef>? covered = RadioJamming.BandsIn(jammer.mhz);
            IntVec3 cell = RadioJamming.CellOf(jammer);
            HashSet<BandDef>? bands = covered == null ? null : new HashSet<BandDef>(covered);
            // Radio 0.248.0 (JAM3): a spot jammer's slices, from the table kept per list of ranges; empty for every other jammer.
            IReadOnlyList<JamSlice> slices = RadioJamming.SlicesIn(jammer.mhz);
            var span = SpanOfRanges(jammer.mhz);
            if (span <= 0) continue;
            // Radio 0.325.0 (slice 20): a building's beam and gap, read from its comp once a snapshot.
            CompJammer? building = (jammer.source as ThingWithComps)?.GetComp<CompJammer>();
            jams.Add(new Jam(cell, Decibels.FromWatts(jammer.watts), span, bands, slices, building));
            signature = unchecked(signature * 31 + Gen.HashCombineInt(cell.GetHashCode(), (int)jammer.watts) + (bands?.Count ?? -1));
            if (building != null) signature = unchecked(signature * 31 + (int)building.BeamBearing + (int)building.GapSteps * 7);
            // Seen in play (Radio 0.45.0, row 707): a jammer heard by the radio, and whose.
            var whose = jammer.source?.Faction == Faction.OfPlayer ? "ours" : "theirs";
            if (jammer.source != null && Seen.Wants("radio.jamming", jammer.source, whose))
                Seen.Note("radio.jamming", jammer.source, jammer.watts.ToString("0") + " W sent out", whose);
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
    /// blanker with <see cref="LocalNoiseAt"/> instead (Radio 0.117.0), and through its antenna and cable since Radio 0.158.0.
    /// </summary>
    public double LocalNoiseDbm(IntVec3 cell, float metresPerCell) => LocalNoiseAt(cell, metresPerCell).TotalDbm;

    /// <summary>
    /// Local noise at a cell by kind (Radio 0.117.0, rows MN4 and MN5), at the reference frequency: each source by the inverse-square law,
    /// faded to nothing towards its radius (<see cref="NoiseFloor.ReachingMilliwatts"/>), power-summed by kind, so each band can shift each kind by its
    /// slope and a blanker can cut the clicks alone (<see cref="LocalNoise.HeardDbm"/>). One pass over the merged sources whatever the
    /// band: a source's reach is the same on every band, only its loudness shifts (a simplification, for the cost). Jammers are not in it:
    /// they are asked for by band, <see cref="JammingDbm"/>. Allocates nothing. For a picture, and so without what is on the move unless
    /// <paramref name="withMoving"/> says so (Radio 0.564.0): what stands at a cell asks <see cref="LocalNoiseAtAntenna"/>.
    /// </summary>
    public LocalNoise LocalNoiseAt(IntVec3 cell, float metresPerCell, bool withMoving = false)
    {
        var noise = LocalNoise.None;
        foreach (var source in sources)
        {
            if (source.Moving && !withMoving) continue;
            double milliwatts = source.At(cell, metresPerCell, fadeStartFraction);
            if (milliwatts > 0) noise = noise.Plus(source.Kind, milliwatts);
        }
        return noise;
    }

    /// <summary>
    /// <see cref="LocalNoiseAt"/> for a cell an antenna stands at, kept (Radio 0.189.1): every radio on a map is weighed
    /// against every antenna of every station, each time with the noise at both ends, so without this the same few cells were summed over every
    /// source dozens of times a pass. A picture asking about each cell once asks <see cref="LocalNoiseAt"/>, and keeps nothing.
    /// <para>Radio 0.580.0: kept past the next snapshot too, where no source that changed reaches the cell. Until then every round began by
    /// summing every source again at both ends of every kept link (about 140 ms of the minute in the owner's recording of 28 Dec 2026).</para>
    /// </summary>
    public LocalNoise LocalNoiseAtAntenna(IntVec3 cell, float metresPerCell)
    {
        // A picture of a whole map's cover asks the link budget about thousands of cells: more than this are not worth keeping.
        if (antennaScale != metresPerCell || atAntenna.Count >= MostCellsKept)
        {
            atAntenna.Clear();
            antennaScale = metresPerCell;
        }
        if (atAntenna.TryGet(cell.x, cell.z, out LocalNoise held)) return held;
        LocalNoise now = LocalNoiseAt(cell, metresPerCell, withMoving: true);
        atAntenna.Set(cell.x, cell.z, now);
        return now;
    }

    /// <summary>
    /// Whose noise is the most of what a receiver hears at a cell, and its share of it (Radio 0.158.0, row MN12): the loudest machine of the
    /// loudest merged source there. Since Radio 0.164.0 on the receiver's own frequency and after its own gear (<paramref name="cuts"/>), as an engine
    /// is far louder than a console on HF and not on 2 m, and one a noise canceller has silenced is no longer to blame. Null where nothing reaches.
    /// Asked for one place at a time, by what the player reads.
    /// </summary>
    public (Thing Machine, double Share)? LoudestAt(IntVec3 cell, float metresPerCell, double mhz, in NoiseCuts cuts = default)
    {
        NoiseSlopes slopes = Slopes;
        double hash = slopes.Weight(NoiseKind.SteadyHash, mhz, cuts), clicks = slopes.Weight(NoiseKind.Clicks, mhz, cuts),
            whistles = slopes.Weight(NoiseKind.Whistles, mhz, cuts);
        Thing? machine = null, nextMachine = null;
        double most = 0, next = 0, total = 0;
        foreach (var source in sources)
        {
            double heard = source.At(cell, metresPerCell, fadeStartFraction)
                * (source.Kind == NoiseKind.Clicks ? clicks : source.Kind == NoiseKind.Whistles ? whistles : hash);
            total += heard;
            if (heard <= next || source.Loudest is not { Spawned: true }) continue;
            if (heard > most) (next, nextMachine, most, machine) = (most, machine, heard, source.Loudest);
            else (next, nextMachine) = (heard, source.Loudest);
        }
        if (machine == null) return null;
        double kept = most * cuts.LoudestKept;
        total -= most - kept;
        return nextMachine != null && next > kept ? (nextMachine, next / total) : (machine, kept / total);
    }

    /// <summary>The machines that lift the noise at a cell the most, the loudest first, each with its merged source's share of all of it (Radio 0.193.0, a telescope's quiet hours).</summary>
    public void LoudestFew(IntVec3 cell, float metresPerCell, double mhz, int most, List<(Thing Machine, double Share)> into)
    {
        into.Clear();
        NoiseSlopes slopes = Slopes;
        double hash = slopes.Weight(NoiseKind.SteadyHash, mhz, default), clicks = slopes.Weight(NoiseKind.Clicks, mhz, default), whistles = slopes.Weight(NoiseKind.Whistles, mhz, default), total = 0;
        foreach (var source in sources)
        {
            double heard = source.At(cell, metresPerCell, fadeStartFraction) * (source.Kind == NoiseKind.Clicks ? clicks : source.Kind == NoiseKind.Whistles ? whistles : hash);
            if (heard <= 0) continue;
            total += heard;
            if (source.Loudest is not { Spawned: true } machine) continue;
            int at = into.Count;
            while (at > 0 && into[at - 1].Share < heard) at--;
            if (at < most) into.Insert(at, (machine, heard));
            if (into.Count > most) into.RemoveAt(most);
        }
        for (int i = 0; i < into.Count; i++) into[i] = (into[i].Machine, into[i].Share / total);
    }

    /// <summary>Each kind's slope by band now, with the player's setting (Radio 0.117.0, row MN5).</summary>
    public static NoiseSlopes Slopes => RadioMachineNoiseDef.Current.Slopes(RadioMod.Settings.gentlerMachineNoiseOnHf);

    /// <summary>
    /// Jamming reaching a 0 dBi antenna at a cell, in dBm within a receiver's bandwidth on one band, or −∞ when no jammer covers that
    /// band (Radio 0.45.0, EW1): each jammer by free space (<see cref="Jamming.AtAntennaDbm"/>), power-summed. Allocates nothing.
    /// <para>Radio 0.248.0 (JAM3, JAM8): a spot jammer's slice reaches a receiver by where its net sits in the band (<paramref name="place"/>):
    /// all of the slice's density over the part of the net it covers, a spill far below elsewhere (<see cref="SpotJamming"/>); a net with no
    /// place known hears the slice's average over the band. One overlap test per slice, only for a jammer with one on this band.</para>
    /// </summary>
    public double JammingDbm(IntVec3 cell, float metresPerCell, double bandwidthHz, BandDef band, in BandPlace place = default)
    {
        if (jams.Count == 0) return double.NegativeInfinity;
        double milliwatts = 0;
        foreach (var jam in jams)
        {
            if (jam.Covers(band))
            {
                var metres = jam.Cell.DistanceTo(cell) * metresPerCell;
                milliwatts += Decibels.ToMilliwatts(Jamming.AtAntennaDbm(jam.RadiatedDbm + jam.ShapeDb(cell, place), jam.SpanHz, bandwidthHz, metres, band.centreMHz));
                continue;
            }
            for (int i = 0; i < jam.Slices.Count; i++)
            {
                JamSlice slice = jam.Slices[i];
                if (slice.Band != band) continue;
                double heard = SpotJamming.HeardWidthHz(bandwidthHz, band.lowMHz, band.highMHz, slice.LowMHz, slice.HighMHz, place, band.ChannelWidthHz,
                    RadioRulesDef.Current.spotSpillDb);
                if (heard <= 0) continue;
                var metres = jam.Cell.DistanceTo(cell) * metresPerCell;
                milliwatts += Decibels.ToMilliwatts(Jamming.AtAntennaDbm(jam.RadiatedDbm + jam.ShapeDb(cell, place), jam.SpanHz, heard, metres, band.centreMHz));
            }
        }
        return Decibels.MilliwattsToDbm(milliwatts);
    }
}
