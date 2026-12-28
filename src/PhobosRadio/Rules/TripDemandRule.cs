using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// One pair of towns with deals a party could carry (world industry slice 2, piece 5, EC12, IN18): the seller, the buyer, the kilograms a quadrum of all
/// their deals, the tick their delivery has been due since (when a party last set out between them, else when their first deal began), and how far.
/// </summary>
public readonly record struct TripDemand(string Seller, string Buyer, double Kilograms, int Since, double Tiles)
{
    /// <summary>The pair's key, as a run and the record of trips keep it: seller, then buyer.</summary>
    public string Key => TripDemandRule.KeyOf(Seller, Buyer);
}

/// <summary>
/// Trips follow the deals (world industry slice 2, piece 5, EC12, IN18), game-free. Among the deals between towns near a home, the pair whose delivery
/// has waited longest sends the next party; a tie falls by the world's seed and the pair, as IN3's ties do. <b>No dice</b> (the owner's card
/// <c>wi2-route-dice</c>, "Honest: real causes and seeds"): a weekly run's day comes from a seed of the run and the week, so the same run in the same
/// week always sets out at the same hour.
/// </summary>
public static class TripDemandRule
{
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string KeyOf(string seller, string buyer) => seller + ">" + buyer;

    /// <summary>
    /// The pairs a party could carry: the deals grouped by seller and buyer, where both towns are near a home (<paramref name="near"/>, by town key) and the
    /// trip is within <paramref name="mostTiles"/>. A pair has been due since the tick a party last set out between them (<paramref name="served"/>, by
    /// <see cref="KeyOf"/>), or since its first deal began (<paramref name="tickOfQuadrum"/> turns a deal's quadrum into a tick), whichever is later.
    /// </summary>
    public static List<TripDemand> Demands(IEnumerable<IndustryDeal> deals, Func<string, bool> near, double mostTiles,
        IReadOnlyDictionary<string, int>? served, Func<int, int> tickOfQuadrum)
    {
        var pairs = new List<TripDemand>();
        foreach (IGrouping<(string seller, string buyer), IndustryDeal> pair in deals.Where(d => d.tiles <= mostTiles).GroupBy(static d => (d.seller, d.buyer)))
        {
            (string seller, string buyer) = pair.Key;
            if (!near(seller) || !near(buyer)) continue;
            int since = tickOfQuadrum(pair.Min(static d => d.from));
            if (served != null && served.TryGetValue(KeyOf(seller, buyer), out int last)) since = Math.Max(since, last);
            pairs.Add(new TripDemand(seller, buyer, pair.Sum(static d => Math.Max(0.0, d.kilograms)), since, pair.Max(static d => d.tiles)));
        }
        return pairs;
    }

    /// <summary>
    /// The pairs in the order they send parties: longest due first (the earliest <see cref="TripDemand.Since"/>), then by the seed and the pair, so the
    /// same facts always give the same trip. A pair with a party on the road already (<paramref name="busy"/>, by key) waits for it.
    /// </summary>
    public static List<TripDemand> Order(IEnumerable<TripDemand> demands, IReadOnlyCollection<string>? busy, int seed) => demands
        .Where(d => busy == null || !busy.Contains(d.Key))
        .OrderBy(static d => d.Since)
        .ThenBy(d => IndustryDealRule.Tie(seed, d.Seller, d.Buyer, "trip"))
        .ThenBy(static d => d.Key, StringComparer.Ordinal)
        .ToList();

    /// <summary>
    /// How long a pair waits between parties (the agent's choice [A]): a quadrum shared by the trips a quadrum its deals are carried in
    /// (<see cref="GoodsManifestFigures.tripsPerQuadrum"/>), so each party carries its share of the deals and no more go than the deals fill.
    /// </summary>
    public static int EveryTicks(double tripsPerQuadrum, int ticksPerQuadrum) => (int)Math.Max(1.0, ticksPerQuadrum / Math.Max(0.1, tripsPerQuadrum));

    /// <summary>The pairs whose next party is due by <paramref name="now"/>: one never served is due from its first deal; one served waits its share.</summary>
    public static List<TripDemand> Due(IEnumerable<TripDemand> demands, int now, int everyTicks, IReadOnlyDictionary<string, int>? served) =>
        demands.Where(d => served == null || !served.TryGetValue(d.Key, out int last) || now - last >= everyTicks).ToList();

    /// <summary>The pair longest due, or null where none waits.</summary>
    public static TripDemand? Next(IEnumerable<TripDemand> demands, IReadOnlyCollection<string>? busy, int seed) =>
        Order(demands, busy, seed) is { Count: > 0 } order ? order[0] : null;

    /// <summary>A seeded share, 0 to 1, of a run in a week: the same seed, run and week always give the same, in place of a roll of the dice.</summary>
    public static double RunRoll(int seed, string run, int week) => IndustryDealRule.Tie(seed, run, week.ToString(Invariant), "run") / (double)uint.MaxValue;

    /// <summary>The week a tick falls in, for a run of so many days: the second part of <see cref="RunRoll"/>'s seed.</summary>
    public static int WeekOf(int tick, int everyDays, int ticksPerDay) => Math.Max(0, tick) / Math.Max(1, Math.Max(1, everyDays) * ticksPerDay);

    /// <summary>The hour, 1 to a run's whole period, that a new run first sets out after it begins, from its seed.</summary>
    public static int FirstHour(int seed, string run, int everyDays, int hoursPerDay)
    {
        int hours = Math.Max(1, Math.Max(1, everyDays) * hoursPerDay);
        return 1 + Math.Min(hours - 1, (int)(RunRoll(seed, run, -1) * hours));
    }

    /// <summary>A length within a range, by the run's seed (for a run with no deal to say how long it lasts).</summary>
    public static int Within(int seed, string run, int least, int most) =>
        most <= least ? least : least + Math.Min(most - least, (int)(RunRoll(seed, run, -2) * (most - least + 1)));

    /// <summary>One of <paramref name="count"/> choices for a thing, by the seed and its key (a line of road talk): the same thing always the same.</summary>
    public static int Choice(int seed, string key, int count) => count <= 1 ? 0 : (int)(IndustryDealRule.Tie(seed, key, "", "choice") % (uint)count);
}
