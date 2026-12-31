using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>What a pipe across the world map carries, and what comes of it when it breaks (Framework 0.894.0; docs/development/world-lines.md, WL13 to WL15). Goes on the pipe's <see cref="PhobosWorldLineDef"/>.</summary>
public class PhobosWorldPipe : DefModExtension
{
    /// <summary>What flows through one tile in a day with one pump behind it. Farther, it is less (<see cref="PipeLineRule"/>).</summary>
    public float perDayAtOneTile = 1500f;
    /// <summary>What a tile of it holds: a new pipe is filled before anything arrives.</summary>
    public float heldPerTile = 8f;

    // ---- When it breaks ----
    /// <summary>The filth it leaves at the edge of a home where it ends; none for water.</summary>
    public ThingDef? spill;
    public int spillSpots = 5;
    /// <summary>The chance that what runs out burns: broken by itself, and cut by somebody. 0 for what does not burn.</summary>
    public float fireChance;
    public float fireChanceCut;
    public int fireSpots = 4;
    public float fireSize = 0.6f;
    /// <summary>What a town near the leak thinks of it, and how many tiles away "near" reaches (the power lines' own figure says the same three for theirs).</summary>
    public int goodwill;
    public float townTiles = 3f;
    public HistoryEventDef? goodwillEvent;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (perDayAtOneTile <= 0f) yield return "perDayAtOneTile must be above 0";
        if (heldPerTile < 0f) yield return "heldPerTile must not be below 0";
        if (fireChance is < 0f or > 1f || fireChanceCut is < 0f or > 1f) yield return "fireChance and fireChanceCut must be from 0 to 1";
        if (goodwill != 0 && goodwillEvent == null) yield return "goodwill needs a goodwillEvent";
        if (townTiles < 0f) yield return "townTiles must not be below 0";
    }
}

/// <summary>A stretch of pipe: what is in it is saved.</summary>
public class PipeStretch : WorldStretch
{
    public float held;
    /// <summary>What went through it in the last hour, counted for a day. Not saved: the next hour says it again.</summary>
    public float perDay;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref held, "PhobosPipeHeld");
    }
}

/// <summary>
/// An end of a pipe across the world map (Framework 0.1044.0). A pump at a home is one (<see cref="CompPhobosLinePump"/>); a world object of any mod's that makes or uses what a pipe carries is another, with no map
/// and no pump: put this on its class, and the pipe finds it by itself. Asked once a game hour, in this order: <see cref="Fetch"/>, then <see cref="Sent"/> or <see cref="Got"/>, then
/// <see cref="Deliver"/> for one that takes; <see cref="Stood"/> for one that does neither.
/// </summary>
public interface IPhobosPipeEnd
{
    /// <summary>The pipe it is an end of; null while it is none.</summary>
    PhobosWorldLineDef? PipeLine { get; }
    PlanetTile Tile { get; }
    bool Sends { get; }
    bool Takes { get; }
    /// <summary>What it has to send, and what it has room for, in the pipe's own units.</summary>
    float Held { get; }
    float Room { get; }
    void Fetch();
    /// <param name="onTheWay">How many of the pumps along the pipe it has to power.</param>
    void Sent(double units, int onTheWay);
    /// <param name="joined">Whether whole pipe joins it to one that sends.</param>
    void Got(double units, bool joined);
    void Deliver();
    void Stood();
}

/// <summary>
/// A pipe between places, with a <see cref="CompPhobosLinePump"/>, or a world object that is an <see cref="IPhobosPipeEnd"/>, at each end (Framework 0.894.0; docs/development/world-lines.md, WL13 to WL15). Any pipe can be written in XML with this worker, a
/// <see cref="PipeStretch"/> for its stretches and a <see cref="PhobosWorldPipe"/> for its figures. A stretch laid with a part has a pump on the way.
/// <para>Cost: once a game hour, while there is any such pipe: the pumps, and one search from each that takes.</para>
/// </summary>
public class WorldPipeWorker : WorldLineWorker
{
    static readonly PhobosWorldPipe usual = new();

    public PhobosWorldPipe Figures => Kind.GetModExtension<PhobosWorldPipe>() ?? usual;

    /// <summary>Every pump of this pipe's that stands on a map.</summary>
    public IEnumerable<CompPhobosLinePump> Pumps => Find.Maps.SelectMany(static map => MapRegistry<CompPhobosLinePump>.On(map)).Where(pump => pump.Props.line == Kind);

