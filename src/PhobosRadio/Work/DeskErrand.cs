using Phobos.Framework.Interface;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist called to a radio desk for a feature's step (Radio 0.346.0, MD18 slice A; <see cref="RadioDeskCall"/>): they walk to a seat,
/// sit, and the step runs once. Never seated (interrupted, the desk gone), a message says so and nothing was done.
/// </summary>
public class JobDriver_PhobosDeskErrand : JobDriver_PhobosAtDesk
{
    DeskErrand? errand;
    bool done;

    /// <summary>The errand while it is still to be done, the colonist on the way or sitting down; null once done (E9).</summary>
    internal DeskErrand? Waiting => done ? null : errand ?? RadioDeskCall.Peek(job);

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        errand ??= RadioDeskCall.Take(job);
        return base.TryMakePreToilReservations(errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        errand ??= RadioDeskCall.Take(job);
        // A desk job with no errand comes only from a save made before 0.526.1 while it waited in the queue: nothing is left to do at the desk,
        // so the colonist says so and the job ends at once, rather than sitting there for nothing.
        if (errand == null && !done)
        {
            Messages.Message("PhobosRadioDeskCall_Forgotten".Translate(pawn.LabelShort.Named("PAWN")).Resolve(), new LookTargets(pawn),
                MessageTypeDefOf.RejectInput, historical: false);
            yield break;
        }
        this.FailOn(() => !NetworkDesks.Works(Desk));
        AddFinishAction(_ =>
        {
            if (!done && errand != null) Messages.Message(errand.Interrupted(pawn), new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        });
        yield return GoToDesk();
        Toil sit = Seated("PhobosRadio_DeskErrand", () =>
        {
            done = true;
            if (errand?.Run(pawn, Desk) is { } why) Messages.Message(why, new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        });
        sit.defaultCompleteMode = ToilCompleteMode.Delay;
        sit.defaultDuration = FactionCallOnTheGo.OnTheLineTicks;
        sit.WithDelayBar();
        yield return sit;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref errand, "PhobosRadio_Errand");
        Scribe_Values.Look(ref done, "PhobosRadio_ErrandDone");
    }
}

/// <summary>
/// The errands of desk jobs still waiting in a colonist's queue, kept through a save (Radio 0.526.1; the mid-work review of 20 Dec 2026). The game
/// saves a queued job but not its driver, which holds the errand, so without this a word queued behind other work was lost at a load and the
/// colonist sat at the desk for nothing. Each errand is saved by its job's ID and handed back to that job once the game has loaded.
/// <para>Cost: a walk of every map's pawns' job queues at a save and once after a load; nothing per tick.</para>
/// </summary>
public sealed class GameComponent_PhobosQueuedErrands : GameComponent
{
    List<int> jobIds = new();
    List<DeskErrand> errands = new();

    public GameComponent_PhobosQueuedErrands(Game game) { }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) Gather();
        Scribe_Collections.Look(ref jobIds, "PhobosRadio_QueuedErrandJobs", LookMode.Value);
        Scribe_Collections.Look(ref errands, "PhobosRadio_QueuedErrands", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.Saving) Forget();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        jobIds ??= new List<int>();
        errands ??= new List<DeskErrand>();
    }

    /// <summary>Once everything is loaded: each saved errand goes back to the queued job with its ID, before any job can start.</summary>
    public override void LoadedGame()
    {
        if (jobIds.Count > 0 && jobIds.Count == errands.Count)
        {
            var byJob = new Dictionary<int, DeskErrand>();
            for (int i = 0; i < jobIds.Count; i++)
                if (errands[i] != null) byJob[jobIds[i]] = errands[i];
            foreach (Job job in QueuedDeskJobs())
            {
                if (!byJob.TryGetValue(job.loadID, out DeskErrand? errand) || errand == null) continue;
                RadioDeskCall.HandBack(job, errand);
                if (Seen.Wants("radio.desk-errand.kept")) Seen.Note("radio.desk-errand.kept", null, errand.GetType().Name);
            }
        }
        Forget();
    }

    void Gather()
    {
        Forget();
        foreach (Job job in QueuedDeskJobs())
        {
            if (RadioDeskCall.Queued(job) is not { } errand) continue;
            jobIds.Add(job.loadID);
            errands.Add(errand);
        }
    }

    void Forget()
    {
        jobIds = new List<int>();
        errands = new List<DeskErrand>();
    }

    static IEnumerable<Job> QueuedDeskJobs()
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.jobs?.jobQueue is not { } queue) continue;
                foreach (QueuedJob queued in queue)
                    if (queued.job?.def == RadioDeskCallDefOf.PhobosRadio_DeskErrand) yield return queued.job;
            }
    }
}
