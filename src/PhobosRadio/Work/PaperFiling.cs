using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Bringing joint papers to the folder they were put in (Radio 0.161.0; docs/development/radio-data-links.md, DL81): those too far from it to go in at once. Hauling work.
/// <para>Cost: with no paper waiting, one count read when a hauler looks for work.</para>
/// </summary>
public class WorkGiver_PhobosFilePapers : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !JointPapers.AnyWaiting;

    /// <summary>What the papers are to be fetched from: the paper itself where it lies, else its shelf or its folder.</summary>
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        var from = new HashSet<Thing>();
        foreach ((JointPaper paper, PaperFolder _) in JointPapers.ToBring(pawn.Map))
            if (paper.SpawnedParentOrMe is { } place) from.Add(place);
        return from;
    }

    static (JointPaper Paper, PaperFolder Folder)? Next(Pawn pawn, Thing place, bool forced)
    {
        foreach ((JointPaper paper, PaperFolder folder) in JointPapers.ToBring(pawn.Map))
            if (paper.SpawnedParentOrMe == place && !paper.IsForbiddenHeld(pawn) && !folder.IsForbiddenHeld(pawn) && pawn.CanReserve(paper, 1, -1, null, forced)
                && folder.SpawnedParentOrMe is { } there && pawn.CanReach(there, PathEndMode.ClosestTouch, Danger.Some)) return (paper, folder);
        return null;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        JointPapers.AnyWaiting && pawn.CanReach(t, PathEndMode.ClosestTouch, Danger.Some) && Next(pawn, t, forced) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (Next(pawn, t, forced) is not { } next) return null;
        Job job = JobMaker.MakeJob(JointResearchDefOf.PhobosRadio_FilePaper, next.Paper, next.Folder);
        job.count = 1;
        return job;
    }
}

/// <summary>Fetches one paper, from the ground, a shelf or another folder, and puts it in its own.</summary>
public class JobDriver_PhobosFilePaper : JobDriver
{
    JointPaper? Paper => job.GetTarget(TargetIndex.A).Thing as JointPaper;
    PaperFolder? Folder => job.GetTarget(TargetIndex.B).Thing as PaperFolder;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => Paper != null && pawn.Reserve(Paper, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Paper is not { } paper || Folder is not { } folder || !JointPapers.InPlace(folder) || !folder.Wanted.Contains(paper));
        yield return Walk("PhobosRadio_GoToPaper", () => Paper);
        yield return Toils_General.Do(() => from = Paper?.ParentHolder as PaperFolder);
        // As the game's own reading job takes a book from a shelf.
        yield return Toils_Haul.StartCarryThing(TargetIndex.A, canTakeFromInventory: true);
        yield return Toils_General.Do(() => JointPapers.Tidy(from));
        yield return Walk("PhobosRadio_GoToFolder", () => Folder);
        yield return Toils_General.Do(() =>
        {
            if (Paper is not { } paper || Folder is not { } folder || !JointPapers.Brought(pawn, paper, folder)) EndJobWith(JobCondition.Incompletable);
        });
    }

    /// <summary>The folder it was taken from, if it was in one.</summary>
    PaperFolder? from;

    /// <summary>To wherever a thing is now, on the ground or inside something.</summary>
    static Toil Walk(string name, System.Func<Thing?> to)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.initAction = () =>
        {
            if (to()?.SpawnedParentOrMe is { } place) toil.actor.pather.StartPath(place, PathEndMode.ClosestTouch);
            else toil.actor.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return toil;
    }
}
