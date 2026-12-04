using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>What a caravan does along a line.</summary>
public enum LineWorkKind
{
    Lay,
    Mend,
    Tend,
    TakeDown,
}

/// <summary>A caravan working along a line by itself, from stretch to stretch. Saved.</summary>
public sealed class LineJob : IExposable
{
    public Caravan? caravan;
    public LineWorkKind kind;
    /// <summary>The stretch it works at, and how many hours it has put into it.</summary>
    public PlanetTile a = PlanetTile.Invalid;
    public PlanetTile b = PlanetTile.Invalid;
    public float done;
    /// <summary>Where it has been sent, to work from.</summary>
    public PlanetTile stand = PlanetTile.Invalid;
    public int startedTick;
    public int finished;

    /// <summary>What holds it up now, said once when it changes; not saved.</summary>
    public string? heldUp;

    public void ExposeData()
    {
        Scribe_References.Look(ref caravan, "PhobosLineCaravan");
        Scribe_Values.Look(ref kind, "PhobosLineKind");
        Scribe_Values.Look(ref a, "PhobosLineA", PlanetTile.Invalid);
        Scribe_Values.Look(ref b, "PhobosLineB", PlanetTile.Invalid);
        Scribe_Values.Look(ref done, "PhobosLineDone");
        Scribe_Values.Look(ref stand, "PhobosLineStand", PlanetTile.Invalid);
        Scribe_Values.Look(ref startedTick, "PhobosLineStarted");
        Scribe_Values.Look(ref finished, "PhobosLineFinished");
    }
}

/// <summary>
/// Laying, mending, going over and taking down a line (Framework 0.455.0; RP1 and RP9; the owner's card: "Plan a route, then lay it": a caravan works along it by itself, and can stop and go on later). A
/// caravan takes the nearest stretch that wants its work, along the line where it stands on one; works while it is halted and awake; and is sent on to the next. Sent anywhere else, it has left the work.
/// </summary>
public static class LineWork
{
    public static bool Wants(LineJob job, PowerSpan span) => Wants(job.kind, span, job.startedTick);

    static bool Wants(LineWorkKind kind, PowerSpan span, int startedTick) => kind switch
    {
        LineWorkKind.Lay => !span.built,
        LineWorkKind.Mend => span.built && span.down && !span.takeDown,
        // One somebody has tapped is never too new to be looked at: nobody who goes over a line passes that by.
        LineWorkKind.Tend => span.Live && !span.takeDown && span.tendedTick < startedTick
            && (span.tappedBy != null || startedTick - span.tendedTick > PhobosPowerLineRulesDef.Current.tendAfterDays * GenDate.TicksPerDay),
        _ => span.built && span.takeDown,
    };

    /// <summary>The kinds of work there are to do now, anywhere.</summary>
    public static IEnumerable<LineWorkKind> Open(WorldComponent_PhobosPowerLines lines)
    {
        int now = Find.TickManager.TicksGame;
        foreach (LineWorkKind kind in new[] { LineWorkKind.Mend, LineWorkKind.Lay, LineWorkKind.Tend, LineWorkKind.TakeDown })
            if (lines.Spans.Any(span => Wants(kind, span, now))) yield return kind;
    }

    /// <summary>What one stretch takes from the caravan.</summary>
    public static IEnumerable<ThingDefCountClass> CostOf(LineWorkKind kind, PowerSpan span) => kind switch
    {
        LineWorkKind.Lay => span.Cost,
        LineWorkKind.Mend => PhobosPowerLineRulesDef.Current.mendCost,
        _ => Enumerable.Empty<ThingDefCountClass>(),
    };

    public static float HoursOf(LineWorkKind kind, PowerSpan span)
    {
        var rules = PhobosPowerLineRulesDef.Current;
        float hours = kind switch { LineWorkKind.Lay => rules.layHours, LineWorkKind.Mend => rules.mendHours, LineWorkKind.Tend => rules.tendHours, _ => rules.takeDownHours };
        return hours * (float)PowerLineRule.WorkFactor(Mathf.Max(Steepness(span.a), Steepness(span.b)));
    }

