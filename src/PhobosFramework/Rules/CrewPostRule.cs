using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a post is for, game-free (PE1 of docs/development/strategic-submarine-people.md). A host's own stations each name one of these, so
/// a modder's boat may have stations of its own while the watch bill still knows what an empty one costs (PE11). Saved by name in a host's
/// roster: never rename one.
/// </summary>
public enum PostKind
{
    /// <summary>Helm and planes: steering and depth keeping.</summary>
    Helm,
    /// <summary>The ballast panel: trim and depth changes.</summary>
    Ballast,
    /// <summary>Sonar: her ears.</summary>
    Sonar,
    /// <summary>The plot: where she is and where the others are.</summary>
    Plot,
    /// <summary>Fire control: one of the two keys at a launch (PE8).</summary>
    FireControl,
    /// <summary>Signals: sending and hearing.</summary>
    Signals,
    /// <summary>The plant's panel, in the plant room.</summary>
    Plant,
}

/// <summary>Where a host is, as her posts care (PE2): the rungs of her depth ladder, read as four states.</summary>
public enum WatchState
{
    /// <summary>Moored at her berth: she keeps her trim at a jetty.</summary>
    Berth,
    /// <summary>On the surface, under way.</summary>
    Surfaced,
    /// <summary>Under, with masts that can be raised.</summary>
    Periscope,
    /// <summary>Under, with no masts: deep, or at a launch rung.</summary>
    Deep,
}

/// <summary>How many of one kind of post a state needs.</summary>
public readonly record struct PostNeed(PostKind Kind, int Count);

/// <summary>An upgrade that joins one post's work to another's (PE12): the first kind is no longer needed wherever the second is.</summary>
public readonly record struct PostMerge(PostKind From, PostKind Into);

/// <summary>A person's fitness for a post, from 0 (cannot stand it) up.</summary>
public readonly record struct PostFitness(PostKind Kind, double Fitness);

/// <summary>
/// Posts by rung, and who can stand them (Framework 0.814.0; PE1, PE2, PE6 and PE12 of docs/development/strategic-submarine-people.md),
/// game-free. How many posts a host needs depends on where she is; her upgrades can join posts, never below two under way; and a person's
/// fitness for a post comes from their capacities and one skill, as the game's own work speeds are worked. Every count and figure here is
/// the agent's [A], for the owner to revise; a host's Def may name its own counts.
/// </summary>
/// <remarks>
/// For the next game: a caller needs only a state (moored, or a rung's depth and masts), the posts its own stations stand for, and for each
/// person a capacity level and a skill level, 0 to 20, for each post. Nothing here names a submarine.
/// </remarks>
public static class CrewPostRule
{
    /// <summary>The fewest posts under way, whatever her upgrades (PE12 [A]): someone steers, someone watches her plant.</summary>
    public const int LeastUnderWay = 2;

    /// <summary>Two more at fire control at a launch, for the two keys (PE2, PE8 [A]).</summary>
    public const int LaunchPosts = 2;

    /// <summary>A skill level's share of a fitness (PE6 [A]): 0.4 at level 0, 1 at level 10, 1.6 at level 20, as the game's work speeds rise with skill.</summary>
    public static double SkillFactor(int level) => 0.4 + 0.06 * Math.Clamp(level, 0, 20);

    /// <summary>Where a host is, from whether she is moored and the rung she is at: a rung at 0 m is the surface; under, masts make periscope depth.</summary>
    public static WatchState StateOf(bool moored, LadderRung rung)
    {
        if (moored) return WatchState.Berth;
        if (rung.DepthMetres <= 0) return WatchState.Surfaced;
        return rung.Masts ? WatchState.Periscope : WatchState.Deep;
    }

    /// <summary>
    /// The posts each state needs, the record's PE2 [A]: at her berth 2 (the plant, the ballast panel); surfaced 4 (helm, plot, signals,
    /// plant); at periscope depth 5 (and sonar); deep 4 (helm, ballast, sonar, plant).
    /// </summary>
    public static IReadOnlyList<PostNeed> Default(WatchState state) => state switch
    {
        WatchState.Berth => Berth,
        WatchState.Surfaced => Surfaced,
        WatchState.Periscope => Periscope,
        _ => Deep,
    };

    static readonly PostNeed[] Berth = { new(PostKind.Plant, 1), new(PostKind.Ballast, 1) };
    static readonly PostNeed[] Surfaced = { new(PostKind.Helm, 1), new(PostKind.Plot, 1), new(PostKind.Signals, 1), new(PostKind.Plant, 1) };
    static readonly PostNeed[] Periscope =
        { new(PostKind.Helm, 1), new(PostKind.Plot, 1), new(PostKind.Signals, 1), new(PostKind.Sonar, 1), new(PostKind.Plant, 1) };
    static readonly PostNeed[] Deep = { new(PostKind.Helm, 1), new(PostKind.Ballast, 1), new(PostKind.Sonar, 1), new(PostKind.Plant, 1) };

    /// <summary>
    /// The posts needed now: the state's own, two more at fire control while launching, and her upgrades' merges taken away, each kind it
    /// joins to another gone wherever the other is needed. Under way, merges never take her below <see cref="LeastUnderWay"/> posts: a merge
    /// that would is skipped. Every kind is listed once, in the order it was first named.
    /// </summary>
    public static List<PostNeed> Needed(IReadOnlyList<PostNeed> forState, bool underWay, bool launching, IReadOnlyList<PostMerge>? merges = null)
    {
        List<PostNeed> needs = new();
        foreach (PostNeed need in forState) Add(needs, need.Kind, need.Count);
        if (launching) Add(needs, PostKind.FireControl, LaunchPosts);
        if (merges == null) return needs;
        foreach (PostMerge merge in merges)
        {
            int from = needs.FindIndex(n => n.Kind == merge.From);
            if (from < 0 || merge.From == merge.Into || !needs.Exists(n => n.Kind == merge.Into)) continue;
            if (underWay && Count(needs) - needs[from].Count < LeastUnderWay) continue;
            needs.RemoveAt(from);
        }
        return needs;
    }

    static void Add(List<PostNeed> needs, PostKind kind, int count)
    {
        if (count <= 0) return;
        int at = needs.FindIndex(n => n.Kind == kind);
        if (at < 0) needs.Add(new PostNeed(kind, count));
        else needs[at] = new PostNeed(kind, needs[at].Count + count);
    }

    /// <summary>How many posts the list holds in all.</summary>
    public static int Count(IReadOnlyList<PostNeed> needs)
    {
        int total = 0;
        foreach (PostNeed need in needs) total += need.Count;
        return total;
    }

    /// <summary>
    /// A person's fitness for a post (PE6 [A]): the product of the capacities the post needs, each held to 0 to 1.5 as the game holds them,
    /// times <see cref="SkillFactor"/> of its skill. A skill the person cannot use, or a person who cannot stand any watch now (downed, in a
    /// mental break, in bed sick), gives 0.
    /// </summary>
    public static double Fitness(IReadOnlyList<double> capacities, int skill, bool skillDisabled, bool able)
    {
        if (!able || skillDisabled) return 0;
        double product = 1;
        foreach (double level in capacities) product *= Math.Clamp(level, 0, 1.5);
        return product * SkillFactor(skill);
    }

    /// <summary>Below this fitness a post is named weak in her window (PE6 [A]): someone standing it is worse than an average hand.</summary>
    public const double Weak = 0.6;

    /// <summary>Whether a fitness is enough to stand a post at all.</summary>
    public static bool CanStand(double fitness) => fitness > 0;
}
