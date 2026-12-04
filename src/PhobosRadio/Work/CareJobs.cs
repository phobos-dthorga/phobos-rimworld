using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Somebody goes to read or hear what a counsellor sent them (Radio 0.222.0; docs/development/radio-care-mail.md, CL24): the game's own patient work, which everybody does for themself.
/// <para>Cost: a count with no reply waiting; with some, a look through those few for this one person, and how their tape would reach them only where one is theirs.</para>
/// </summary>
public class WorkGiver_PhobosOwnReply : WorkGiver
{
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MailedTherapy.For(pawn) == null;

    public override Job? NonScanJob(Pawn pawn) => MailedTherapy.For(pawn) is { } reply ? MailedTherapy.OwnJob(pawn, reply) : null;
}

/// <summary>
/// Somebody brings a counsellor's reply to one who cannot come for it: in doctors' work anybody, friends first; in hauling, friends only. Which of the two it is, its own Def says by its
/// work type.
/// <para>Cost: a count with no reply waiting; with some, a look at those few patients.</para>
/// </summary>
public class WorkGiver_PhobosBringReply : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    bool FriendsOnly => def.workType != WorkTypeDefOf.Doctor;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MailedTherapy.Waiting.Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (CareReply reply in MailedTherapy.Waiting)
            if (reply.patient is { Spawned: true } patient && patient != pawn && patient.Map == pawn.Map && MailedTherapy.MustBeBrought(patient)) yield return patient;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn patient && MailedTherapy.BringJob(pawn, patient, FriendsOnly, forced) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn patient ? MailedTherapy.BringJob(pawn, patient, FriendsOnly, forced) : null;
}

/// <summary>Reading a counsellor's letter at the desk it came to.</summary>
public class JobDriver_PhobosReadReply : JobDriver_PhobosAtDesk
{
    public override string GetReport() => "PhobosRadioCare_ReadReport".Translate((MailedTherapy.For(pawn)?.counsellorName ?? "?").Named("COUNSELLOR")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => MailedTherapy.For(pawn) == null);
        yield return GoToDesk(forbiddenFails: true);
        Toil read = Seated("PhobosRadio_ReadReply");
        read.defaultCompleteMode = ToilCompleteMode.Delay;
        read.defaultDuration = CareRulesDef.Current.ReadTicks;
        read.WithProgressBarToilDelay(TargetIndex.A);
        yield return read;
        yield return Toils_General.Do(() =>
        {
            if (MailedTherapy.For(pawn) is { } reply) MailedTherapy.Read(reply, null);
        });
    }
}

/// <summary>
/// Reading a counsellor's words out to somebody who cannot come for them: the page is fetched from the station, and whoever reads stays by a patient who wanders, reading on whenever they
/// are near. How far they got keeps, whoever goes on with it.
/// </summary>
public class JobDriver_PhobosBringReply : JobDriver
{
    const int PageTicks = 90;
    const float Near = 2.9f;

    Pawn? Patient => job.targetB.Pawn;
    CareReply? Reply => MailedTherapy.For(Patient);

    // Nobody is booked: a patient must be free for whoever tends them meanwhile.
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override string GetReport() => "PhobosRadioCare_BringReport".Translate((Reply?.counsellorName ?? "?").Named("COUNSELLOR"), (Patient?.LabelShort ?? "?").Named("PATIENT")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Patient is not { Dead: false, Spawned: true } patient || patient.Map != pawn.Map || Reply == null || MindCare.Violent(patient));
        Toil fetch = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        fetch.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return fetch;
        yield return Toils_General.WaitWith(TargetIndex.A, PageTicks, useProgressBar: true);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
        Toil read = ToilMaker.MakeToil("PhobosRadio_ReadOut");
        read.tickIntervalAction = delta =>
        {
            Pawn patient = Patient!;
            if (!pawn.Position.InHorDistOf(patient.Position, Near) || !GenSight.LineOfSight(pawn.Position, patient.Position, pawn.Map, skipFirstCell: true))
            {
                if (pawn.pather.Moving && pawn.pather.Destination.Thing == patient) return;
                if (pawn.CanReach(patient, PathEndMode.Touch, Danger.Some)) pawn.pather.StartPath(patient, PathEndMode.Touch);
                else EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (pawn.pather.Moving) pawn.pather.StopDead();
            pawn.rotationTracker.FaceTarget(patient);
            if (Reply is not { } reply || (reply.done += delta) < CareRulesDef.Current.ReadTicks) return;
            MailedTherapy.Read(reply, pawn);
            EndJobWith(JobCondition.Succeeded);
        };
        read.handlingFacing = true;
        read.defaultCompleteMode = ToilCompleteMode.Never;
        read.WithProgressBar(TargetIndex.B, () => (Reply?.done ?? 0f) / Mathf.Max(1, CareRulesDef.Current.ReadTicks));
        yield return read;
    }
}
