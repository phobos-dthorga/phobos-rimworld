using System.Collections.Generic;
using Phobos.Framework.Computing;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// A recon picture worked up by a computer (Radio 0.436.0; docs/development/recon-satellites.md, RS10, and the computers kit's CK10 and CK30): a job on
/// the queue of a computer that reaches its home's store, for a picture on that store. When it is whole the picture is read as by eye, but finding more
/// (<see cref="ReconRule.ByMachine"/>); a colonist may still read it by eye first, and then the job is dropped. It finishes without a word (Radio 0.591.0):
/// what is new is told with the rest, once the home's computers have finished (<see cref="ReconNews"/>). Its work and memory are its picture's (<see cref="ReconRule.WorkUp"/>).
/// </summary>
public class ReconWorkUpWorker : ComputerJobWorker
{
    /// <summary>A work-up job for a picture, with its figures.</summary>
    public ComputerJob For(ReconPicture picture)
    {
        ComputerJob job = Make("PhobosRadioRecon_WorkUpJob".Translate(picture.FileLabel.Named("FILE")).Resolve(), ReconPictures.JobKey(picture).ToString());
        (double units, double gb, bool wide) = ReconRule.WorkUp(picture.look, picture.sense, picture.quick);
        (job.work, job.memoryGb, job.wide) = ((float)units, (float)gb, wide);
        return job;
    }

    static ReconPicture? PictureOf(ComputerJob job) => int.TryParse(job.data, out int key) ? ReconPictures.ByKey(key) : null;

    public override bool StillWanted(ComputerJob job, CompPhobosComputerJobs at) =>
        PictureOf(job) is { } picture && at.parent.Map is { } map && picture.home?.Map == map && DataFiles.OnStore(map, picture)
        && map.GetComponent<MapComponent_PhobosDataStore>() is { } store && store.Reaches(at.parent);

    public override string Finish(ComputerJob job, CompPhobosComputerJobs at)
    {
        if (PictureOf(job) is { } picture) ReconPictures.WorkUp(picture, at.parent);
        return "";
    }

    public override IEnumerable<ComputerJobOffer> Offers(CompPhobosComputerJobs at)
    {
        if (at.parent.Map is not { } map || map.GetComponent<MapComponent_PhobosDataStore>() is not { Works: true } store || !store.Reaches(at.parent)) yield break;
        HashSet<string> queued = ReconWorkUps.Queued(map);
        foreach (ReconPicture picture in ReconPictures.Waiting)
        {
            if (picture.home?.Map != map || !DataFiles.OnStore(map, picture) || queued.Contains(ReconPictures.JobKey(picture).ToString())) continue;
            ReconPicture each = picture;
            yield return new ComputerJobOffer("PhobosRadioRecon_WorkUpOffer".Translate(each.FileLabel.Named("FILE")).Resolve(), () => For(each));
        }
    }
}

/// <summary>
/// Work-ups queue themselves (Radio 0.436.0; the owner's card of 13 Dec 2026, "Automatic, plus by hand"): each picture on a home's store with no work-up
/// queued goes to the working computer on the store's network that would have it done soonest (<see cref="ComputerJobKinds.Best"/>).
/// Cost: nothing while no picture waits; otherwise, every 250 ticks, a walk of the home's computers' queues and one sum for each picture not yet queued.
/// </summary>
public static class ReconWorkUps
{
    static PhobosComputerJobDef? kind;

    static PhobosComputerJobDef Kind => kind ??= DefDatabase<PhobosComputerJobDef>.GetNamed("PhobosRadio_ReconWorkUp");

    /// <summary>The pictures (by their job keys) with a work-up queued on any computer of this home.</summary>
    public static HashSet<string> Queued(Map map)
    {
        var queued = new HashSet<string>();
        if (map.GetComponent<MapComponent_PhobosDataNet>() is not { } net) return queued;
        foreach (CompPhobosDataPort port in net.Ports)
            if (port.parent.GetComp<CompPhobosComputerJobs>() is { } jobs)
                foreach (ComputerJob job in jobs.Jobs)
                    if (job.def == Kind) queued.Add(job.data);
        return queued;
    }

    public static void Look()
    {
        if (ReconPictures.Waiting.Count == 0) return;
        var queuedAt = new Dictionary<Map, HashSet<string>>();
        foreach (ReconPicture picture in new List<ReconPicture>(ReconPictures.Waiting))
        {
            if (picture.home?.Map is not { } map || map.GetComponent<MapComponent_PhobosDataStore>() is not { Works: true } store || !DataFiles.OnStore(map, picture)) continue;
            if (!queuedAt.TryGetValue(map, out HashSet<string>? queued)) queuedAt[map] = queued = Queued(map);
            string key = ReconPictures.JobKey(picture).ToString();
            if (queued.Contains(key)) continue;
            ComputerJob job = ((ReconWorkUpWorker)Kind.Worker).For(picture);
            if (ComputerJobKinds.Best(map, job, jobs => store.Reaches(jobs.parent)) is not { } best) continue;
            best.Add(job);
            queued.Add(key);
            if (Seen.Wants("radio.recon-workup-queued", best.parent)) Seen.Note("radio.recon-workup-queued", best.parent, picture.place + " on " + best.parent.LabelShort);
        }
    }
}
