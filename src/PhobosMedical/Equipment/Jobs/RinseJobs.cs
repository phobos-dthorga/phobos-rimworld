using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Services;
using RimWorld;
using Verse;
using Verse.AI;
using Phobos.Medical.Comps;

namespace Phobos.Medical.Jobs;

/// <summary>
/// Anyone who can walk, with acid on their skin, runs to the nearest safety shower. Inserted by XML into the game's constant think tree for
/// people, after moving away from heat (it interrupts work; the game's gate skips drafted, downed, burning, asleep and broken pawns).
/// </summary>
public class JobGiver_PhobosRinseSelf : ThinkNode_JobGiver
{
    protected override Job? TryGiveJob(Pawn pawn) => RinseService.SelfRinseJob(pawn);
}

/// <summary>Stand under the shower and rinse for its full time. Target A is the station.</summary>
public class JobDriver_PhobosRinse : JobDriver
{
    Thing Station => job.targetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(Station, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        yield return Toils_General.Do(() =>
        {
            if (!RinseService.TryDrawWater(Station, pawn)) EndJobWith(JobCondition.Incompletable);
        });
        yield return Toils_General.Wait(RinseService.RinseTicks(Station)).WithProgressBarToilDelay(TargetIndex.A)
            .PlaySustainerOrSound(() => Station.TryGetComp<CompPhobosRinseStation>()?.Props.showerSound);
        yield return Toils_General.Do(() => RinseService.Finish(pawn));
    }
}

/// <summary>Doctor work: draw water at a safety shower and rinse the acid off a patient who can't walk. All decisions are <see cref="RinseService"/>'s.</summary>
public class WorkGiver_PhobosRinsePatient : WorkGiver_PhobosPatients
{
    protected override IEnumerable<Pawn> Patients(Map map) => RinseService.PatientsNeedingRinse(map);

    protected override bool NoneWaiting(Map map) => RinseService.PatientsNeedingRinse(map).Count == 0;

    protected override bool Off(Pawn worker) => RinseService.StationDefs.Count == 0;

    protected override Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain)
    {
        Job? job = RinseService.RinsePatientJob(doctor, patient, forced);
        if (job == null && explain && patient != doctor && RinseService.IsPatientNeedingRinse(patient) && FieldCare.CanReserve(doctor, patient, forced))
        {
            JobFailReason.Is("PhobosMedical_NoRinseStation".Translate());
        }
        return job;
    }
}

/// <summary>Target A is the station, B the patient: draw water at the station, carry it over and rinse.</summary>
public class JobDriver_PhobosRinsePatient : JobDriver_PhobosAtPatient
{
    Thing Station => job.targetA.Thing;

    // The station is held whole, as one shower serves one rinse at a time.
    protected override bool HoldA(bool errorOnFailed) => pawn.Reserve(Station, job, 1, -1, null, errorOnFailed);

    protected override bool StillNeeded() => RinseService.NeedsRinse(Patient);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        FailOnPatientGone();
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.Do(() =>
        {
            if (!RinseService.TryDrawWater(Station, Patient)) EndJobWith(JobCondition.Incompletable);
        });
        yield return Toils_General.Wait(RinseService.FillTicks(Station), TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
        Toil rinse = Toils_General.Wait(RinseService.RinseTicks(Station), TargetIndex.B).WithProgressBarToilDelay(TargetIndex.B);
        rinse.activeSkill = () => SkillDefOf.Medicine;
        rinse.PlaySustainerOrSound(() => Station.TryGetComp<CompPhobosRinseStation>()?.Props.pourSound);
        yield return rinse;
        yield return Toils_General.Do(() => RinseService.Finish(Patient));
    }
}
