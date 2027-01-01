using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

[DefOf]
public static class PlantJobDefOf
{
    public static JobDef PhobosFramework_FeedPlant = null!;
    public static JobDef PhobosFramework_EmptyPlant = null!;
    public static JobDef PhobosFramework_LightPlant = null!;
    public static JobDef PhobosFramework_TendPlant = null!;
    public static JobDef PhobosFramework_WatchWorks = null!;

    static PlantJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PlantJobDefOf));
}

/// <summary>Work at a plant (<see cref="PlantHands"/>). Skipped at once on a map with none.</summary>
public abstract class WorkGiver_PhobosPlant : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !PlantHands.On(pawn.Map, pawn.Faction).Any();
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => PlantHands.On(pawn.Map, pawn.Faction).Select(comp => (Thing)comp.parent);

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false) =>
        thing.TryGetComp<CompPhobosPlant>() is not { Run: not null } comp || thing.IsForbidden(pawn) || thing.IsBurning() || !pawn.CanReach(thing, PathEndMode.Touch, Danger.Some) ? null
            : JobAt(pawn, comp, forced);

    protected abstract Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced);

    protected static Job? Hold(Pawn pawn, CompPhobosPlant comp, JobDef def, bool forced) =>
        pawn.CanReserve(comp.parent, 1, -1, null, forced) ? JobMaker.MakeJob(def, comp.parent) : null;
}

/// <summary>Hauling work: brings fuel and stone to a plant whose stores are low.</summary>
public class WorkGiver_PhobosFeedPlant : WorkGiver_PhobosPlant
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced) => PlantHands.BringJob(pawn, comp, forced);
}

/// <summary>Hauling work: takes what a plant has made out of its bin.</summary>
public class WorkGiver_PhobosEmptyPlant : WorkGiver_PhobosPlant
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced)
    {
        if (PlantHands.ToEmpty(comp, forced) != null) return Hold(pawn, comp, PlantJobDefOf.PhobosFramework_EmptyPlant, forced);
        // An order by hand at a store whose goods do not run says why (asphalt gone cold).
        if (forced && comp.TwoWay is { } hatch && comp.NotFlowing(hatch.vessel) is { } why) JobFailReason.Is(why);
        return null;
    }
}

/// <summary>Basic work: lights a plant's fire that has fuel and has gone out.</summary>
public class WorkGiver_PhobosLightPlant : WorkGiver_PhobosPlant
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced) =>
        !comp.Run!.WantsLighting() ? null : Hold(pawn, comp, PlantJobDefOf.PhobosFramework_LightPlant, forced);
}

/// <summary>Research work, before the bench: puts right a machine whose adjustment has drifted.</summary>
public class WorkGiver_PhobosTendPlant : WorkGiver_PhobosPlant
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced) => comp.Tending.ByHand ? null : comp.Tending.JobFor(pawn, forced);
}

/// <summary>Basic work: what a machine needs doing by hand every few hours (Framework 0.1053.0, HM203): a blast furnace tapped.</summary>
public class WorkGiver_PhobosHandsAtPlant : WorkGiver_PhobosPlant
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced) => comp.Tending.ByHand ? comp.Tending.JobFor(pawn, forced) : null;
}

/// <summary>Fetches one stack and puts it into the plant.</summary>
public class JobDriver_PhobosFeedPlant : JobDriver
{
    const TargetIndex Goods = TargetIndex.A, Building = TargetIndex.B;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.GetTarget(Goods), job, 1, -1, null, errorOnFailed);

    protected virtual void Put(ThingWithComps building)
    {
        if (building.GetComp<CompPhobosPlant>() is { } comp) PlantHands.PutIn(pawn, comp);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        AddFinishAction(_ => PlantBooks.HandsLeft(job.GetTarget(Building).Thing?.TryGetComp<CompPhobosPlant>(), startTick));
        this.FailOnDespawnedNullOrForbidden(Building);
        this.FailOnBurningImmobile(Building);
        yield return Toils_Goto.GotoThing(Goods, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(Goods).FailOnSomeonePhysicallyInteracting(Goods);
        yield return Toils_Haul.StartCarryThing(Goods, putRemainderInQueue: false, subtractNumTakenFromJobCount: true);
        yield return Toils_Goto.GotoThing(Building, PathEndMode.Touch);
        Toil put = ToilMaker.MakeToil("PhobosFeedPlant");
        put.initAction = () =>
        {
            if (job.GetTarget(Building).Thing is ThingWithComps building) Put(building);
        };
        put.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return put;
    }
}

