using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One kind's share of a station's channels (Radio 0.8.0): its shape, the radios served, the channels they hold, where its
/// block starts, and how many more of it would fit.</summary>
public readonly record struct KindLedger(ChannelKindDef Kind, KindShape Shape, int Served, int Held, int Start, int Room);

/// <summary>A station's channels as the ledger last counted them (Radio 0.7.0; by kind since 0.8.0).</summary>
public sealed class StationChannels
{
    public static readonly StationChannels None = new(0, System.Array.Empty<KindLedger>());

    public StationChannels(int channels, IReadOnlyList<KindLedger> kinds, float widthHz = 0f, DataUse? data = null)
    {
        Channels = channels;
        Kinds = kinds;
        WidthHz = widthHz;
        foreach (var kind in kinds) Calls += kind.Held;
        Data = data;
        // Radio 0.150.0: data has only what the calls leave, so a call that came since it last looked takes its channel at once.
        InUse = Calls + System.Math.Clamp(channels - Calls, 0, data?.Channels ?? 0);
    }

    public int Channels { get; }
    /// <summary>One channel's width at this station, in Hz (Radio 0.86.0: HF's 3 kHz, VHF's 25 kHz), or 0 for the rules' width.</summary>
    public float WidthHz { get; }
    /// <summary>Every kind, in the ledger's order (<see cref="ChannelKindDef.InOrder"/>), in use or not.</summary>
    public IReadOnlyList<KindLedger> Kinds { get; }
    /// <summary>The channels its calls hold.</summary>
    public int Calls { get; }
    /// <summary>The data crossing it now (Radio 0.150.0), or null.</summary>
    public DataUse? Data { get; }
    /// <summary>The channels its calls and its data hold.</summary>
    public int InUse { get; }
    public int Free => System.Math.Max(0, Channels - InUse);

    /// <summary>One kind's share, or an empty one when the ledger has not counted it.</summary>
    public KindLedger Of(ChannelKindDef kind)
    {
        var at = kind.LedgerIndex;
        return at >= 0 && at < Kinds.Count ? Kinds[at] : new KindLedger(kind, default, 0, 0, 0, 0);
    }
}

/// <summary>
/// The map's radio picture: every worn hand-held, and every radio built into a vehicle of the colony (Radio 0.10.0,
/// <see cref="CarriedRadios"/>), evaluated against every base station, recomputed on a short interval and never saved. Gizmos, inspect strings and the thought read this cache; nothing
/// else computes a link. Since Radio 0.7.0 it also keeps the channel ledger: which station serves each radio in touch, from each
/// station's pool of channels (<see cref="Channels"/>), counted by kind since 0.8.0 (<see cref="ChannelKindDef"/>).
/// </summary>
public sealed class RadioNet : MapComponent
{
    /// <summary>The cycle in which radios sharing a channel take their turns, in ticks (ten seconds; authored).</summary>
    public const int KeyCycleTicks = 600;

    // Weak: loading a game never calls MapRemoved, and a plain reference would keep the last game's map.
    private static readonly ConditionalWeakTable<Map, RadioNet> byMap = new();

    private readonly NoiseService noise = new();
    private readonly List<LinkEvaluation> pairs = new();
    private readonly Dictionary<Pawn, LinkEvaluation> bestByPawn = new();
    private readonly Dictionary<Thing, int> inTouchByStation = new();
    /// <summary>What each station's line about its antennas names: the one its best link here uses, or all of them when it has several.</summary>
    private readonly Dictionary<Thing, (string Label, int Count)> antennasByStation = new();
    /// <summary>Each station's ends as this round worked them out, and the scale they were worked out at (Radio 0.521.0): read by
    /// <see cref="EndpointsOf"/>, so a reader outside the round never walks a station's feedlines again.</summary>
    private readonly Dictionary<CompRadio, List<RadioEndpoint>> endsByStation = new();
    private float endsMetresPerCell = float.NaN;
    private readonly List<CompRadio> stations = new();
    /// <summary>Every radio that goes with a pawn: worn hand-helds, and radios built into vehicles (Radio 0.10.0), with that pawn.</summary>
    private readonly List<(CompRadio radio, Pawn holder)> mobileRadios = new();
    /// <summary>One colonist's hand-helds while the net gathers them (Radio 0.67.0): kept, so a recompute allocates nothing for it.</summary>
    private readonly List<CompRadio> handhelds = new();
    /// <summary>The pawns a radio is built into that the net counts now (Radio 0.10.0).</summary>
    private readonly HashSet<Pawn> carriers = new();
    /// <summary>Built-in radios whose links are worked out but which ask no channel (<see cref="CarriedRadioUse.StandingBy"/>).</summary>
    private readonly HashSet<Thing> standingBy = new();
    /// <summary>Built-in radios that ask a picture too (<see cref="CarriedRadioUse.InUseWithPicture"/>; Radio 0.15.0).</summary>
    private readonly HashSet<Thing> wantsPicture = new();
    /// <summary>Those whose picture the station serving their orders also serves (Radio 0.15.0).</summary>
    private readonly HashSet<Thing> pictureServed = new();
    /// <summary>The pictures served coarse (Radio 0.173.0): how much of the whole picture each signal carries, below 1.</summary>
    private readonly Dictionary<Thing, double> coarsePictures = new();
    /// <summary>The picture kind's name: a vehicle's camera, two channels at once (Radio 0.9.0's ChannelKinds.xml).</summary>
    public const string PictureKindName = "PhobosRadio_KindVehiclePicture";
    /// <summary>The colonist working each station, at its console (Radio 0.12.0), counted at each pass.</summary>
    private readonly Dictionary<Thing, Pawn> operatorAt = new();
    /// <summary>How many vehicles each station serves on its channels (Radio 0.12.0).</summary>
    private readonly Dictionary<Thing, int> vehiclesOn = new();
    /// <summary>The stations that serve a vehicle and have nobody working them (Radio 0.12.0): the operator's work.</summary>
    private readonly List<Thing> stationsWantingOperator = new();
    /// <summary>The base turrets on this map (Radio 0.18.0), registered as they spawn: the net never scans the buildings for them.</summary>
    private readonly List<CompRemoteTurret> turrets = new();
    /// <summary>Each turret's station on its feedline, those of them its operator watches, and each station's turrets, at each pass.</summary>
    private readonly Dictionary<Thing, Thing> turretStation = new();
    private readonly HashSet<Thing> turretWatched = new();
    private readonly Dictionary<Thing, int> turretsOn = new();
    /// <summary>Whether enemies were about at the last pass, when a station calls an operator for its turrets [A]. Only read with turrets.</summary>
    private bool threat;
    /// <summary>
    /// The radios of base turrets no coax reaches (Radio 0.20.0): fixed radios, worked out with the hand-helds and vehicles at each pass.
    /// </summary>
    private readonly List<CompRadio> fixedRadios = new();
    /// <summary>The control kind's name: a vehicle's orders, one channel for two radios (Radio 0.9.0's ChannelKinds.xml).</summary>
    public const string ControlKindName = "PhobosRadio_KindVehicleControl";
    /// <summary>The station each radio in touch is served by, kept between recomputes so a holder keeps its channel. Never saved.</summary>
    private Dictionary<int, int> held = new();
    private readonly Dictionary<Pawn, Thing> servedBy = new();
    private readonly HashSet<Pawn> busy = new();
    /// <summary>Calls made at a desk this pass (Radio 0.51.0), and those the desk's station had no channel for.</summary>
    private readonly List<(Pawn Caller, Thing Desk)> deskCalls = new();
    private readonly HashSet<Pawn> deskBusy = new();
    private readonly Dictionary<Thing, List<Thing>> servedOn = new();
    /// <summary>The net's change sounds (Radio 0.30.0): nothing saved, worked out after each recompute.</summary>
    private readonly RadioNetSounds sounds = new();
    /// <summary>Each served radio's station, its kind (its index in the ledger) and its place among that station's radios of the kind.</summary>
    private readonly Dictionary<Thing, (Thing station, int kind, int place)> placeOf = new();
    private Dictionary<Thing, StationChannels> channelsOf = new();
    /// <summary>The ledger the round before (F6), read while a round gathers its radios; never saved.</summary>
    private Dictionary<Thing, StationChannels> lastChannels = new();
    /// <summary>Whether a round is gathering its radios now, with this round's ledger still empty (F6).</summary>
    private bool collecting;
    private int nextRecomputeTick = -1;
    private bool dirty = true;
    private bool unpoweredStation;

