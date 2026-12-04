using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// An evening call to someone close who is away (Radio 0.63.0; docs/development/radio-life-on-the-air.md, RN8): at a station's desk (target A),
/// for the job's count in ticks. On a hand-held it is a call on the go since Radio 0.135.0 (<see cref="EveningCallOnTheGo"/>). Whom they call is handed over as the job starts
/// (<see cref="Pending"/>) and saved with the job. A desk with no channel for the call hangs up at once, and the caller could not get through.
/// </summary>
public class JobDriver_PhobosEveningCall : JobDriver_PhobosAtDesk, IRadioDeskCall
{
    /// <summary>Whom the next call is to, set by the talk pass just around starting the job; read once, as the job starts.</summary>
    internal static (Pawn Away, int Tie, bool Faint)? Pending;

    private Pawn? away;
    private int tie = (int)TalkRule.Tie.Friend;
    private bool faint;
    private int talked;
    private bool talking;

    /// <summary>Talking at a desk takes a channel there, as every call at a desk does (Radio 0.51.0).</summary>
    public Thing? CallingFrom => talking && job.targetA.HasThing ? job.targetA.Thing : null;

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        if (Pending is not { } pending) return;
        away = pending.Away;
        tie = pending.Tie;
        faint = pending.Faint;
    }

    public override string GetReport() => "PhobosRadioTalk_EveningCallReport".Translate((away?.LabelShort ?? "?").Named("AWAY")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Saved mid-call on a hand-held before Radio 0.135.0: the rest of the call goes on beside the caller's work.
        if (!job.targetA.HasThing)
        {
            yield return Toils_General.Do(() =>
            {
                if (away != null) RadioCallsOnTheGo.Start(new EveningCallOnTheGo { away = away, tie = tie, faint = faint }, pawn,
                    RadioRoutes.LocalCarrier(pawn), System.Math.Max(60, job.count) - talked);
            });
            yield break;
        }
        this.FailOn(() => away == null || away.Dead || away.Destroyed);
        yield return GoToDesk();
        Toil talk = Seated("PhobosRadio_EveningCall", () =>
        {
            talking = true;
            if (away != null) RadioTalk.CallBegan(pawn, away, faint, job.targetA.Thing);
        }, delta => talked += delta, hangsUpBusy: true);
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = System.Math.Max(60, job.count);
        talk.WithProgressBarToilDelay(TargetIndex.A);
        talk.socialMode = RandomSocialMode.Off;
        talk.AddFinishAction(() =>
        {
            if (!talking) return;
            talking = false;
            RadioTalk.CallEnded(pawn, away, (TalkRule.Tie)tie, talked, System.Math.Max(60, job.count), faint);
        });
        yield return talk;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref away, "PhobosRadio_Away");
        Scribe_Values.Look(ref tie, "PhobosRadio_Tie", (int)TalkRule.Tie.Friend);
        Scribe_Values.Look(ref faint, "PhobosRadio_Faint");
        Scribe_Values.Look(ref talked, "PhobosRadio_Talked");
        Scribe_Values.Look(ref talking, "PhobosRadio_Talking");
    }
}
