using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One input of a recipe: a good, and how many of it.</summary>
public readonly record struct GoodsInput(string Good, double Units);

/// <summary>
/// One way a good is made (world industry IN12): its product and count, and its inputs, each already read as one good. Where a recipe allows a
/// choice (any metal, any raw food), the reader picks the good with <see cref="GoodsInputRule.PickStandIn"/> or a family's stand-in, as the game
/// counts that good's units.
/// </summary>
public sealed class GoodsRecipe
{
    public string Product = "";
    public double Count = 1.0;
    public List<GoodsInput> Inputs = new();
}

/// <summary>One good a recipe allows as an input: its name, its worth in silver and its kinds of material, for <see cref="GoodsInputRule.Choose"/>.</summary>
public readonly record struct GoodsChoice(string Name, double Worth, IReadOnlyList<string> Stuff);

/// <summary>What the input table needs of a good: its family (null when it is no good the families sort), its worth in silver and its mass in kilograms.</summary>
public readonly record struct GoodsLook(string? Family, double Worth, double Mass);

/// <summary>
/// One family's row of the input table: what its goods are made from, by family, as shares of the inputs' worth in a typical recipe (the mean
/// of each recipe's own shares); and middle values over its recipes, the weight going in over the weight coming out (Alfred Weber's material index) and the share of the product's worth the work adds.
/// </summary>
public sealed class GoodsInputRow
{
    public string Family = "";
    /// <summary>How many recipes made a good of this family.</summary>
    public int Recipes;
    /// <summary>Each input family's share of the inputs' worth, the mean over the recipes, adding to 1; the key <see cref="GoodsInputRule.Unsorted"/> for inputs no family sorts.</summary>
    public Dictionary<string, double> Shares = new(StringComparer.Ordinal);
    /// <summary>The middle value of weight in over weight out; above 1 a hall belongs by its inputs, below 1 by the people who buy.</summary>
    public double WeightInOut;
    /// <summary>The middle value of the share of a product's worth that its inputs do not account for: what the work adds.</summary>
    public double WorkShare;
    /// <summary>The middle worth of the family's goods made by recipe, in silver a kilogram.</summary>
    public double WorthPerKilogram;
}

/// <summary>
/// The input table (world industry IN12; Framework 0.769.0), game-free: Wassily Leontief's input-output table, drawn from the game's own recipes.
/// It says what each family needs of the others, for a town's halls and its needs. Worth and weight are the game's, not the world's [A].
/// </summary>
public static class GoodsInputRule
{
    /// <summary>The key for inputs that no family sorts (a thing traders never deal in, made and used on the spot).</summary>
    public const string Unsorted = "";

    /// <summary>
    /// The good a choice of inputs is read as: the one of middle worth (by worth, then name), so neither the dearest nor the cheapest choice
    /// decides a whole family's inputs. Null when there is no choice to make.
    /// </summary>
    public static string? PickStandIn(IEnumerable<(string Name, double Worth)> allowed)
    {
        var list = allowed.Where(a => !string.IsNullOrEmpty(a.Name)).Distinct()
            .OrderBy(a => a.Worth).ThenBy(a => a.Name, StringComparer.Ordinal).ToList();
        return list.Count == 0 ? null : list[(list.Count - 1) / 2].Name;
    }

    /// <summary>The good a kind of material is read as: the first family's stand-in for the first of the kinds that has one (Metallic: Steel), or null.</summary>
    public static string? StandInFor(IEnumerable<string> stuffKinds, IReadOnlyList<GoodsFamilyFigures> families)
    {
        foreach (string kind in stuffKinds)
            foreach (GoodsFamilyFigures family in families)
                if (family.StuffStandIns.TryGetValue(kind, out string? good) && !string.IsNullOrEmpty(good)) return good;
        return null;
    }

    /// <summary>
    /// The good a recipe's choice of inputs is read as (<paramref name="allowed"/>: each good's name, worth and kinds of material): where every
    /// choice is one kind of material and that kind's stand-in is among them, the stand-in; else the one of middle worth (<see cref="PickStandIn"/>).
    /// </summary>
    public static string? Choose(IReadOnlyList<GoodsChoice> allowed, IReadOnlyList<GoodsFamilyFigures> families)
    {
        if (allowed.Count == 0) return null;
        foreach (string kind in allowed[0].Stuff)
        {
            string? standIn = StandInFor(new[] { kind }, families);
            if (standIn != null && allowed.Any(a => a.Name == standIn) && allowed.All(a => a.Stuff.Contains(kind))) return standIn;
        }
        return PickStandIn(allowed.Select(a => (a.Name, a.Worth)));
    }

