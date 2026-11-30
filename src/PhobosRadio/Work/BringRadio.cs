using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A radio for the sick (Radio 0.127.0; docs/development/radio-everyday-and-radar.md, RE13): a colonist resting in bed for their health with no
/// hand-held of their own; a colonist with Doctor work brings one from storage into their pack, so company through the night and calls for
/// help reach them. Doctor work, after the game's own tending.
/// <para>Cost: asked only when a doctor looks for work; a walk over the map's free colonists for one in a medical rest with no hand-held, then
/// the game's closest-reachable search for a loose hand-held.</para>
/// </summary>
public class WorkGiver_PhobosBringRadio : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => RadioNet.For(pawn.Map).Stations.Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (Pawn patient in pawn.Map.mapPawns.FreeColonistsSpawned)
            if (Wants(patient)) yield return patient;
    }

    /// <summary>A colonist in bed resting for their health, with no hand-held of their own.</summary>
    public static bool Wants(Pawn patient) =>
        patient.InBed() && HealthAIUtility.ShouldSeekMedicalRest(patient) && PawnHandhelds.First(patient) == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t is Pawn patient && patient != pawn && Wants(patient) && pawn.CanReserve(patient, 1, -1, null, forced) && LooseRadio(pawn) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (LooseRadio(pawn) is not { } radio) return null;
        Job job = JobMaker.MakeJob(EverydayDefOf.PhobosRadio_BringRadio, radio, t);
        job.count = 1;
        return job;
    }

    /// <summary>The nearest hand-held lying loose (not worn, not forbidden) that this colonist can reach and reserve.</summary>
    public static Thing? LooseRadio(Pawn pawn) =>
        GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.Apparel), PathEndMode.ClosestTouch,
            TraverseParms.For(pawn), 9999f,
            thing => thing.TryGetComp<CompRadio>() is { Props.isStation: false } && !thing.IsForbidden(pawn) && pawn.CanReserve(thing), null, 0, 30);
}

/// <summary>Fetch a hand-held (target A) and put it in the patient's pack (target B).</summary>
public class JobDriver_PhobosBringRadio : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA, job, 1, 1, null, errorOnFailed) && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    public override string GetReport() => "PhobosRadioSick_Report".Translate(((job.targetB.Thing as Pawn)?.LabelShort ?? "?").Named("PATIENT")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOnDestroyedNullOrForbidden(TargetIndex.B);
        this.FailOn(() => job.targetB.Thing is not Pawn patient || !WorkGiver_PhobosBringRadio.Wants(patient));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(TargetIndex.A);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
        Toil give = ToilMaker.MakeToil("PhobosRadio_GiveRadio");
        give.initAction = () =>
        {
            if (job.targetB.Thing is not Pawn patient || pawn.carryTracker.CarriedThing is not { } radio) return;
            // What left the carrier, counted by the Framework (the game's answer can read nought on a merge).
            if (Phobos.Framework.Items.ThingMoves.Transfer(pawn.carryTracker.innerContainer, radio, patient.inventory.innerContainer, 1) <= 0) return;
            string text = "PhobosRadioSick_Given".Translate(pawn.LabelShort.Named("NURSE"), patient.LabelShort.Named("PATIENT")).Resolve();
            Messages.Message(text, new LookTargets(patient), MessageTypeDefOf.SilentInput, historical: false);
            RadioLog.Add(RadioLogKind.Talk, text);
            RadioNet.For(patient.Map).MarkDirty();
            if (Seen.Wants("radio.sick-radio", patient)) Seen.Note("radio.sick-radio", patient, pawn.LabelShort);
        };
        give.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return give;
    }
}
