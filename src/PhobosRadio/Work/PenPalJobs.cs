using System.Collections.Generic;
using Phobos.Framework.Correspondence;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Writing to a friend in one's own time (Radio 0.225.0; docs/development/radio-care-mail.md, CL36): half an hour at a desk, as recreation.
/// <para>Cost: asked only when somebody with time off looks for something to do. A walk over the pairs there are, and where it is this one's turn, one look at the way the letter would go; where it
/// would not go, that is asked again only after some hours.</para>
/// </summary>
public class JoyGiver_PhobosWriteToFriend : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || !pawn.IsColonist || pawn.Map is not { IsPlayerHome: true } map || !TapePlaying.Able(pawn) || PenPals.ToWrite(pawn) is not { } next) return null;
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(map), forCall: false) is not { } desk || !next.Worker.WouldGo(next.Pair, pawn)) return null;
        Job job = JobMaker.MakeJob(def.jobDef, desk);
        // Which letter: the pair's own number, as whoever it is for may be nowhere a job could point to.
        job.count = next.Pair.id;
        return job;
    }
}

/// <summary>The writing itself. Done, it goes as any mail does.</summary>
public class JobDriver_PhobosWriteToFriend : JobDriver_PhobosAtDesk
{
    PhobosCorrespondence? Pair => Correspondences.WithId(job.count);

    public override string GetReport() => Pair is { } pair ? "PhobosRadioPen_WriteReport".Translate((pair.ours == pawn ? pair.otherName : pair.ours?.LabelShort ?? "?").Named("OTHER")).Resolve() : base.GetReport();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Pair is not { def.Worker: PenPalWorker } || !RadioFlare.Works(Desk));
        yield return GoToDesk(forbiddenFails: true);
        // Full of recreation or not, they finish what they have to say.
        Toil write = Seated("PhobosRadio_WriteToFriend", tick: delta => JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None));
        write.defaultCompleteMode = ToilCompleteMode.Delay;
        write.defaultDuration = Mathf.Max(1, (int)(((Pair?.def?.Worker as PenPalWorker)?.Rules.writeHours ?? 0.5f) * GenDate.TicksPerHour));
        write.WithProgressBarToilDelay(TargetIndex.A);
        yield return write;
        yield return Toils_General.Do(() =>
        {
            if (Pair is { def.Worker: PenPalWorker worker } pair) worker.Written(pair, pawn);
        });
    }
}