/// <summary>Walks to a plant, works at it a moment, and does one thing.</summary>
public abstract class JobDriver_PhobosAtPlant : JobDriver
{
    protected CompPhobosPlant? Comp => TargetA.Thing?.TryGetComp<CompPhobosPlant>();
    /// <summary>How long it takes, ticks (authored).</summary>
    protected abstract int Ticks { get; }
    /// <summary>Whether it is still to be done.</summary>
    protected abstract bool Wanted(CompPhobosPlant comp);
    protected abstract void Do(CompPhobosPlant comp);

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        AddFinishAction(_ => PlantBooks.HandsLeft(Comp, startTick));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.WaitWith(TargetIndex.A, Ticks, useProgressBar: true, maintainPosture: true).FailOn(() => Comp is not { Run: not null } comp || !Wanted(comp));
        Toil act = ToilMaker.MakeToil("PhobosAtPlant");
        act.initAction = () =>
        {
            if (Comp is { Run: not null } comp) Do(comp);
        };
        act.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return act;
    }
}

public class JobDriver_PhobosEmptyPlant : JobDriver_PhobosAtPlant
{
    protected override int Ticks => 180;
    protected override bool Wanted(CompPhobosPlant comp) => PlantHands.ToEmpty(comp, forced: true) != null;
    protected override void Do(CompPhobosPlant comp) => PlantHands.TakeOut(pawn, comp, job.playerForced);
}

public class JobDriver_PhobosLightPlant : JobDriver_PhobosAtPlant
{
    protected override int Ticks => 240;
    protected override bool Wanted(CompPhobosPlant comp) => comp.Run!.WantsLighting();
    protected override void Do(CompPhobosPlant comp) => PlantHands.Light(comp);
}

/// <summary>Reads a machine's gauges and sets its valves and feeds right, at the colonist's research speed. Work begun and left is gone on with by whoever comes next.</summary>
public class JobDriver_PhobosTendPlant : JobDriver
{
    /// <summary>Experience a tick in what the work asks for, as the game's research gives.</summary>
    const float LearnPerTick = 0.1f;

    CompPhobosPlant? Comp => TargetA.Thing?.TryGetComp<CompPhobosPlant>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);

    /// <summary>What they are doing, in the machine's own words where it has some.</summary>
    public override string GetReport() => Comp is { Tending.ByHand: true } comp ? comp.Tending.Words(static care => care.report, "PhobosPlant_CareKept") : base.GetReport();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        AddFinishAction(_ => PlantBooks.HandsLeft(Comp, startTick));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        SkillDef skill = Comp?.Tending.Skill ?? SkillDefOf.Intellectual;
        Toil tend = ToilMaker.MakeToil("PhobosTendPlant");
        bool finished = false;
        tend.tickIntervalAction = delta =>
        {
            if (Comp is not { Run: not null } comp) return;
            tend.actor.rotationTracker.FaceTarget(TargetA);
            tend.actor.skills?.Learn(skill, LearnPerTick * delta);
            if (!comp.Tending.Work(tend.actor, comp.Tending.Speed(tend.actor) * delta)) return;
            finished = true;
            ReadyForNextToil();
        };
        tend.FailOn(() => !finished && Comp?.Tending.WantedBy(pawn) != true);
        tend.defaultCompleteMode = ToilCompleteMode.Never;
        tend.WithProgressBar(TargetIndex.A, () => Comp?.Tending.Progress ?? 1f);
        tend.activeSkill = () => skill;
        yield return tend;
    }
}
