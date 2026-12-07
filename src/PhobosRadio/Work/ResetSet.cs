using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Resetting a set a nuclear pulse tripped (Radio 0.300.0; docs/development/nuclear-pulse-and-radio.md, PU2; the owner's card 1 of 7 Dec 2026:
/// "a reset job, or by itself after a day"): a colonist on radio watch goes to it, switches it off, checks its fuses and protection, and brings
/// it back on the air. Stations, amplifiers, radars, jammers and running vehicles' radios; a hand-held's carrier does it alone within the hour.
/// <para><b>One pair of hands</b> (the many-hands rule): one set's front panel, one person at it.</para>
/// <para>Cost: asked when radio watch work is looked for; nothing while no set is tripped (a count read).</para>
/// </summary>
public class WorkGiver_PhobosResetSet : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => pawn.Map == null || !RadioPulse.ToReset(pawn.Map).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => RadioPulse.ToReset(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        RadioPulse.Tripped(t) && !t.IsForbidden(pawn) && pawn.CanReserve(t, 1, -1, null, forced);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(ResetSetDefOf.PhobosRadio_ResetSet, t);
}

/// <summary>At the set (target A) for a quarter of an hour, then it is back on the air.</summary>
public class JobDriver_PhobosResetSet : JobDriver
{
    /// <summary>How long a reset takes [authored]: a quarter of a game hour.</summary>
    const int Ticks = 625;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => !RadioPulse.Tripped(job.targetA.Thing));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil reset = Toils_General.Wait(Ticks, TargetIndex.A);
        reset.WithProgressBarToilDelay(TargetIndex.A);
        reset.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        yield return reset;
        yield return Toils_General.Do(() => RadioPulse.Reset(job.targetA.Thing, pawn));
    }
}

[DefOf]
public static class ResetSetDefOf
{
    public static JobDef PhobosRadio_ResetSet = null!;

    static ResetSetDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ResetSetDefOf));
}
