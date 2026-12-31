using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>What the planner and the world map ask of the lines of one kind, whatever their stretches are.</summary>
public interface IWorldLineNet
{
    PhobosWorldLineDef Kind { get; }
    IEnumerable<WorldStretch> AllStretches { get; }
    /// <summary>What a line can be laid with, in the order of menus.</summary>
    IReadOnlyList<PhobosWorldLineMaterialDef> Materials { get; }

    /// <summary>What a route would take, laid with this.</summary>
    WorldLineFigures Figures(IReadOnlyList<PlanetTile> route, PhobosWorldLineMaterialDef material);

    /// <summary>Why a route will not do, in the player's words, or null.</summary>
    string? RouteRefusal(WorldLineFigures figures);

    /// <summary>The whole of a route in words, with each thing it could be laid with.</summary>
    string RouteText(IReadOnlyList<PlanetTile> route, IReadOnlyList<(PhobosWorldLineMaterialDef Material, WorldLineFigures Figures)> choices);

    /// <summary>Plans the stretches of a route that are not there yet. Returns how many.</summary>
    int Plan(IReadOnlyList<PlanetTile> route, PhobosWorldLineMaterialDef material);

    /// <summary>The player has planned so many with the planner; for whatever comes next.</summary>
    void Planned(int count, PhobosWorldLineMaterialDef material);
}

/// <summary>Whose lines are drawn on the world map (Framework 0.853.0). A line written in XML is among them by itself; a mod that keeps its own registers it, as power lines do.</summary>
public static class WorldLineNets
{
    static readonly List<Func<IWorldLineNet?>> kept = new();

    /// <summary>From now on these lines are drawn. Called once, at start-up; asked for the loaded world's, or null.</summary>
    public static void Register(Func<IWorldLineNet?> net) => kept.Add(net);

    public static IEnumerable<IWorldLineNet> All
    {
        get
        {
            foreach (Func<IWorldLineNet?> one in kept)
                if (one() is { } net) yield return net;
            if (WorldComponent_PhobosWorldLines.Current is not { } own) yield break;
            foreach (WorldLineNet net in own.Nets) yield return net;
        }
    }
}

/// <summary>
/// The lines of one kind (Framework 0.853.0; docs/development/world-lines.md, WL10): every stretch, planned, standing or fallen; the caravans at work on them; what a route takes; and what befalls them. It was
/// the power lines' own from 0.455.0. The figures are its <see cref="Kind"/>'s. Subclass it to keep a line of your own beside something else, as power lines are; a line written in XML has a
/// <see cref="WorldLineNet"/> made for it.
/// <para>Whoever keeps it calls <see cref="WorldLineWorks{TStretch}.AdvanceAll"/> every 250 ticks and <see cref="Wear"/> once a day, and saves it with <see cref="Expose"/>. Nothing runs by itself.</para>
/// </summary>
public abstract class WorldLineNet<TStretch> : WorldLineWorks<TStretch>, IWorldLineNet where TStretch : WorldStretch, new()
{
    /// <summary>What three builders of middling skill do in a day, in hours: they sleep eight, and the caravan has its own chores.</summary>
    const float HandsDay = 3f * 12f;

    List<TStretch> stretches = new();
    List<LineJob> jobs = new();
    int planned;
    Dictionary<PlanetTile, int>? nets;

    // ---- What a kind of line says ----

    public abstract PhobosWorldLineDef Kind { get; }

    /// <summary>A stretch that is never too new to be looked at when the line is gone over.</summary>
    protected virtual bool AlwaysTended(TStretch stretch) => false;

    /// <summary>Whether going over the line does any good: it does where a line wears.</summary>
    protected virtual bool CanTend => Kind.fallChancePerDay > 0f;

    /// <summary>The work at a stretch has just been done, and the stretch changed. The caravan is null for a developer's click.</summary>
    protected virtual void Worked(TStretch stretch, LineWorkKind kind, Caravan? caravan) { }

    /// <summary>A stretch has just come down: what to add to the letter, and another title for it, or nulls. <paramref name="worst"/> is a developer's click, asking for the worst that can come of it.</summary>
    protected virtual (string? Title, string? Text) WhatElse(TStretch stretch, Settlement? cutBy, bool worst) => (null, null);

