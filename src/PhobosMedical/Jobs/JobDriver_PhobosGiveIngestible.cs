using System.Collections.Generic;
using Phobos.Framework.Health;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.Jobs;

/// <summary>
/// Carry one item to a patient, who takes it (Medical 0.41.0): the game's own feed-a-patient toils, from the doctor's pack or from the map,
/// so the item's outcomes apply exactly as its mod wrote them. Target A is the item, B the patient. A dose and a radiation medicine are this
/// job; each says only when the patient no longer needs it. The item is held as the search checked it (<see cref="SupplyHold.OneOfStack"/>),
/// and on the ground the hold on the patient keeps other doctors away, never a carrier (FieldCare).
/// </summary>
public abstract class JobDriver_PhobosGiveIngestible : JobDriver
{
    protected const TargetIndex ItemInd = TargetIndex.A;
    protected const TargetIndex PatientInd = TargetIndex.B;

    protected Thing Item => job.targetA.Thing;
    protected Pawn Patient => job.targetB.Pawn;

    /// <summary>Whether the patient still needs what is being brought: the job gives up once not.</summary>
    protected abstract bool StillNeeded();

    bool InPack => pawn.inventory != null && pawn.inventory.Contains(TargetThingA);

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!FieldCare.Reserve(pawn, Patient, job, errorOnFailed)) return false;
        if (!InPack && !SupplyHold.OneOfStack.Take(pawn, Item, job, errorOnFailed)) return false;
        job.count = 1;
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(PatientInd);
        this.FailOn(() => Patient.Dead || !StillNeeded());
        Seen.WhenFieldCareGaveWay(this, () => job.targetB.Pawn);
        Toil fromInventory = Toils_Misc.TakeItemFromInventoryToCarrier(pawn, ItemInd);
        Toil toPatient = Toils_Goto.GotoThing(PatientInd, PathEndMode.Touch);
        yield return Toils_Jump.JumpIf(fromInventory, () => InPack);
        yield return Toils_Goto.GotoThing(ItemInd, PathEndMode.ClosestTouch).FailOnForbidden(ItemInd);
        yield return Toils_Ingest.PickupIngestible(ItemInd, Patient);
        yield return Toils_Jump.Jump(toPatient);
        yield return fromInventory;
        yield return toPatient;
        yield return Toils_Ingest.ChewIngestible(Patient, 1f, ItemInd).FailOnCannotTouch(PatientInd, PathEndMode.Touch);
        yield return Toils_Ingest.FinalizeIngest(Patient, ItemInd);
    }
}
