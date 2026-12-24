using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// Caravans working along something laid across the world map, whatever it is: laying, mending, going over and taking down (Framework 0.849.0; docs/development/world-lines.md, WL1 to WL9; the owner's request
/// of 22 Dec 2026, "a first-class, unified, kit"). It was the power lines' own from 0.455.0. A caravan takes the nearest stretch that wants its work, along the line where it stands on one; works while
/// it is halted and awake, with the machines it has; and is sent on to the next by itself. Sent anywhere else, it has left the work.
/// <para><see cref="WorldLineNet{TStretch}"/> says what a stretch of a <see cref="PhobosWorldLineDef"/> wants, takes and becomes, and is what to use; subclass this one only for a line with nothing of that Def about it. Whoever keeps the line saves <see cref="Jobs"/> and calls <see cref="AdvanceAll"/> every <see cref="Step"/> ticks.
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

    /// <summary>Its texts.</summary>
    public abstract WorldLineTexts Texts { get; }

    /// <summary>How the work divides into carrying, digging and raising.</summary>
    protected virtual LineWorkShares SharesOf(LineWorkKind kind, bool atSea) => atSea ? PhobosWorldLineRulesDef.Current.sea : PhobosWorldLineRulesDef.Current.SharesOf(kind);

    /// <summary>Whether a stretch is worked at from the water, where boats and submersibles do it and nobody on land can.</summary>
    protected virtual bool AtSea(TStretch stretch) => false;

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

    /// <summary>What a caravan at work does now, in words.</summary>
    public string JobText(LineJob job)
    {
        if (job.stuck != null) return Texts.Of("JobStuck", job.stuck.Named("REASON"));
        if (job.caravan!.Tile != job.stand)
        {
            NamedArgument work = Texts.Work(job.kind).Named("WORK");
            return CaravanTravel.ByAir?.Invoke(job.caravan) == true ? Texts.Of("JobFlying", work) : Texts.Of("JobGoing", work);
        }
        if (job.heldUp != null) return Texts.Of("JobHeld", job.heldUp.Named("REASON")) + (job.fetching == null ? "" : "\n" + job.fetching);
        float share = Between(job) is { } stretch ? Mathf.Clamp01(job.done / HoursOf(job.kind, stretch)) : 0f;
        string text = Texts.Job(job.kind, share.ToStringPercent().Named("SHARE"), Stretches.Count(one => Wants(job, one)).Named("LEFT"));
        return job.machines == null ? text : text + "\n" + job.machines;
    }

    TStretch? Between(LineJob job) => Stretches.FirstOrDefault(one => one.A == job.a && one.B == job.b || one.A == job.b && one.B == job.a);

    static PlanetTile Other(TStretch stretch, PlanetTile tile) => stretch.A == tile ? stretch.B : stretch.A;

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    string? Short(Caravan caravan, LineWorkKind kind, TStretch stretch)
    {
        List<ThingDefCountClass> cost = CostOf(kind, stretch).ToList();
        return cost.Any(one => Stacks.Count(Carried(caravan, one.thingDef)) < one.count)
            ? Texts.Of("Short", WorldLineTexts.Cost(cost).Named("COST")) : null;
    }

    /// <summary>Why this caravan cannot begin this work, or null.</summary>
    public string? Refusal(Caravan caravan, LineWorkKind kind)
    {
        if (CaravanHands.BuildingPace(caravan) <= 0f) return Texts.Of("NobodyBuilds");
        int now = Find.TickManager.TicksGame;
        if (Next(caravan, kind, now) is { } next) return Short(caravan, kind, next.Stretch);
        if (kind == LineWorkKind.Tend) return Texts.Of("NothingHere");
        // What is left wants another kind of crew: a boat, or people ashore.
        return Stretches.FirstOrDefault(stretch => Wants(kind, stretch, now)) is not { } left ? Texts.Of("Nothing")
            : AtSea(left) ? Texts.Of("NeedsBoat") : Texts.Of("NeedsLandCrew");
    }

    // ---- What the player asks for ----

    public void Begin(Caravan caravan, LineWorkKind kind)
    {
        if (Refusal(caravan, kind) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // A caravan told to work by hand keeps to it from one kind of work to the next.
        LineJob? before = JobOf(caravan);
        Jobs.RemoveAll(job => job.caravan == caravan);
        var job = new LineJob { caravan = caravan, kind = kind, startedTick = Find.TickManager.TicksGame, byHand = before is { byHand: true }, staysTogether = before is { staysTogether: true } };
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
        job.machines = use && job.caravan != null && Between(job) is { } stretch ? Crew(job, stretch).Text() : null;
        Changed();
    }

    /// <summary>Whether it sends a vehicle home for more when it runs short, or waits for the player (Framework 0.896.0).</summary>
    public void SendForMore(LineJob job, bool send)
    {
        (job.staysTogether, job.fetching, job.fetchSteps) = (!send, null, 0);
        Changed();
    }

    /// <summary>About once an hour while it is short: something of the caravan's goes for more, for all the work it can reach and at least the next tile.</summary>
    void Fetch(LineJob job, Caravan caravan, TStretch next)
    {
        if (job.staysTogether || CrewFetch.Send is not { } send || job.fetchSteps++ % FetchEvery != 0) return;
        (bool sea, bool land) = CaravanMachines.CrossedBy(caravan);
        var all = new List<ThingDefCountClass>();
        foreach (TStretch stretch in Stretches)
        {
            if (!Wants(job, stretch) || !LineWaterRule.Reaches(AtSea(stretch), sea, land)) continue;
            foreach (ThingDefCountClass cost in CostOf(job.kind, stretch))
                if (all.Find(one => one.thingDef == cost.thingDef) is { } sum) sum.count += cost.count;
                else all.Add(new ThingDefCountClass(cost.thingDef, cost.count));
        }
        List<ThingDefCountClass> Lacks(IEnumerable<ThingDefCountClass> wanted) =>
            wanted.Select(one => new ThingDefCountClass(one.thingDef, one.count - Stacks.Count(Carried(caravan, one.thingDef)))).Where(static one => one.count > 0).ToList();
        job.fetching = send(caravan, Lacks(all), Lacks(CostOf(job.kind, next)));
    }

    /// <summary>Steps of 250 ticks between two askings.</summary>
    const int FetchEvery = 10;

    LineCrew Crew(LineJob job, TStretch stretch)
    {
        bool atSea = AtSea(stretch);
        return LineCrew.Of(job.caravan!, SharesOf(job.kind, atSea), atSea);
    }

    // ---- The work ----

    /// <summary>One step of every caravan at work. Call it every <see cref="Step"/> ticks.</summary>
    public void AdvanceAll()
    {
        for (int i = Jobs.Count - 1; i >= 0; i--) Advance(Jobs[i]);
    }

    /// <summary>The nearest stretch that wants this work and the end to work at it from: along the line from where the caravan stands, or else the nearest anywhere (never to go over another line).</summary>
    /// <para>Only what this caravan can get to: a boat works at sea and a crew on foot or in trucks on land (Framework 0.895.0).</para>
    (TStretch Stretch, PlanetTile Stand)? Next(Caravan caravan, LineWorkKind kind, int startedTick)
    {
        PlanetTile from = caravan.Tile;
        (bool sea, bool land) = CaravanMachines.CrossedBy(caravan);
        bool Suits(TStretch stretch) => Wants(kind, stretch, startedTick) && LineWaterRule.Reaches(AtSea(stretch), sea, land);
        // A boat stays afloat where it can: from the shore only where it lies there already.
        PlanetTile Stand(TStretch stretch, PlanetTile at) => at != from && AtSea(stretch) && !WorldLineRoutes.Water(at) ? Other(stretch, at) : at;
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
                if (Suits(stretch)) return (stretch, Stand(stretch, at));
                if (seen.Add(Other(stretch, at))) open.Enqueue(Other(stretch, at));
            }
        }
        if (kind == LineWorkKind.Tend) return null;
        (TStretch, PlanetTile)? nearest = null;
        float best = float.PositiveInfinity;
        foreach (TStretch stretch in all)
        {
            if (!Suits(stretch)) continue;
            foreach (PlanetTile end in new[] { stretch.A, stretch.B })
            {
                float tiles = WorldPlaces.TilesApart(from, end);
                if (tiles >= best) continue;
                (nearest, best) = ((stretch, Stand(stretch, end)), tiles);
            }
        }
        return nearest;
    }

    /// <summary>Takes the next stretch and sends the caravan to it; with none left the work is done.</summary>
    void GoOn(LineJob job)
    {
        Caravan caravan = job.caravan!;
        (job.done, job.heldUp, job.stuck, job.stuckSteps) = (0f, null, null, 0);
        (job.fetching, job.fetchSteps) = (null, 0);
        if (Next(caravan, job.kind, job.startedTick) is not { } next)
        {
            End(job, Texts.Done(job.kind, caravan.LabelCap.Named("CARAVAN"), job.finished.Named("COUNT")), MessageTypeDefOf.TaskCompletion);
            return;
        }
        (job.a, job.b, job.stand) = (next.Stretch.A, next.Stretch.B, next.Stand);
        if (job.stand == caravan.Tile || CaravanTravel.SendTo(caravan, job.stand)) return;
        End(job, Texts.Of("NoWay", caravan.LabelCap.Named("CARAVAN"), WorldPlaces.Describe(job.stand).Named("PLACE")), MessageTypeDefOf.NegativeEvent);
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
            else End(job, Texts.Of("Left", caravan.LabelCap.Named("CARAVAN")), MessageTypeDefOf.NeutralEvent, historical: false);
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
        string? held = pace <= 0f ? Texts.Of("NobodyBuilds") : Short(caravan, job.kind, stretch);
        if (held != null)
        {
            if (held != job.heldUp) Messages.Message(Texts.Of("HeldUp", caravan.LabelCap.Named("CARAVAN"), held.Named("REASON")), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            job.heldUp = held;
            if (pace > 0f) Fetch(job, caravan, stretch);
            return;
        }
        (job.heldUp, job.fetching, job.fetchSteps) = (null, null, 0);
        float hours = Step / (float)GenDate.TicksPerHour;
        LineCrew? crew = job.byHand ? null : Crew(job, stretch);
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
            Messages.Message(Texts.Of("Stuck", caravan.LabelCap.Named("CARAVAN"), why.Named("REASON")), caravan, MessageTypeDefOf.CautionInput, historical: false);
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
