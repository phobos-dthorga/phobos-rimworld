using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// A colonist at a VLF station's Morse key (Radio 0.498.0; the owner's card vl-morse-key, 16 Dec 2026: "A colonist at the key when one is free, tape
/// otherwise"; docs/development/submarine-signals.md, VL7). When an item is due to go by Morse from a station with a key, the best free colonist on its
/// map is called to send it by hand, a skilled hand faster than the tape; with nobody free, or the call come to nothing within the hour, it goes by tape.
/// <para>Cost: nothing by the tick. One look over the map's free colonists when a Morse item is due, once a game hour at most.</para>
/// </summary>
public static class VlfKey
{
    /// <summary>The words a minute of a hand at the key, by Intellectual skill: 15 for a beginner to 25 for a master [A; S for the range: hand
    /// telegraphers sent about 20 to 35, the tape here runs at 18].</summary>
    public static double WordsPerMinute(Pawn pawn) => 15.0 + (pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0) / 2.0;

    /// <summary>Whether a mode is Morse: no modem, timed by words a minute.</summary>
    public static bool IsMorse(ModeDef mode) => mode.modem == null && mode.wordsPerMinute > 0;

    /// <summary>Whether this sending should wait for a hand at the key: Morse, at a station with a key, not called for already.</summary>
    public static bool Wants(CompVlfStation station, ModeDef mode, VlfItem item) =>
        station.Props.keyed && IsMorse(mode) && item.keyCalledFor != item.sendsLeft;

    /// <summary>
    /// Where a colonist stands to key a station: at the hall's door, its interaction cell, for a station on its towers' whole ground (Radio 0.512.0); anywhere
    /// touching an older one. The call's reach check and the job's walk both use it.
    /// </summary>
    public static PathEndMode KeyEnd(Thing station) => station.def.hasInteractionCell ? PathEndMode.InteractionCell : PathEndMode.Touch;

    /// <summary>Calls the best free colonist on the station's map to key an item, with a message saying who and why. False with nobody to call.</summary>
    public static bool Call(CompVlfStation station, VlfItem item)
    {
        if (station.parent.Map is not { } map) return false;
        // F7 (fault-read 16 Dec 2026): a station has one key. While someone is at it or on the way, another item goes by tape.
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
            if (other.CurJobDef == VlfKeyDefOf.PhobosRadio_VlfKey && other.CurJob.targetA.Thing == station.parent) return false;
        Pawn? best = null;
        int bestLevel = -1;
        float bestApart = float.MaxValue;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.Downed || pawn.InMentalState || !RadioUsers.FreeForCall(pawn, toDesk: true)) continue;
            // F7 (fault-read 16 Dec 2026): one already on the way to a key is not taken off it for another.
            if (pawn.CurJobDef == VlfKeyDefOf.PhobosRadio_VlfKey) continue;
            if (pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) != true || pawn.WorkTagIsDisabled(WorkTags.Intellectual)) continue;
            if (!pawn.CanReach(station.parent, KeyEnd(station.parent), Danger.Some)) continue;
            int level = pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
            float apart = pawn.Position.DistanceToSquared(station.parent.Position);
            if (level < bestLevel || (level == bestLevel && apart >= bestApart)) continue;
            (best, bestLevel, bestApart) = (pawn, level, apart);
        }
        if (best == null) return false;
        Job job = JobMaker.MakeJob(VlfKeyDefOf.PhobosRadio_VlfKey, station.parent);
        job.count = item.id;
        if (!best.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return false;
        Messages.Message("PhobosVlf_KeyCalled".Translate(best.LabelShort.Named("PAWN"), station.parent.LabelShort.Named("STATION"), item.subject.Named("SUBJECT")),
            new LookTargets(best), MessageTypeDefOf.NeutralEvent, historical: false);
        return true;
    }
}

[DefOf]
public static class VlfKeyDefOf
{
    public static JobDef PhobosRadio_VlfKey = null!;

    static VlfKeyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VlfKeyDefOf));
}
