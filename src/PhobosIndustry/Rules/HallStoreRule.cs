using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Industry.Rules;

/// <summary>One good an ingredient could be: how many of it a batch takes, and what one is worth and weighs.</summary>
public readonly record struct HallNeed(string Good, int Each, double WorthEach, double KilogramsEach)
{
    public double Worth => Each * WorthEach;
    public double Kilograms => Each * KilogramsEach;
}

/// <summary>What one batch is made from, and how many batches the goods there are enough for.</summary>
public sealed record HallBatch(IReadOnlyList<HallNeed> Takes, int Fed)
{
    public double Worth => Takes.Sum(static take => take.Worth);
    public double Kilograms => Takes.Sum(static take => take.Kilograms);
}

/// <summary>
/// What a hall of the colony's own takes from its store (D'thorga Industry 0.27.0; world industry IN55 to IN57 and IN63). Game-free, with tests. <b>It works as a bench does</b>: each ingredient may be any
/// of the goods the recipe allows, and the hall uses what lies there, the cheapest first.
/// </summary>
public static class HallStoreRule
{
    /// <summary>What the next batches are made from: for each ingredient the cheapest good there is enough of. Null when one of them is short.</summary>
    /// <param name="ingredients">For each ingredient, the goods it could be.</param>
    /// <param name="have">How many of a good lie there.</param>
    public static HallBatch? Pick(IReadOnlyList<IReadOnlyList<HallNeed>> ingredients, Func<string, int> have)
    {
        var taken = new Dictionary<string, int>(StringComparer.Ordinal);
        var picks = new HallNeed[ingredients.Count];
        // The ingredient with the fewest choices first, so that a freer one does not take the only good it could be.
        foreach (int at in Enumerable.Range(0, ingredients.Count).OrderBy(i => ingredients[i].Count).ThenBy(static i => i))
        {
            HallNeed? found = null;
            foreach (HallNeed need in ingredients[at])
                if (need.Each > 0 && have(need.Good) - taken.GetValueOrDefault(need.Good) >= need.Each && (found is not { } best || Before(need, best))) found = need;
            if (found is not { } pick) return null;
            picks[at] = pick;
            taken[pick.Good] = taken.GetValueOrDefault(pick.Good) + pick.Each;
        }
        return new HallBatch(picks, OwnHallRule.Fed(taken.Select(one => (have(one.Key), one.Value))));
    }

    /// <summary>What a batch would be made from if everything were there: the cheapest of every choice. For saying what a good would take; null where an ingredient can be nothing.</summary>
    public static HallBatch? Cheapest(IReadOnlyList<IReadOnlyList<HallNeed>> ingredients)
    {
        var picks = new List<HallNeed>();
        foreach (IReadOnlyList<HallNeed> options in ingredients)
        {
            HallNeed? found = null;
            foreach (HallNeed need in options)
                if (need.Each > 0 && (found is not { } best || Before(need, best))) found = need;
            if (found is not { } pick) return null;
            picks.Add(pick);
        }
        return new HallBatch(picks, int.MaxValue);
    }

    static bool Before(HallNeed one, HallNeed other) => one.Worth < other.Worth - 1e-9 || one.Worth <= other.Worth + 1e-9 && string.CompareOrdinal(one.Good, other.Good) < 0;

    /// <summary>How many batches there is room for, by weight: what goes in makes room for what comes out.</summary>
    public static int Room(double free, double kilogramsIn, double kilogramsOut) =>
        kilogramsOut <= kilogramsIn + 1e-9 ? int.MaxValue : (int)Math.Clamp(Math.Floor(Math.Max(0.0, free) / (kilogramsOut - kilogramsIn) + 1e-9), 0.0, int.MaxValue);

    /// <summary>How many batches it makes until it has as many as it should keep; no end with nothing set.</summary>
    public static int Until(int keep, int have, int each) => keep <= 0 || each <= 0 ? int.MaxValue : Math.Max(0, (keep - have + each - 1) / each);

    /// <summary>The largest share of a store that what goes in may fill, so that there is always room for what is made.</summary>
    public const double InputShare = 2.0 / 3.0;

    /// <summary>How many more kilograms of goods to work with may be brought.</summary>
    public static double RoomForInputs(double holds, double inputs, double all) => Math.Max(0.0, Math.Min(holds * InputShare - inputs, holds - all));
}