    /// <summary>A stretch came down, by itself or cut by a town's people, and all is as it will be; the letter follows.</summary>
    protected virtual void Fallen(TStretch stretch, Settlement? cutBy) { }

    /// <summary>Whether a list ends a line at a tile, though it goes on beyond.</summary>
    protected virtual bool EndsAt(PlanetTile tile) => false;

    /// <summary>What a place on the line is called.</summary>
    public virtual string PlaceName(PlanetTile tile) => WorldLineRoutes.PlaceName(tile);

    protected virtual TStretch NewStretch() => new();

    // ---- What it holds ----

    public IReadOnlyList<TStretch> All => stretches;
    public override IEnumerable<TStretch> Stretches => stretches;
    public override List<LineJob> Jobs => jobs;
    public override WorldLineTexts Texts => Kind.Texts;
    protected override LineWorkShares SharesOf(LineWorkKind kind, bool atSea) => Kind.SharesOf(kind, atSea);
    protected override bool AtSea(TStretch stretch) => Kind.AtSea(stretch.a, stretch.b);
    IEnumerable<WorldStretch> IWorldLineNet.AllStretches => stretches;
    public virtual IReadOnlyList<PhobosWorldLineMaterialDef> Materials => Kind.Materials;

    /// <summary>Raised by one whenever a stretch or a job changes, for whatever keeps what it read.</summary>
    public int Version { get; protected set; }

    public IEnumerable<TStretch> TouchingAll(PlanetTile tile) => stretches.Where(stretch => stretch.Touches(tile));

    public TStretch? Between(PlanetTile a, PlanetTile b) => stretches.FirstOrDefault(stretch => stretch.Joins(a, b));

    /// <summary>Whether standing line joins two places.</summary>
    public bool Joined(PlanetTile a, PlanetTile b)
    {
        if (stretches.Count == 0) return false;
        nets ??= WorldLineRule.Nets(stretches.Where(static stretch => stretch.Live).Select(static stretch => (stretch.a, stretch.b)));
        return nets.TryGetValue(a, out int one) && nets.TryGetValue(b, out int other) && one == other;
    }

    // ---- Changes ----

    public override void Changed() => Version++;

    /// <summary>A stretch was put up, came down, was planned or taken away: drawn again too.</summary>
    public void LinesChanged()
    {
        nets = null;
        Changed();
        WorldDrawLayer_PhobosWorldLines.Redraw(stretches);
    }

    /// <summary>Whether the stretch planned after so many more carries one of the parts.</summary>
    bool PartDue(PhobosWorldLineMaterialDef material, int after) => material.partCost.Count > 0 && (planned + after) % material.partEvery == 0;

    TStretch Make(PlanetTile a, PlanetTile b, PhobosWorldLineMaterialDef material, int after)
    {
        TStretch stretch = NewStretch();
        (stretch.a, stretch.b, stretch.material, stretch.part) = (a, b, material, PartDue(material, after));
        return stretch;
    }

    public int Plan(IReadOnlyList<PlanetTile> route, PhobosWorldLineMaterialDef material)
    {
        int added = 0;
        for (int i = 1; i < route.Count; i++)
        {
            if (Between(route[i - 1], route[i]) != null) continue;
            stretches.Add(Make(route[i - 1], route[i], material, 0));
            planned++;
            added++;
        }
        if (added > 0) LinesChanged();
        return added;
    }

    public virtual void Planned(int count, PhobosWorldLineMaterialDef material) { }

    /// <summary>Drops the planned stretches among these, and asks for the standing ones to be taken down; or takes that back.</summary>
    public void Remove(IEnumerable<TStretch> which, bool remove = true)
    {
        foreach (TStretch stretch in which.ToList())
        {
            if (!stretch.built) stretches.Remove(stretch);
            else stretch.takeDown = remove;
        }
        LinesChanged();
    }

    // ---- What befalls it ----

    /// <summary>The day's chance for each stretch that stands, with its setting on. Call it once a day.</summary>
    public void Wear()
    {
        if (!FrameworkMod.Settings.powerLinesWear || Kind.fallChancePerDay <= 0f) return;
        foreach (TStretch stretch in stretches.Where(static stretch => stretch.Live).ToList())
            if (Rand.Chance((float)stretch.FallChance)) Fall(stretch);
    }

