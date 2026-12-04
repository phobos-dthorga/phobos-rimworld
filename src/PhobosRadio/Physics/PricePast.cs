using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>What a thing cost on one of a town's lists, and how many there were: the hour it was written, since the year nought.</summary>
public readonly record struct PriceAt(int Hour, double Price, int Count);

/// <summary>How a price stands beside those before it.</summary>
public enum PriceTurn { Same, Dearer, Cheaper }

/// <summary>
/// The last lists of one town, one way round (Radio 0.216.0; docs/development/history-views.md, HV5): for each thing what it cost and how many there were on each list that had it. One short text in the
/// save: "$ 812:900:0 1204:340:0,Steel 812:1.9:400 1204:2:75". Game-free.
/// </summary>
public sealed class PricePast
{
    /// <summary>How many lists are kept, how many things, and within how many hours a new list takes the place of the one before (authored).</summary>
    public const int MostLists = 12, MostThings = 120, SameHours = 12;
    /// <summary>The share a price must be off the others' mean to be said to have turned (authored).</summary>
    public const double Turned = 0.03;
    /// <summary>The town's own silver, which every list says: it stands for the lists themselves.</summary>
    public const string Silver = "$";

    readonly Dictionary<string, List<PriceAt>> of = new();

    /// <summary>Each list there is, the oldest first, with the silver the town had.</summary>
    public IReadOnlyList<PriceAt> Lists => Of(Silver);
    public int Things => Math.Max(0, of.Count - 1);

    public IReadOnlyList<PriceAt> Of(string thing) => of.TryGetValue(thing, out List<PriceAt>? points) ? points : Array.Empty<PriceAt>();

    /// <summary>The same with a point for every list, one of nought where the thing was not on it.</summary>
    public List<PriceAt> OnEach(string thing)
    {
        Dictionary<int, PriceAt> had = Of(thing).ToDictionary(static each => each.Hour);
        return Lists.Select(list => had.TryGetValue(list.Hour, out PriceAt at) ? at : new PriceAt(list.Hour, double.NaN, 0)).ToList();
    }

    /// <summary>Adds a list. One written a few hours after the last takes its place, as it says the same.</summary>
    public void Add(int hour, double silver, IEnumerable<(string Thing, double Price, int Count)> lines)
    {
        if (Lists.Count > 0)
        {
            int last = Lists[Lists.Count - 1].Hour;
            if (hour < last) return;
            if (hour - last < SameHours) Drop(last);
        }
        Put(Silver, new PriceAt(hour, silver, 0));
        foreach ((string thing, double price, int count) in lines)
            if (thing != Silver) Put(thing, new PriceAt(hour, price, count));
        while (Lists.Count > MostLists) Drop(Lists[0].Hour);
        // What was longest on no list goes first.
        foreach (string gone in of.Where(static each => each.Key != Silver).OrderByDescending(static each => each.Value[each.Value.Count - 1].Hour).Skip(MostThings).Select(static each => each.Key).ToList())
            of.Remove(gone);
    }

    void Put(string thing, PriceAt at)
    {
        if (!of.TryGetValue(thing, out List<PriceAt>? points)) of[thing] = points = new List<PriceAt>();
        if (points.Count > 0 && points[points.Count - 1].Hour == at.Hour) return;
        points.Add(at);
    }

    void Drop(int hour)
    {
        foreach (string thing in of.Keys.ToList())
        {
            of[thing].RemoveAll(each => each.Hour == hour);
            if (of[thing].Count == 0) of.Remove(thing);
        }
    }

    /// <summary>How the last price of a thing stands beside the mean of those before it.</summary>
    public PriceTurn Turn(string thing)
    {
        IReadOnlyList<PriceAt> points = Of(thing);
        if (points.Count < 2) return PriceTurn.Same;
        double before = points.Take(points.Count - 1).Average(static each => each.Price), now = points[points.Count - 1].Price;
        return before <= 0.0 || Math.Abs(now / before - 1.0) < Turned ? PriceTurn.Same : now > before ? PriceTurn.Dearer : PriceTurn.Cheaper;
    }

    public string Write() => string.Join(",", of.OrderBy(static each => each.Key == Silver ? "" : each.Key, StringComparer.Ordinal).Select(static each => each.Key + " " + string.Join(" ",
        each.Value.Select(static at => at.Hour.ToString(CultureInfo.InvariantCulture) + ":" + at.Price.ToString("0.##", CultureInfo.InvariantCulture) + ":" + at.Count.ToString(CultureInfo.InvariantCulture)))));

    /// <summary>The same read back; what is spoiled is left out.</summary>
    public static PricePast Read(string? text)
    {
        var past = new PricePast();
        foreach (string each in (text ?? "").Split(','))
        {
            string[] parts = each.Split(' ');
            if (parts.Length < 2 || parts[0].Length == 0) continue;
            var points = new List<PriceAt>();
            foreach (string part in parts.Skip(1))
                if (part.Split(':') is [{ } hour, { } price, { } count] && int.TryParse(hour, NumberStyles.Integer, CultureInfo.InvariantCulture, out int at)
                    && double.TryParse(price, NumberStyles.Float, CultureInfo.InvariantCulture, out double silver) && int.TryParse(count, NumberStyles.Integer, CultureInfo.InvariantCulture, out int many)
                    && (points.Count == 0 || at > points[points.Count - 1].Hour))
                    points.Add(new PriceAt(at, silver, many));
            if (points.Count > 0) past.of[parts[0]] = points;
        }
        return past;
    }
}
