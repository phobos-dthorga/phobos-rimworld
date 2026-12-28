using System.Collections.Generic;
using Phobos.Framework.Interface;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Dispatches;

[DefOf]
public static class DispatchJobDefOf
{
    public static JobDef PhobosDispatch_Work = null!;
    public static JobDef PhobosDispatch_Board = null!;
    public static DutyDef PhobosDispatch_Visit = null!;

    static DispatchJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DispatchJobDefOf));
}

/// <summary>Holds somebody who was sent to their work (Framework 0.454.0). What they do next is <see cref="DispatchVisit.NextJob"/>'s.</summary>
public sealed class LordJob_PhobosDispatchVisit : LordJob
{
    public override bool AddFleeToil => false;

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        graph.AddToil(new LordToil_PhobosDispatchVisit());
        return graph;
    }

    /// <summary>They were asked in.</summary>
    public override bool CanOpenAnyDoor(Pawn p) => true;
}

public sealed class LordToil_PhobosDispatchVisit : LordToil
{
    /// <summary>They are here for a few hours, and go home to eat and sleep.</summary>
    public override bool AllowSatisfyLongNeeds => false;

    public override void UpdateAllDuties()
    {
        foreach (Pawn pawn in lord.ownedPawns)
            if (pawn.mindState != null) pawn.mindState.duty = new PawnDuty(DispatchJobDefOf.PhobosDispatch_Visit) { locomotion = LocomotionUrgency.Jog };
    }
}

public sealed class JobGiver_PhobosDispatchVisit : ThinkNode_JobGiver
{
    protected override Job? TryGiveJob(Pawn pawn) => DispatchVisits.Of(pawn)?.NextJob(pawn);
}

/// <summary>Somebody who was sent works at a thing, with the game's bar over them (Framework 0.454.0).</summary>
public sealed class JobDriver_PhobosDispatchWork : JobDriver
{
    DispatchVisit? Visit => DispatchVisits.Of(pawn);

    DispatchTask? Task => Visit?.TaskAt(TargetThingA);

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override string GetReport()
    {
        if (Visit is not { } visit || Task is not { } task) return base.GetReport();
        string doing = "PhobosDispatch_VisitDoing".Translate(visit.Order.Says.Named("WHAT"), task.Label.Named("TASK"), TargetThingA.LabelShort.Named("THING")).Resolve();
        return JobWait.Line(doing, (int)(task.WorkTicks * (1f - visit.Progress(task))));
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        Toil work = ToilMaker.MakeToil();
        work.tickIntervalAction = delta =>
        {
            pawn.rotationTracker.FaceTarget(TargetThingA);
            if (Task is not { } task || Visit!.Work(task, delta)) ReadyForNextToil();
        };
        work.handlingFacing = true;
        work.defaultCompleteMode = ToilCompleteMode.Never;
        work.WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
        work.WithBarForAnyone(() => Task is { } task ? Visit!.Progress(task) : 1f);
        yield return work;
    }
}

/// <summary>Back to what they came in, and away.</summary>
public sealed class JobDriver_PhobosDispatchBoard : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        yield return Toils_General.Do(() => DispatchVisits.Of(pawn)?.Board());
    }
}