    /// <summary>A stretch comes down, by itself or cut by a town's people, and a letter says so. It is of no use until somebody mends it.</summary>
    public void Fall(TStretch stretch, Settlement? cutBy = null, bool worst = false)
    {
        if (!stretch.Live) return;
        stretch.down = true;
        (string? title, string? more) = WhatElse(stretch, cutBy, worst);
        LinesChanged();
        Fallen(stretch, cutBy);
        NamedArgument place = WorldPlaces.Describe(stretch.a).Named("PLACE"), cost = WorldLineTexts.Cost(Kind.mendCost).Named("COST");
        string text = cutBy == null ? Texts.Of("Fell", place, cost) : Texts.Of("WasCut", place, cost, cutBy.LabelCap.Named("TOWN"), cutBy.Faction.Name.Named("FACTION"));
        Find.LetterStack.ReceiveLetter(title ?? Texts.Of(cutBy == null ? "FellLabel" : "CutLabel"), more == null ? text : text + "\n\n" + more, LetterDefOf.NegativeEvent, new GlobalTargetInfo(stretch.a));
    }

    // ---- The work ----

    public override bool Wants(LineWorkKind kind, TStretch stretch, int startedTick) => kind switch
    {
        LineWorkKind.Lay => !stretch.built,
        LineWorkKind.Mend => stretch.built && stretch.down && !stretch.takeDown,
        LineWorkKind.Tend => CanTend && stretch.Live && !stretch.takeDown && stretch.tendedTick < startedTick
            && (AlwaysTended(stretch) || startedTick - stretch.tendedTick > Kind.tendAfterDays * GenDate.TicksPerDay),
        _ => stretch.built && stretch.takeDown,
    };

    public override IEnumerable<ThingDefCountClass> CostOf(LineWorkKind kind, TStretch stretch) => kind switch
    {
        LineWorkKind.Lay => stretch.Cost,
        LineWorkKind.Mend => Kind.mendCost,
        _ => Enumerable.Empty<ThingDefCountClass>(),
    };

    public override float HoursOf(LineWorkKind kind, TStretch stretch) => Kind.HoursOf(kind, stretch.a, stretch.b);

    protected sealed override void Finish(TStretch stretch, LineWorkKind kind, Caravan? caravan)
    {
        stretch.tendedTick = Find.TickManager.TicksGame;
        switch (kind)
        {
            case LineWorkKind.Lay:
                stretch.built = true;
                break;
            case LineWorkKind.Mend:
                stretch.down = false;
                break;
            case LineWorkKind.TakeDown:
                stretches.Remove(stretch);
                GiveBack(stretch, caravan);
                break;
        }
        Worked(stretch, kind, caravan);
        if (kind == LineWorkKind.Tend) Changed();
        else LinesChanged();
    }

    void GiveBack(TStretch stretch, Caravan? caravan)
    {
        if (caravan == null) return;
        foreach (ThingDefCountClass cost in stretch.Cost)
        {
            int back = Mathf.FloorToInt(cost.count * Kind.takeDownReturns);
            if (back <= 0) continue;
            Thing thing = ThingMaker.MakeThing(cost.thingDef);
            thing.stackCount = back;
            CaravanInventoryUtility.GiveThing(caravan, thing);
        }
    }

    // ---- Planning ----

    public WorldLineFigures Figures(IReadOnlyList<PlanetTile> route, PhobosWorldLineMaterialDef material)
    {
        var cost = new Dictionary<ThingDef, int>();
        float hours = 0f;
        int tiles = 0;
        var way = new List<WorldStretch>();
        var fresh = new List<PlanetTile>();
        var passed = new HashSet<(PlanetTile, PlanetTile)>();
        for (int i = 1; i < route.Count; i++)
        {
            if (Between(route[i - 1], route[i]) is { } there)
            {
                way.Add(there);
                continue;
            }
            if (!passed.Add((route[i - 1], route[i])) || passed.Contains((route[i], route[i - 1]))) continue;
            TStretch stretch = Make(route[i - 1], route[i], material, tiles);
            way.Add(stretch);
            tiles++;
            hours += HoursOf(LineWorkKind.Lay, stretch);
            foreach (ThingDefCountClass one in stretch.Cost) cost[one.thingDef] = (cost.TryGetValue(one.thingDef, out int had) ? had : 0) + one.count;
            fresh.Add(stretch.a);
            fresh.Add(stretch.b);
        }
        return new WorldLineFigures(tiles, cost.Select(static entry => new ThingDefCountClass(entry.Key, entry.Value)).ToList(), hours, way, fresh);
    }