    /// <summary>
    /// One link kept between rounds (Radio 0.481.0; docs/development/performance-savings.md, N1 and N2): what it was worked out from, as one
    /// number, and the round it was worked out in. When its ends have moved or changed it is kept as it was and queued, with the ends as they
    /// are now, to be worked out again within the net's budget.
    /// <para>Since the fault-read of 16 Dec 2026 (F1) it also keeps where its ends were, the machines' noise there, and the map's change stamp it
    /// has seen: a wall, a roof or a machine elsewhere on the map leaves it be, and only a change on its own line or at its own ends queues it.</para>
    /// </summary>
    private sealed class KeptLink
    {
        public LinkEvaluation? Link;
        public int Print;
        public int Round;
        /// <summary>The round it was last met in: one not met in a round has lost a radio or an antenna, and leaves the queue.</summary>
        public int Met;
        /// <summary>The last wall, door, rock or roof change on the map it has seen (<see cref="RadioCoverage.Stamp()"/>).</summary>
        public int Stamp;
        public IntVec3 CellA, CellB;
        public int NoiseA, NoiseB;
        public bool Queued;
        public RadioEndpoint? NextA, NextB;
        public int NextPrint;
    }

    /// <summary>The links kept, by the radio, the station and the antenna it is heard through (the station for its own; F2: an index into its
    /// antennas could name another antenna once one was built or taken down); those met this round, which take their place at its end.</summary>
    private Dictionary<(Thing Radio, Thing Station, Thing End), KeptLink> kept = new(), keptNow = new();
    /// <summary>
    /// The kept links waiting to be worked out again, oldest first. Since the fault-read of 16 Dec 2026 (F2) it is kept from round to round, so a link
    /// queued long ago is served before one queued now; until then it was rebuilt each round in the same order and served from its head, so with
    /// more waiting than the budget allowed, the links at its tail were never reached.
    /// </summary>
    private readonly List<KeptLink> toRefresh = new();
    private int refreshAt;
    private int round;
    /// <summary>What every link on the map was worked out against this round: the radio gear's changes, the jammers, the scale and the rules
    /// (F1: no longer every wall, roof and machine on the map, which each link now weighs on its own line and at its own ends).</summary>
    private int mapPrint;
    private RadioCoverage? coverage;

    public RadioNet(Map map) : base(map) { }

    /// <summary>The net for a map, kept so callers never scan the component list each time.</summary>
    public static RadioNet For(Map map)
    {
        if (byMap.TryGetValue(map, out var net)) return net;
        net = map.GetComponent<RadioNet>();
        if (net != null) byMap.AddOrUpdate(map, net);
        return net!;
    }

    private int version;

    /// <summary>Goes up at each recompute (Radio 0.143.0), so a page read from this net knows when to read it again.</summary>
    public int Version
    {
        get
        {
            EnsureFresh();
            return version;
        }
    }

    /// <summary>Whether a base station stands on this map with no power, and so reaches nobody.</summary>
    public bool HasUnpoweredStation
    {
        get
        {
            EnsureFresh();
            return unpoweredStation;
        }
    }

    /// <summary>
    /// Each tick, after the net (Radio 0.14.0): a tie-in that works something out a little at a time on a map with a net (the cover map
    /// for vehicles driven from afar) hangs on here, so it needs no map component of its own in the save. Keep a handler cheap when it has
    /// nothing to do.
    /// </summary>
    public static event System.Action<RadioNet>? Ticked;

    public override void MapComponentTick()
    {
        using (Phobos.Framework.Debug.PhobosTiming.Measure("radio net"))
        {
            if (dirty || Find.TickManager.TicksGame >= nextRecomputeTick) Recompute();
            else if (refreshAt < toRefresh.Count) Refresh();
        }
        Ticked?.Invoke(this);
    }

    /// <summary>
    /// Between rounds (Radio 0.481.0, N2): the queued links worked out again, oldest first, for at most the rules' budget this tick. What is
    /// worked out shows at the next round, so everything that reads the net sees one whole set.
    /// </summary>
    private void Refresh()
    {
        var rules = RadioRulesDef.Current;
        // Fault-read of 16 Dec 2026 (F1): from one pool for every map, so the net spends at most its figure a second, not its figure every tick.
        double allowed = RadioNetBudget.Allowance(rules);
        if (allowed <= 0) return;
        var metresPerCell = RadioMod.Settings.metresPerCell;
        int worked = 0;
        // Radio 0.579.1: the clock is read only after a link was really worked. Read at every turn, also for links that had gone, the reading
        // cost about seven times what the links did (the recording of 28 Dec 2026).
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        double spent = 0;
        while (refreshAt < toRefresh.Count && spent < allowed)
        {
            var link = toRefresh[refreshAt++];
            link.Queued = false;
            if (link.NextA is not { } a || link.NextB is not { } b || a.Thing.Destroyed || b.Thing.Destroyed) continue;
            Work(link, a, b, link.NextPrint, rules, metresPerCell);
            worked++;
            spent = System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds;
        }
        RadioNetBudget.Spent(spent, worked, rules);
    }

    /// <summary>Works a kept link out now, from these ends, and notes what it was worked out from.</summary>
    private void Work(KeptLink link, RadioEndpoint a, RadioEndpoint b, int print, RadioRulesDef rules, float metresPerCell)
    {
        link.Link = LinkBudgetService.Evaluate(map, a, b, noise, rules, metresPerCell);
        (link.Print, link.Round, link.Stamp, link.CellA, link.CellB) = (print, round, Coverage.Stamp(), a.Cell, b.Cell);
        (link.NoiseA, link.NoiseB) = (NoisePrint(a.Cell, metresPerCell), NoisePrint(b.Cell, metresPerCell));
        (link.NextA, link.NextB) = (null, null);
    }

    private RadioCoverage Coverage => coverage ??= RadioCoverage.For(map);

    /// <summary>The machines' noise at a cell from this round's snapshot, as one number rounded to the noise rules' step (F1).</summary>
    private int NoisePrint(IntVec3 cell, float metresPerCell) =>
        noise.LocalNoiseAtAntenna(cell, metresPerCell).Print(RadioMachineNoiseDef.Current.signatureStepDb);

    /// <summary>
    /// The link between a radio and one antenna of a station this round (Radio 0.481.0, N1 to N3): kept while it is still good (<see cref="StillGood"/>);
    /// else kept as it was and queued, oldest first, to be worked out within the net's budget (F2: until 16 Dec 2026 a round worked out what it met
    /// first while its budget lasted, so the same links always went first). A link never worked out (a radio or a station new to the net) is worked
    /// out now, whatever the budget. <paramref name="radioPrint"/> and <paramref name="endPrint"/> are the ends' fingerprints, worked out once a round
    /// for each end (F3), and <paramref name="walker"/> says whether the radio moves about with someone.
    /// </summary>
    private LinkEvaluation? LinkOf(RadioEndpoint radio, int radioPrint, Pawn? walker, CompRadio station, RadioEndpoint stationEnd, int endPrint,
        RadioRulesDef rules, float metresPerCell)
    {
        var key = (radio.Thing, station.parent, stationEnd.Antenna ?? station.parent);
        int print = System.HashCode.Combine(radioPrint, endPrint, mapPrint);
        if (!kept.TryGetValue(key, out var link))
        {
            link = new KeptLink();
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            Work(link, radio, stationEnd, print, rules, metresPerCell);
            RadioNetBudget.Spent(System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds, 0, rules);
            keptNow[key] = link;
            link.Met = round;
            return link.Link;
        }
        keptNow[key] = link;
        link.Met = round;
        if (StillGood(link, radio, stationEnd, print, walker, rules, metresPerCell)) return link.Link;
        (link.NextA, link.NextB, link.NextPrint) = (radio, stationEnd, print);
        if (!link.Queued)
        {
            link.Queued = true;
            toRefresh.Add(link);
        }
        return link.Link;
    }

