using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Industry.Rules;

/// <summary>Goods a hall should buy: so many pieces of one of the things an ingredient could be.</summary>
public readonly record struct HallLack(HallNeed Need, int Pieces);

/// <summary>
/// What a hall of the colony's own buys, how much it makes for sale, and what silver goes home (D'thorga Industry 0.28.0; world industry IN63 to IN65). Game-free, with tests, and no chance anywhere. Who buys
/// and sells, and at what price, is <see cref="OwnHallRule"/>'s.
/// </summary>
public static class HallTradeRule
{
    /// <summary>How many batches it makes when it sells: until it has what is kept there, and what towns would still take.</summary>
    public static int Until(int keep, int wanted, int have, int each) => each <= 0 ? 0 : (int)Math.Clamp(((long)Math.Max(0, keep) + Math.Max(0, wanted) - have + each - 1) / each, 0, int.MaxValue);

    /// <summary>
    /// What to buy, so that there are goods for so many batches, or for as many as the silver pays for. An ingredient nobody sells holds the others back, so nothing is bought that would lie there with half of
    /// what it needs.
    /// </summary>
    /// <param name="ingredients">For each ingredient, the goods it could be.</param>
    /// <param name="have">How many of a good lie there.</param>
    /// <param name="landed">What one costs, brought there; null where nobody sells it at a price worth paying.</param>
    public static List<HallLack> Lacking(IReadOnlyList<IReadOnlyList<HallNeed>> ingredients, Func<string, int> have, int batches, Func<HallNeed, double?> landed, double purse)
    {
        var lacks = new List<HallLack>();
        if (batches <= 0 || ingredients.Count == 0) return lacks;
        var counted = new HashSet<string>(StringComparer.Ordinal);
        var stocks = new List<(long Has, HallNeed? Buy, double Cost)>();
        // The ingredient with the fewest choices first, as a batch is picked, so that a good two of them could be is counted once.
        foreach (IReadOnlyList<HallNeed> options in ingredients.OrderBy(static options => options.Count))
        {
            long has = 0;
            HallNeed? buy = null;
            double least = double.PositiveInfinity;
            foreach (HallNeed need in options)
            {
                if (need.Each <= 0) continue;
                if (counted.Add(need.Good)) has += Math.Max(0, have(need.Good)) / need.Each;
                if (landed(need) is not { } each || each * need.Each >= least) continue;
                (buy, least) = (need, each * need.Each);
            }
            stocks.Add((has, buy, least));
            if (buy == null) batches = (int)Math.Min(batches, has);
        }
        double Cost(int upTo) => stocks.Sum(stock => stock.Buy == null || upTo <= stock.Has ? 0.0 : (upTo - stock.Has) * stock.Cost);
        int low = 0, high = batches;
        while (low < high)
        {
            int mid = low + (high - low + 1) / 2;
            if (Cost(mid) <= purse + 1e-6) low = mid;
            else high = mid - 1;
        }
        foreach ((long has, HallNeed? buy, _) in stocks)
            if (buy is { } need && low > has) lacks.Add(new HallLack(need, (int)Math.Min(int.MaxValue, (low - has) * need.Each)));
        return lacks;
    }

    /// <summary>What of a purse goes home: all over the mark, and never what the hired hands are paid for the days to come.</summary>
    /// <param name="mark">What is to be kept there; below 0, everything is.</param>
    public static int Home(int purse, int mark, double payADay, int days) => mark < 0 ? 0 : Math.Max(0, purse - Math.Max(mark, (int)Math.Ceiling(Math.Max(0.0, payADay) * Math.Max(0, days))));
}
