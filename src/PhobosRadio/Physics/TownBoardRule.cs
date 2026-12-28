using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>One notice as the pick for the paper weighs it: its place in the list it came from, its section's order, how many days old it is, and how far away its poster lives.</summary>
public readonly record struct BoardWeighed(int Index, int Section, int Days, double Tiles);

/// <summary>
/// The towns' notice boards (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW29 and RW30), game-free: when word of a thing reaches another town, how long a notice hangs, which small
/// notices a town has up, and which notices the colony's paper prints. <b>No dice</b>: a town's own number and the day decide what the world does not. <b>Every figure is authored [A].</b>
/// </summary>
public static class TownBoardRule
{
    /// <summary>How long a notice hangs unless its Def says otherwise, in days.</summary>
    public const int Hangs = 10;
    /// <summary>Word goes from town to town with whoever travels: so many tiles a day, and never less than a day.</summary>
    public const double TilesADay = 12.0;
    /// <summary>A small notice hangs this many days, and one town in this many has one up.</summary>
    public const int SmallDays = 8, SmallTowns = 4;
    /// <summary>What a town has too much or too little of is worth a notice from this much silver a quadrum.</summary>
    public const double GoodsLeastWorth = 150.0;
    /// <summary>A place where armed people are said to be is spoken of by towns this near.</summary>
    public const double CampTiles = 15.0;
    /// <summary>A town speaks of another's fortunes when that town is this near.</summary>
    public const double WordTiles = 40.0;
    /// <summary>The notices an issue prints: so many by anybody, one more for every so many levels of the editor's skill, and no more than this.</summary>
    public const int PrintedLeast = 2, PrintedMost = 6, SkillForOneMore = 5;

    /// <summary>How many days word of something takes to reach a town that far away.</summary>
    public static int WordDays(double tiles) => double.IsNaN(tiles) || tiles <= 0.0 ? 1 : double.IsInfinity(tiles) ? int.MaxValue : Math.Max(1, (int)Math.Ceiling(tiles / TilesADay));

    /// <summary>Whether a town that far away has heard, by today, of what happened on a day.</summary>
    public static bool HasHeard(double tiles, int day, int today) => WordDays(tiles) is var takes && takes < int.MaxValue && today >= day + takes;

    /// <summary>
    /// What a town believes of another's fortunes: this quadrum's, once word of the quadrum's turn has come, and until then the last one's. Whether it is the last one's, and how many days old that is.
    /// </summary>
    public static (bool Last, int Days) Believes(double tiles, int daysSinceTurn, int quadrumDays) =>
        daysSinceTurn >= WordDays(tiles) ? (false, daysSinceTurn) : (true, daysSinceTurn + quadrumDays);

    /// <summary>A number that is always the same for the same three: what a notice's words are drawn with, so it reads the same whenever it is looked at.</summary>
    public static int Seed(int town, int day, int kind)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (int each in new[] { town, day, kind })
                for (int i = 0; i < 4; i++) h = (h ^ (byte)(each >> (8 * i))) * 16777619;
            // The last bytes in change only the low bits much: mixed once more, or towns with numbers next to each other would say the same things.
            h ^= h >> 15;
            h *= 2246822519;
            h ^= h >> 13;
            return (int)(h & 0x7fffffff);
        }
    }

    /// <summary>
    /// The day a town's small notice went up, or null where it has none up. Each town changes its own every <see cref="SmallDays"/> days, not all on one day, and one in
    /// <see cref="SmallTowns"/> has anything to say.
    /// </summary>
    public static int? SmallSince(int town, int today)
    {
        int shift = (int)((uint)Seed(town, 0, 7) % SmallDays), since = today - (today + shift) % SmallDays;
        return today >= 0 && Seed(town, since, 11) % SmallTowns == 0 ? Math.Max(0, since) : null;
    }

    /// <summary>A weight as a person would put it on a board: two figures, and the rest noughts.</summary>
    public static double Rounded(double kilograms)
    {
        if (double.IsNaN(kilograms) || kilograms <= 0.0) return 0.0;
        double step = Math.Pow(10.0, Math.Floor(Math.Log10(kilograms)) - 1.0);
        return Math.Round(kilograms / step) * step;
    }

    /// <summary>How many notices an issue has room for, by the editor's skill (0 to 20).</summary>
    public static int Printed(int skill) => Math.Clamp(PrintedLeast + Math.Max(0, skill) / SkillForOneMore, PrintedLeast, PrintedMost);

    /// <summary>
    /// Which notices an issue prints: the newest of each section first, the sections in their own order; then, while there is room, whatever is left, the newest first. Of two as new, the nearer; of two
    /// as near, the one that came first in the list. The same board always gives the same pick.
    /// </summary>
    public static List<int> Pick(IEnumerable<BoardWeighed> notices, int room)
    {
        List<BoardWeighed> all = notices.OrderBy(static each => each.Days).ThenBy(static each => each.Tiles).ThenBy(static each => each.Index).ToList();
        List<BoardWeighed> first = all.GroupBy(static each => each.Section).OrderBy(static group => group.Key).Select(static group => group.First()).ToList();
        var taken = new HashSet<int>(first.Select(static each => each.Index));
        return first.Concat(all.Where(each => !taken.Contains(each.Index))).Take(Math.Max(0, room)).Select(static each => each.Index).ToList();
    }
}
