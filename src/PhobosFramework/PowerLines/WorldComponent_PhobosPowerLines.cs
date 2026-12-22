using Phobos.Framework.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// Power lines across the world map (Framework 0.455.0; docs/development/remote-power.md, RP1 to RP6; the owner's cards of 4 Dec 2026): every stretch, the caravans at work on them, the towns' leave and their
/// contracts, and what each place sends and gets. The sums are <see cref="PowerFlowRule"/>'s; the work is <see cref="PowerLineWorks"/>'; the towns are <see cref="PowerTowns"/>'.
/// <para>Cost: nothing while there is no line. Otherwise a step of 250 ticks for the caravans at work and the batteries' levels; the whole sum when something has changed (at most once in those
/// 250 ticks) and once a game hour; and a chance for each stretch once a day.</para>
/// </summary>
public sealed class WorldComponent_PhobosPowerLines : WorldComponent
{
    public const int Step = PowerLineWorks.Step;

    List<PowerSpan> spans = new();
    List<LineJob> jobs = new();
    List<PowerLeave> leaves = new();
    List<PowerContract> contracts = new();
    int planned;

    readonly HashSet<CompPhobosTransformer> transformers = new();
    readonly Dictionary<PlanetTile, PowerPlace> places = new();
    List<WorldObject_PhobosPowerStation>? stations;
    Dictionary<PlanetTile, int>? nets;
    bool changed = true;

    public WorldComponent_PhobosPowerLines(World world) : base(world) => Works = new PowerLineWorks(this);

    /// <summary>The caravans' work along the lines.</summary>
    public PowerLineWorks Works { get; }

    static readonly KeptWorldPart<WorldComponent_PhobosPowerLines> kept = new();

    /// <summary>The loaded world's, kept once found (Framework 0.497.1: it was looked up on every call).</summary>
    public static WorldComponent_PhobosPowerLines? Current => kept.Get();

    /// <summary>Raised by one whenever a stretch, a job or a contract changes, for whatever keeps what it read.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<PowerSpan> Spans => spans;
    public List<LineJob> Jobs => jobs;
    public List<PowerLeave> Leaves => leaves;
    public List<PowerContract> Contracts => contracts;
    public IEnumerable<CompPhobosTransformer> Transformers => transformers;

    /// <summary>What a place on the lines sends and gets now, or null for one no line touches.</summary>
    public PowerPlace? At(PlanetTile tile) => places.TryGetValue(tile, out PowerPlace? place) ? place : null;

    public IEnumerable<PowerSpan> TouchingAll(PlanetTile tile) => spans.Where(span => span.Touches(tile));

    public PowerSpan? Between(PlanetTile a, PlanetTile b) => spans.FirstOrDefault(span => span.Joins(a, b));

    /// <summary>The places that only make power (Framework 0.457.0).</summary>
    public List<WorldObject_PhobosPowerStation> Stations => stations ??= Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPowerStation>().Where(static station => !station.Destroyed).ToList();

    /// <summary>Whether there is anything to do with lines: one stands or is planned, or a transformer or a power place is there to begin one, or another
    /// mod has something that drives a line (Framework 0.756.0: Signals and Society's ELF transmitter, whose aerial may be a line that carries no power).</summary>
    public bool InUse => spans.Count > 0 || transformers.Count > 0 || Stations.Count > 0 || lineUsers.Exists(static wants => wants());

    static readonly List<System.Func<bool>> lineUsers = new();

    /// <summary>Another mod says when it has something a line can be laid for, so the Plan button is offered with no power place yet. Called once, at start-up.</summary>
    public static void RegisterLineUser(System.Func<bool> wants) => lineUsers.Add(wants);

    /// <summary>Whether standing wire joins two places (Framework 0.457.0, RP7). Power need not flow.</summary>
    public bool Joined(PlanetTile a, PlanetTile b)
    {
        if (spans.Count == 0) return false;
        nets ??= PowerLineLifeRule.Nets(spans.Where(static span => span.Live).Select(static span => (span.a, span.b)));
        return nets.TryGetValue(a, out int one) && nets.TryGetValue(b, out int other) && one == other;
    }

    /// <summary>The years since anybody saw to the oldest stretch at a place that carries power now, and 0 where none does (Framework 0.457.0, RP8: an old line hums).</summary>
    public float YearsUntendedAt(PlanetTile tile)
    {
        float years = 0f;
        foreach (PowerSpan span in spans)
            if (span.Touches(tile) && span.Live && span.flow is { Flow: > 0 }) years = Mathf.Max(years, span.YearsUntended);
        return years;
    }

    // ---- Changes ----

    /// <summary>What flows is worked out again at the next step.</summary>
    public void Changed()
    {
        changed = true;
        Version++;
    }

