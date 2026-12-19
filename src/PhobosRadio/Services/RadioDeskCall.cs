using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// What a feature asks a colonist to do once seated at a radio desk (Radio 0.346.0, MD18 slice A): saved with the job, so a load keeps it.
/// </summary>
public abstract class DeskErrand : IExposable
{
    /// <summary>Does the feature's step, seated at <paramref name="desk"/>. Returns why it could not be done, or null.</summary>
    public abstract string? Run(Pawn pawn, Thing desk);

    /// <summary>Why the colonist was sent, for the message as they go: "{PAWN} is going to the radio desk to ...".</summary>
    public abstract string Going(Pawn pawn);

    /// <summary>The message when they never got to sit: interrupted, the desk gone, or the game loaded before the errand could be read.</summary>
    public abstract string Interrupted(Pawn pawn);

    public virtual void ExposeData() { }
}

/// <summary>
/// Calling the most appropriate colonist to a radio desk when a feature needs someone there (Radio 0.346.0, MD18 slice A; the owner's rule of
/// 9 Dec 2026 in src/PhobosRadio/AGENTS.md): who goes, to which desk, and the ordered job that runs the feature's step once they sit.
/// Nobody sitting at a desk stops being a refusal; nobody able, no working desk, and the town out of reach still are, with their reason.
/// <para>Cost: nothing per tick. One look over the map's free colonists and its stations when the player acts.</para>
/// </summary>
public static class RadioDeskCall
{
    /// <summary>The colonist and desk for a call now, or why there are none. Someone already seated at a working desk who is free goes first,
    /// with no walk; otherwise the best by <paramref name="skill"/> (Social when null), ties to whoever is nearest a working desk.</summary>
    public static (Pawn? Pawn, Thing? Desk, string? Refused) Choose(Map map, CallNeeds needs, SkillDef? skill = null)
    {
        skill ??= SkillDefOf.Social;
        // Radio 0.467.0 (RMD3): the desktops on the data network weigh in with the stations, so whoever is called walks to the nearest of either.
        List<Thing> desks = RadioNet.For(map).Stations.Select(static s => (Thing)s.parent)
            .Where(desk => desk.Spawned && desk.Map == map && RadioFlare.Works(desk)).Concat(NetworkDesks.On(map)).ToList();
        if (desks.Count == 0) return (null, null, "PhobosRadioDeskCall_NoDesk".Translate().Resolve());
        foreach (Pawn seated in RadioWatch.Of(map).AtDesks)
            if (RadioWatch.DeskOf(seated) is { } at && desks.Contains(at) && RadioRoutes.AtDesk(seated, at, needs) == null) return (seated, at, null);
        string? why = null;
        Pawn? best = null;
        Thing? bestDesk = null;
        int bestLevel = -1;
        float bestApart = float.MaxValue;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.Downed || pawn.InMentalState || !RadioUsers.FreeForCall(pawn, toDesk: true)) continue;
            int level = pawn.skills?.GetSkill(skill)?.Level ?? 0;
            if (level < bestLevel) continue;
            (Thing? desk, float apart, string? refused) = Nearest(pawn, desks, needs);
            if (desk == null) { why ??= refused; continue; }
            if (level == bestLevel && apart >= bestApart) continue;
            (best, bestDesk, bestLevel, bestApart) = (pawn, desk, level, apart);
        }
        return best == null ? (null, null, why ?? "PhobosRadioDeskCall_Nobody".Translate().Resolve()) : (best, bestDesk, null);
    }

    static (Thing? Desk, float Apart, string? Refused) Nearest(Pawn pawn, List<Thing> desks, CallNeeds needs)
    {
        Thing? near = null;
        float apart = float.MaxValue;
        string? why = null;
        foreach (Thing desk in desks)
        {
            if (RadioRoutes.AtDesk(pawn, desk, needs) is { } refused) { why ??= refused; continue; }
            if (!pawn.CanReach(desk, PathEndMode.InteractionCell, Danger.Some)) { why ??= "NoPath".Translate().Resolve(); continue; }
            float d = pawn.Position.DistanceToSquared(desk.Position);
            if (d < apart) (near, apart) = (desk, d);
        }
        return (near, apart, why);
    }

    /// <summary>The colonist is at the desk already: the step runs now. Otherwise they are sent, with a message saying who and why.</summary>
    public static string? Send(Pawn pawn, Thing desk, DeskErrand errand)
    {
        if (RadioWatch.DeskOf(pawn) == desk) return errand.Run(pawn, desk);
        Job job = JobMaker.MakeJob(RadioDeskCallDefOf.PhobosRadio_DeskErrand, desk);
        Handed.AddOrUpdate(job, errand);
        if (!pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return "PhobosRadioDeskCall_Nobody".Translate().Resolve();
        if (NetworkDesks.IsDesktop(desk)) NetworkDesks.NoteUse(desk, NetworkDesks.StationFor(desk), "errand");
        Messages.Message(errand.Going(pawn), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, historical: false);
        return null;
    }

    /// <summary>The errand for a job just made, read once by its driver, which then saves it itself.</summary>
    static readonly ConditionalWeakTable<Job, DeskErrand> Handed = new();

    /// <summary>The errand handed to a job its driver has not read yet, left in place; null for none.</summary>
    internal static DeskErrand? Peek(Job job) => Handed.TryGetValue(job, out DeskErrand? errand) ? errand : null;

    /// <summary>
    /// Whether a colonist is on the way to a desk, or queued to go, with an errand of this kind that <paramref name="match"/> takes (the fault-read
    /// of 16 Dec 2026, E9): a word sent by desk is on its way as surely as one by courier, so pressing again must not send a second. Read from the
    /// colonists' own jobs, so nothing is kept that could disagree with them. Cost: a walk of the free colonists of every map when asked.
    /// </summary>
    public static bool OnTheWay<T>(System.Func<T, bool> match) where T : DeskErrand
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                if (pawn.jobs is not { } jobs) continue;
                if (jobs.curDriver is Work.JobDriver_PhobosDeskErrand { Waiting: T now } && match(now)) return true;
                foreach (QueuedJob queued in jobs.jobQueue)
                    if (Queued(queued.job) is T later && match(later)) return true;
            }
        return false;
    }

    /// <summary>
    /// The errand of a desk job still waiting in a colonist's queue, or null for any other job (the mid-work review of 20 Dec 2026). An ordered
    /// job queued behind one that cannot be interrupted has its driver made at once, and the driver takes the errand from <see cref="Handed"/>,
    /// so the errand is read from the driver the job keeps, or from the table where none was made yet.
    /// </summary>
    internal static DeskErrand? Queued(Job? job)
    {
        if (job == null || job.def != RadioDeskCallDefOf.PhobosRadio_DeskErrand) return null;
        return job.GetCachedDriverDirect is Work.JobDriver_PhobosDeskErrand driver ? driver.Waiting : Peek(job);
    }

    /// <summary>Hands an errand to a job read from a save (<see cref="Work.GameComponent_PhobosQueuedErrands"/>), for its driver to take as it starts.</summary>
    internal static void HandBack(Job job, DeskErrand errand) => Handed.AddOrUpdate(job, errand);

    internal static DeskErrand? Take(Job job)
    {
        if (!Handed.TryGetValue(job, out DeskErrand? errand)) return null;
        Handed.Remove(job);
        return errand;
    }
}

[DefOf]
public static class RadioDeskCallDefOf
{
    public static JobDef PhobosRadio_DeskErrand = null!;

    static RadioDeskCallDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioDeskCallDefOf));
}