    /// <summary>
    /// Whether a kept link stands this round (F1): its ends' gear and the map's radio gear are as they were, it is younger than the rules' most kept
    /// rounds, no wall, door, rock or roof changed on its own line, the machines' noise at its ends is as it was, and its radio has not moved; or, for
    /// a radio someone carries, has moved too little to change what the link buys (<see cref="KeptLinkRule"/>) and is not under another roof. A
    /// radio the player has selected is worked out as it moves, so its drawn line follows it.
    /// </summary>
    private bool StillGood(KeptLink link, RadioEndpoint radio, RadioEndpoint stationEnd, int print, Pawn? walker, RadioRulesDef rules, float metresPerCell)
    {
        if (link.Print != print || round - link.Round >= rules.netMostKeptRounds || link.NextA != null) return false;
        if (stationEnd.Cell != link.CellB) return false;
        if (Coverage.ChangedOnLine(link.CellA, link.CellB, link.Stamp)) return false;
        // Nothing on its line changed: it has seen every change so far, and the next round need walk its line only after a new one.
        link.Stamp = Coverage.Stamp();
        if (NoisePrint(link.CellA, metresPerCell) != link.NoiseA || NoisePrint(link.CellB, metresPerCell) != link.NoiseB) return false;
        if (radio.Cell == link.CellA) return true;
        if (walker == null || Find.Selector.IsSelected(walker)) return false;
        if (!radio.Cell.InBounds(map) || map.roofGrid.RoofAt(radio.Cell) != map.roofGrid.RoofAt(link.CellA)) return false;
        if (link.Link is not { } known) return true;
        return KeptLinkRule.Keeps(radio.Cell.DistanceToSquared(link.CellA), link.CellA.DistanceTo(link.CellB), known.MarginDb, rules.MarginBands,
            rules.netWalkerSlackShare, rules.netEdgeDb);
    }

    public override void MapRemoved()
    {
        Clear();
        kept.Clear();
        toRefresh.Clear();
        sounds.Reset();
        byMap.Remove(map);
    }

    /// <summary>Whether a pawn is spawned, free and of the colony: the only pawns whose radios count.</summary>
    public static bool Counts(Pawn pawn) => pawn.Spawned && pawn.IsFreeNonSlaveColonist;

    public bool TryGetBest(Pawn pawn, out LinkEvaluation? link)
    {
        EnsureFresh();
        return bestByPawn.TryGetValue(pawn, out link);
    }

    public IReadOnlyList<LinkEvaluation> PairsFor(Thing station)
    {
        EnsureFresh();
        var result = new List<LinkEvaluation>();
        foreach (var pair in pairs) if (pair.B.Thing == station) result.Add(pair);
        return result;
    }

    public int InTouchCount(Thing station)
    {
        EnsureFresh();
        return inTouchByStation.TryGetValue(station, out var count) ? count : 0;
    }

    /// <summary>
    /// A station's ends (its built-in aerial and every antenna on its coax) as the last round worked them out (Radio 0.521.0), or worked out
    /// now for a station the round did not count or at another scale. A reader that walks every station from outside the round, such as a
    /// vehicle's Comms reading, uses this in place of <see cref="StationEndpoints"/>, which follows each feedline again. Read only: the round
    /// owns the list, and the next round replaces it.
    /// </summary>
    public IReadOnlyList<RadioEndpoint> EndpointsOf(CompRadio station, float metresPerCell)
    {
        EnsureFresh();
        return metresPerCell == endsMetresPerCell && endsByStation.TryGetValue(station, out var ends) ? ends : StationEndpoints(station, metresPerCell);
    }

    /// <summary>The powered base stations the last pass counted (Radio 0.14.0, for the cover map). Read only; the net owns the list.</summary>
    public IReadOnlyList<CompRadio> Stations
    {
        get
        {
            EnsureFresh();
            return stations;
        }
    }

    /// <summary>The station serving a colonist's radio on one of its channels, or null.</summary>
    public Thing? ServedBy(Pawn pawn)
    {
        EnsureFresh();
        return servedBy.TryGetValue(pawn, out var station) ? station : null;
    }

    /// <summary>Whether the net counts a radio built into this pawn now (a vehicle with its radio fitted; Radio 0.10.0).</summary>
    public bool Carries(Pawn pawn)
    {
        EnsureFresh();
        return carriers.Contains(pawn);
    }

    /// <summary>A radio built into this pawn has its links worked out but asks no channel until it is in use (Radio 0.10.0).</summary>
    public bool IsStandingBy(Pawn pawn)
    {
        EnsureFresh();
        return standingBy.Contains(pawn);
    }

    /// <summary>
    /// Whether the station serving this vehicle's orders serves its picture too (Radio 0.15.0, step 6): asked for while it is driven drafted,
    /// and only where the picture's own margin holds, so the picture fails first as the vehicle goes further or behind cover.
    /// </summary>
    public bool HasPicture(Pawn vehicle)
    {
        EnsureFresh();
        return pictureServed.Contains(vehicle);
    }

    /// <summary>What a gun's accuracy is multiplied by when it is aimed through this machine's picture (Radio 0.173.0; docs/development/radio-data-links.md,
    /// DL46): 1 but for a picture the signal leaves coarse.</summary>
    public float PictureAim(Thing machine)
    {
        EnsureFresh();
        if (!coarsePictures.TryGetValue(machine, out double share)) return 1f;
        var rules = RadioRulesDef.Current;
        return (float)PictureRule.Aim(share, rules.pictureLeastShare, rules.pictureWorstAim);
    }

    /// <summary>A vehicle picture's id in the ledger: the radio's own, negated, so it never meets a thing's.</summary>
    private static int PictureId(Thing radio) => -radio.thingIDNumber - 1;

    /// <summary>The road cameras whose pictures this net's stations serve now (Radio 0.181.0; <see cref="PictureHolds"/>), each with its station.</summary>
    private readonly HashSet<(Thing Camera, Thing Station)> roadPictures = new();

    /// <summary>Whether this station holds its channels for this road camera's picture now.</summary>
    public bool HoldsRoadPicture(Thing station, Thing camera)
    {
        EnsureFresh();
        return roadPictures.Contains((camera, station));
    }

    /// <summary>The colonist working this station now, or null (Radio 0.12.0).</summary>
    public Pawn? OperatorAt(Thing station)
    {
        EnsureFresh();
        return operatorAt.TryGetValue(station, out var pawn) ? pawn : null;
    }

    /// <summary>How many vehicles this station serves on its channels (Radio 0.12.0).</summary>
    public int VehiclesOn(Thing station)
    {
        EnsureFresh();
        return vehiclesOn.TryGetValue(station, out var count) ? count : 0;
    }

    /// <summary>Whether this station serves a vehicle and so has work for an operator (Radio 0.12.0).</summary>
    public bool HasVehiclesToDrive(Thing station) => VehiclesOn(station) > 0 || TurretsCalling(station);

    /// <summary>Whether this station has base turrets on its feedline while enemies are about (Radio 0.18.0): work for an operator too.</summary>
    public bool TurretsCalling(Thing station)
    {
        EnsureFresh();
        return threat && turretsOn.ContainsKey(station);
    }

    /// <summary>Whether this station serves a vehicle and nobody works it (Radio 0.12.0).</summary>
    public bool WantsOperator(Thing station) => HasVehiclesToDrive(station) && OperatorAt(station) == null;

    /// <summary>The stations that serve a vehicle with nobody working them (Radio 0.12.0).</summary>
    public IReadOnlyList<Thing> StationsWantingOperator
    {
        get
        {
            EnsureFresh();
            return stationsWantingOperator;
        }
    }