    /// <summary>A stretch was put up, came down, was planned or taken away: drawn again too.</summary>
    public void LinesChanged()
    {
        nets = null;
        Changed();
        foreach (PlanetLayer layer in spans.Select(static span => span.a.Layer).Append(Find.WorldGrid.Surface).Distinct()) Find.World.renderer.SetDirty<WorldDrawLayer_PhobosPowerLines>(layer);
    }

    /// <summary>A power place was founded, loaded or given up.</summary>
    public void StationsChanged()
    {
        stations = null;
        Changed();
    }

    public void Join(CompPhobosTransformer transformer)
    {
        transformers.Add(transformer);
        Changed();
    }

    public void Leave(CompPhobosTransformer transformer)
    {
        transformers.Remove(transformer);
        Changed();
    }

    /// <summary>Whether the stretch planned after so many more carries one of the parts.</summary>
    public bool PartDue(PhobosPowerWireDef wire, int after) => wire.partCost.Count > 0 && (planned + after) % wire.partEvery == 0;

    /// <summary>Plans the stretches of a route that are not there yet. Returns how many.</summary>
    public int Plan(IReadOnlyList<PlanetTile> route, PhobosPowerWireDef wire)
    {
        int added = 0;
        for (int i = 1; i < route.Count; i++)
        {
            if (Between(route[i - 1], route[i]) != null) continue;
            spans.Add(new PowerSpan { a = route[i - 1], b = route[i], wire = wire, part = PartDue(wire, 0) });
            planned++;
            added++;
        }
        if (added > 0) LinesChanged();
        return added;
    }

    /// <summary>Drops the planned stretches among these, and asks for the standing ones to be taken down; or takes that back.</summary>
    public void Remove(IEnumerable<PowerSpan> which, bool remove = true)
    {
        foreach (PowerSpan span in which.ToList())
        {
            if (!span.built) spans.Remove(span);
            else span.takeDown = remove;
        }
        LinesChanged();
    }

    /// <summary>Takes a stretch away altogether.</summary>
    public void Gone(PowerSpan span)
    {
        spans.Remove(span);
        LinesChanged();
    }

    // ---- Each step ----

