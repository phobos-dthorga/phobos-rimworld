using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>What the colony took from a town, and gave it, of one family of goods in one day, in silver at the goods' own worth.</summary>
public readonly record struct ColonyTradeEntry(int Quadrum, int Day, string Town, int Faction, string Family, double Took, double Gave);

/// <summary>
/// What the colony really traded with towns, by family of goods (Framework 0.937.0; YD27 and YD29 of docs/development/strategic-submarine-yard.md),
/// game-free. Prices read it a quadrum at a time (a town the colony bought steel from has less of it to spare), and word of a great work reads it over
/// the last days (traders talk about whoever buys so much). Kept <see cref="KeptDays"/> days, one entry a town, family and day.
/// </summary>
public sealed class ColonyTradeBook
{
    /// <summary>How long an entry is kept [A]: four quadrums, so it always holds the last whole one, and as far back as traders remember.</summary>
    public const int KeptDays = 60;

    readonly List<ColonyTradeEntry> entries = new();

    public IReadOnlyList<ColonyTradeEntry> Entries => entries;

    /// <summary>One trade's goods of a family, added to that day's entry for the town.</summary>
    public void Add(int quadrum, int day, string town, int faction, string family, double took, double gave)
    {
        (took, gave) = (Clean(took), Clean(gave));
        if (took + gave <= 0.0 || string.IsNullOrEmpty(town) || string.IsNullOrEmpty(family)) return;
        int at = entries.FindIndex(e => e.Quadrum == quadrum && e.Day == day && e.Town == town && e.Family == family);
        if (at < 0) entries.Add(new ColonyTradeEntry(quadrum, day, town, faction, family, took, gave));
        else entries[at] = entries[at] with { Faction = faction, Took = entries[at].Took + took, Gave = entries[at].Gave + gave };
    }

    /// <summary>Forgets what is older than <see cref="KeptDays"/> days.</summary>
    public void Prune(int today) => entries.RemoveAll(e => today - e.Day > KeptDays);

    /// <summary>What was taken and given in one quadrum, by town and family; null with no trade in it.</summary>
    public IReadOnlyDictionary<(string Town, string Family), (double Took, double Gave)>? In(int quadrum)
    {
        Dictionary<(string, string), (double Took, double Gave)>? sums = null;
        foreach (ColonyTradeEntry e in entries)
        {
            if (e.Quadrum != quadrum) continue;
            sums ??= new Dictionary<(string, string), (double, double)>();
            (double Took, double Gave) had = sums.TryGetValue((e.Town, e.Family), out (double, double) h) ? h : (0.0, 0.0);
            sums[(e.Town, e.Family)] = (had.Took + e.Took, had.Gave + e.Gave);
        }
        return sums;
    }

    /// <summary>
    /// Who talks about what the colony bought (YD29): with <paramref name="worth"/> or more of a family taken in the last <paramref name="days"/> days, each
    /// faction that sold <paramref name="least"/> or more of it, the largest first; empty under that worth.
    /// </summary>
    public List<(int Faction, double Took)> Talk(int today, string family, int days, double worth, double least = TalkShare)
    {
        var by = new Dictionary<int, double>();
        double all = 0.0;
        foreach (ColonyTradeEntry e in entries)
        {
            if (e.Family != family || today - e.Day > days || e.Took <= 0.0) continue;
            by[e.Faction] = (by.TryGetValue(e.Faction, out double had) ? had : 0.0) + e.Took;
            all += e.Took;
        }
        if (worth <= 0.0 || all < worth) return new List<(int, double)>();
        return by.Where(p => p.Value >= all * least).OrderByDescending(static p => p.Value).ThenBy(static p => p.Key).Select(static p => (p.Key, p.Value)).ToList();
    }

    /// <summary>How many days back to look for what a work was bought for: <paramref name="days"/>, and never before the day it was begun, where that is known.</summary>
    public static int Within(int days, int today, int? begunDay) => begunDay is { } begun ? Math.Clamp(today - begun, 0, days) : days;

    /// <summary>The share of it all a faction must have sold to notice how much there was [A]: a tenth.</summary>
    public const double TalkShare = 0.1;

    public List<string> ToLines() => entries.Select(static e => string.Join("|", I(e.Quadrum), I(e.Day), e.Town, I(e.Faction), e.Family, D(e.Took), D(e.Gave))).ToList();

    /// <summary>Back from saved lines; one that does not read is passed over.</summary>
    public void Restore(IEnumerable<string>? lines)
    {
        entries.Clear();
        foreach (string line in lines ?? Array.Empty<string>())
        {
            string[] f = (line ?? "").Split('|');
            if (f.Length < 7 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int quadrum)
                || !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day) || !int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int faction)
                || !double.TryParse(f[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double took) || !double.TryParse(f[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double gave)) continue;
            Add(quadrum, day, f[2], faction, f[4], took, gave);
        }
    }

    static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
    static string D(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);
}

/// <summary>What a town with the hall for it offers to supply for a great work (Framework 0.937.0; YD28), game-free. Every figure is authored [A].</summary>
public static class WorkOfferRule
{
    /// <summary>The share of what its hall turns out in a quadrum that a town would put by for one buyer.</summary>
    public const double HallShare = 0.5;
    /// <summary>The least and the most silver's worth a town writes a letter for: a small hall's half quadrum is above the least.</summary>
    public const double LeastWorth = 100.0, MostWorth = 3000.0;
    /// <summary>The price over the goods' worth, before the town's own prices: dearer than making it, cheaper than a trader's 1.4.</summary>
    public const double PriceFactor = 1.2;
    /// <summary>How far off a town still offers, in tiles.</summary>
    public const double MostTiles = 60.0;
    /// <summary>How long the offer stands, in days.</summary>
    public const int Days = 10;

    /// <summary>
    /// How many of a good a town offers: what the work still wants, held to <see cref="HallShare"/> of what its hall makes in a quadrum and to
    /// <see cref="MostWorth"/>; one, of a good so dear that the share would not reach it but the whole quadrum would. 0 for an offer not worth a letter, by the
    /// silver it could come to before it is cut to whole pieces.
    /// </summary>
    public static int Count(int wanted, double worthEach, double hallQuadrum)
    {
        if (wanted <= 0 || !(worthEach > 0.0) || !(hallQuadrum > 0.0)) return 0;
        double most = Math.Min(MostWorth, hallQuadrum * HallShare);
        if (Math.Min(wanted * worthEach, most) < LeastWorth) return 0;
        int count = (int)Math.Min(wanted, Math.Floor(most / worthEach));
        return count == 0 && worthEach <= hallQuadrum ? 1 : count;
    }

    /// <summary>The agreed price for one: its worth, by the town's own prices for its family.</summary>
    public static double Price(double worthEach, double townFactor) => Math.Max(0.0, worthEach) * (townFactor > 0.0 ? townFactor : 1.0) * PriceFactor;
}