    /// <summary>
    /// Whether a station drives this vehicle's radio now (Radio 0.12.0; the autonomous vehicles record, step 5): it serves it on a channel,
    /// a colonist works the station, and the vehicle is among the first the operator can drive at once (the rules' vehicles per
    /// operator, the ledger's order deciding which).
    /// </summary>
    public bool Drives(Thing station, Thing radio)
    {
        var place = PlaceOf(station, radio);
        return place >= 0 && OperatorAt(station) != null && place < RadioRulesDef.Current.vehiclesPerOperator;
    }

    /// <summary>A vehicle served by a station that does not drive it: nobody works the station, or its operator has their hands full.</summary>
    public bool WaitsForOperator(Pawn vehicle) => ServedBy(vehicle) is { } station && !Drives(station, vehicle);

    /// <summary>In touch with a station, but every station that can hear them has its channels full: the net is busy for them.</summary>
    public bool IsBusy(Pawn pawn)
    {
        EnsureFresh();
        return busy.Contains(pawn);
    }

    /// <summary>A station's channels: how many, and each kind's share of them.</summary>
    /// <summary>Whether this colonist's call at a desk found no channel at the last pass (Radio 0.51.0).</summary>
    public bool DeskCallBusy(Pawn pawn) => deskBusy.Contains(pawn);

    /// <summary>
    /// Whether one more call at this desk would find a channel of the local voice kind, by the last pass's ledger (Radio 0.51.0); true before
    /// the first pass has counted the station.
    /// </summary>
    public bool DeskHasRoom(Thing desk)
    {
        // Radio 0.467.0: a desktop's call takes a channel of the station it goes out through.
        if (NetworkDesks.IsDesktop(desk)) desk = NetworkDesks.StationFor(desk);
        // F6: while a round gathers its radios its own ledger is still empty, so the round before's is read.
        if (!collecting) EnsureFresh();
        var ledger = collecting ? lastChannels : channelsOf;
        return !ledger.TryGetValue(desk, out var channels) || channels.Of(ChannelKindDef.LocalVoice).Room > 0;
    }

    /// <summary>
    /// The station a call at a desk goes out through this round (F6): the desk itself for a station; for a desktop, the station that served this
    /// caller's call the round before while it is still one of its ways out, so a call keeps its channel; else the first with room by the last
    /// ledger (<see cref="NetworkDesks.StationFor"/>).
    /// </summary>
    private Thing DeskStation(Thing desk, Pawn caller)
    {
        if (!NetworkDesks.IsDesktop(desk)) return desk;
        if (held.TryGetValue(caller.thingIDNumber, out int heldAt))
        {
            IReadOnlyList<Thing> ways = NetworkDesks.WaysOut(desk);
            for (int i = 0; i < ways.Count; i++)
                if (ways[i].thingIDNumber == heldAt) return ways[i];
        }
        return NetworkDesks.StationFor(desk);
    }

    public StationChannels ChannelsOf(Thing station)
    {
        EnsureFresh();
        return channelsOf.TryGetValue(station, out var channels) ? channels : StationChannels.None;
    }

    /// <summary>
    /// A radio's place among the radios of its kind a station serves, which sets its channel and its turn; -1 when it is not served
    /// there.
    /// </summary>
    public int PlaceOf(Thing station, Thing radio)
    {
        EnsureFresh();
        return placeOf.TryGetValue(radio, out var at) && at.station == station ? at.place : -1;
    }

    /// <summary>The kind's share a served radio counts in at a station, or null when it is not served there.</summary>
    public KindLedger? LedgerOf(Thing station, Thing radio)
    {
        EnsureFresh();
        if (!placeOf.TryGetValue(radio, out var at) || at.station != station) return null;
        var channels = ChannelsOf(station);
        return at.kind < channels.Kinds.Count ? channels.Kinds[at.kind] : null;
    }

    /// <summary>The channel a served radio's use starts on at a station, counting from 0, or -1.</summary>
    public int ChannelOf(Thing station, Thing radio)
    {
        var place = PlaceOf(station, radio);
        return place >= 0 && LedgerOf(station, radio) is { } ledger ? Channels.ChannelOf(place, ledger.Shape, ledger.Start) : -1;
    }

    /// <summary>The radios a station serves, kind by kind in the ledger's order, each kind in its places.</summary>
    public IReadOnlyList<Thing> ServedOn(Thing station)
    {
        EnsureFresh();
        return servedOn.TryGetValue(station, out var radios) ? radios : (IReadOnlyList<Thing>)System.Array.Empty<Thing>();
    }

    /// <summary>
    /// Whether a served radio is taking its turn on its channel now. Since Radio 0.63.0 (docs/development/radio-life-on-the-air.md, RN1), with
    /// colonists talking by themselves, a colonist's hand-held on the local voice net is keyed only while they really talk (<see
    /// cref="RadioAir"/>), so the lamp, the needle and the waterfall show real speech; other kinds (orders, pictures, the guard) keep their
    /// mode's duty cycle, as before.
    /// </summary>
    public bool RadioKeyed(Thing station, Thing radio)
    {
        var place = PlaceOf(station, radio);
        if (place < 0 || LedgerOf(station, radio) is not { } ledger) return false;
        if (RadioAir.Live && ledger.Kind == ChannelKindDef.LocalVoice && CompRadio.HolderOf(radio) is { } holder && holder.RaceProps.Humanlike)
            return RadioAir.Speaking(holder);
        return Channels.KeyedNow(place, ledger.Shape.RadiosPerUse, Find.TickManager.TicksGame + Seed(station), KeyCycleTicks,
            ledger.Kind.Mode.dutyCycle);
    }

    /// <summary>
    /// Whether a station is answering anyone now: one of its served radios is taking its turn (the lamp, the needle), or since Radio 0.63.0
    /// a colonist talking at its desk is speaking.
    /// </summary>
    public bool StationKeyed(Thing station)
    {
        foreach (var radio in ServedOn(station)) if (RadioKeyed(station, radio)) return true;
        if (RadioAir.Live)
        {
            foreach (var (caller, desk) in deskCalls) if (desk == station && !deskBusy.Contains(caller) && RadioAir.Speaking(caller)) return true;
        }
        return false;
    }

    /// <summary>Each station's turns start at its own point in the cycle, so two stations are not keyed in step.</summary>
    private static int Seed(Thing station) => station.thingIDNumber * 37;

    /// <summary>The station's line about its antennas, for its inspect text and its tab: the one it has, or every one on its coax, as each call
    /// is worked on whichever serves it best (Radio 0.137.0; until then the line named only the strongest on this map).</summary>
    public string AntennaLine(Thing station)
    {
        EnsureFresh();
        var (label, count) = antennasByStation.TryGetValue(station, out var held) ? held : ("PhobosRadio_AntennaBuiltIn".Translate().Resolve(), 1);
        return count > 1
            ? "PhobosRadio_StationAntennas".Translate(label.Named("ANTENNAS")).Resolve()
            : "PhobosRadio_StationAntenna".Translate(label.Named("ANTENNA")).Resolve();
    }

    /// <summary>The antennas on a station's coax by name, the same kind counted once ("2x HF dipole"), or its built-in one alone.</summary>
    private static (string Label, int Count) AntennasOf(List<RadioEndpoint> ends)
    {
        if (ends.Count <= 1) return (ends[0].AntennaLabel, 1);
        var names = new List<string>();
        var counts = new List<int>();
        for (var i = 1; i < ends.Count; i++)
        {
            var at = names.IndexOf(ends[i].AntennaLabel);
            if (at >= 0) counts[at]++;
            else
            {
                names.Add(ends[i].AntennaLabel);
                counts.Add(1);
            }
        }
        for (var i = 0; i < names.Count; i++) if (counts[i] > 1) names[i] = counts[i] + "x " + names[i];
        return (string.Join(", ", names), ends.Count - 1);
    }

    public void MarkDirty() => dirty = true;

    /// <summary>The noise snapshot every link on this map was worked out against; the coverage overlay reads the same one.</summary>
    public NoiseService Noise
    {
        get
        {
            EnsureFresh();
            return noise;
        }
    }