    /// <summary>
    /// The table, a row for each family that has a recipe whose product it sorts. A recipe with no product worth, or none of whose inputs has a
    /// worth, says nothing and is passed over.
    /// </summary>
    public static Dictionary<string, GoodsInputRow> Build(IEnumerable<GoodsRecipe> recipes, Func<string, GoodsLook?> look)
    {
        var worthBy = new Dictionary<string, Dictionary<string, double>>(StringComparer.Ordinal);
        var weights = new Dictionary<string, List<double>>(StringComparer.Ordinal);
        var work = new Dictionary<string, List<double>>(StringComparer.Ordinal);
        var perKilogram = new Dictionary<string, List<double>>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (GoodsRecipe recipe in recipes)
        {
            GoodsLook? product = look(recipe.Product);
            if (product is not { Family: not null } made || made.Worth <= 0.0 || recipe.Count <= 0.0) continue;
            double outWorth = made.Worth * recipe.Count, outMass = made.Mass * recipe.Count;
            double inWorth = 0.0, inMass = 0.0;
            var byFamily = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (GoodsInput input in recipe.Inputs)
            {
                if (input.Units <= 0.0 || look(input.Good) is not { } used || used.Worth <= 0.0) continue;
                double worth = used.Worth * input.Units;
                string key = used.Family ?? Unsorted;
                byFamily[key] = byFamily.TryGetValue(key, out double sum) ? sum + worth : worth;
                inWorth += worth;
                inMass += Math.Max(0.0, used.Mass) * input.Units;
            }
            if (inWorth <= 0.0) continue;
            string family = made.Family;
            counts[family] = counts.TryGetValue(family, out int n) ? n + 1 : 1;
            if (!worthBy.TryGetValue(family, out var totals)) worthBy[family] = totals = new Dictionary<string, double>(StringComparer.Ordinal);
            // Each recipe one vote: its own shares, so a few dear recipes do not speak for a whole family.
            foreach (var (key, worth) in byFamily) totals[key] = totals.TryGetValue(key, out double sum) ? sum + worth / inWorth : worth / inWorth;
            Add(weights, family, outMass > 0.0 ? inMass / outMass : double.NaN);
            Add(work, family, Math.Clamp(1.0 - inWorth / outWorth, 0.0, 1.0));
            Add(perKilogram, family, made.Mass > 0.0 ? made.Worth / made.Mass : double.NaN);
        }
        var table = new Dictionary<string, GoodsInputRow>(StringComparer.Ordinal);
        foreach (var (family, totals) in worthBy)
        {
            double all = totals.Values.Sum();
            table[family] = new GoodsInputRow
            {
                Family = family,
                Recipes = counts[family],
                Shares = totals.ToDictionary(kv => kv.Key, kv => all > 0.0 ? kv.Value / all : 0.0, StringComparer.Ordinal),
                WeightInOut = Middle(weights[family]),
                WorkShare = Middle(work[family]),
                WorthPerKilogram = Middle(perKilogram[family]),
            };
        }
        return table;
    }

    static void Add(Dictionary<string, List<double>> lists, string key, double value)
    {
        if (!lists.TryGetValue(key, out var list)) lists[key] = list = new List<double>();
        if (!double.IsNaN(value) && !double.IsInfinity(value)) list.Add(value);
    }

    /// <summary>
    /// Each family's usual worth in silver a kilogram (Framework 0.772.0): the middle of its goods' worth over their mass, so one dear oddment does not
    /// set a family's price. A good with no worth or no mass is passed over; a family with none left has no figure, and cannot be carried in a deal.
    /// </summary>
    public static Dictionary<string, double> FamilyWorths(IEnumerable<(string Family, double Worth, double Mass)> goods)
    {
        var lists = new Dictionary<string, List<double>>(StringComparer.Ordinal);
        foreach (var (family, worth, mass) in goods)
            if (!string.IsNullOrEmpty(family) && worth > 0.0 && mass > 0.0) Add(lists, family, worth / mass);
        var worths = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var pair in lists)
            if (pair.Value.Count > 0) worths[pair.Key] = Middle(pair.Value);
        return worths;
    }

    /// <summary>The middle value (the mean of the two middle ones for an even count), or 0 for none.</summary>
    public static double Middle(IReadOnlyCollection<double> values)
    {
        if (values.Count == 0) return 0.0;
        var sorted = values.OrderBy(v => v).ToList();
        int half = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[half] : (sorted[half - 1] + sorted[half]) / 2.0;
    }
}
