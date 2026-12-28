using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Work;

/// <summary>
/// A post: a station someone stands a watch at (Framework 0.817.0; PE1, PE5 and PE6 of docs/development/strategic-submarine-people.md). What it
/// is for, and the capacities and the skill a person's fitness for it is worked from (<see cref="CrewPostRule.Fitness"/>). Any building may be
/// one: a boat's helm, a bunker's radio desk. Data only; the watch bill is the host's.
/// </summary>
public class CompProperties_PhobosPost : CompProperties
{
    /// <summary>What the post is for, by which the host knows what an empty one costs.</summary>
    public PostKind kind = PostKind.Helm;
    /// <summary>The capacities a fitness is worked from, each held to 0 to 1.5 and multiplied.</summary>
    public List<PawnCapacityDef> capacities = new();
    /// <summary>The skill a fitness is worked from. None: every hand counts as level 10.</summary>
    public SkillDef? skill;

    public CompProperties_PhobosPost() => compClass = typeof(CompPhobosPost);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (capacities.Count == 0) yield return "a post names no capacities: every person would be equally fit for it";
    }
}

/// <summary>A post standing on a map, listed by its map so the watch never walks every building.</summary>
public class CompPhobosPost : ThingComp
{
    public CompProperties_PhobosPost Props => (CompProperties_PhobosPost)props;

    public PostKind Kind => Props.kind;

    /// <summary>The posts standing on a map.</summary>
    public static IReadOnlyList<CompPhobosPost> On(Map map) => MapRegistry<CompPhobosPost>.On(map);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosPost>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosPost>.Remove(map, this);
    }

    /// <summary>This person's fitness for the post, from 0 (cannot stand it).</summary>
    public double FitnessOf(Pawn pawn) => Watches.Fitness(pawn, Props);

    /// <summary>Whoever stands the post now, or null.</summary>
    public Pawn? Standing
    {
        get
        {
            if (!parent.Spawned)
                return null;
            var p = parent.Map.reservationManager.FirstRespectedReserver(parent, null);
            return p != null && p.CurJobDef == WatchDefOf.PhobosWatch_StandWatch ? p : null;
        }
    }

    public override string CompInspectStringExtra()
    {
        Pawn? standing = Standing;
        return standing == null
            ? "PhobosWatch_PostEmpty".Translate().Resolve()
            : "PhobosWatch_PostStood".Translate(standing.LabelShort.Named("PERSON")).Resolve();
    }
}

/// <summary>
/// What a watch is stood for: a boat, a bunker, anything with posts and a crew (PE5). The host says which posts it needs now, who is its crew,
/// which kind of post each person's section stands, and the way to a post in another of its rooms. A map with posts and no host needs every
/// post it has, and anyone may stand them.
/// </summary>
public interface IPhobosPostHost
{
    /// <summary>The posts needed now, by kind.</summary>
    IReadOnlyList<PostNeed> PostsNeeded { get; }
    /// <summary>Whether this person stands this host's watches at all: her crew, and not her captain (PE7).</summary>
    bool Crew(Pawn pawn);
    /// <summary>The kind of post this person stands, by the watch bill, or null for any.</summary>
    PostKind? KindFor(Pawn pawn);
    /// <summary>What to go through from this map toward a needed post of this kind in another of the host's rooms, or null.</summary>
    Thing? WayTo(Map from, PostKind kind);
    /// <summary>The job that takes someone through that way (Framework 0.954.0): the host's own, so the core names no hatch.</summary>
    Job Through(Thing way);
}

/// <summary>Who hosts the posts on a map: each mod that has hosts gives a finder, asked in turn (the vehicles give one for a hull's rooms).</summary>
public static class PostHosts
{
    static readonly List<Func<Map, IPhobosPostHost?>> Finders = new();

    public static void Register(Func<Map, IPhobosPostHost?> finder)
    {
        if (!Finders.Contains(finder)) Finders.Add(finder);
    }

    public static IPhobosPostHost? For(Map map)
    {
        foreach (Func<Map, IPhobosPostHost?> finder in Finders)
        {
            if (finder(map) is { } host) return host;
        }
        return null;
    }
}

