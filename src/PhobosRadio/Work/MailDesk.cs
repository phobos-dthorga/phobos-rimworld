using System.Collections.Generic;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Working the mail (Radio 0.188.0; docs/development/radio-mail.md, ML11; the owner's card of 4 Dec 2026, "Machine, better with a person"): somebody sits down at an HF station
/// where mail waits that they could send or fetch now and the machine could not for another hour or more. Radio watch work; <see cref="MailSteps.Wanted"/> decides.
/// </summary>
public class WorkGiver_PhobosWorkMail : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !MailSteps.Wanted(pawn.Map);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => HfMail.Desks(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        !t.IsForbidden(pawn) && MailSteps.OperatorOf(pawn.Map) == null && DeskSeats.CanSit(pawn, t) && RadioNet.For(pawn.Map).DeskHasRoom(t) && pawn.CanReach(t, PathEndMode.Touch, pawn.NormalMaxDanger());

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(MailDeskDefOf.PhobosRadio_WorkMail, t);
}

/// <summary>Somebody at the desk with the mail. While they sit there the mail's own looks find them; they get up once there is nothing more they could do.</summary>
public class JobDriver_PhobosWorkMail : JobDriver_PhobosAtDesk
{
    const int LeastTicks = 600, AskTicks = 250;

    int sat;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(Desk));
        yield return GoToDesk(forbiddenFails: true);
        Toil work = Seated("PhobosRadio_WorkMail", () =>
        {
            MailSteps.Sits(pawn.Map, pawn);
            RadioSounds.Modem(Desk, "mail");
        }, delta =>
        {
            int before = sat;
            sat += delta;
            if (sat / AskTicks == before / AskTicks) return;
            MailSteps.Sits(pawn.Map, pawn);
            if (sat >= LeastTicks && !MailSteps.WantedNow(pawn.Map)) ReadyForNextToil();
        });
        work.defaultCompleteMode = ToilCompleteMode.Delay;
        work.defaultDuration = (int)(RadioRulesDef.Current.mailDeskHours * GenDate.TicksPerHour);
        work.WithProgressBarToilDelay(TargetIndex.A);
        yield return work;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sat, "PhobosRadio_MailSat");
    }
}

[DefOf]
public static class MailDeskDefOf
{
    public static JobDef PhobosRadio_WorkMail = null!;
    public static ThoughtDef PhobosRadio_WorkedMail = null!;

    static MailDeskDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MailDeskDefOf));
}
