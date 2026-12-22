using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// The keys of a kind of line's texts (<c>PhobosPowerLines.xml</c>, "The work", has them all, with what each is given). <paramref name="Any"/> begins those with nothing about the kind of work
/// (<c>Stop</c>, <c>HeldUp</c>); the others are followed by it: <c>WorkLay</c> and <c>WorkLayDesc</c>, <c>DoneLay</c>, <c>JobLay</c>. Written out one by one, so a search for a text finds who asks for it.
/// </summary>
public sealed record WorldLineTexts(string Any, string Work, string Done, string Job);

/// <summary>
/// Caravans working along something laid across the world map, whatever it is: laying, mending, going over and taking down (Framework 0.849.0; docs/development/world-lines.md, WL1 to WL9; the owner's request
/// of 22 Dec 2026, "a first-class, unified, kit"). It was the power lines' own from 0.455.0. A caravan takes the nearest stretch that wants its work, along the line where it stands on one; works while
/// it is halted and awake, with the machines it has; and is sent on to the next by itself. Sent anywhere else, it has left the work.
/// <para>Subclass it for a kind of line, with what a stretch wants, takes and becomes. Whoever keeps the line saves <see cref="Jobs"/> and calls <see cref="AdvanceAll"/> every <see cref="Step"/> ticks.
/// It saves nothing itself, and does nothing while nobody works.</para>
/// </summary>
public abstract class WorldLineWorks<TStretch> where TStretch : class, IWorldStretch
{
    /// <summary>The ticks from one step of the work to the next.</summary>
    public const int Step = 250;

    // ---- What a kind of line says ----

    /// <summary>The caravans at work, kept and saved by whoever keeps the line.</summary>
    public abstract List<LineJob> Jobs { get; }
    public abstract IEnumerable<TStretch> Stretches { get; }

    /// <summary>Whether a stretch wants this work, for a caravan that began at this tick.</summary>
    public abstract bool Wants(LineWorkKind kind, TStretch stretch, int startedTick);

    /// <summary>What one stretch takes from the caravan.</summary>
    public abstract IEnumerable<ThingDefCountClass> CostOf(LineWorkKind kind, TStretch stretch);

    /// <summary>The work at a stretch, in hours of one person of middling skill by hand.</summary>
    public abstract float HoursOf(LineWorkKind kind, TStretch stretch);

    /// <summary>The work at a stretch is done: change it. The caravan is null for a developer's click.</summary>
    protected abstract void Finish(TStretch stretch, LineWorkKind kind, Caravan? caravan);

    /// <summary>The keys of its texts.</summary>
    protected abstract WorldLineTexts Texts { get; }

    /// <summary>How the work divides into carrying, digging and raising.</summary>
    protected virtual LineWorkShares SharesOf(LineWorkKind kind) => PhobosWorldLineRulesDef.Current.SharesOf(kind);

    /// <summary>Whether it is laid at sea, where boats and submersibles help and trucks do not.</summary>
    protected virtual bool AtSea => false;

    /// <summary>A job began, ended or went on; for whatever keeps what it read.</summary>
    public virtual void Changed() { }

    // ---- What it answers ----

    static readonly LineWorkKind[] InOrder = { LineWorkKind.Mend, LineWorkKind.Lay, LineWorkKind.Tend, LineWorkKind.TakeDown };

    public bool Wants(LineJob job, TStretch stretch) => Wants(job.kind, stretch, job.startedTick);

    /// <summary>The kinds of work there are to do now, anywhere.</summary>
    public IEnumerable<LineWorkKind> Open()
    {
        int now = Find.TickManager.TicksGame;
        return InOrder.Where(kind => Stretches.Any(stretch => Wants(kind, stretch, now)));
    }

    public LineJob? JobOf(Caravan caravan) => Jobs.FirstOrDefault(job => job.caravan == caravan);

    /// <summary>One of this line's own texts, with nothing to fill in.</summary>
    public string Say(string what) => (Texts.Any + what).Translate().Resolve();

    /// <summary>What a caravan at work does now, in words.</summary>
    public string JobText(LineJob job)
    {
        if (job.stuck != null) return (Texts.Any + "JobStuck").Translate(job.stuck.Named("REASON")).Resolve();
        if (job.caravan!.Tile != job.stand) return (Texts.Any + "JobGoing").Translate((Texts.Work + job.kind).Translate().Named("WORK")).Resolve();
        if (job.heldUp != null) return (Texts.Any + "JobHeld").Translate(job.heldUp.Named("REASON")).Resolve();
        float share = Between(job) is { } stretch ? Mathf.Clamp01(job.done / HoursOf(job.kind, stretch)) : 0f;
        string text = (Texts.Job + job.kind).Translate(share.ToStringPercent().Named("SHARE"), Stretches.Count(one => Wants(job, one)).Named("LEFT")).Resolve();
        return job.machines == null ? text : text + "\n" + job.machines;
    }