    /// <summary>Every end of it: the pumps at homes, and the places of any mod's on the world map.</summary>
    public IEnumerable<IPhobosPipeEnd> Ends => Pumps.Concat<IPhobosPipeEnd>(Find.WorldObjects.AllWorldObjects.OfType<IPhobosPipeEnd>().Where(end => end.PipeLine == Kind));

    /// <summary>Spoken of once there is a pump to begin from.</summary>
    public override bool Offered => Pumps.Any();

    public string Amount(double units) => Kind.Texts.Of("PipeAmount", units.ToString(units is > 0 and < 10 ? "0.#" : "0").Named("COUNT"));

    // ---- What flows ----

    public override void Hour()
    {
        List<PipeStretch> live = Net.All.OfType<PipeStretch>().Where(static stretch => stretch.Live).ToList();
        foreach (PipeStretch stretch in live) stretch.perDay = 0f;
        List<IPhobosPipeEnd> pumps = Ends.ToList();
        if (pumps.Count == 0) return;

        var nodes = new Dictionary<PlanetTile, int>();
        int Node(PlanetTile tile)
        {
            if (!nodes.TryGetValue(tile, out int node)) nodes[tile] = node = nodes.Count;
            return node;
        }
        List<PipeSpan> spans = live.Select(stretch => new PipeSpan { A = Node(stretch.a), B = Node(stretch.b), Pump = stretch.part, Held = stretch.held, Holds = Figures.heldPerTile }).ToList();
        foreach (IPhobosPipeEnd pump in pumps) pump.Fetch();
        List<(IPhobosPipeEnd Pump, PipeEnd End)> senders = pumps.Where(static pump => pump.Sends).Select(pump => (pump, new PipeEnd { Node = Node(pump.Tile), Units = pump.Held })).ToList(),
            takers = pumps.Where(static pump => pump.Takes).Select(pump => (pump, new PipeEnd { Node = Node(pump.Tile), Units = pump.Room })).ToList();
        double before = pumps.Sum(static pump => (double)pump.Held) + live.Sum(static stretch => (double)stretch.held);
        PipeLineRule.Solve(spans, senders.Select(static one => one.End).ToList(), takers.Select(static one => one.End).ToList(), Figures.perDayAtOneTile, 1);

        for (int i = 0; i < live.Count; i++) (live[i].held, live[i].perDay) = ((float)spans[i].Held, (float)spans[i].Flow * GenDate.HoursPerDay);
        // The pumps on the way are fed by the pumps that send into the same pipe.
        Dictionary<int, int> joined = WorldLineRule.Nets(spans.Where(static span => span.Flow > 0).Select(static span => (span.A, span.B)));
        foreach ((IPhobosPipeEnd pump, PipeEnd end) in senders)
        {
            int onTheWay = 0;
            if (end.Moved > 0 && joined.TryGetValue(end.Node, out int net))
            {
                int with = senders.Count(other => other.End.Moved > 0 && joined.TryGetValue(other.End.Node, out int theirs) && theirs == net);
                onTheWay = spans.Count(span => span.Pump && span.Flow > 0 && joined[span.A] == net);
                onTheWay = (onTheWay + with - 1) / with;
            }
            pump.Sent(end.Moved, onTheWay);
        }
        foreach ((IPhobosPipeEnd pump, PipeEnd end) in takers)
        {
            Thing? on = (pump as CompPhobosLinePump)?.parent;
            if (end.Moved > 0 && Seen.Wants("framework.pipe-line", on, Kind.defName + " arrived"))
                Seen.Note("framework.pipe-line", on, end.Moved.ToString("0.#") + " in an hour", Kind.defName + " arrived");
            pump.Got(end.Moved, end.Reached);
        }
        if (senders.Any(static one => one.End.Moved > 0))
        {
            // What the pumps and the pipe hold together is as much as before: a whole pipe loses nothing.
            double lost = before - pumps.Sum(static pump => (double)pump.Held) - live.Sum(static stretch => (double)stretch.held);
            bool kept = System.Math.Abs(lost) < 0.05;
            if (Seen.WantsResult("framework.pipe-line.kept", kept, null, Kind.defName))
                Seen.Result("framework.pipe-line.kept", kept, null, lost.ToString("0.###") + " lost in an hour", Kind.defName, new[] { new KeyValuePair<string, double>("lost", System.Math.Abs(lost)) });
        }
        foreach ((IPhobosPipeEnd pump, _) in takers) pump.Deliver();
        foreach (IPhobosPipeEnd pump in pumps)
            if (!pump.Sends && !pump.Takes) pump.Stood();
    }