    public string RouteText(IReadOnlyList<PlanetTile> route, IReadOnlyList<(PhobosWorldLineMaterialDef Material, WorldLineFigures Figures)> choices)
    {
        WorldLineFigures first = choices[0].Figures;
        var text = new StringBuilder(Texts.Of("Route", PlaceName(route[0]).Named("FROM"), PlaceName(route[route.Count - 1]).Named("TO"), first.Tiles.Named("TILES"),
            WorldPlaces.DistanceText(route.Count - 1).Named("DISTANCE"), (first.Hours / HandsDay).ToString("0.#").Named("DAYS")));
        foreach ((PhobosWorldLineMaterialDef material, WorldLineFigures figures) in choices) text.Append("\n\n").Append(MaterialText(material, figures));
        foreach (string note in RouteNotes(first)) text.Append("\n\n").Append(note);
        if (RouteRefusal(first) is { } why) text.Append("\n\n").Append(why);
        return text.ToString();
    }

    public virtual string? RouteRefusal(WorldLineFigures figures) => null;

    /// <summary>What a route takes laid with one thing, in words, and what it would be worth.</summary>
    protected virtual string MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures) =>
        Texts.Of("RouteWire", material.LabelCap.Named("WIRE"), WorldLineTexts.Cost(figures.Cost).Named("COST"));

    /// <summary>What else to say of a route before it is planned.</summary>
    protected virtual IEnumerable<string> RouteNotes(WorldLineFigures figures) => Enumerable.Empty<string>();

    // ---- For lists ----

    /// <summary>Every line as a list shows it: cut at forks, at places, and where what it is laid with or its state changes.</summary>
    public List<WorldLineRun<TStretch>> Runs()
    {
        var beside = new Dictionary<PlanetTile, List<TStretch>>();
        foreach (TStretch stretch in stretches)
            foreach (PlanetTile end in new[] { stretch.a, stretch.b })
            {
                if (!beside.TryGetValue(end, out List<TStretch>? list)) beside[end] = list = new List<TStretch>();
                list.Add(stretch);
            }
        bool Goes(PlanetTile tile, TStretch stretch, out TStretch? next)
        {
            next = null;
            List<TStretch> here = beside[tile];
            if (here.Count != 2 || EndsAt(tile) || Find.WorldObjects.ObjectsAt(tile).Any(static place => place is MapParent)) return false;
            next = here[0] == stretch ? here[1] : here[0];
            return next.built == stretch.built && next.material == stretch.material && next.takeDown == stretch.takeDown;
        }
        var runs = new List<WorldLineRun<TStretch>>();
        var seen = new HashSet<TStretch>();
        foreach (TStretch first in stretches)
        {
            if (seen.Contains(first)) continue;
            // Back to one end of its run, then forward to the other.
            TStretch start = first;
            PlanetTile end = first.a;
            var back = new HashSet<TStretch> { first };
            while (Goes(end, start, out TStretch? before) && back.Add(before!)) (start, end) = (before!, before!.Other(end));
            var run = new List<TStretch>();
            PlanetTile at = end;
            TStretch? step = start;
            while (step != null && seen.Add(step))
            {
                run.Add(step);
                at = step.Other(at);
                step = Goes(at, step, out TStretch? next) ? next : null;
            }
            runs.Add(new WorldLineRun<TStretch>(run, end, at));
        }
        return runs;
    }

    // ---- Saving ----

    /// <summary>Saves and loads the stretches and the jobs, under the names the power lines gave them. Call it from the <c>ExposeData</c> of whatever keeps the line.</summary>
    public void Expose()
    {
        Scribe_Collections.Look(ref stretches, "PhobosLineSpans", LookMode.Deep);
        Scribe_Collections.Look(ref jobs, "PhobosLineJobs", LookMode.Deep);
        Scribe_Values.Look(ref planned, "PhobosLinePlanned");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        stretches ??= new List<TStretch>();
        jobs ??= new List<LineJob>();
        stretches.RemoveAll(static stretch => stretch == null || !stretch.a.Valid || !stretch.b.Valid || stretch.material == null);
        jobs.RemoveAll(static job => job?.caravan == null);
        nets = null;
    }
}