/// <summary>
/// The Watch hour and standing a watch (Framework 0.817.0; PE4 and PE5; the owner's card pe-watch-where: "A Watch hour in the Schedule tab").
/// In a Watch hour a person goes to an empty post they can stand and stays there for the hour, as a person stays at a research bench: a duty
/// taken before other work, broken off for the game's own emergencies, and for food or sleep only when urgent. With no post to stand they work,
/// as in a Work hour.
/// </summary>
public static class Watches
{
    /// <summary>Below this rest a person leaves a watch for bed: the game's "very tired" [C: Need_Rest.ThreshVeryTired].</summary>
    public const float LeaveForBedBelow = 0.14f;

    /// <summary>How long a watch job runs before the person looks again (to eat, or because their hour ended): an in-game hour.</summary>
    public const int LookAgainTicks = 2500;

    static bool? postsExist;

    /// <summary>Whether any installed mod has a post to stand. With none, the Schedule tab offers no Watch hour (Framework 0.889.0; the owner's card
    /// fwc-buttons, 24 Dec 2026). Looked up once, when the tab first asks.</summary>
    public static bool PostsExist => postsExist ??= DefDatabase<ThingDef>.AllDefsListForReading.Any(static def => def.GetCompProperties<CompProperties_PhobosPost>() != null);

    public static bool OnWatchHour(Pawn pawn) => pawn.timetable?.CurrentAssignment == WatchDefOf.PhobosWatch;

    /// <summary>Whether this person can stand any watch now: not downed, in no mental break, not in bed with a sickness (PE6).</summary>
    public static bool Able(Pawn pawn) =>
        !pawn.Dead && !pawn.Downed && !pawn.InMentalState && pawn.health != null && !HealthAIUtility.ShouldSeekMedicalRest(pawn);

    /// <summary>A person's fitness for a post (PE6): their capacities and one skill, through <see cref="CrewPostRule.Fitness"/>.</summary>
    public static double Fitness(Pawn pawn, CompProperties_PhobosPost post) => Fitness(pawn, post.capacities, post.skill);

    static double Fitness(Pawn pawn, List<PawnCapacityDef> capacities, SkillDef? skill)
    {
        if (pawn.health?.capacities == null) return 0;
        var levels = new double[capacities.Count];
        for (int i = 0; i < capacities.Count; i++) levels[i] = pawn.health.capacities.GetLevel(capacities[i]);
        SkillRecord? record = skill == null ? null : pawn.skills?.GetSkill(skill);
        int level = skill == null ? 10 : record?.Level ?? 0;
        bool disabled = skill != null && (record == null || record.TotallyDisabled);
        return CrewPostRule.Fitness(levels, level, disabled, Able(pawn));
    }

    /// <summary>A person's fitness for each kind among these posts: the best post of each kind.</summary>
    public static WatchHand Hand(int id, Pawn pawn, IEnumerable<CompProperties_PhobosPost> posts)
    {
        var fitness = new Dictionary<PostKind, double>();
        foreach (CompProperties_PhobosPost post in posts)
        {
            double f = Fitness(pawn, post);
            if (!fitness.TryGetValue(post.kind, out double had) || f > had) fitness[post.kind] = f;
        }
        return new WatchHand(id, fitness);
    }

    /// <summary>
    /// Paints one person's watch into their schedule (PE4): their section's hours as Watch, the hours of sleep the bill allows just before
    /// them as Sleep, the rest as Anything. A section of -1 (no watch) leaves the schedule as it was.
    /// </summary>
    public static void Paint(Pawn pawn, int section, int sections)
    {
        if (pawn.timetable == null || section < 0 || sections <= 0) return;
        (int from, int to) = WatchBillRule.WatchHours(section, sections);
        int sleep = (int)SettlingLineRule.SleepHoursADay(sections);
        for (int hour = 0; hour < 24; hour++)
        {
            int sinceStart = ((hour - from) % 24 + 24) % 24;
            int beforeStart = ((from - hour) % 24 + 24) % 24;
            TimeAssignmentDef paint = sinceStart < to - from ? WatchDefOf.PhobosWatch
                : beforeStart > 0 && beforeStart <= sleep ? TimeAssignmentDefOf.Sleep
                : TimeAssignmentDefOf.Anything;
            pawn.timetable.SetAssignment(hour, paint);
        }
    }

