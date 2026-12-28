using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// One piece of work somebody who was sent does at a thing (Framework 0.454.0; docs/development/faction-dispatches.md, FD10). What they brought for it is <see cref="DispatchVisit.Goods"/>.
/// A new sort of work is one class; how the visitor comes, walks, works and leaves stays the same. Saved with the dispatch.
/// </summary>
public abstract class DispatchTask : IExposable
{
    protected Thing? thing;

    public bool done;

    /// <summary>Where the work is.</summary>
    public Thing? Thing => thing;

    /// <summary>What it is, for a list: "repair the starter".</summary>
    public abstract string Label { get; }

    /// <summary>How long it takes, in ticks (authored: an hour).</summary>
    public virtual int WorkTicks => GenDate.TicksPerHour;

    /// <summary>Whether it still needs doing.</summary>
    public virtual bool Wanted => thing is { Destroyed: false };

    /// <summary>Does it. False when it came to nothing.</summary>
    public abstract bool Do(DispatchVisit visit);

    public virtual void ExposeData()
    {
        Scribe_References.Look(ref thing, "thing");
        Scribe_Values.Look(ref done, "done");
    }
}

/// <summary>Where a visit is. Saved: a new one goes last.</summary>
public enum VisitStage
{
    /// <summary>Not there yet, or still landing.</summary>
    Coming,
    Working,
    Leaving,
    Over,
}

/// <summary>
/// Somebody a faction sends to a place to work there (Framework 0.454.0; the owner's card of 4 Dec 2026, "Gets out and works"): they get out, walk over, do one task after another, and go back
/// the way they came. They are on the map like any visitor: they can be shot at, fall and be tended. The order keeps it, and looks at it every 250 ticks.
/// </summary>
public sealed class DispatchVisit : IExposable
{
    /// <summary>How long their ride waits for somebody who fell, in ticks: six hours (authored).</summary>
    const int WaitForFallenTicks = 6 * GenDate.TicksPerHour;

    /// <summary>The longest they stay, in ticks, whatever is left to do: a day (authored).</summary>
    const int LongestTicks = GenDate.TicksPerDay;

    /// <summary>How long after their ride is gone another comes for them in space, where nobody walks home (authored).</summary>
    const int FetchTicks = 2 * GenDate.TicksPerHour;

    public List<DispatchTask> tasks = new();
    /// <summary>The visitor's part of the price, as a share: it returns when only the goods could come.</summary>
    public float share;
    /// <summary>Whether they land though there are enemies, as they were asked to.</summary>
    public bool landAnyway;
    public VisitStage stage;

    DispatchOrder order = null!;
    PhobosCarrierDef? carrier;
    Pawn? visitor;
    Thing? ride;
    Caravan? road;
    bool onRoad;
    int mapId = -1;
    int since = -1, downedSince = -1, strandedSince = -1;
    float worked;
    List<string> failed = new();

    public DispatchVisit() { }

    public DispatchVisit(IEnumerable<DispatchTask> tasks, float share, bool landAnyway)
    {
        this.tasks = tasks.ToList();
        this.share = share;
        this.landAnyway = landAnyway;
    }

    /// <summary>Told by its order, which saves it.</summary>
    internal void Of(DispatchOrder of) => order = of;

    public DispatchOrder Order => order;

    /// <summary>What they brought and have not used.</summary>
    public List<ThingDefCountClass> Goods => order.goods;

    public Pawn? Visitor => visitor;

    /// <summary>How they come, for the letter.</summary>
    public string ArrivalText => carrier?.arrivalText ?? "";

    /// <summary>Whether they set off home again by air (Framework 0.458.0).</summary>
    public bool WentHome { get; private set; }

    /// <summary>What they came in, where it waits for them; null for one who walked.</summary>
    public Thing? Ride => ride;

    /// <summary>The convoy they work at on the road, where there is no map to get out on (Framework 0.456.0); null otherwise.</summary>
    public Caravan? Road => onRoad && stage == VisitStage.Working ? road : null;

    /// <summary>The share of the task at hand that is done.</summary>
    public float Progress(DispatchTask task) => Mathf.Clamp01(worked / Mathf.Max(1, task.WorkTicks));

    // ---- Coming ----