    // ---- What it says ----

    /// <summary>What a day brings through a way of so many tiles: all of it one push where no pump stands on it.</summary>
    double PerDay(IEnumerable<WorldStretch> way) => PipeLineRule.PerDay(Figures.perDayAtOneTile, PipeLineRule.LongestPush(way.Select(static stretch => stretch.part)));

    public override string MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures) =>
        Kind.Texts.Of("PipeRoute", material.LabelCap.Named("WIRE"), WorldLineTexts.Cost(figures.Cost).Named("COST"), Amount(PerDay(figures.Way)).Named("AMOUNT"));

    public override IEnumerable<string> RouteNotes(WorldLineFigures figures)
    {
        yield return Kind.Texts.Of("PipeRouteFill", Amount(figures.Way.Count * Figures.heldPerTile).Named("AMOUNT"));
    }

    public override WorldLineTile? Tile(WorldLineRun<WorldStretch> run) => new(Kind.Texts.Of("PipeTile"),
        Kind.Texts.Of("PipePerDay", Amount(run.Stretches.OfType<PipeStretch>().Select(static stretch => (double)stretch.perDay).DefaultIfEmpty().Max()).Named("AMOUNT")),
        Kind.Texts.Of("PipeTileTip", Amount(PerDay(run.Stretches)).Named("MOST"), Amount(run.Stretches.OfType<PipeStretch>().Sum(static stretch => (double)stretch.held)).Named("HELD")));

    // ---- When it breaks ----

    /// <summary>
    /// What was in it here runs out, with half of what stands in the pipe on either side. Fuel may burn: whether a leak meets a spark is chance, as the game keeps nothing that could say it, and one cut by people
    /// at work with tools meets one more often.
    /// </summary>
    public override (string? Title, string? Text) WhatElse(WorldStretch stretch, Settlement? cutBy, bool worst)
    {
        if (stretch is not PipeStretch broken) return (null, null);
        var figures = Figures;
        if (worst) broken.held = figures.heldPerTile;
        double ran = broken.held;
        broken.held = broken.perDay = 0f;
        foreach (PipeStretch beside in Net.All.OfType<PipeStretch>().Where(other => other != broken && other.Live && (other.Touches(broken.a) || other.Touches(broken.b))))
        {
            ran += beside.held / 2;
            beside.held /= 2;
        }
        if (ran < 0.5) return (null, null);
        var said = new List<string> { Kind.Texts.Of("PipeLeaked", Amount(ran).Named("AMOUNT")) };
        WorldStretch[] here = { broken };
        bool burns = figures.fireChance > 0f && (worst || Rand.Chance(cutBy == null ? figures.fireChance : figures.fireChanceCut));
        if (figures.spill != null)
            foreach (Map home in WorldLineHarm.Spill(here, figures.spill, figures.spillSpots)) said.Add(Kind.Texts.Of("PipeSpilled", home.Parent.LabelCap.Named("HOME")));
        if (burns)
        {
            said.Add(Kind.Texts.Of("PipeFire"));
            said.AddRange(WorldLineHarm.FiresAtHomes(here, Kind.Texts, figures.fireSpots, figures.fireSize));
        }
        if (figures.goodwill != 0)
            said.AddRange(WorldLineHarm.Anger(WorldLineHarm.TownsNear(new[] { broken.a, broken.b }, figures.townTiles), figures.goodwill, figures.goodwillEvent!,
                (town, faction, goodwill) => Kind.Texts.Of("PipeTown", town, faction, goodwill)));
        string what = burns ? "burnt" : "leaked";
        if (Seen.Wants("framework.pipe-line", null, Kind.defName + " " + what)) Seen.Note("framework.pipe-line", null, ran.ToString("0.#") + " ran out", Kind.defName + " " + what);
        return (burns ? Kind.Texts.Of("PipeFireLabel") : null, string.Join("\n\n", said));
    }
}
