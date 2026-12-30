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
using Seen = Phobos.Radio.Seen;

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

    List<PowerLeave> leaves = new();
    List<PowerContract> contracts = new();

    readonly HashSet<CompPhobosTransformer> transformers = new();
    readonly Dictionary<PlanetTile, PowerPlace> places = new();
    List<WorldObject_PhobosPowerStation>? stations;
    bool changed = true;
    PowerLineWorks cable;
    [Unsaved] List<PowerSpan>? spans;
    [Unsaved] Dictionary<PlanetTile, int>? nets;

    public WorldComponent_PhobosPowerLines(World world) : base(world) => (Works, cable) = (new PowerLineWorks(this), new PowerLineWorks(this, undersea: true));

    /// <summary>The lines themselves, and the caravans' work along them.</summary>
    public PowerLineWorks Works { get; }

    /// <summary>The undersea power cable (Framework 0.895.0; docs/development/world-lines.md, WL16): a net of its own that boats lay. What flows knows no difference: a line that comes to the shore goes on in the cable
    /// that begins there.</summary>
    public PowerLineWorks Cable => cable;

    /// <summary>The net a stretch belongs to.</summary>
    public PowerLineWorks NetOf(PowerSpan span) => span.material?.line == cable.Kind ? cable : Works;

    static readonly KeptWorldPart<WorldComponent_PhobosPowerLines> kept = new();

    /// <summary>The loaded world's, kept once found (Framework 0.497.1: it was looked up on every call).</summary>
    public static WorldComponent_PhobosPowerLines? Current => kept.Get();

    /// <summary>Raised by one whenever a stretch, a job or a contract changes, for whatever keeps what it read.</summary>
    public int Version => Works.Version + cable.Version;

    /// <summary>Every stretch, over land and under the sea.</summary>
    public IReadOnlyList<PowerSpan> Spans => cable.All.Count == 0 ? Works.All : spans ??= Works.All.Concat(cable.All).ToList();
    public List<PowerLeave> Leaves => leaves;
    public List<PowerContract> Contracts => contracts;
    public IEnumerable<CompPhobosTransformer> Transformers => transformers;

    /// <summary>What a place on the lines sends and gets now, or null for one no line touches.</summary>
    public PowerPlace? At(PlanetTile tile) => places.TryGetValue(tile, out PowerPlace? place) ? place : null;

    /// <summary>What touches a tile, over land and under the sea.</summary>
    public IEnumerable<PowerSpan> TouchingAll(PlanetTile tile) => Spans.Where(span => span.Touches(tile));

    /// <summary>The places that only make power (Framework 0.457.0).</summary>
    public List<WorldObject_PhobosPowerStation> Stations => stations ??= Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPowerStation>().Where(static station => !station.Destroyed).ToList();

    List<IPhobosPowerMaker>? makersBeside; // not saved: looked up again

    /// <summary>Places that make power beside other work of their own, once they can (0.619.0).</summary>
    public List<IPhobosPowerMaker> MakersBeside => makersBeside ??= Find.WorldObjects.AllWorldObjects.Where(static place => !place.Destroyed).OfType<IPhobosPowerMaker>().Where(static maker => maker.MakesPower).ToList();

    /// <summary>Whether there is anything to do with lines: one stands or is planned, or a transformer or a power place is there to begin one, or another
    /// mod has something that drives a line (Framework 0.756.0: Signals and Society's ELF transmitter, whose aerial is a line).</summary>
    public bool InUse => Spans.Count > 0 || transformers.Count > 0 || Stations.Count > 0 || MakersBeside.Count > 0 || lineUsers.Exists(static wants => wants());

    static readonly List<System.Func<bool>> lineUsers = new();

    /// <summary>Another mod says when it has something a line can be laid for, so the Plan button is offered with no power place yet. Called once, at start-up.</summary>
    public static void RegisterLineUser(System.Func<bool> wants) => lineUsers.Add(wants);

    /// <summary>Whether standing wire joins two places (Framework 0.457.0, RP7). Power need not flow.</summary>
    public bool Joined(PlanetTile a, PlanetTile b)
    {
        if (cable.All.Count == 0) return Works.Joined(a, b);
        nets ??= WorldLineRule.Nets(Spans.Where(static span => span.Live).Select(static span => (span.a, span.b)));
        return nets.TryGetValue(a, out int one) && nets.TryGetValue(b, out int other) && one == other;
    }

    /// <summary>The years since anybody saw to the oldest stretch at a place that carries power now, and 0 where none does (Framework 0.457.0, RP8: an old line hums).</summary>
    public float YearsUntendedAt(PlanetTile tile)
    {
        float years = 0f;
        // Over land only: nothing hums under the sea.
        foreach (PowerSpan span in Works.All)
            if (span.Touches(tile) && span.Live && span.flow is { Flow: > 0 }) years = Mathf.Max(years, span.YearsUntended);
        return years;
    }

    // ---- Changes ----

    /// <summary>What flows is worked out again at the next step.</summary>
    public void Changed() => Works.Changed();

    /// <summary>The same, from the lines themselves.</summary>
    internal void FlowChanged() => (changed, spans, nets) = (true, null, null);

    /// <summary>A power place was founded, loaded or given up.</summary>
    public void StationsChanged()
    {
        (stations, makersBeside) = (null, null);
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

    // ---- Each step ----

    public override void WorldComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % Step != 0 || contracts.Count == 0 && !InUse) return;
        Works.AdvanceAll();
        cable.AdvanceAll();
        foreach (CompPhobosTransformer transformer in transformers)
            if (transformer.LookAtBatteries()) changed = true;
        bool hour = now % GenDate.TicksPerHour == 0;
        if (hour && now % GenDate.TicksPerDay == 0)
        {
            Works.Wear();
            PowerLineDangers.Day(this);
            WorldLineEnemies.Day(cable);
        }
        if (changed || hour) Settle();
        if (hour) PowerTowns.Hour(this);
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
        foreach (PowerSpan span in Spans)
        {
            (span.flow, span.tap) = (null, null);
            if (!span.Live || span.Wire is not { carriesPower: true } wire) continue;
            span.flow = new FlowSpan { A = Node(span.a), B = Node(span.b), Ohms = wire.OhmsPerTile };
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
        List<IPhobosPowerMaker> beside = MakersBeside.Where(maker => number.ContainsKey(maker.Tile)).ToList();
        foreach (PlanetTile tile in makers.Select(static maker => maker.Tile).Concat(beside.Select(static maker => maker.Tile)))
            if (!places.ContainsKey(tile)) places[tile] = new PowerPlace();
        List<FlowFeeder> Feeders(IEnumerable<CompPhobosTransformer> from) => from.Where(sender => number.ContainsKey(sender.Tile)).GroupBy(static sender => sender.Tile)
            .Select(group => new FlowFeeder { Node = number[group.Key], Most = group.Sum(static sender => (double)sender.watts), Rank = 1 })
            .Concat(makers.Select(maker => new FlowFeeder { Node = number[maker.Tile], Most = maker.Watts })).Concat(beside.Select(maker => new FlowFeeder { Node = number[maker.Tile], Most = maker.PowerWatts })).ToList();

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
        foreach (IPhobosPowerMaker maker in MakersBeside)
            maker.PowerSends = number.TryGetValue(maker.Tile, out int at) ? (float)(feeders.FirstOrDefault(feeder => feeder.Node == at && feeder.Rank == 0)?.Sent ?? 0) : 0f;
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
        Works.Settled();
        Note(feeders);
        NoteCable();
    }

    static float Share(List<FlowFeeder> feeders, CompPhobosTransformer sender, Dictionary<PlanetTile, int> number) =>
        number.TryGetValue(sender.Tile, out int node) && feeders.FirstOrDefault(feeder => feeder.Node == node && feeder.Rank == 1) is { Most: > 0 } feeder ? (float)(feeder.Sent * sender.watts / feeder.Most) : 0f;

    void Note(List<FlowFeeder> feeders)
    {
        double sent = feeders.Sum(static feeder => feeder.Sent);
        float gets = places.Values.Sum(static place => place.Gets);
        if (sent <= 0 || !Seen.Wants("framework.power-line", null, "carries")) return;
        Seen.Note("framework.power-line", null, sent.ToString("0") + " W sent, " + gets.ToString("0") + " W arrive, over " + Spans.Count(static span => span.flow is { Flow: > 0 }) + " stretches", "carries",
            new[] { new KeyValuePair<string, double>("sent", sent), new KeyValuePair<string, double>("arrives", gets) });
    }

    /// <summary>Power crosses the sea: what goes in at one shore, and what is lost under water.</summary>
    void NoteCable()
    {
        if (cable.All.Count == 0 || !cable.All.Any(static span => span.flow is { Flow: > 0 })) return;
        double into = cable.All.Max(static span => span.flow?.Flow ?? 0), lost = cable.All.Sum(static span => span.flow?.Lost ?? 0);
        bool held = lost >= 0 && lost <= into;
        if (!Seen.WantsResult("framework.power-cable.carries", held)) return;
        Seen.Result("framework.power-cable.carries", held, null, into.ToString("0") + " W into the sea, " + lost.ToString("0") + " W lost under it, over "
            + cable.All.Count(static span => span.flow is { Flow: > 0 }) + " tiles", null, new[] { new KeyValuePair<string, double>("into", into), new KeyValuePair<string, double>("lost", lost) });
    }

    // ---- For lists ----

    /// <summary>Every line as a list shows it.</summary>
    public List<PowerRun> Runs() => Works.Runs().Concat(cable.Runs()).Select(static run => new PowerRun(run)).ToList();

    // ---- Saving ----

    public override void ExposeData()
    {
        Works.Expose();
        // Nothing is written for a cable nobody has planned.
        if (Scribe.mode != LoadSaveMode.Saving || cable.All.Count > 0 || cable.Jobs.Count > 0) Scribe_Deep.Look(ref cable, "PhobosPowerCable", this, true);
        cable ??= new PowerLineWorks(this, undersea: true);
        Scribe_Collections.Look(ref leaves, "PhobosLineLeaves", LookMode.Deep);
        Scribe_Collections.Look(ref contracts, "PhobosLineContracts", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        leaves ??= new List<PowerLeave>();
        contracts ??= new List<PowerContract>();
        leaves.RemoveAll(static leave => leave?.town == null);
        contracts.RemoveAll(static contract => contract?.town == null);
        FlowChanged();
    }
}