    /// <summary>Local noise at a cell from the last snapshot, by kind at the reference frequency (Radio 0.117.0). Kept for the cell until the
    /// next snapshot (Radio 0.137.0): a call afar weighs the same few antennas against many places.</summary>
    public Physics.LocalNoise LocalNoiseAt(IntVec3 cell)
    {
        EnsureFresh();
        return noise.LocalNoiseAtAntenna(cell, RadioMod.Settings.metresPerCell);
    }

    /// <summary>Local noise at a cell from the last snapshot, in dBm, or −∞ when nothing reaches it.</summary>
    public double NoiseAt(IntVec3 cell)
    {
        EnsureFresh();
        return noise.LocalNoiseAtAntenna(cell, RadioMod.Settings.metresPerCell).TotalDbm;
    }

    /// <summary>
    /// The link between two colonists' own hand-helds, set to set with no station between (Radio 0.120.0, RN19: a person as a relay), against the
    /// noise every other link on the map was worked out against; null when either has no hand-held or they share no band. Worked out each
    /// time it is asked, never kept: only a relay search for an urgent call asks, for at most the rules' few colonists.
    /// </summary>
    public LinkEvaluation? HandheldLink(Pawn from, Pawn to)
    {
        EnsureFresh();
        if (PawnHandhelds.First(from) is not { } a || PawnHandhelds.First(to) is not { } b) return null;
        var metresPerCell = RadioMod.Settings.metresPerCell;
        return LinkBudgetService.Evaluate(map, RadioEndpoint.BuiltIn(a.parent, from.Position, a), RadioEndpoint.BuiltIn(b.parent, to.Position, b), noise,
            RadioRulesDef.Current, metresPerCell);
    }

    private void EnsureFresh()
    {
        if (dirty) Recompute();
    }

    private void Clear()
    {
        pairs.Clear();
        bestByPawn.Clear();
        inTouchByStation.Clear();
        antennasByStation.Clear();
        endsByStation.Clear();
        stations.Clear();
        mobileRadios.Clear();
        carriers.Clear();
        standingBy.Clear();
        roadPictures.Clear();
        wantsPicture.Clear();
        pictureServed.Clear();
        coarsePictures.Clear();
        operatorAt.Clear();
        vehiclesOn.Clear();
        stationsWantingOperator.Clear();
        turretStation.Clear();
        turretWatched.Clear();
        turretsOn.Clear();
        threat = false;
        fixedRadios.Clear();
        servedBy.Clear();
        busy.Clear();
        deskCalls.Clear();
        deskBusy.Clear();
        servedOn.Clear();
        placeOf.Clear();
        channelsOf.Clear();
        unpoweredStation = false;
    }

    private void Recompute()
    {
        var rules = RadioRulesDef.Current;
        dirty = false;
        version++;
        nextRecomputeTick = Find.TickManager.TicksGame + rules.recomputeIntervalTicks;
        // Fault-read of 16 Dec 2026 (F6): last round's ledger is kept while the radios are gathered, so a desktop's call chooses among its stations
        // by the channels they really had, not by a ledger just emptied, where every station seemed to have room.
        (lastChannels, channelsOf) = (channelsOf, lastChannels);
        Clear();
        noise.Snapshot(map, rules);
        // F1: what the queue left as the round closes, for a recording; F2: what it did not reach stays at its head, oldest first, and is served
        // before anything queued from now on.
        RadioNetBudget.RoundClosed(toRefresh.Count - refreshAt);
        toRefresh.RemoveRange(0, refreshAt);
        refreshAt = 0;
        round++;
        CollectStations();
        // Before the check below, so a vehicle's radio still shows "no station" (Radio 0.10.0).
        collecting = true;
        try
        {
            CollectMobileRadios();
        }
        finally
        {
            collecting = false;
        }
        CollectTurretRadios();
        if (stations.Count == 0)
        {
            foreach (var waiting in toRefresh) waiting.Queued = false;
            toRefresh.Clear();
            sounds.Heard(this, map, servedOn);
            return;
        }

        var metresPerCell = RadioMod.Settings.metresPerCell;
        endsMetresPerCell = metresPerCell;
        // F1: no longer the map's whole change count and noise, which changed with any wall, frame, roof or machine anywhere: those are weighed
        // link by link (StillGood). What is left is what every link reads alike.
        mapPrint = System.HashCode.Combine(Coverage.GearChanges, noise.JamSignature, metresPerCell, rules);
        // Radio 0.189.1: each radio's own end is worked out once and weighed against every station, not once for each of them. F3: so is its
        // fingerprint, and each station end's below: until 16 Dec 2026 both were worked out again for every pair.
        var mobileEnds = new List<(RadioEndpoint end, Pawn wearer, int print)>(mobileRadios.Count);
        foreach (var (handheld, wearer) in mobileRadios)
        {
            var end = RadioEndpoint.BuiltIn(handheld.parent, wearer.Position, handheld);
            mobileEnds.Add((end, wearer, end.Fingerprint(withCell: false)));
        }
        var fixedEnds = new List<(RadioEndpoint end, int print)>(fixedRadios.Count);
        foreach (var fixedRadio in fixedRadios)
        {
            var end = RadioEndpoint.BuiltIn(fixedRadio.parent, fixedRadio.parent.Position, fixedRadio);
            fixedEnds.Add((end, end.Fingerprint()));
        }
        var endPrints = new List<int>();
        foreach (var station in stations)
        {
            var stationEnds = StationEndpoints(station, metresPerCell);
            endsByStation[station] = stationEnds;
            endPrints.Clear();
            for (int end = 0; end < stationEnds.Count; end++) endPrints.Add(stationEnds[end].Fingerprint());
            foreach (var (handheldEnd, wearer, print) in mobileEnds)
            {
                if (BestOf(handheldEnd, print, wearer, station, stationEnds, endPrints, rules, metresPerCell) is not { } link) continue;
                pairs.Add(link);
                if (!bestByPawn.TryGetValue(wearer, out var best) || link.MarginDb > best.MarginDb) bestByPawn[wearer] = link;
            }
            // Base turrets' own radios (Radio 0.20.0): fixed, so each is one more link per station, worked out as a hand-held's.
            foreach (var (fixedEnd, print) in fixedEnds)
                if (BestOf(fixedEnd, print, null, station, stationEnds, endPrints, rules, metresPerCell) is { } link) pairs.Add(link);
            // Radio 0.137.0: every antenna on its coax, not only the one its best link here uses: a call afar may use another.
            antennasByStation[station.parent] = AntennasOf(stationEnds);
        }
        // Only the links met this round are kept: a radio or an antenna gone takes its links with it, and leaves the queue (F2).
        (kept, keptNow) = (keptNow, kept);
        keptNow.Clear();
        int at = 0;
        for (int i = 0; i < toRefresh.Count; i++)
        {
            var waiting = toRefresh[i];
            if (waiting.Met == round) toRefresh[at++] = waiting;
            else waiting.Queued = false;
        }
        toRefresh.RemoveRange(at, toRefresh.Count - at);
        if (noise.JammerCount > 0) NoteJammedLinks();
        ServeFromChannels(rules);
        ServeTurrets(rules);
        // Radio 0.30.0: the squelch of each radio newly in touch, and a station's knob as it moves a radio, from this recompute's changes.
        sounds.Heard(this, map, servedOn);
    }

    /// <summary>A radio's best link with a station, over every antenna it can use: the one with the most to spare, or null where none shares a band.
    /// The one loop the hand-helds, the vehicles and the turrets share (F12).</summary>
    private LinkEvaluation? BestOf(RadioEndpoint radio, int radioPrint, Pawn? walker, CompRadio station, List<RadioEndpoint> stationEnds, List<int> endPrints,
        RadioRulesDef rules, float metresPerCell)
    {
        LinkEvaluation? link = null;
        for (int end = 0; end < stationEnds.Count; end++)
        {
            var candidate = LinkOf(radio, radioPrint, walker, station, stationEnds[end], endPrints[end], rules, metresPerCell);
            if (candidate != null && (link == null || candidate.MarginDb > link.MarginDb)) link = candidate;
        }
        return link;
    }