    public override void WorldComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % Step != 0 || contracts.Count == 0 && !InUse) return;
        Works.AdvanceAll();
        foreach (CompPhobosTransformer transformer in transformers)
            if (transformer.LookAtBatteries()) changed = true;
        bool hour = now % GenDate.TicksPerHour == 0;
        if (hour && now % GenDate.TicksPerDay == 0)
        {
            Weather();
            PowerLineDangers.Day(this);
        }
        if (changed || hour) Settle();
        if (hour) PowerTowns.Hour(this);
    }

    /// <summary>The day's chance for each stretch that stands, with its setting on.</summary>
    void Weather()
    {
        if (!FrameworkMod.Settings.powerLinesWear) return;
        foreach (PowerSpan span in spans.Where(static span => span.Live).ToList())
            if (Rand.Chance((float)span.FallChance)) Fall(span);
    }

    /// <summary>A stretch comes down, by itself or cut by a town's people: nothing goes through it until somebody mends it. It may set the country alight (<see cref="PowerLineDangers"/>).</summary>
    public void Fall(PowerSpan span, Settlement? cutBy = null, bool burns = false)
    {
        if (!span.Live) return;
        bool carried = span.flow is { Flow: > 0 };
        span.down = true;
        string? fire = PowerLineDangers.Burn(this, span, carried, certain: burns);
        LinesChanged();
        Settle();
        NamedArgument place = WorldPlaces.Describe(span.a).Named("PLACE"), cost = LineText.Cost(PhobosPowerLineRulesDef.Current.mendCost).Named("COST");
        string text = cutBy == null ? "PhobosLine_Fell".Translate(place, cost).Resolve() : "PhobosLine_Cut".Translate(place, cost, cutBy.LabelCap.Named("TOWN"), cutBy.Faction.Name.Named("FACTION")).Resolve();
        Find.LetterStack.ReceiveLetter((fire != null ? "PhobosLine_FireLabel" : cutBy != null ? "PhobosLine_CutLabel" : "PhobosLine_FellLabel").Translate(), fire == null ? text : text + "\n\n" + fire,
            LetterDefOf.NegativeEvent, new GlobalTargetInfo(span.a));
        string how = cutBy == null ? "fell" : "cut";
        if (Seen.Wants("framework.power-line", null, how)) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), how);
    }

    // ---- Who gets what ----

    /// <summary>The whole sum: which home sends how much, and what reaches each town, far place and home that takes.</summary>
    public void Settle()
    {
        changed = false;
        var rules = PhobosPowerLineRulesDef.Current;
        var number = new Dictionary<PlanetTile, int>();
        int Node(PlanetTile tile) => number.TryGetValue(tile, out int at) ? at : number[tile] = number.Count;
        var wires = new List<FlowSpan>();
        var users = new List<FlowUser>();
        foreach (PowerSpan span in spans)
        {
            (span.flow, span.tap) = (null, null);
            if (!span.Live || span.wire is not { carriesPower: true }) continue;
            span.flow = new FlowSpan { A = Node(span.a), B = Node(span.b), Ohms = span.wire.OhmsPerTile };
            wires.Add(span.flow);
            // Whoever hangs on the wire is served before anybody who was meant to be.
            if (span.tappedBy != null && FrameworkMod.Settings.powerLinesTapped) users.Add(span.tap = new FlowUser { Node = span.flow.B, Wants = span.tapWatts, Rank = -1 });
        }
        List<CompPhobosTransformer> senders = transformers.Where(static transformer => transformer.Sends).ToList();
        places.Clear();
        foreach (PlanetTile tile in number.Keys.ToList())
        {
            // Towns that pay first, then far places, then homes: a home takes all it is set to take, and would leave nothing for the others.
            float town = contracts.Where(contract => contract.town?.Tile == tile).Sum(static contract => contract.watts);
            float far = PowerLinePlaces.WantedAt(tile);
            float home = transformers.Where(transformer => transformer.Takes && transformer.Tile == tile).Sum(static transformer => (float)transformer.watts);
            int node = number[tile];
            if (town > 0f) users.Add(new FlowUser { Node = node, Wants = town, Rank = 0 });
            if (far > 0f) users.Add(new FlowUser { Node = node, Wants = far, Rank = 1 });
            if (home > 0f) users.Add(new FlowUser { Node = node, Wants = home, Rank = 2 });
            if (town + far + home > 0f || senders.Exists(sender => sender.Tile == tile)) places[tile] = new PowerPlace { Wants = town + far + home };
        }
        // Places that only make power give first: what they make is there whether anybody takes it or not.
        List<WorldObject_PhobosPowerStation> makers = Stations.Where(station => number.ContainsKey(station.Tile)).ToList();
        foreach (WorldObject_PhobosPowerStation maker in makers)
            if (!places.ContainsKey(maker.Tile)) places[maker.Tile] = new PowerPlace();
        List<FlowFeeder> Feeders(IEnumerable<CompPhobosTransformer> from) => from.Where(sender => number.ContainsKey(sender.Tile)).GroupBy(static sender => sender.Tile)
            .Select(group => new FlowFeeder { Node = number[group.Key], Most = group.Sum(static sender => (double)sender.watts), Rank = 1 })
            .Concat(makers.Select(maker => new FlowFeeder { Node = number[maker.Tile], Most = maker.Watts })).ToList();

        // A transformer its home cannot feed now still shows the home what it would draw, so that the home's own net switches it on again once there is enough; nothing is sent meanwhile.
        if (senders.Exists(static sender => !sender.PowerOn))
        {
            List<FlowFeeder> would = Feeders(senders);
            PowerFlowRule.Solve(wires, would, users, rules.volts);
            foreach (CompPhobosTransformer sender in senders) sender.Draw(Share(would, sender, number));
        }
        List<FlowFeeder> feeders = Feeders(senders.Where(static sender => sender.PowerOn));
        PowerFlowRule.Solve(wires, feeders, users, rules.volts);
        foreach (CompPhobosTransformer sender in senders.Where(static sender => sender.PowerOn)) sender.Draw(Share(feeders, sender, number));
        foreach (WorldObject_PhobosPowerStation station in Stations)
        {
            station.sends = number.TryGetValue(station.Tile, out int at) ? (float)(feeders.FirstOrDefault(feeder => feeder.Node == at && feeder.Rank == 0)?.Sent ?? 0) : 0f;
            string sends = station.Kind.kind + ".sends";
            if (station.sends > 0f && Seen.Wants("framework.power-station", null, sends)) Seen.Note("framework.power-station", null, station.LabelCap + ", " + station.sends.ToString("0") + " W", sends);
        }
        foreach (KeyValuePair<PlanetTile, PowerPlace> entry in places)
        {
            int node = number[entry.Key];
            entry.Value.Sends = (float)feeders.Where(feeder => feeder.Node == node).Sum(static feeder => feeder.Sent);
            List<FlowUser> here = users.Where(user => user.Node == node).ToList();
            entry.Value.Gets = (float)here.Sum(static user => user.Gets);
            entry.Value.Reached = here.Exists(static user => user.Reached);
        }
        foreach (CompPhobosTransformer taker in transformers.Where(static transformer => transformer.Takes))
        {
            FlowUser? here = number.TryGetValue(taker.Tile, out int node) ? users.FirstOrDefault(user => user.Node == node && user.Rank == 2) : null;
            taker.Give(here == null || here.Wants <= 0 ? 0f : (float)(here.Gets * taker.watts / here.Wants));
            if (taker.Flow > 0f && Seen.Wants("framework.power-line", taker.parent, "home to home")) Seen.Note("framework.power-line", taker.parent, taker.Flow.ToString("0") + " W", "home to home");
        }
        foreach (CompPhobosTransformer idle in transformers.Where(static transformer => !transformer.Takes && !transformer.Sends)) idle.Draw(0f);
        foreach (PowerContract contract in contracts)
            contract.gets = contract.town is { } town && number.TryGetValue(town.Tile, out int node) && users.FirstOrDefault(user => user.Node == node && user.Rank == 0) is { Wants: > 0 } served
                ? (float)(served.Gets * contract.watts / served.Wants) : 0f;
        Version++;
        Note(feeders);
    }

    static float Share(List<FlowFeeder> feeders, CompPhobosTransformer sender, Dictionary<PlanetTile, int> number) =>
        number.TryGetValue(sender.Tile, out int node) && feeders.FirstOrDefault(feeder => feeder.Node == node && feeder.Rank == 1) is { Most: > 0 } feeder ? (float)(feeder.Sent * sender.watts / feeder.Most) : 0f;

    void Note(List<FlowFeeder> feeders)
    {
        double sent = feeders.Sum(static feeder => feeder.Sent);
        float gets = places.Values.Sum(static place => place.Gets);
        if (sent <= 0 || !Seen.Wants("framework.power-line", null, "carries")) return;
        Seen.Note("framework.power-line", null, sent.ToString("0") + " W sent, " + gets.ToString("0") + " W arrive, over " + spans.Count(static span => span.flow is { Flow: > 0 }) + " stretches", "carries",
            new[] { new KeyValuePair<string, double>("sent", sent), new KeyValuePair<string, double>("arrives", gets) });
    }

    // ---- For lists ----

    /// <summary>Every line as a list shows it: cut at forks, at places, and where the wire or its state changes.</summary>
    public List<PowerRun> Runs()
    {
        var beside = new Dictionary<PlanetTile, List<PowerSpan>>();
        foreach (PowerSpan span in spans)
            foreach (PlanetTile end in new[] { span.a, span.b })
            {
                if (!beside.TryGetValue(end, out List<PowerSpan>? list)) beside[end] = list = new List<PowerSpan>();
                list.Add(span);
            }
        bool Goes(PlanetTile tile, PowerSpan span, out PowerSpan? next)
        {
            next = null;
            List<PowerSpan> here = beside[tile];
            if (here.Count != 2 || places.ContainsKey(tile) || Find.WorldObjects.ObjectsAt(tile).Any(static place => place is MapParent)) return false;
            next = here[0] == span ? here[1] : here[0];
            return next.built == span.built && next.wire == span.wire && next.takeDown == span.takeDown;
        }
        var runs = new List<PowerRun>();
        var seen = new HashSet<PowerSpan>();
        foreach (PowerSpan first in spans)
        {
            if (seen.Contains(first)) continue;
            // Back to one end of its run, then forward to the other.
            PowerSpan start = first;
            PlanetTile end = first.a;
            var back = new HashSet<PowerSpan> { first };
            while (Goes(end, start, out PowerSpan? before) && back.Add(before!)) (start, end) = (before!, before!.Other(end));
            var run = new List<PowerSpan>();
            PlanetTile at = end;
            PowerSpan? step = start;
            while (step != null && seen.Add(step))
            {
                run.Add(step);
                at = step.Other(at);
                step = Goes(at, step, out PowerSpan? next) ? next : null;
            }
            runs.Add(new PowerRun(run, end, at));
        }
        return runs;
    }

    // ---- Saving ----

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref spans, "PhobosLineSpans", LookMode.Deep);
        Scribe_Collections.Look(ref jobs, "PhobosLineJobs", LookMode.Deep);
        Scribe_Collections.Look(ref leaves, "PhobosLineLeaves", LookMode.Deep);
        Scribe_Collections.Look(ref contracts, "PhobosLineContracts", LookMode.Deep);
        Scribe_Values.Look(ref planned, "PhobosLinePlanned");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        spans ??= new List<PowerSpan>();
        jobs ??= new List<LineJob>();
        leaves ??= new List<PowerLeave>();
        contracts ??= new List<PowerContract>();
        spans.RemoveAll(static span => span == null || !span.a.Valid || !span.b.Valid || span.wire == null);
        jobs.RemoveAll(static job => job?.caravan == null);
        leaves.RemoveAll(static leave => leave?.town == null);
        contracts.RemoveAll(static contract => contract?.town == null);
        changed = true;
    }
}
