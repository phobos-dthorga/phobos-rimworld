using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Defs;
using Phobos.Medical.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.Jobs;

/// <summary>
/// Take one device to the patient and use it. A kit is fitted once and used up; a sustained device (a hand pump) is worked for as
/// long as the patient needs it, up to one turn, then kept. Target A is the device (in the doctor's inventory or on the map), B the patient.
/// </summary>
public class JobDriver_PhobosUseDevice : JobDriver_PhobosAtPatient
{
    const TargetIndex DeviceInd = ItemInd;

    Thing Device => job.targetA.Thing;
    PhobosPatientDeviceExtension Extension => DeviceService.Extension(Device.def);

    int ticksSinceRefresh;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ticksSinceRefresh, "PhobosMedical_TicksSinceRefresh");
    }

    // A pump gives way to the carry to a bed (field care's hold); the device is held as its search checked it.
    protected override bool HoldA(bool errorOnFailed) => InPack || SupplyHold.OneDevice.Take(pawn, Device, job, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        FailOnPatientGone();
        foreach (Toil toil in FetchThenGoToPatient(Toils_Goto.GotoThing(DeviceInd, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(DeviceInd),
            Toils_Haul.StartCarryThing(DeviceInd, subtractNumTakenFromJobCount: true))) yield return toil;

        Toil use = Toils_General.Wait(Extension.workTicks, PatientInd).WithProgressBarToilDelay(PatientInd).FailOnCannotTouch(PatientInd, PathEndMode.Touch);
        // A kit is checked once, before it is fitted; a pump stops as soon as the patient no longer needs it.
        use.AddFailCondition(() => !Extension.sustained && !DeviceService.Needs(Patient, Extension));
        if (Extension.sustained)
        {
            // The game's wait already stops the doctor and turns them to the patient: keep both, and add to them.
            System.Action? stop = use.initAction;
            System.Action<int>? face = use.tickIntervalAction;
            use.initAction = () =>
            {
                stop?.Invoke();
                ticksSinceRefresh = 0;
                DeviceService.Apply(Patient, Extension);
            };
            use.tickIntervalAction = delta =>
            {
                face?.Invoke(delta);
                ticksSinceRefresh += delta;
                if (ticksSinceRefresh < Extension.refreshTicks) return;
                ticksSinceRefresh = 0;
                if (!DeviceService.Needs(Patient, Extension))
                {
                    ReadyForNextToil();
                    return;
                }
                DeviceService.Apply(Patient, Extension);
            };
        }
        use.activeSkill = () => SkillDefOf.Medicine;
        use.PlaySustainerOrSound(() => Extension.useSound);
        yield return use;

        yield return Toils_General.Do(() =>
        {
            if (!Extension.sustained) DeviceService.Apply(Patient, Extension);
            Thing? carried = pawn.carryTracker.CarriedThing;
            if (carried == null) return;
            if (Extension.consumed)
            {
                carried.SplitOff(1).Destroy();
            }
            else
            {
                pawn.carryTracker.innerContainer.TryTransferToContainer(carried, pawn.inventory.innerContainer);
            }
        });
    }
}