    /// <summary>
    /// Seen in play (Radio 0.45.0, row 707; EW1): a radio whose best link jamming holds back, still in touch (it burns through) or lost.
    /// Runs only while the map has a jammer, and reads each radio's best link once.
    /// </summary>
    private void NoteJammedLinks()
    {
        foreach (var (pawn, link) in bestByPawn)
        {
            if (double.IsNegativeInfinity(link.JammingAtLimitingReceiverDbm)) continue;
            var variant = link.InTouch ? "burns through" : "lost";
            if (!Seen.Wants("radio.jammed-link", pawn, variant) || !link.JammingLimits) continue;
            Seen.Note("radio.jammed-link", pawn, link.Mode.label + ", " + link.MarginDb.ToString("0.0") + " dB to spare", variant);
        }
    }

    /// <summary>A base turret spawned on this map (Radio 0.18.0): the net works it in at its next pass.</summary>
    public void AddTurret(CompRemoteTurret turret)
    {
        if (!turrets.Contains(turret)) turrets.Add(turret);
        dirty = true;
    }

    public void RemoveTurret(CompRemoteTurret turret)
    {
        turrets.Remove(turret);
        dirty = true;
    }

    /// <summary>Whether a station's operator watches this turret now (Radio 0.18.0).</summary>
    public bool TurretWatched(Thing turret)
    {
        EnsureFresh();
        return turretWatched.Contains(turret);
    }

    /// <summary>The powered station on this turret's feedline, or null (Radio 0.18.0).</summary>
    public Thing? TurretStation(Thing turret)
    {
        EnsureFresh();
        return turretStation.TryGetValue(turret, out var station) ? station : null;
    }

    /// <summary>
    /// The base turrets linked by coax (Radio 0.18.0; the owner's cards of 26 Nov 2026): each takes the powered station on its feedline, and
    /// one of that station's operator's hands after its vehicles, in their order. While enemies are about, a station with turrets and nobody
    /// at its console wants an operator [A], as one serving a vehicle does always.
    /// <para>Cost: nothing without turrets; with them, one walk of each turret's feedline connectors and the game's threat check, once a
    /// pass (about once a second), as the record states.</para>
    /// </summary>
    private void ServeTurrets(RadioRulesDef rules)
    {
        if (turrets.Count == 0) return;
        // The hands taken at each station by radios of the control kind (vehicles and turrets by radio, Radio 0.20.0), ahead of coax turrets.
        var controlKind = DefDatabase<ChannelKindDef>.GetNamedSilentFail(ControlKindName)?.LedgerIndex ?? -1;
        var controlOn = new Dictionary<Thing, int>();
        foreach (var entry in placeOf.Values)
        {
            if (entry.kind == controlKind) controlOn[entry.station] = (controlOn.TryGetValue(entry.station, out var c) ? c : 0) + 1;
        }
        var coaxOn = new Dictionary<Thing, int>();
        foreach (var turret in turrets)
        {
            if (!turret.parent.Spawned) continue;
            Thing at;
            bool hand;
            if (coaxStation.TryGetValue(turret.parent, out var station))
            {
                at = station;
                var place = (controlOn.TryGetValue(at, out var control) ? control : 0) + (coaxOn.TryGetValue(at, out var before) ? before : 0);
                coaxOn[at] = before + 1;
                hand = RemoteTurretRule.HasHand(operatorAt.ContainsKey(at), place, rules.vehiclesPerOperator);
            }
            else if (placeOf.TryGetValue(turret.parent, out var served))
            {
                // By its own radio (Radio 0.20.0): served on the control kind, its picture on the same station, and a hand in the ledger's order.
                at = served.station;
                hand = pictureServed.Contains(turret.parent) && RemoteTurretRule.HasHand(operatorAt.ContainsKey(at), served.place, rules.vehiclesPerOperator);
                if (hand && Seen.Wants("radio.turret-by-radio", turret.parent)) Seen.Note("radio.turret-by-radio", turret.parent, at.LabelShort);
            }
            else continue;
            turretStation[turret.parent] = at;
            turretsOn[at] = (turretsOn.TryGetValue(at, out var on) ? on : 0) + 1;
            if (hand) turretWatched.Add(turret.parent);
            if (threat && !operatorAt.ContainsKey(at) && !stationsWantingOperator.Contains(at)) stationsWantingOperator.Add(at);
        }
    }

    /// <summary>Each turret's powered station on its coax, found before the links (Radio 0.20.0): coax first, its own radio otherwise.</summary>
    private readonly Dictionary<Thing, Thing> coaxStation = new();

    /// <summary>
    /// The radios of base turrets no coax reaches (Radio 0.20.0): while enemies are about each asks a control channel and the picture, as a
    /// driven vehicle does [A]; otherwise it stands by, its link worked out and shown but no channel held.
    /// <para>Cost: nothing without turrets; with them, one feedline walk each and the game's threat check, once a pass.</para>
    /// </summary>
    private void CollectTurretRadios()
    {
        coaxStation.Clear();
        if (turrets.Count == 0) return;
        threat = GenHostility.AnyHostileActiveThreatToPlayer(map);
        turrets.Sort((a, b) => a.parent.thingIDNumber.CompareTo(b.parent.thingIDNumber));
        foreach (var turret in turrets)
        {
            if (!turret.parent.Spawned) continue;
            if (turret.Port is { } port && FeedlineService.StationOn(port) is { } station && stations.Contains(station))
            {
                coaxStation[turret.parent] = station.parent;
                continue;
            }
            if (turret.parent.TryGetComp<CompRadio>() is not { } radio || radio.Props.isStation) continue;
            fixedRadios.Add(radio);
            if (threat) wantsPicture.Add(turret.parent);
            else standingBy.Add(turret.parent);
        }
    }

