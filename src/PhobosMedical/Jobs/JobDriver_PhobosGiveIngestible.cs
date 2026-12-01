using System.Collections.Generic;
using Phobos.Framework.Health;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.Jobs;

/// <summary>
/// A doctor's job at a patient (Medical 0.41.0, the code tidy's round two): target A is what the doctor brings or uses (an item, a device,
/// a station), B the patient. Holds the patient as field care does (on the ground it keeps other doctors away, never a carrier), then
/// whatever A needs; gives up if the patient goes, dies, or no longer needs it; and notes when a carrier lifted them. The dose, the radiation
/// medicine, the device and the rinse share it; each adds its own hold on A and its own toils.
/// </summary>
public abstract class JobDriver_PhobosAtPatient : JobDriver
{
    protected const TargetIndex ItemInd = TargetIndex.A;
    protected const TargetIndex PatientInd = TargetIndex.B;

    protected Pawn Patient => job.targetB.Pawn;

    /// <summary>The hold on target A, taken after the patient's.</summary>
    protected abstract bool HoldA(bool errorOnFailed);

    /// <summary>Whether the patient still needs what is being done: the job gives up once not. Always, by default.</summary>
    protected virtual bool StillNeeded() => true;

    /// <summary>Whether target A is in the doctor's pack, to be taken from there rather than fetched.</summary>
    protected bool InPack => pawn.inventory != null && pawn.inventory.Contains(TargetThingA);

    public override bool TryMakePreToilReservations(bool errorOnFailed) => FieldCare.Reserve(pawn, Patient, job, errorOnFailed) && HoldA(errorOnFailed);

    /// <summary>The fail conditions every job at a patient shares. Call first in MakeNewToils.</summary>
    protected void FailOnPatientGone()
    {
        this.FailOnDespawnedNullOrForbidden(PatientInd);
        this.FailOn(() => Patient.Dead || !StillNeeded());
        Seen.WhenFieldCareGaveWay(this, () => job.targetB.Pawn);
    }

    /// <summary>Target A into the doctor's hands, from their pack or from where it lies (<paramref name="goTo"/>, then
    /// <paramref name="pickUp"/>), and then to the patient.</summary>
    protected IEnumerable<Toil> FetchThenGoToPatient(Toil goTo, Toil pickUp)
    {
        Toil fromInventory = Toils_Misc.TakeItemFromInventoryToCarrier(pawn, ItemInd);
        Toil toPatient = Toils_Goto.GotoThing(PatientInd, PathEndMode.Touch);
        yield return Toils_Jump.JumpIf(fromInventory, () => InPack);
        yield return goTo;
        yield return pickUp;
        yield return Toils_Jump.Jump(toPatient);
        yield return fromInventory;
        yield return toPatient;
    }
}

/// <summary>
/// Carry one item to a patient, who takes it (Medical 0.41.0): the game's own feed-a-patient toils, from the doctor's pack or from the map,
/// so the item's outcomes apply exactly as its mod wrote them. A dose and a radiation medicine are this job; each says only when the patient
/// no longer needs it. The item is held as the search checked it (<see cref="SupplyHold.OneOfStack"/>).
/// </summary>
public abstract class JobDriver_PhobosGiveIngestible : JobDriver_PhobosAtPatient
{
    protected Thing Item => job.targetA.Thing;

    protected override bool HoldA(bool errorOnFailed)
    {
        if (!InPack && !SupplyHold.OneOfStack.Take(pawn, Item, job, errorOnFailed)) return false;
        job.count = 1;
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        FailOnPatientGone();
        foreach (Toil toil in FetchThenGoToPatient(Toils_Goto.GotoThing(ItemInd, PathEndMode.ClosestTouch).FailOnForbidden(ItemInd),
            Toils_Ingest.PickupIngestible(ItemInd, Patient))) yield return toil;
        yield return Toils_Ingest.ChewIngestible(Patient, 1f, ItemInd).FailOnCannotTouch(PatientInd, PathEndMode.Touch);
        yield return Toils_Ingest.FinalizeIngest(Patient, ItemInd);
    }
}
