using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>What a story in a town's paper does to how others think of the colony: nothing, better, or worse.</summary>
public enum PaperOpinion
{
    None,
    Better,
    Worse,
}

/// <summary>
/// One story in a town's own paper (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ30): what it is about, the day it tells of (with <paramref name="UpTo"/>, the earliest it can have
/// been), its words as printed, whom or where it can be found by, and what it makes others think of the colony. <b>Every story is true</b>: a paper may leave out, and never makes up.
/// </summary>
public sealed record PaperStory(string Topic, int Day, bool UpTo, string Key, PaperOpinion Opinion, string Words)
{
    public string ToField() => string.Join(";", GazetteRule.Clean(Topic), Day.ToString(CultureInfo.InvariantCulture), UpTo ? "1" : "0", GazetteRule.Clean(Key),
        ((int)Opinion).ToString(CultureInfo.InvariantCulture), GazetteRule.Clean(Words));

    public static PaperStory? FromField(string? field) => field?.Split(';') is { Length: 6 } p && p[5].Length > 0
        ? new PaperStory(p[0], GazetteRule.I(p[1]), p[2] == "1", p[3], (PaperOpinion)Math.Clamp(GazetteRule.I(p[4]), 0, 2), p[5]) : null;
}

/// <summary>One thing a town's editor could print: its place in the list it came from, what it is about, and its day.</summary>
public readonly record struct PaperWeighed(int Index, string Topic, int Day);

/// <summary>What an editor made of the days: what is printed, in order, and what was left out for the paper's slant, never for want of room.</summary>
public sealed record PaperPage(IReadOnlyList<int> Printed, IReadOnlyList<int> LeftOut);

/// <summary>
/// The towns' own papers, game-free (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ31): when a town's next issue is out, how many stories it has room for, in what order, and what
/// its slant leaves out. <b>No dice</b>: a town's own number decides which day of the five it prints on, and the same facts always give the same page. <b>Every figure is authored [A].</b>
/// </summary>
public static class TownPaperRule
{
    /// <summary>The stories a paper has room for, by its town's size from smallest (0, a village) to largest (3, a city); one small notice comes beside them.</summary>
    public static int Room(int size) => size switch { <= 1 => 5, 2 => 7, _ => 9 };

    /// <summary>What a town thinks of the colony never falls below this for what it reads: a paper never starts a war.</summary>
    public const int NoWorseBelow = -70;

    /// <summary>A shift of its own for each town, so they do not all print on one day.</summary>
    static int Shift(int seed) => (int)((uint)seed % GazetteRule.IssueDays);

    /// <summary>The days a town has printed for before the colony came, as issues: an old paper has a high number.</summary>
    static int Before(int seed) => 40 + (int)((uint)seed / 7 % 2400);

    /// <summary>The number of the issue a town has out on a day of the game: a new one every <see cref="GazetteRule.IssueDays"/> days.</summary>
    public static int Number(int seed, int day) => Before(seed) + (Math.Max(0, day) + Shift(seed)) / GazetteRule.IssueDays;

    /// <summary>
    /// The page an editor makes: what the slant leads with first, then the graver before the lighter (<paramref name="gravest"/>, in order; what is not in it comes last), then the newer. What the
    /// slant leaves out is told apart, so that whoever knows better can see it is missing. No more of one topic than <see cref="MostOfATopic"/>.
    /// </summary>
    public static PaperPage Page(IEnumerable<PaperWeighed> facts, IReadOnlyList<string> gravest, ICollection<string> leads, ICollection<string> leavesOut, int room)
    {
        List<PaperWeighed> all = facts.ToList();
        int Grave(string topic)
        {
            for (int i = 0; i < gravest.Count; i++)
                if (gravest[i] == topic) return i;
            return gravest.Count;
        }
        List<PaperWeighed> ranked = all.Where(each => !leavesOut.Contains(each.Topic)).OrderBy(each => leads.Contains(each.Topic) ? 0 : 1).ThenBy(each => Grave(each.Topic))
            .ThenByDescending(static each => each.Day).ThenBy(static each => each.Index).ToList();
        var had = new Dictionary<string, int>();
        var printed = new List<int>();
        foreach (PaperWeighed each in ranked)
        {
            if (printed.Count >= room) break;
            int before = had.TryGetValue(each.Topic, out int count) ? count : 0;
            if (before >= MostOfATopic) continue;
            had[each.Topic] = before + 1;
            printed.Add(each.Index);
        }
        return new PaperPage(printed, all.Where(each => leavesOut.Contains(each.Topic)).OrderBy(each => Grave(each.Topic)).ThenBy(static each => each.Index).Select(static each => each.Index).ToList());
    }

    /// <summary>One issue prints at most this many stories of one topic, or a region at war would read as one long list.</summary>
    public const int MostOfATopic = 2;

    /// <summary>
    /// What reading of the colony does to a faction's goodwill: a point up or down, once a quadrum for each faction whatever is printed (the owner's card of 30 Dec 2026), and never a point down for
    /// one that already thinks badly of it.
    /// </summary>
    public static int Goodwill(PaperOpinion opinion, int goodwill, int quadrum, int? lastQuadrum) => opinion == PaperOpinion.None || lastQuadrum == quadrum ? 0
        : opinion == PaperOpinion.Better ? 1 : goodwill <= NoWorseBelow ? 0 : -1;

    /// <summary>Of several stories, what they make of the colony together: the more of either; as many of both leave it as it was.</summary>
    public static PaperOpinion Together(IEnumerable<PaperOpinion> stories)
    {
        int sum = stories.Sum(static each => each == PaperOpinion.Better ? 1 : each == PaperOpinion.Worse ? -1 : 0);
        return sum > 0 ? PaperOpinion.Better : sum < 0 ? PaperOpinion.Worse : PaperOpinion.None;
    }

    /// <summary>Which kept issues go: more than <paramref name="aTown"/> of one town, and then more than <paramref name="inAll"/>, the oldest first. The places in the list, which is oldest first.</summary>
    public static List<int> Dropped(IReadOnlyList<int> towns, int aTown, int inAll)
    {
        var dropped = new List<int>();
        var newer = new Dictionary<int, int>();
        int kept = 0;
        for (int i = towns.Count - 1; i >= 0; i--)
        {
            int had = newer.TryGetValue(towns[i], out int count) ? count : 0;
            if (had >= aTown || kept >= inAll) dropped.Add(i);
            else
            {
                newer[towns[i]] = had + 1;
                kept++;
            }
        }
        return dropped;
    }
}