    static int Steepness(PlanetTile tile) => Find.WorldGrid[tile]?.hilliness switch { Hilliness.SmallHills => 1, Hilliness.LargeHills => 2, Hilliness.Mountainous or Hilliness.Impassable => 3, _ => 0 };

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    static string? Short(Caravan caravan, LineWorkKind kind, PowerSpan span)
    {
        List<ThingDefCountClass> cost = CostOf(kind, span).ToList();
        return cost.Any(one => Stacks.Count(Carried(caravan, one.thingDef)) < one.count) ? "PhobosLine_Short".Translate(LineText.Cost(cost).Named("COST")).Resolve() : null;
    }

    /// <summary>Why this caravan cannot begin this work, or null.</summary>
    public static string? Refusal(WorldComponent_PhobosPowerLines lines, Caravan caravan, LineWorkKind kind)
    {
        if (CaravanHands.BuildingPace(caravan) <= 0f) return "PhobosLine_NobodyBuilds".Translate().Resolve();
        if (Next(lines, caravan.Tile, kind, Find.TickManager.TicksGame) is not { } next) return (kind == LineWorkKind.Tend ? "PhobosLine_NothingHere" : "PhobosLine_Nothing").Translate().Resolve();
        return Short(caravan, kind, next.Span);
    }

    public static void Begin(WorldComponent_PhobosPowerLines lines, Caravan caravan, LineWorkKind kind)
    {
        if (Refusal(lines, caravan, kind) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        lines.Jobs.RemoveAll(job => job.caravan == caravan);
        var job = new LineJob { caravan = caravan, kind = kind, startedTick = Find.TickManager.TicksGame };
        lines.Jobs.Add(job);
        GoOn(lines, job);
        lines.Changed();
    }

    public static void Stop(WorldComponent_PhobosPowerLines lines, Caravan caravan)
    {
        lines.Jobs.RemoveAll(job => job.caravan == caravan);
        lines.Changed();
    }

    public static LineJob? JobOf(WorldComponent_PhobosPowerLines lines, Caravan caravan) => lines.Jobs.FirstOrDefault(job => job.caravan == caravan);

    /// <summary>The nearest stretch that wants this work and the end to work at it from: along the line from where the caravan stands, or else the nearest anywhere (never to go over another line).</summary>
    static (PowerSpan Span, PlanetTile Stand)? Next(WorldComponent_PhobosPowerLines lines, PlanetTile from, LineWorkKind kind, int startedTick)
    {
        var seen = new HashSet<PlanetTile> { from };
        var open = new Queue<PlanetTile>();
        open.Enqueue(from);
        while (open.Count > 0)
        {
            PlanetTile at = open.Dequeue();
            foreach (PowerSpan span in lines.TouchingAll(at))
            {
                if (Wants(kind, span, startedTick)) return (span, at);
                if (seen.Add(span.Other(at))) open.Enqueue(span.Other(at));
            }
        }
        if (kind == LineWorkKind.Tend) return null;
        (PowerSpan, PlanetTile)? nearest = null;
        float best = float.PositiveInfinity;
        foreach (PowerSpan span in lines.Spans)
        {
            if (!Wants(kind, span, startedTick)) continue;
            foreach (PlanetTile end in new[] { span.a, span.b })
            {
                float tiles = WorldPlaces.TilesApart(from, end);
                if (tiles >= best) continue;
                (nearest, best) = ((span, end), tiles);
            }
        }
        return nearest;
    }

    /// <summary>Takes the next stretch and sends the caravan to it; with none left the work is done.</summary>
    static void GoOn(WorldComponent_PhobosPowerLines lines, LineJob job)
    {
        Caravan caravan = job.caravan!;
        (job.done, job.heldUp) = (0f, null);
        if (Next(lines, caravan.Tile, job.kind, job.startedTick) is not { } next)
        {
            lines.Jobs.Remove(job);
            lines.Changed();
            Messages.Message(("PhobosLine_Done" + job.kind).Translate(caravan.LabelCap.Named("CARAVAN"), job.finished.Named("COUNT")), caravan, MessageTypeDefOf.TaskCompletion);
            return;
        }
        (job.a, job.b, job.stand) = (next.Span.a, next.Span.b, next.Stand);
        if (job.stand == caravan.Tile || CaravanTravel.SendTo(caravan, job.stand)) return;
        lines.Jobs.Remove(job);
        lines.Changed();
        Messages.Message("PhobosLine_NoWay".Translate(caravan.LabelCap.Named("CARAVAN"), WorldPlaces.Describe(job.stand).Named("PLACE")), caravan, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>One step of 250 ticks.</summary>
    public static void Advance(WorldComponent_PhobosPowerLines lines, LineJob job)
    {
        if (job.caravan is not { Destroyed: false } caravan)
        {
            lines.Jobs.Remove(job);
            return;
        }
        if (caravan.Tile != job.stand)
        {
            // On its way there; halted anywhere else, or on its way elsewhere, it has been given something else to do.
            if (CaravanTravel.UnderWay(caravan)) return;
            lines.Jobs.Remove(job);
            lines.Changed();
            Messages.Message("PhobosLine_Left".Translate(caravan.LabelCap.Named("CARAVAN")), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        if (CaravanTravel.UnderWay(caravan) && !CaravanTravel.Halted(caravan)) return;
        if (lines.Between(job.a, job.b) is not { } span || !Wants(job, span))
        {
            // Somebody else has seen to it, or the plan was dropped.
            GoOn(lines, job);
            return;
        }
        if (caravan.NightResting) return;
        float pace = CaravanHands.BuildingPace(caravan);
        string? held = pace <= 0f ? "PhobosLine_NobodyBuilds".Translate().Resolve() : Short(caravan, job.kind, span);
        if (held != null)
        {
            if (held != job.heldUp) Messages.Message("PhobosLine_HeldUp".Translate(caravan.LabelCap.Named("CARAVAN"), held.Named("REASON")), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            job.heldUp = held;
            return;
        }
        job.heldUp = null;
        job.done += pace * WorldComponent_PhobosPowerLines.Step / GenDate.TicksPerHour;
        foreach (Pawn hand in CaravanHands.All(caravan)) hand.skills?.Learn(SkillDefOf.Construction, 0.04f * WorldComponent_PhobosPowerLines.Step);
        if (job.done < HoursOf(job.kind, span)) return;
        foreach (ThingDefCountClass cost in CostOf(job.kind, span).ToList()) Stacks.Spend(Carried(caravan, cost.thingDef), cost.count);
        Finish(lines, span, job.kind, caravan);
        job.finished++;
        GoOn(lines, job);
    }

    static void Finish(WorldComponent_PhobosPowerLines lines, PowerSpan span, LineWorkKind kind, Caravan? caravan)
    {
        span.tendedTick = Find.TickManager.TicksGame;
        PowerLineDangers.Look(lines, span);
        switch (kind)
        {
            case LineWorkKind.Lay:
                span.built = true;
                PowerTowns.Crossed(lines, span);
                break;
            case LineWorkKind.Mend:
                span.down = false;
                break;
            case LineWorkKind.TakeDown:
                lines.Gone(span);
                foreach (ThingDefCountClass cost in span.Cost)
                {
                    int back = Mathf.FloorToInt(cost.count * PhobosPowerLineRulesDef.Current.takeDownReturns);
                    if (caravan == null || back <= 0) continue;
                    Thing thing = ThingMaker.MakeThing(cost.thingDef);
                    thing.stackCount = back;
                    CaravanInventoryUtility.GiveThing(caravan, thing);
                }
                break;
        }
        if (kind == LineWorkKind.Tend) lines.Changed();
        else lines.LinesChanged();
        if (Seen.Wants("framework.power-line", null, kind.ToString())) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), kind.ToString());
    }

    /// <summary>For trying it: every planned stretch stands, and every fallen one is mended.</summary>
    internal static int DevFinish(WorldComponent_PhobosPowerLines lines)
    {
        List<PowerSpan> open = lines.Spans.Where(static span => !span.built || span.down).ToList();
        foreach (PowerSpan span in open) Finish(lines, span, span.built ? LineWorkKind.Mend : LineWorkKind.Lay, null);
        return open.Count;
    }
}