    /// <summary>
    /// The channel ledger (Radio 0.7.0; by kind since 0.8.0): every radio in touch is served by the best station with room for one
    /// more of its kind; a radio already served keeps its station while it stays in touch with it. Kinds with a lower order are served
    /// first, then the strongest; a kind that pre-empts (0.9.0) takes channels from the kinds after it when it finds no room. A radio
    /// in touch that no station has room for is busy. Only served radios count as in touch with a station, for its draw, its lamp and
    /// the colonist's mood.
    /// <para>Cost: one pass over the links already worked out, a sort, and a few lookups per radio, about once a second; pre-emption
    /// adds one pass over a full station's radios, only for a radio that pre-empts and found no room.</para>
    /// </summary>
    private void ServeFromChannels(RadioRulesDef rules)
    {
        var kinds = ChannelKindDef.InOrder;
        if (kinds.Count == 0) return;
        var shapes = new KindShape[kinds.Count];
        for (var k = 0; k < kinds.Count; k++)
        {
            shapes[k] = new KindShape(Channels.PerUse(kinds[k].Mode.bandwidthHz, rules.channelWidthHz),
                Channels.RadiosPerUse(kinds[k].Mode.dutyCycle), kinds[k].preempts);
        }
        var channelsByStation = new Dictionary<int, int>();
        var stationById = new Dictionary<int, CompRadio>();
        foreach (var station in stations)
        {
            channelsByStation[station.parent.thingIDNumber] = (int)RadioUpgrades.Figure(station.parent, RadioUpgrades.Channels, station.Props.channels);
            stationById[station.parent.thingIDNumber] = station;
        }

        // Each radio in touch, with its kind and the stations it is in touch with, best first.
        var linksByRadio = new Dictionary<Thing, List<LinkEvaluation>>();
        foreach (var pair in pairs)
        {
            // A built-in radio standing by is shown, never served (Radio 0.10.0).
            if (!pair.InTouch || standingBy.Contains(pair.A.Thing)) continue;
            if (!linksByRadio.TryGetValue(pair.A.Thing, out var links)) linksByRadio[pair.A.Thing] = links = new List<LinkEvaluation>();
            links.Add(pair);
        }
        var ordered = new List<(Thing radio, int kind, List<LinkEvaluation> links)>();
        foreach (var entry in linksByRadio)
        {
            entry.Value.Sort((a, b) => b.MarginDb.CompareTo(a.MarginDb));
            var kind = entry.Key.TryGetComp<CompRadio>()?.Kind ?? ChannelKindDef.LocalVoice;
            // Radio 0.63.0 (RN2, RN6): a drafted colonist's hand-held is on the guard net, served first and never cut off by chatter.
            if (kind == ChannelKindDef.LocalVoice && CompRadio.HolderOf(entry.Key) is { Drafted: true } && ChannelKindDef.GuardVoice is { } guard) kind = guard;
            // Radio 0.76.0 (RN6): a colonist calling for help or reporting a sighting is on the urgent kind, before the guard and home nets.
            if ((kind == ChannelKindDef.LocalVoice || kind == ChannelKindDef.GuardVoice) && CompRadio.HolderOf(entry.Key) is { } caller
                && RadioAir.Urgent(caller) && ChannelKindDef.UrgentVoice is { } urgent) kind = urgent;
            ordered.Add((entry.Key, kind.LedgerIndex, entry.Value));
        }
        ordered.Sort((a, b) =>
        {
            if (a.kind != b.kind) return a.kind.CompareTo(b.kind);
            var byMargin = b.links[0].MarginDb.CompareTo(a.links[0].MarginDb);
            return byMargin != 0 ? byMargin : a.radio.thingIDNumber.CompareTo(b.radio.thingIDNumber);
        });
        var candidates = new List<ChannelCandidate>(ordered.Count);
        foreach (var (radio, kind, links) in ordered)
        {
            var best = new List<int>(links.Count);
            foreach (var link in links) best.Add(link.B.Thing.thingIDNumber);
            candidates.Add(new ChannelCandidate(radio.thingIDNumber, kind, best));
        }
        // A vehicle's picture (Radio 0.15.0, step 6): a second use of its radio, of the picture kind, offered to the stations where the
        // picture's margin on the same path holds, best first. Its id is the radio's, negated, so it never meets a thing's.
        // Radio 0.173.0 (DL46): where speeds follow the signal, a picture too weak to be whole is served coarse, down to the rules' least share of it.
        var pictureKind = wantsPicture.Count == 0 ? null : DefDatabase<ChannelKindDef>.GetNamedSilentFail(PictureKindName);
        var goesCoarse = RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon;
        var pictureShares = new Dictionary<(Thing radio, int station), double>();
        if (pictureKind != null)
        {
            foreach (var (radio, _, links) in ordered)
            {
                if (!wantsPicture.Contains(radio)) continue;
                var best = new List<int>(links.Count);
                foreach (var link in links)
                {
                    var pictureMargin = OtherMode.MarginDb(link.MarginDb, link.Mode.bandwidthHz, link.Mode.requiredSnrDb,
                        pictureKind.Mode.bandwidthHz, pictureKind.Mode.requiredSnrDb);
                    var share = PictureRule.Served(pictureMargin, pictureKind.Mode.bandwidthHz, pictureKind.Mode.requiredSnrDb, rules.pictureShortfallDb,
                        rules.pictureLeastShare, goesCoarse);
                    if (share <= 0) continue;
                    if (share < 1) pictureShares[(radio, link.B.Thing.thingIDNumber)] = share;
                    best.Add(link.B.Thing.thingIDNumber);
                }
                if (best.Count > 0) candidates.Add(new ChannelCandidate(PictureId(radio), pictureKind.LedgerIndex, best));
            }
            // The ledger serves kinds in their order: keep each kind's candidates in the order they were added (strongest first).
            candidates = candidates.OrderBy(c => c.Kind).ToList();
        }

        // A call made at a desk (Radio 0.51.0; the owner's card of 27 Nov 2026: "like a hand-held"): one use of the local voice kind, offered
        // to that desk's station only. Its id is the caller's, which no radio's ever is. Served after the radios of its kind already counted.
        var voice = ChannelKindDef.LocalVoice;
        if (deskCalls.Count > 0)
        {
            foreach (var (caller, desk) in deskCalls)
                if (stationById.ContainsKey(desk.thingIDNumber)) candidates.Add(new ChannelCandidate(caller.thingIDNumber, voice.LedgerIndex, new List<int> { desk.thingIDNumber }));
            candidates = candidates.OrderBy(c => c.Kind).ToList();
        }

        // A road camera's picture that somebody watches (Radio 0.181.0): one use of its own kind, at the station it comes in at.
        var roadKind = ChannelKindDef.RoadPicture;
        var watched = roadKind == null ? new List<(Thing Camera, Thing Station)>() : PictureHolds.At(map).Where(w => !wantsPicture.Contains(w.Camera)).ToList();
        if (watched.Count > 0)
        {
            foreach (var (camera, station) in watched)
                if (stationById.ContainsKey(station.thingIDNumber)) candidates.Add(new ChannelCandidate(PictureId(camera), roadKind!.LedgerIndex, new List<int> { station.thingIDNumber }));
            candidates = candidates.OrderBy(c => c.Kind).ToList();
        }

        var served = Channels.Allocate(channelsByStation, shapes, candidates, held);
        foreach (var (camera, station) in watched)
            if (served.TryGetValue(PictureId(camera), out var at) && at == station.thingIDNumber) roadPictures.Add((camera, station));
        // Desk calls served, by station; one the station had no room for is busy, and its colonist hangs up.
        var deskCallsOn = new Dictionary<int, int>();
        foreach (var (caller, desk) in deskCalls)
        {
            if (served.TryGetValue(caller.thingIDNumber, out var at) && at == desk.thingIDNumber) deskCallsOn[at] = (deskCallsOn.TryGetValue(at, out var c) ? c : 0) + 1;
            else deskBusy.Add(caller);
        }
        held = served;
        // Pictures served, by station; one counts only where the same station serves the vehicle's orders.
        var picturesOn = new Dictionary<int, int>();
        if (pictureKind != null)
        {
            foreach (var radio in wantsPicture)
            {
                if (!served.TryGetValue(PictureId(radio), out var pictureStation)) continue;
                picturesOn[pictureStation] = (picturesOn.TryGetValue(pictureStation, out var p) ? p : 0) + 1;
                if (!served.TryGetValue(radio.thingIDNumber, out var orderStation) || orderStation != pictureStation) continue;
                pictureServed.Add(radio);
                if (!pictureShares.TryGetValue((radio, pictureStation), out var share)) continue;
                coarsePictures[radio] = share;
                // Seen in play (Radio 0.173.0, row 1172): a camera's picture served coarse.
                var what = radio is Pawn ? "vehicle" : "turret";
                if (Seen.Wants("radio.coarse-picture", radio, what))
                    Seen.Note("radio.coarse-picture", radio, radio.LabelShort, what, new[] { new KeyValuePair<string, double>("share", share) });
            }
        }
        var kindOf = new Dictionary<Thing, int>();
        foreach (var (radio, kind, links) in ordered)
        {
            var wearer = CompRadio.HolderOf(radio);
            if (!served.TryGetValue(radio.thingIDNumber, out var stationId) || !stationById.TryGetValue(stationId, out var station))
            {
                if (wearer != null)
                {
                    busy.Add(wearer);
                    // Seen in play (Radio 0.17.0, row 474): a radio in reach with no channel left for it is net busy.
                    Seen.Note("radio.net-busy", wearer, null, "busy");
                }
                continue;
            }
            if (wearer != null) servedBy[wearer] = station.parent;
            // Seen in play (Radio 0.63.0, row 780): a drafted colonist's hand-held served on the guard net.
            if (wearer != null && kinds[kind] == ChannelKindDef.GuardVoice && Seen.Wants("radio.guard-net", wearer))
                Seen.Note("radio.guard-net", wearer, station.parent.LabelShort);
            // Seen in play (Radio 0.76.0, row 817): a colonist's urgent call served on the urgent kind.
            if (wearer != null && kinds[kind] == ChannelKindDef.UrgentVoice && Seen.Wants("radio.urgent-net", wearer))
                Seen.Note("radio.urgent-net", wearer, station.parent.LabelShort);
            // Seen in play (Radio 0.17.0, row 475): a station other than the radio's best took it, the best one's channels being full.
            if (wearer != null && links[0].B.Thing != station.parent) Seen.Note("radio.channel-station", station.parent, wearer.LabelShort, "overflow");
            // A radio built into a vehicle is the vehicle itself (Radio 0.12.0): count it for the operator's work.
            if (radio is Pawn) vehiclesOn[station.parent] = (vehiclesOn.TryGetValue(station.parent, out var vehicles) ? vehicles : 0) + 1;
            if (!servedOn.TryGetValue(station.parent, out var list)) servedOn[station.parent] = list = new List<Thing>();
            list.Add(radio);
            kindOf[radio] = kind;
            inTouchByStation[station.parent] = (inTouchByStation.TryGetValue(station.parent, out var n) ? n : 0) + 1;
        }

        // Each station's radios kind by kind, each kind's block of channels after the one before it.
        var counts = new int[kinds.Count];
        foreach (var station in stations)
        {
            System.Array.Clear(counts, 0, counts.Length);
            if (servedOn.TryGetValue(station.parent, out var list))
            {
                list.Sort((a, b) => kindOf[a] != kindOf[b] ? kindOf[a].CompareTo(kindOf[b]) : a.thingIDNumber.CompareTo(b.thingIDNumber));
                foreach (var radio in list) placeOf[radio] = (station.parent, kindOf[radio], counts[kindOf[radio]]++);
            }
            // Its desk calls hold channels of the local voice kind (Radio 0.51.0).
            if (deskCallsOn.TryGetValue(station.parent.thingIDNumber, out var calls)) counts[voice.LedgerIndex] += calls;
            // Its pictures hold channels of their own kind too (Radio 0.15.0).
            if (pictureKind != null && picturesOn.TryGetValue(station.parent.thingIDNumber, out var pictures)) counts[pictureKind.LedgerIndex] += pictures;
            // And the road cameras watched through it (Radio 0.181.0).
            if (roadPictures.Count > 0) counts[roadKind!.LedgerIndex] += roadPictures.Count(w => w.Station == station.parent);
            var total = channelsByStation[station.parent.thingIDNumber];
            var ledgers = new KindLedger[kinds.Count];
            var start = 0;
            for (var k = 0; k < kinds.Count; k++)
            {
                var heldHere = Channels.ChannelsHeld(counts[k], shapes[k]);
                ledgers[k] = new KindLedger(kinds[k], shapes[k], counts[k], heldHere, start, Channels.Room(k, counts, shapes, total));
                start += heldHere;
            }
            channelsOf[station.parent] = new StationChannels(total, ledgers, BandDef.ChannelWidthHzOf(station.Bands), DataChannels.At(station.parent));
            if (vehiclesOn.ContainsKey(station.parent) && !operatorAt.ContainsKey(station.parent)) stationsWantingOperator.Add(station.parent);
        }
    }

