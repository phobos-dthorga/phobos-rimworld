using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>Sends a builder to a gantry crane's post while it has something to lift (HM236): it works without one, at half the pace.</summary>
public class WorkGiver_PhobosCraneOperator : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.InteractionCell;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapRegistry<IPhobosHeavyCrane>.On(pawn.Map).Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) =>
        MapRegistry<IPhobosHeavyCrane>.On(pawn.Map).OfType<CompPhobosGantryCrane>().Where(static crane => crane.WantsOperator).Select(static crane => (Thing)crane.parent).ToList();

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (thing.TryGetComp<CompPhobosGantryCrane>() is not { WantsOperator: true } || thing.IsForbidden(pawn) || thing.IsBurning()) return null;
        return pawn.CanReserveAndReach(thing, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced) ? JobMaker.MakeJob(CraneJobDefOf.PhobosFramework_OperateCrane, thing, 1500, checkOverrideOnExpiry: true) : null;
    }
}

/// <summary>Somebody at the levers, for as long as the crane has something to lift and a little after.</summary>
public class JobDriver_PhobosOperateCrane : JobDriver
{
    /// <summary>How long they wait for the next lift before they leave.</summary>
    const int IdleTicks = 300;
    int idle;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        Toil work = ToilMaker.MakeToil("PhobosOperateCrane");
        work.tickIntervalAction = delta =>
        {
            if (TargetThingA.TryGetComp<CompPhobosGantryCrane>() is not { } crane)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            pawn.rotationTracker.FaceTarget(TargetA);
            if (crane.WantsOperator)
            {
                idle = 0;
                crane.Operate(pawn);
                pawn.skills?.Learn(SkillDefOf.Construction, 0.05f * delta);
            }
            else if ((idle += delta) > IdleTicks) EndJobWith(JobCondition.Succeeded);
        };
        work.handlingFacing = true;
        work.activeSkill = static () => SkillDefOf.Construction;
        work.defaultCompleteMode = ToilCompleteMode.Never;
        yield return work;
    }
}

[DefOf]
public static class CraneJobDefOf
{
    public static JobDef PhobosFramework_OperateCrane = null!;

    static CraneJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CraneJobDefOf));
}