    TStretch? Between(LineJob job) => Stretches.FirstOrDefault(one => one.A == job.a && one.B == job.b || one.A == job.b && one.B == job.a);

    static PlanetTile Other(TStretch stretch, PlanetTile tile) => stretch.A == tile ? stretch.B : stretch.A;

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    string? Short(Caravan caravan, LineWorkKind kind, TStretch stretch)
    {
        List<ThingDefCountClass> cost = CostOf(kind, stretch).ToList();
        return cost.Any(one => Stacks.Count(Carried(caravan, one.thingDef)) < one.count)
            ? (Texts.Any + "Short").Translate(cost.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true).Named("COST")).Resolve() : null;
    }

    /// <summary>Why this caravan cannot begin this work, or null.</summary>
    public string? Refusal(Caravan caravan, LineWorkKind kind)
    {
        if (CaravanHands.BuildingPace(caravan) <= 0f) return Say("NobodyBuilds");
        if (Next(caravan.Tile, kind, Find.TickManager.TicksGame) is not { } next) return Say(kind == LineWorkKind.Tend ? "NothingHere" : "Nothing");
        return Short(caravan, kind, next.Stretch);
    }

    /// <summary>The name of a kind of work along this line, and what it does.</summary>
    public (string Label, string Text) WorkText(LineWorkKind kind) => ((Texts.Work + kind).Translate().Resolve(), (Texts.Work + kind + "Desc").Translate().Resolve());

    // ---- What the player asks for ----

    public void Begin(Caravan caravan, LineWorkKind kind)
    {
        if (Refusal(caravan, kind) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // A caravan told to work by hand keeps to it from one kind of work to the next.
        bool byHand = JobOf(caravan) is { byHand: true };
        Jobs.RemoveAll(job => job.caravan == caravan);
        var job = new LineJob { caravan = caravan, kind = kind, startedTick = Find.TickManager.TicksGame, byHand = byHand };
        Jobs.Add(job);
        GoOn(job);
        Changed();
    }

    public void Stop(Caravan caravan)
    {
        Jobs.RemoveAll(job => job.caravan == caravan);
        Changed();
    }

    /// <summary>Whether the machines help with this job, or it is done by hand.</summary>
    public void UseMachines(LineJob job, bool use)
    {
        job.byHand = !use;
        job.machines = use && job.caravan != null ? LineCrew.Of(job.caravan, SharesOf(job.kind), AtSea).Text() : null;
        Changed();
    }

    // ---- The work ----

    /// <summary>One step of every caravan at work. Call it every <see cref="Step"/> ticks.</summary>
    public void AdvanceAll()
    {
        for (int i = Jobs.Count - 1; i >= 0; i--) Advance(Jobs[i]);
    }

    /// <summary>The nearest stretch that wants this work and the end to work at it from: along the line from where the caravan stands, or else the nearest anywhere (never to go over another line).</summary>
    (TStretch Stretch, PlanetTile Stand)? Next(PlanetTile from, LineWorkKind kind, int startedTick)
    {
        List<TStretch> all = Stretches.ToList();
        var seen = new HashSet<PlanetTile> { from };
        var open = new Queue<PlanetTile>();
        open.Enqueue(from);
        while (open.Count > 0)
        {
            PlanetTile at = open.Dequeue();
            foreach (TStretch stretch in all)
            {
                if (stretch.A != at && stretch.B != at) continue;
                if (Wants(kind, stretch, startedTick)) return (stretch, at);
                if (seen.Add(Other(stretch, at))) open.Enqueue(Other(stretch, at));
            }
        }
        if (kind == LineWorkKind.Tend) return null;
        (TStretch, PlanetTile)? nearest = null;
        float best = float.PositiveInfinity;
        foreach (TStretch stretch in all)
        {
            if (!Wants(kind, stretch, startedTick)) continue;
            foreach (PlanetTile end in new[] { stretch.A, stretch.B })
            {
                float tiles = WorldPlaces.TilesApart(from, end);
                if (tiles >= best) continue;
                (nearest, best) = ((stretch, end), tiles);
            }
        }
        return nearest;
    }

    /// <summary>Takes the next stretch and sends the caravan to it; with none left the work is done.</summary>
    void GoOn(LineJob job)
    {
        Caravan caravan = job.caravan!;
        (job.done, job.heldUp, job.stuck, job.stuckSteps) = (0f, null, null, 0);
        if (Next(caravan.Tile, job.kind, job.startedTick) is not { } next)
        {
            End(job, (Texts.Done + job.kind).Translate(caravan.LabelCap.Named("CARAVAN"), job.finished.Named("COUNT")).Resolve(), MessageTypeDefOf.TaskCompletion);
            return;
        }
        (job.a, job.b, job.stand) = (next.Stretch.A, next.Stretch.B, next.Stand);
        if (job.stand == caravan.Tile || CaravanTravel.SendTo(caravan, job.stand)) return;
        End(job, (Texts.Any + "NoWay").Translate(caravan.LabelCap.Named("CARAVAN"), WorldPlaces.Describe(job.stand).Named("PLACE")).Resolve(), MessageTypeDefOf.NegativeEvent);
    }

    void End(LineJob job, string text, MessageTypeDef type, bool historical = true)
    {
        Jobs.Remove(job);
        Changed();
        Messages.Message(text, job.caravan, type, historical);
    }

    void Advance(LineJob job)
    {
        if (job.caravan is not { Destroyed: false } caravan)
        {
            Jobs.Remove(job);
            return;
        }
        if (caravan.Tile != job.stand)
        {
            // On its way there; halted anywhere else, or on its way elsewhere, it has been given something else to do.
            if (CaravanTravel.UnderWay(caravan)) LookIfStuck(job, caravan);
            else End(job, (Texts.Any + "Left").Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        (job.stuck, job.stuckSteps) = (null, 0);
        if (CaravanTravel.UnderWay(caravan) && !CaravanTravel.Halted(caravan)) return;
        if (Between(job) is not { } stretch || !Wants(job, stretch))
        {
            // Somebody else has seen to it, or the plan was dropped.
            GoOn(job);
            return;
        }
        if (caravan.NightResting) return;
        float pace = CaravanHands.BuildingPace(caravan);
        string? held = pace <= 0f ? Say("NobodyBuilds") : Short(caravan, job.kind, stretch);
        if (held != null)
        {
            if (held != job.heldUp) Messages.Message((Texts.Any + "HeldUp").Translate(caravan.LabelCap.Named("CARAVAN"), held.Named("REASON")), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            job.heldUp = held;
            return;
        }
        job.heldUp = null;
        float hours = Step / (float)GenDate.TicksPerHour;
        LineCrew? crew = job.byHand ? null : LineCrew.Of(caravan, SharesOf(job.kind), AtSea);
        job.machines = crew?.Text();
        job.done += pace * hours * (crew?.SpeedUp ?? 1f);
        crew?.Work(hours);
        foreach (Pawn hand in CaravanHands.All(caravan)) hand.skills?.Learn(SkillDefOf.Construction, 0.04f * Step);
        if (job.done < HoursOf(job.kind, stretch)) return;
        foreach (ThingDefCountClass cost in CostOf(job.kind, stretch).ToList()) Stacks.Spend(Carried(caravan, cost.thingDef), cost.count);
        Finish(stretch, job.kind, caravan);
        if (crew is { Any: true } && Seen.Wants("framework.line-machines", null, job.kind.ToString()))
            Seen.Note("framework.line-machines", null, WorldPlaces.Describe(job.a) + ": " + job.machines, job.kind.ToString());
        job.finished++;
        GoOn(job);
    }

    /// <summary>A caravan on its way that does not move says why, once it has stood for a while: brakes that pump up or a short halt are nobody's trouble.</summary>
    void LookIfStuck(LineJob job, Caravan caravan)
    {
        if (CaravanTravel.Stuck(caravan) is not { } why)
        {
            (job.stuck, job.stuckSteps) = (null, 0);
            return;
        }
        if (++job.stuckSteps < PhobosWorldLineRulesDef.Current.stuckSteps) return;
        if (job.stuck == null)
        {
            Messages.Message((Texts.Any + "Stuck").Translate(caravan.LabelCap.Named("CARAVAN"), why.Named("REASON")), caravan, MessageTypeDefOf.CautionInput, historical: false);
            if (Seen.Wants("framework.line-stuck")) Seen.Note("framework.line-stuck", null, why);
        }
        job.stuck = why;
    }

    /// <summary>For trying it: every planned stretch stands, and every fallen one is mended.</summary>
    internal int DevFinish()
    {
        int now = Find.TickManager.TicksGame, count = 0;
        foreach (TStretch stretch in Stretches.ToList())
        {
            LineWorkKind kind = Wants(LineWorkKind.Lay, stretch, now) ? LineWorkKind.Lay : LineWorkKind.Mend;
            if (!Wants(kind, stretch, now)) continue;
            Finish(stretch, kind, null);
            count++;
        }
        return count;
    }
}