    /// <summary>The post this person should stand now on their map, or null: of their section's kind first, then the fittest they can stand.</summary>
    public static CompPhobosPost? PostFor(Pawn pawn, IPhobosPostHost? host)
    {
        IReadOnlyList<CompPhobosPost> posts = CompPhobosPost.On(pawn.Map);
        if (posts.Count == 0) return null;
        PostKind? wanted = host?.KindFor(pawn);
        IReadOnlyList<PostNeed>? needs = host?.PostsNeeded;
        CompPhobosPost? best = null;
        double bestScore = 0;
        foreach (CompPhobosPost post in posts)
        {
            if (needs != null && Open(post, needs, pawn) <= 0) continue;
            if (post.parent.IsForbidden(pawn) || !pawn.CanReserveAndReach(post.parent, PathEndMode.Touch, Danger.Some)) continue;
            double fitness = post.FitnessOf(pawn);
            if (!CrewPostRule.CanStand(fitness)) continue;
            double score = fitness + (wanted == post.Kind ? 100 : 0);
            if (score > bestScore)
            {
                best = post;
                bestScore = score;
            }
        }
        return best;
    }

    /// <summary>How many more of this post's kind the host needs stood on this map, not counting this person.</summary>
    static int Open(CompPhobosPost post, IReadOnlyList<PostNeed> needs, Pawn pawn)
    {
        int needed = 0;
        foreach (PostNeed need in needs)
        {
            if (need.Kind == post.Kind) needed += need.Count;
        }
        if (needed <= 0) return 0;
        foreach (CompPhobosPost other in CompPhobosPost.On(post.parent.Map))
        {
            if (other.Kind == post.Kind && other.Standing is { } standing && standing != pawn) needed--;
        }
        return needed;
    }
}

/// <summary>Stand a watch at a post in a Watch hour (PE5). Inserted before the game's needs and work (Defs: PhobosWatch_StandWatch).</summary>
public class JobGiver_PhobosStandWatch : ThinkNode_JobGiver
{
    protected override Job? TryGiveJob(Pawn pawn)
    {
        if (!Watches.OnWatchHour(pawn) || !pawn.IsColonist || !pawn.Spawned || !Watches.Able(pawn)) return null;
        // Food and bed come first only when urgent: an hour's watch is stood hungry or tired, as any watch is.
        if (pawn.needs?.food is { CurCategory: >= HungerCategory.UrgentlyHungry }) return null;
        if (pawn.needs?.rest is { } rest && rest.CurLevel < Watches.LeaveForBedBelow) return null;
        IPhobosPostHost? host = PostHosts.For(pawn.Map);
        if (host != null && !host.Crew(pawn)) return null;
        if (Watches.PostFor(pawn, host) is { } post)
        {
            Job job = JobMaker.MakeJob(WatchDefOf.PhobosWatch_StandWatch, post.parent);
            job.expiryInterval = Watches.LookAgainTicks;
            job.checkOverrideOnExpire = true;
            return job;
        }
        // Their section's post is in another of the host's rooms: the watch bill takes them there (SB20).
        if (host?.KindFor(pawn) is PostKind kind && host.WayTo(pawn.Map, kind) is { } way && pawn.CanReach(way, PathEndMode.Touch, Danger.Some))
        {
            return host.Through(way);
        }
        return null;
    }
}

/// <summary>Goes to a post and stands it until the Watch hour ends.</summary>
public class JobDriver_PhobosStandWatch : JobDriver
{
    const int LookTicks = 250;

