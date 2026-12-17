using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.GoodsReport;

/// <summary>
/// Runs the goods families' real rules (<see cref="GoodsSort"/>, <see cref="GoodsInputRule"/>) over goods and recipes read from a mod list's patched
/// Defs, for <c>python scripts/goods-report.py</c>. Standard input:
/// <c>{"families": [...], "parents": {category: parent}, "goods": [...], "things": {name: {"worth", "mass", "stuff", "nutrition", "volume"}}, "recipes": [...]}</c>;
/// standard output: each good's family and reason, and the input table.
/// <para>What stays here is how the game counts an input's units (<c>IngredientCount.CountRequiredOfFor</c>: the count over the value of one unit, by
/// nutrition or by volume, rounded up), which the game does itself in play: an approximation of the game's own, labelled as such in the report.</para>
/// </summary>
public static class Program
{
    // The rules' figures are plain fields, and a family's cargo is its kind's name.
    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        IncludeFields = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    sealed class Input
    {
        public List<GoodsFamilyFigures> Families { get; set; } = new();
        public Dictionary<string, string?> Parents { get; set; } = new();
        public List<GoodsFacts> Goods { get; set; } = new();
        public Dictionary<string, Thing> Things { get; set; } = new();
        public List<Recipe> Recipes { get; set; } = new();
    }

    sealed class Thing
    {
        public double Worth { get; set; }
        public double Mass { get; set; } = 1.0;
        public List<string> Stuff { get; set; } = new();
        public double Nutrition { get; set; }
        public double Volume { get; set; } = 1.0;
    }

    sealed class Recipe
    {
        public string Product { get; set; } = "";
        public double Count { get; set; } = 1.0;
        public List<Ingredient> Inputs { get; set; } = new();
    }

    sealed class Ingredient
    {
        public List<string> Allowed { get; set; } = new();
        public double Count { get; set; }
        /// <summary>"nutrition", "volume", or "units" for a cost list's plain count.</summary>
        public string Getter { get; set; } = "units";
    }

    public static int Main()
    {
        Input? input = JsonSerializer.Deserialize<Input>(Console.In.ReadToEnd(), Options);
        if (input == null)
        {
            Console.Error.WriteLine("No input: give the goods, families and recipes as JSON on standard input.");
            return 2;
        }
        var sort = new GoodsSort(input.Families, input.Parents);
        Dictionary<string, GoodsSorted> sorted = sort.Sort(input.Goods);

        GoodsLook? Look(string name) => input.Things.TryGetValue(name, out Thing? thing)
            ? new GoodsLook(sorted.TryGetValue(name, out GoodsSorted s) ? s.Family : null, thing.Worth, thing.Mass)
            : null;

        var recipes = new List<GoodsRecipe>();
        int chosen = 0;
        foreach (Recipe recipe in input.Recipes)
        {
            var made = new GoodsRecipe { Product = recipe.Product, Count = recipe.Count };
            foreach (Ingredient ingredient in recipe.Inputs)
            {
                var allowed = ingredient.Allowed.Where(input.Things.ContainsKey)
                    .Select(name => new GoodsChoice(name, input.Things[name].Worth, input.Things[name].Stuff)).ToList();
                string? good = GoodsInputRule.Choose(allowed, input.Families);
                if (good == null) continue;
                if (allowed.Count > 1) chosen++;
                made.Inputs.Add(new GoodsInput(good, Units(ingredient, input.Things[good])));
            }
            recipes.Add(made);
        }
        Dictionary<string, GoodsInputRow> table = GoodsInputRule.Build(recipes, Look);
        // Each family's usual worth a kilogram (Framework 0.772.0), as the game works it out at start-up (GoodsFamilies.WorthPerKg).
        Dictionary<string, double> worths = GoodsInputRule.FamilyWorths(input.Goods.Where(g => sorted[g.Name].Family != null && input.Things.ContainsKey(g.Name))
            .Select(g => (sorted[g.Name].Family!, input.Things[g.Name].Worth, input.Things[g.Name].Mass)));

        var output = new JsonObject
        {
            ["sorted"] = new JsonArray(input.Goods.Select(g => (JsonNode)new JsonObject
            {
                ["name"] = g.Name,
                ["family"] = sorted[g.Name].Family,
                ["reason"] = sorted[g.Name].Reason.ToString(),
            }).ToArray()),
            ["recipes"] = recipes.Count,
            ["choices"] = chosen,
            ["worthPerKg"] = new JsonObject(worths.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => KeyValuePair.Create(kv.Key, (JsonNode?)Math.Round(kv.Value, 3)))),
            ["table"] = new JsonArray(table.Values.OrderBy(r => r.Family, StringComparer.Ordinal).Select(r => (JsonNode)new JsonObject
            {
                ["family"] = r.Family,
                ["recipes"] = r.Recipes,
                ["shares"] = new JsonObject(r.Shares.OrderByDescending(kv => kv.Value)
                    .Select(kv => new KeyValuePair<string, JsonNode?>(kv.Key, Math.Round(kv.Value, 4)))),
                ["weightInOut"] = Math.Round(r.WeightInOut, 3),
                ["workShare"] = Math.Round(r.WorkShare, 3),
                ["worthPerKilogram"] = Math.Round(r.WorthPerKilogram, 2),
            }).ToArray()),
        };
        Console.Out.Write(output.ToJsonString());
        return 0;
    }

    /// <summary>How many units of a good an input's count is, as the game counts them: by nutrition or by volume, rounded up; a cost list's count as it stands.</summary>
    static double Units(Ingredient ingredient, Thing good)
    {
        double per = ingredient.Getter switch
        {
            "nutrition" => good.Nutrition,
            "volume" => good.Volume,
            _ => 1.0,
        };
        if (per <= 0.0) per = 1.0;
        return ingredient.Getter == "units" ? ingredient.Count : Math.Ceiling(ingredient.Count / per - 1e-9);
    }
}
