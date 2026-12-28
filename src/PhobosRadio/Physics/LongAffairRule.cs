using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>A matter that waits for something to come true: its number, since when it has waited, and whether that can still happen.</summary>
public readonly record struct LongWait(int Id, long Since, bool CanBe);

/// <summary>
/// Letters that come to something long after (Radio 0.588.0; docs/development/research-letters-and-payback.md, Part F): how many may wait, what makes way for another, and the figures of the three
/// that ship. Game-free. <b>Every figure is authored</b>, and none of them is a chance: what comes, comes because something in the world is so.
/// </summary>
public static class LongAffairRule
{
    /// <summary>The most that wait at once for one home (RW41).</summary>
    public const int Most = 24;
    /// <summary>A year of the planet's, in days.</summary>
    public const int YearDays = 60;

    /// <summary>
    /// Which one makes way when another begins to wait: with room for it, none (null); else the one that has waited longest of those that can no longer come true; and with none of those there is no
    /// room (-1), so what waits already is never pushed out by something newer.
    /// </summary>
    public static int? MakesWay(IReadOnlyList<LongWait> waiting, int most = Most)
    {
        if (waiting.Count < most) return null;
        int found = -1;
        long since = long.MaxValue;
        foreach (LongWait each in waiting)
            if (!each.CanBe && each.Since < since) (found, since) = (each.Id, each.Since);
        return found;
    }

    // ---- The sealed envelope (RW43) ----

    /// <summary>
    /// What the unfinished work in an envelope is worth, in points: the papers that were with them when they went quiet, or the least that makes a round where none were, at the share they always added,
    /// and what they had put by.
    /// </summary>
    public static double Unfinished(double away, double leastRound, double share, double held) => Math.Max(Math.Max(0, away), Math.Max(0, leastRound)) * Math.Max(0, share) + Math.Max(0, held);

    /// <summary>What is left of their trust, in projects' worth of work, when an envelope is opened while they still write: half of all there was to know.</summary>
    public static double AfterOpened(double projectsSent, double trustProjects) => Math.Max(0, Math.Min(projectsSent, trustProjects)) * 0.5;

    // ---- The swindle (RW48) ----

    /// <summary>How long a swindler needs to work through one place before the next; how long after that they are worth looking for; and how far from where they post their letters they look, in tiles.</summary>
    public const int VictimLeastDays = 15, VictimMostDays = 2 * YearDays, VictimTiles = 60;

    /// <summary>
    /// Whether a town is the next to pay: near enough to where the letters are posted, doing well, so that there is silver to ask for, and with as much put by as the colony lost, where anybody counts
    /// that (<paramref name="purse"/>; null where nobody does).
    /// </summary>
    public static bool Pays(double tiles, bool good, double? purse, int lost) => tiles <= VictimTiles && good && (purse is not { } has || has >= lost);

    /// <summary>What a watch finds on a swindler, of what the colony lost: half, as half is spent.</summary>
    public static int Found(int lost) => lost <= 0 ? 0 : WorldPostRule.Round(lost * 0.5);

    /// <summary>Whether a place of this size (0 a village to 3 a city) keeps a watch that could take anybody.</summary>
    public static bool HasWatch(int size, bool hard) => size >= 1 && !hard;

    // ---- The friend by letter who rises (RW50) ----

    /// <summary>The letters there and back, and the closeness, of two who have written to each other for a year or more and so would be written to first.</summary>
    public const int FriendLetters = 6, FriendStage = 2;

    /// <summary>Whether what is between two has lasted: a year of it, and enough letters; friends besides have to be close, where rivals only have to go on.</summary>
    public static bool Lasting(double days, int letters, int stage, bool friends) => days >= YearDays && letters >= FriendLetters && (!friends || stage >= FriendStage);

    /// <summary>
    /// Whom a people without a leader turn to: whoever of those the colony writes with is best with people (Social), where that is better than the one who would lead them otherwise. -1 for none of
    /// them. The first of two as good stands.
    /// </summary>
    public static int Rises(IReadOnlyList<int> social, int other)
    {
        int found = -1, best = other;
        for (int i = 0; i < social.Count; i++)
            if (social[i] > best) (found, best) = (i, social[i]);
        return found;
    }
}