    CompPhobosPost? Post => job.targetA.Thing?.TryGetComp<CompPhobosPost>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => !Watches.Able(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil stand = ToilMaker.MakeToil("PhobosStandWatch");
        stand.initAction = () =>
        {
            if (Post is { } post && Seen.Wants("watch.stand", post.parent, post.Kind.ToString()))
            {
                Seen.Note("watch.stand", post.parent, pawn.LabelShort, post.Kind.ToString());
            }
        };
        stand.tickAction = () =>
        {
            pawn.rotationTracker.FaceTarget(job.targetA);
            if (pawn.IsHashIntervalTick(LookTicks) && !Watches.OnWatchHour(pawn)) EndJobWith(JobCondition.Succeeded);
        };
        stand.defaultCompleteMode = ToilCompleteMode.Never;
        stand.handlingFacing = true;
        stand.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        yield return stand;
    }
}

/// <summary>
/// The game knows only its own hours (Framework 0.817.0). Its work and rest givers end in an error for any other hour [C: JobGiver_Work.GetPriority
/// and JobGiver_GetRest.GetPriority throw NotImplementedException], so in a Watch hour these answer first and skip them; every other hour goes to
/// the game unchanged. A person with no post to stand works, as in a Work hour (9); bed only when very tired, as in Meditate's hour (8 below
/// 0.16). Exosuit Framework answers for its own hour the same way, so the two never meet.
/// </summary>
[HarmonyPatch(typeof(JobGiver_Work), nameof(JobGiver_Work.GetPriority))]
public static class WatchHourWorkPriority
{
    public const float Work = 9f;

    public static bool Prefix(Pawn pawn, ref float __result)
    {
        if (!Watches.OnWatchHour(pawn)) return true;
        __result = pawn.workSettings is { EverWork: true } ? Work : 0f;
        return false;
    }
}

/// <inheritdoc cref="WatchHourWorkPriority"/>
[HarmonyPatch(typeof(JobGiver_GetRest), nameof(JobGiver_GetRest.GetPriority))]
public static class WatchHourRestPriority
{
    public const float Bed = 8f;
    public const float BedBelow = 0.16f;

    public static bool Prefix(Pawn pawn, ref float __result)
    {
        if (!pawn.RaceProps.Humanlike || !Watches.OnWatchHour(pawn)) return true;
        Need_Rest? rest = pawn.needs?.rest;
        __result = rest != null && rest.CurLevel < BedBelow && RestUtility.CanFallAsleep(pawn) ? Bed : 0f;
        return false;
    }
}

/// <summary>
/// The Watch hour's button in the Schedule tab (Framework 0.817.0; PE4), drawn by the game's own selector so it looks as the game's hours do. The
/// game draws its hours in a row and hard-codes them; other mods add theirs after it, each counting the ones before it, so ours comes after the
/// game's, Royalty's Meditate, Reading Schedule's and Exosuit Framework's.
/// </summary>
[HarmonyPatch(typeof(TimeAssignmentSelector), nameof(TimeAssignmentSelector.DrawTimeAssignmentSelectorGrid))]
public static class WatchHourButton
{
    static readonly Action<Rect, TimeAssignmentDef> Draw =
        AccessTools.MethodDelegate<Action<Rect, TimeAssignmentDef>>(AccessTools.Method(typeof(TimeAssignmentSelector), "DrawTimeAssignmentSelectorFor"));

    public static void Postfix(Rect rect)
    {
        if (!Watches.PostsExist) return;
        Rect slot = rect;
        slot.yMax -= 2f;
        slot.xMax = slot.center.x;
        slot.yMax = slot.center.y;
        int before = 4 + (ModsConfig.RoyaltyActive ? 1 : 0) + (ModsConfig.IsActive("Safair.ReadingSchedule") ? 1 : 0)
            + (ModsConfig.IsActive("aoba.exosuit.framework") ? 1 : 0);
        slot.x += slot.width * before;
        Draw(slot, WatchDefOf.PhobosWatch);
    }
}

[DefOf]
public static class WatchDefOf
{
    public static TimeAssignmentDef PhobosWatch = null!;
    public static JobDef PhobosWatch_StandWatch = null!;

    static WatchDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WatchDefOf));
}