    private void CollectStations()
    {
        // Radio 0.480.1: from the map's own list of stations (CompRadio.StationsOn), not a walk of every building the colony owns.
        foreach (var radio in CompRadio.StationsOn(map))
        {
            var building = radio.parent;
            if (building.Faction != Faction.OfPlayer) continue;
            // Flicked off, broken down or unwired: it reaches nobody. Since Radio 0.72.0 a solar flare alone does not stop it (the radio's own
            // flare, RadioFlare.Works).
            if (!Phobos.Radio.Services.RadioFlare.Works(building))
            {
                // Radio 0.300.0: one off the air by a nuclear pulse or unplugged has power; the hand-helds' button must not say it lacks it.
                if (!RadioPulse.OffAir(building)) unpoweredStation = true;
                continue;
            }
            stations.Add(radio);
        }
    }

    /// <summary>
    /// Worn hand-helds, then radios built into the colony's pawns that are not people (a vehicle's, through
    /// <see cref="CarriedRadios"/>; Radio 0.10.0). Cost: the colony's free colonists' apparel, as before, and one comp lookup for each
    /// other spawned pawn of the colony (its vehicles, animals and mechanoids), about once a second.
    /// </summary>
    private void CollectMobileRadios()
    {
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned)
        {
            // A colonist working a station's console is its operator (Radio 0.12.0).
            if (pawn.jobs?.curDriver is Work.JobDriver_RemoteOperation { AtConsole: true, Station: { } station }) operatorAt[station] = pawn;
            // A call made at a desk (Radio 0.51.0) asks that station for a channel, as a hand-held does.
            // Radio 0.467.0: one at a desktop asks the station its network goes out through.
            if (pawn.jobs?.curDriver is IRadioDeskCall { CallingFrom: { } desk })
            {
                Thing through = DeskStation(desk, pawn);
                if (through != desk) NetworkDesks.NoteUse(desk, through, "call");
                deskCalls.Add((pawn, through));
            }
            if (!Counts(pawn)) continue;
            // Worn, or with none worn the best one carried in the inventory, as a Combat Extended loadout leaves it (Radio 0.67.0).
            handhelds.Clear();
            PawnHandhelds.InUse(pawn, handhelds);
            for (int i = 0; i < handhelds.Count; i++)
            {
                CompRadio radio = handhelds[i];
                mobileRadios.Add((radio, pawn));
                if (radio.Wearer == null && Seen.Wants("radio.carried-handheld", pawn)) Seen.Note("radio.carried-handheld", pawn, radio.parent.LabelNoCount);
            }
        }
        handhelds.Clear();
        // Radio 0.135.0: a long call made on the go asks its carrier for a channel, as a call at its desk would.
        RadioCallsOnTheGo.AddCarrierCalls(map, deskCalls);
        foreach (var pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
        {
            if (pawn.RaceProps.Humanlike) continue;
            var radio = pawn.GetComp<CompRadio>();
            if (radio == null || radio.Props.isStation) continue;
            var use = CarriedRadios.UseOf(pawn, radio);
            if (use == CarriedRadioUse.Off) continue;
            mobileRadios.Add((radio, pawn));
            carriers.Add(pawn);
            if (use == CarriedRadioUse.StandingBy) standingBy.Add(pawn);
            if (use == CarriedRadioUse.InUseWithPicture) wantsPicture.Add(pawn);
        }
    }

    /// <summary>
    /// Every antenna a station can use: its built-in whip, plus each antenna building on its coax that a
    /// cable path reaches. The link picks the best of them, so the best antenna for the band emerges.
    /// </summary>
    public static List<RadioEndpoint> StationEndpoints(CompRadio station, float metresPerCell)
    {
        // Radio 0.130.0 (RE10): a station tuned up lately gains a little at every antenna.
        float tuned = station.Tuned ? RadioRulesDef.Current.tuneGainDb : 0f;
        var ends = new List<RadioEndpoint> { RadioEndpoint.BuiltIn(station.parent, station.parent.Position, station) };
        ends[0].TunedDb = tuned;
        // Radio 0.248.0 (JAM8): where its nets sit, worked out once for all its ends.
        var place = BandPlaces.Of(station);
        ends[0].Place = place;
        var port = station.parent.TryGetComp<CompFeedlinePort>();
        if (port?.PipeNet == null) return ends;
        foreach (var antenna in FeedlineService.AntennasOn(port))
        {
            if (!antenna.parent.Spawned) continue;
            var path = FeedlineService.Path(port.PipeNet, station.parent, antenna.parent, metresPerCell);
            if (path == null) continue;
            var end = RadioEndpoint.ViaAntenna(station, antenna, path);
            end.TunedDb = tuned;
            end.Place = place;
            if (end.Bands.Count > 0) ends.Add(end);
        }
        RadioDiversity.Fit(station, ends);
        // LR51: a coast station, sending on a band the others can only hear.
        if (Seen.Wants("radio.mf-sends", station.parent) && station.Props.bands.Exists(static band => band.upgradeHearsOnly))
            Seen.Note("radio.mf-sends", station.parent, station.Props.transmitPowerWatts.ToString("0") + " W");
        return ends;
    }
}