    /// <summary>Sets out by the first way that can. False when none can, with nothing begun.</summary>
    public bool Begin(DispatchPlace place)
    {
        foreach (PhobosCarrierDef way in DispatchCarriers.For(order.sender, place))
        {
            carrier = way;
            mapId = place.Road == null ? place.Map.uniqueID : -1;
            since = Find.TickManager.TicksGame;
            if (!way.Worker.Arrive(this, place))
            {
                // Whoever was to come that way does not.
                if (visitor is { Spawned: false, Destroyed: false }) visitor.Destroy();
                visitor = null;
                ride = null;
                continue;
            }
            if (Seen.Wants("dispatch.visit", null, way.defName)) Seen.Note("dispatch.visit", null, order.sender.Name, way.defName);
            return true;
        }
        carrier = null;
        return false;
    }

    /// <summary>The carrier's: what they come in, from the moment it is on the map.</summary>
    public void ComesIn(Thing vehicle, Pawn? aboard = null)
    {
        ride = vehicle;
        visitor = aboard;
    }

    /// <summary>The carrier's: somebody to send, of the sender's people and able to do the work; dressed for space where it is airless.</summary>
    public Pawn MakeVisitor(Map map)
    {
        PawnKindDef kind = order.sender.def.basicMemberKind ?? PawnKindDefOf.Villager;
        Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, order.sender, PawnGenerationContext.NonPlayer, map.Tile, forceGenerateNewPawn: true,
            mustBeCapableOfViolence: false, validatorPostGear: p => !p.WorkTagIsDisabled(WorkTags.ManualSkilled)));
        if (pawn.skills?.GetSkill(SkillDefOf.Construction) is { TotallyDisabled: false } skill) skill.Level = Mathf.Max(skill.Level, DispatchRule.VisitorSkill);
        if (DispatchPlace.IsSpace(map))
            foreach (string name in new[] { "Apparel_Vacsuit", "Apparel_VacsuitHelmet" })
                if (DefDatabase<ThingDef>.GetNamedSilentFail(name) is { } suit)
                    pawn.apparel?.Wear((Apparel)ThingMaker.MakeThing(suit, GenStuff.DefaultStuffFor(suit)), dropReplacedApparel: false);
        visitor = pawn;
        return pawn;
    }

    /// <summary>The carrier's: they stand on the map, out of what they came in, and begin.</summary>
    public void Out()
    {
        if (visitor is not { Spawned: true }) return;
        stage = VisitStage.Working;
        GiveLord();
    }

    /// <summary>The carrier's: what they came in found nowhere to land and has gone, and they stand at the map's edge. They walk there and back.</summary>
    public void OutOnFoot()
    {
        ride = null;
        Out();
    }

    /// <summary>The carrier's: they have met this convoy on the road and begin at once, with nobody to be seen (Framework 0.456.0).</summary>
    public void OutOnRoad(Caravan convoy)
    {
        road = convoy;
        onRoad = true;
        stage = VisitStage.Working;
    }

    void GiveLord()
    {
        if (visitor is { Spawned: true } && visitor.GetLord() == null)
            LordMaker.MakeNewLord(order.sender, new LordJob_PhobosDispatchVisit(), visitor.Map, new[] { visitor });
    }

    // ---- Working ----

    /// <summary>What the visitor does next, for their think tree.</summary>
    internal Job? NextJob(Pawn pawn)
    {
        if (stage == VisitStage.Working)
        {
            foreach (DispatchTask task in tasks)
            {
                if (task.done || !task.Wanted || StandBy(pawn, task.Thing) is not { } cell) continue;
                return JobMaker.MakeJob(DispatchJobDefOf.PhobosDispatch_Work, task.Thing, cell);
            }
            Finish();
        }
        if (stage == VisitStage.Leaving && ride is { Spawned: true } && StandBy(pawn, ride) is { } beside)
            return JobMaker.MakeJob(DispatchJobDefOf.PhobosDispatch_Board, ride, beside);
        return null;
    }

    /// <summary>The nearest open cell beside a thing that they can walk to: they work from there, whatever its size.</summary>
    static IntVec3? StandBy(Pawn pawn, Thing? thing)
    {
        if (thing is not { Spawned: true } || thing.Map != pawn.Map) return null;
        foreach (IntVec3 cell in thing.OccupiedRect().ExpandedBy(1).EdgeCells.OrderBy(c => c.DistanceToSquared(pawn.Position)))
            if (cell.InBounds(pawn.Map) && cell.Standable(pawn.Map) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) return cell;
        return null;
    }

    /// <summary>The task at this thing that is being done.</summary>
    internal DispatchTask? TaskAt(Thing? thing) => stage == VisitStage.Working ? tasks.Find(t => !t.done && t.Thing == thing && t.Wanted) : null;

    /// <summary>The visitor works at a task for so many ticks; true once it is finished, whatever came of it.</summary>
    internal bool Work(DispatchTask task, int ticks)
    {
        worked += ticks;
        if (worked < task.WorkTicks) return false;
        worked = 0f;
        if (task.Do(this))
        {
            task.done = true;
            string type = task.GetType().Name;
            if (Seen.Wants("dispatch.task", visitor, type)) Seen.Note("dispatch.task", visitor, task.Label, type);
        }
        else
        {
            // Tried, and not to be tried again.
            failed.Add(task.Label);
            tasks.Remove(task);
        }
        return true;
    }

    /// <summary>Takes what a task needs from what they brought. False when it is not there, with nothing taken.</summary>
    public bool Use(ThingDef def, int count)
    {
        if (Goods.Where(g => g.thingDef == def).Sum(g => g.count) < count) return false;
        foreach (ThingDefCountClass good in Goods.Where(g => g.thingDef == def).ToList())
        {
            int take = Mathf.Min(count, good.count);
            good.count -= take;
            count -= take;
        }
        Goods.RemoveAll(g => g.count <= 0);
        return true;
    }

    /// <summary>Everything they brought, as things, for a task that puts it aboard.</summary>
    public List<Thing> TakeGoods()
    {
        List<Thing> things = GameComponent_PhobosDispatches.Make(Goods);
        Goods.Clear();
        return things;
    }

    /// <summary>A step of the work on the road: one task after another, while the convoy stands.</summary>
    bool LookOnRoad(int now)
    {
        bool there = road is { Destroyed: false } && order.target.Find()?.Road == road;
        bool stands = there && carrier?.Worker.Stands(this) != false;
        if (stands && !order.sender.HostileTo(order.receiver) && now - since <= LongestTicks && TaskOnRoad is { } task)
        {
            if (Work(task, GameComponent_PhobosDispatches.LookTicks)) carrier?.Worker.Worked(this);
            return false;
        }
        if (!stands) Seen.Note("dispatch.road-left", null, order.sender.Name);
        WentHome = true;
        Finish(stands ? "" : "PhobosDispatch_VisitRoadLeft".Translate(order.sender.Name.Named("FACTION"), (order.target.Label ?? "").Named("THING")).Resolve() + "\n\n");
        stage = VisitStage.Over;
        return true;
    }

    DispatchTask? TaskOnRoad => tasks.Find(t => !t.done && t.Wanted);

    /// <summary>What they are doing on the road and how long it still takes, for the convoy's own line.</summary>
    public string? RoadLine => Road == null || TaskOnRoad is not { } task ? null
        : JobWait.Line("PhobosDispatch_VisitRoadDoing".Translate(order.sender.Name.Named("FACTION"), task.Label.Named("TASK")).Resolve(), (int)(task.WorkTicks * (1f - Progress(task))));

    /// <summary>They have done what they can: the player is told, what is left over is put down, and they go.</summary>
    /// <param name="why">Why they stop before they are done, with a blank line after it, or nothing.</param>
    void Finish(string why = "")
    {
        stage = VisitStage.Leaving;
        worked = 0f;
        List<string> did = tasks.Where(t => t.done).Select(t => t.Label).ToList();
        List<string> left = tasks.Where(t => !t.done && t.Wanted).Select(t => t.Label).Concat(failed).ToList();
        NamedArgument who = (visitor?.LabelShort ?? order.sender.Name).Named("VISITOR"), thing = (order.target.Label ?? "").Named("THING");
        string text = (left.Count == 0 ? "PhobosDispatch_VisitDone".Translate(who, thing) : "PhobosDispatch_VisitPart".Translate(who, thing, left.ToLineList("  - ").Named("LEFT"))).Resolve();
        if (did.Count > 0) text += "\n\n" + "PhobosDispatch_VisitDid".Translate(did.ToLineList("  - ").Named("WHAT")).Resolve();
        PutDownGoods();
        if (!order.receiver.IsPlayer) return;
        Find.LetterStack.ReceiveLetter(left.Count == 0 ? "PhobosDispatch_VisitDoneLabel".Translate() : "PhobosDispatch_VisitPartLabel".Translate(), why + text,
            left.Count == 0 ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent,
            order.target.Subject is { Spawned: true } subject ? subject : onRoad ? order.target.Find()?.Look ?? LookTargets.Invalid : visitor, order.sender);
    }

    void PutDownGoods()
    {
        if (Goods.Count == 0) return;
        if (onRoad)
        {
            // With the convoy, or where its people are now.
            if (order.target.Find() is not { } place) return;
            foreach (Thing thing in TakeGoods())
            {
                if (place.Road != null) CaravanInventoryUtility.GiveThing(place.Road, thing);
                else GenPlace.TryPlaceThing(thing, place.Near, place.Map, ThingPlaceMode.Near);
            }
            return;
        }
        if (visitor is not { SpawnedOrAnyParentSpawned: true }) return;
        Map map = visitor.MapHeld;
        IntVec3 at = visitor.PositionHeld;
        foreach (Thing thing in TakeGoods()) GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near);
    }

    // ---- Going ----

    /// <summary>The visitor stands by what they came in: they go aboard and it leaves.</summary>
    internal void Board()
    {
        if (ride == null || carrier == null || !carrier.Worker.Board(this)) return;
        WentHome = true;
        stage = VisitStage.Over;
    }

    /// <summary>Every 250 ticks: what became of them. True once it is over.</summary>
    public bool Look()
    {
        int now = Find.TickManager.TicksGame;
        if (stage == VisitStage.Over) return true;
        if (onRoad) return LookOnRoad(now);
        bool rideGone = ride is { Destroyed: true } or Pawn { Dead: true };
        if (visitor == null || visitor.Destroyed || visitor.Dead)
        {
            // Nobody has got out yet, and it is still on its way in.
            if (visitor == null && !rideGone && now - since < LongestTicks) return false;
            Lost(rideGone);
            return true;
        }
        if (rideGone)
        {
            // Left behind with a map the ship flew from, it is not their loss to enemies.
            if (visitor.MapHeld?.uniqueID == mapId) RideLost();
            ride = null;
            strandedSince = now;
        }
        if (stage == VisitStage.Coming)
        {
            // Shot down on the way in, and out of the wreck alive: they came to work, and walk from there.
            if (ride != null || !visitor.Spawned) return now - since > 2 * LongestTicks && End();
            Out();
        }
        if (!visitor.Spawned)
        {
            // Carried, in a cabin, or under way aboard a gravship.
            return now - since > 2 * LongestTicks && End();
        }
        if (visitor.Downed)
        {
            if (downedSince < 0) downedSince = now;
            if (now - downedSince < WaitForFallenTicks) return false;
            Message("PhobosDispatch_VisitLeftBehind", MessageTypeDefOf.NegativeEvent);
            return End();
        }
        downedSince = -1;
        if (stage == VisitStage.Working && (now - since > LongestTicks || order.sender.HostileTo(order.receiver))) Finish();
        // The ship flew off with them, or a fight broke their orders.
        GiveLord();
        if (stage != VisitStage.Leaving || ride != null) return now - since > 2 * LongestTicks && End();
        if (!DispatchPlace.IsSpace(visitor.Map))
        {
            visitor.GetLord()?.Notify_PawnLost(visitor, PawnLostCondition.LordRejected);
            LordMaker.MakeNewLord(order.sender, new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: false, canDefendSelf: true), visitor.Map, new[] { visitor });
            return true;
        }
        if (strandedSince < 0) strandedSince = now;
        if (now - strandedSince < FetchTicks) return false;
        strandedSince = now;
        foreach (PhobosCarrierDef way in DispatchCarriers.For(order.sender, new DispatchPlace(visitor.Map, visitor.Position)))
        {
            if (!way.Worker.Fetch(this, new DispatchPlace(visitor.Map, visitor.Position))) continue;
            carrier = way;
            mapId = visitor.Map.uniqueID;
            break;
        }
        return false;
    }

    /// <summary>No more is done for them: their ride goes, and they are a guest who leaves when they can.</summary>
    bool End()
    {
        PutDownGoods();
        if (ride is { Destroyed: false }) carrier?.Worker.Leave(this);
        visitor?.GetLord()?.Notify_PawnLost(visitor, PawnLostCondition.LordRejected);
        stage = VisitStage.Over;
        return true;
    }

    void Lost(bool rideGone)
    {
        if (rideGone) RideLost();
        Message("PhobosDispatch_VisitLost", MessageTypeDefOf.NegativeEvent);
        End();
    }

    /// <summary>What they came in was destroyed: they mind that more than the price.</summary>
    void RideLost()
    {
        Seen.Note("dispatch.ride-lost", null, order.sender.Name);
        if (!order.receiver.IsPlayer || order.sender.HostileTo(order.receiver)) return;
        int loss = order.def.lostRideGoodwill;
        if (loss > 0) order.receiver.TryAffectGoodwillWith(order.sender, -loss, canSendMessage: false, canSendHostilityLetter: true);
        Message("PhobosDispatch_VisitRideLost", MessageTypeDefOf.NegativeEvent, loss);
    }

    void Message(string key, MessageTypeDef type, int goodwill = 0)
    {
        if (!order.receiver.IsPlayer) return;
        Messages.Message(key.Translate(order.sender.Name.Named("FACTION"), (visitor?.LabelShort ?? "").Named("VISITOR"), (order.target.Label ?? "").Named("THING"),
            goodwill.Named("GOODWILL")).Resolve(), visitor is { Spawned: true } ? visitor : LookTargets.Invalid, type);
    }

    public void ExposeData()
    {
        Scribe_Collections.Look(ref tasks, "tasks", LookMode.Deep);
        Scribe_Collections.Look(ref failed, "failed", LookMode.Value);
        Scribe_Values.Look(ref share, "share");
        Scribe_Values.Look(ref landAnyway, "landAnyway");
        Scribe_Values.Look(ref stage, "stage");
        Scribe_Defs.Look(ref carrier, "carrier");
        Scribe_References.Look(ref visitor, "visitor", saveDestroyedThings: true);
        Scribe_References.Look(ref ride, "ride");
        Scribe_Values.Look(ref mapId, "mapId", -1);
        Scribe_Values.Look(ref onRoad, "onRoad");
        Scribe_References.Look(ref road, "road");
        Scribe_Values.Look(ref since, "since", -1);
        Scribe_Values.Look(ref downedSince, "downedSince", -1);
        Scribe_Values.Look(ref strandedSince, "strandedSince", -1);
        Scribe_Values.Look(ref worked, "worked");
        bool wentHome = WentHome;
        Scribe_Values.Look(ref wentHome, "wentHome");
        WentHome = wentHome;
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        tasks ??= new List<DispatchTask>();
        tasks.RemoveAll(t => t == null);
        failed ??= new List<string>();
    }
}

/// <summary>The visits under way.</summary>
public static class DispatchVisits
{
    static IEnumerable<DispatchVisit> All => GameComponent_PhobosDispatches.Current?.Orders.Where(o => o.visit != null && o.fate == DispatchFate.Working).Select(o => o.visit!)
        ?? Enumerable.Empty<DispatchVisit>();

    public static DispatchVisit? Of(Pawn pawn) => All.FirstOrDefault(v => v.Visitor == pawn);

    public static DispatchVisit? In(Thing ride) => All.FirstOrDefault(v => v.Ride == ride);

    /// <summary>Those at work on this convoy on the road (Framework 0.456.0).</summary>
    public static DispatchVisit? On(Caravan road) => All.FirstOrDefault(v => v.Road == road);

    /// <summary>The visitors on their feet on this map.</summary>
    public static IEnumerable<Pawn> On(Map map) => All.Select(v => v.Visitor).Where(p => p is { Spawned: true } && p.Map == map).Select(p => p!);
}
