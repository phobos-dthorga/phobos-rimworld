using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// Runs the living economy's real rules (<see cref="EconomyRule"/>, <see cref="EconomyPlace"/>) over a history of measures, quadrum by quadrum, for
/// phobos-modkit's <c>replay</c> command (its docs/replay.md gives the JSON in and out). Standard input: <c>{"figures": {name: value}, "inputs":
/// {"periods": [...], "places": [...], "arrivals": [...], "robberies": [...]}}</c>; standard output: every place's output, trend, verdict and cause
/// for each quadrum, each group's (a faction's) and the whole world's.
/// <para><b>The quadrum's turn here follows <c>LivingEconomy.Turn</c> in the radio mod, line for line</b>: that method reads the game's towns, so it
/// cannot be compiled here. Whoever changes one changes the other; gathering the game-free part of the turn into <see cref="EconomyRule"/> would
/// remove this second copy (noted in docs/development/living-economy.md).</para>
/// </summary>
public static class Program
{
    sealed class Town
    {
        public string Key = "", Name = "", Group = "";
        public int Id;
        public JsonObject Measures = new();
        public readonly EconomyPlace Place = new();
        public readonly List<double> Values = new(), Trends = new(), Hardship = new();
        public readonly List<int> States = new(), Causes = new();
    }

    sealed class Sum
    {
        public string Key = "", Name = "";
        public readonly EconomyPlace Place = new();
        public readonly List<double> Values = new(), Trends = new();
        public readonly List<int> States = new();
    }

    public static int Main()
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(Console.In.ReadToEnd());
        }
        catch (JsonException error)
        {
            Console.Error.WriteLine("The replay's input is not JSON: " + error.Message);
            return 2;
        }
        var figures = new EconomyFigures();
        var defaults = Figures(figures);
        foreach (KeyValuePair<string, JsonNode?> set in root?["figures"]?.AsObject() ?? new JsonObject())
        {
            if (typeof(EconomyFigures).GetField(set.Key) is not { } field || set.Value == null)
            {
                Console.Error.WriteLine("No figure is named " + set.Key + ". The figures: " + string.Join(", ", defaults.Select(static pair => pair.Key)) + ".");
                return 2;
            }
            double value = set.Value.GetValue<double>();
            // Boxed apart: one conditional would turn the whole number into a float first, which an int field refuses.
            object boxed = field.FieldType == typeof(int) ? (int)Math.Round(value) : (object)(float)value;
            field.SetValue(figures, boxed);
        }
        JsonObject inputs = root?["inputs"]?.AsObject() ?? new JsonObject();
        int periods = inputs["periods"]?.AsArray().Count ?? 0;
        var towns = new List<Town>();
        foreach (JsonNode? node in inputs["places"]?.AsArray() ?? new JsonArray())
        {
            if (node is not JsonObject place) continue;
            var town = new Town
            {
                Key = (string?)place["key"] ?? "", Name = (string?)place["name"] ?? "", Group = (string?)place["group"] ?? "",
                Measures = place["measures"]?.AsObject() ?? new JsonObject(),
            };
            town.Id = towns.Count;
            town.Place.key = town.Key;
            towns.Add(town);
        }
        var byKey = towns.ToDictionary(static town => town.Key);
        var groups = new Dictionary<string, Sum>();
        var world = new Sum { Key = "w", Name = "" };
        var arrivals = Events(inputs["arrivals"], periods);
        var robberies = Events(inputs["robberies"], periods);

        for (int period = 0; period < periods; period++)
        {
            // What the quadrum gathered: the measures handed in, and the arrivals and robberies on its roads (LivingEconomy.Sample, Arrived, Robbed).
            foreach (Town town in towns)
            {
                EconomyQuadrum q = town.Place.now;
                q.realGrowth = At(town, "realGrowth", period, 0);
                q.ordinaryGrowth = At(town, "ordinaryGrowth", period, 0);
                q.days = (int)At(town, "days", period, 0);
                q.blight = At(town, "blight", period, q.days);
                q.pollution = (float)At(town, "pollution", period, 0);
                q.trade += At(town, "trade", period, 0);
                q.robbed += At(town, "robbed", period, 0);
                q.hits = (int)At(town, "hits", period, 0);
                q.peopleLost = (int)At(town, "peopleLost", period, 0);
                q.warDays = (int)At(town, "warDays", period, 0);
                q.neighboursFallen = (int)At(town, "neighboursFallen", period, 0);
                q.newOwner = At(town, "newOwner", period, 0) > 0;
                q.nuclear = At(town, "nuclear", period, 0) > 0;
                if (town.Place.firstQuadrum < 0 && q.days > 0) town.Place.firstQuadrum = period;
            }
            foreach ((string from, string to, int count) in arrivals[period])
            {
                if (!byKey.TryGetValue(from, out Town? a) || !byKey.TryGetValue(to, out Town? b)) continue;
                double silver = figures.arrivalSilver * count;
                a.Place.now.trade += silver;
                b.Place.now.trade += silver;
                a.Place.partners[b.Id] = (a.Place.partners.TryGetValue(b.Id, out double had) ? had : 0) + silver;
                b.Place.partners[a.Id] = (b.Place.partners.TryGetValue(a.Id, out double held) ? held : 0) + silver;
            }
            foreach ((string from, string _, int count) in robberies[period])
                if (byKey.TryGetValue(from, out Town? a)) a.Place.now.robbed += figures.arrivalSilver * count;

            // The quadrum's turn (LivingEconomy.Turn).
            var spill = new Dictionary<int, double>();
            var sums = new Dictionary<string, double>();
            double all = 0;
            bool any = false;
            foreach (Town town in towns)
            {
                EconomyPlace place = town.Place;
                EconomyQuadrum q = place.now;
                if (q.days == 0 && place.outputs.Count == 0)
                {
                    town.Values.Add(double.NaN);
                    town.Trends.Add(double.NaN);
                    town.Hardship.Add(double.NaN);
                    town.States.Add(-1);
                    town.Causes.Add(0);
                    continue;
                }
                int people = (int)At(town, "people", period, figures.peopleUnknown);
                double moved = q.trade - q.robbed;
                q.tradeChange = place.outputs.Count == 0 ? 0 : moved - place.lastTrade;
                double output = EconomyRule.Output(people, q.days > 0 ? q.HarvestShare(figures) : 1f, moved + q.spill, q.Damage(figures), figures);
                EconomyCause cause = EconomyRule.MainCause(q, place.Output, output, figures);
                place.Close(output, cause, figures.trendQuadrums, figures);
                double trend = place.Trend(figures), partnersSum = place.partners.Values.Sum();
                if (partnersSum > 0)
                    foreach (KeyValuePair<int, double> partner in place.partners)
                        spill[partner.Key] = (spill.TryGetValue(partner.Key, out double had) ? had : 0) + EconomyRule.Spill(output, trend, partner.Value / partnersSum, partner.Value, figures);
                place.lastTrade = moved;
                q.Clear();
                foreach (int id in place.partners.Keys.ToList())
                    if ((place.partners[id] *= 0.5) < 0.5) place.partners.Remove(id);
                sums[town.Group] = (sums.TryGetValue(town.Group, out double sum) ? sum : 0) + output;
                all += output;
                any = true;
                town.Values.Add(output);
                town.Trends.Add(trend);
                town.States.Add((int)place.run.Verdict);
                town.Causes.Add((int)cause);
            }
            foreach (KeyValuePair<int, double> each in spill) towns[each.Key].Place.now.spill += each.Value;
            foreach (KeyValuePair<string, double> each in sums)
            {
                if (!groups.TryGetValue(each.Key, out Sum? group)) groups[each.Key] = group = new Sum { Key = each.Key, Name = each.Key };
                Close(group, each.Value, period, figures);
            }
            foreach (Sum group in groups.Values) Pad(group, period);
            if (any) Close(world, all, period, figures);
            Pad(world, period);
            // The loans' hardship (LivingEconomy.Hardship): 1 until the town has two quadrums measured.
            foreach (Town town in towns)
            {
                if (town.Hardship.Count > period) continue;
                EconomyVerdict faction = groups.TryGetValue(town.Group, out Sum? group) ? group.Place.run.Verdict : EconomyVerdict.Normal;
                town.Hardship.Add(town.Place.outputs.Count >= 2 ? EconomyRule.Hardship(town.Place.Gap(figures), faction, figures) : 1.0);
            }
        }

        var result = new JsonObject
        {
            ["states"] = new JsonArray(Enum.GetNames<EconomyVerdict>().Select(static name => (JsonNode)name).ToArray()),
            ["causes"] = new JsonArray(Enum.GetNames<EconomyCause>().Select(static name => (JsonNode)name).ToArray()),
            ["figures"] = Object(Figures(figures)),
            ["defaults"] = Object(defaults),
            ["places"] = new JsonArray(towns.Select(static town => (JsonNode)new JsonObject
            {
                ["key"] = town.Key, ["values"] = Numbers(town.Values), ["trends"] = Numbers(town.Trends), ["states"] = Whole(town.States),
                ["causes"] = Whole(town.Causes), ["series"] = new JsonObject { ["hardship"] = Numbers(town.Hardship) },
            }).ToArray()),
            ["groups"] = new JsonArray(groups.Values.OrderBy(static group => group.Key, StringComparer.Ordinal).Select(static group => (JsonNode)new JsonObject
            {
                ["key"] = group.Key, ["name"] = group.Name, ["values"] = Numbers(group.Values), ["trends"] = Numbers(group.Trends), ["states"] = Whole(group.States),
            }).ToArray()),
            ["whole"] = new JsonObject { ["values"] = Numbers(world.Values), ["trends"] = Numbers(world.Trends), ["states"] = Whole(world.States) },
        };
        Console.Out.WriteLine(result.ToJsonString());
        return 0;
    }

    /// <summary>A faction's or the world's quadrum (LivingEconomy.Close, without its news).</summary>
    static void Close(Sum sum, double output, int period, EconomyFigures f)
    {
        Pad(sum, period - 1);
        sum.Place.Close(output, EconomyCause.None, f.historyQuadrums, f);
        sum.Values.Add(output);
        sum.Trends.Add(sum.Place.Trend(f));
        sum.States.Add((int)sum.Place.run.Verdict);
    }

    /// <summary>Fills a sum's series up to a period with "not measured", so every series is as long as the periods.</summary>
    static void Pad(Sum sum, int period)
    {
        while (sum.Values.Count <= period)
        {
            sum.Values.Add(double.NaN);
            sum.Trends.Add(double.NaN);
            sum.States.Add(-1);
        }
    }

    /// <summary>A measure's value in a period: a list gives one a period, a number stands for every period, and a missing one is the fallback.</summary>
    static double At(Town town, string measure, int period, double fallback)
    {
        JsonNode? node = town.Measures[measure];
        if (node is JsonArray list) return period < list.Count && list[period] is { } item ? item.GetValue<double>() : fallback;
        return node is JsonValue value ? value.GetValue<double>() : fallback;
    }

    /// <summary>Road events by period: each <c>{"period", "from", "to", "count"}</c>.</summary>
    static List<(string From, string To, int Count)>[] Events(JsonNode? node, int periods)
    {
        var events = Enumerable.Range(0, periods).Select(static _ => new List<(string, string, int)>()).ToArray();
        foreach (JsonNode? item in node?.AsArray() ?? new JsonArray())
        {
            if (item is not JsonObject each || (int?)each["period"] is not { } period || period < 0 || period >= periods) continue;
            events[period].Add(((string?)each["from"] ?? "", (string?)each["to"] ?? "", (int?)each["count"] ?? 1));
        }
        return events;
    }

    static List<KeyValuePair<string, double>> Figures(EconomyFigures figures) =>
        typeof(EconomyFigures).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(static field => field.MetadataToken)
            .Select(field => new KeyValuePair<string, double>(field.Name, Math.Round(Convert.ToDouble(field.GetValue(figures), CultureInfo.InvariantCulture), 6))).ToList();

    static JsonObject Object(List<KeyValuePair<string, double>> pairs)
    {
        var made = new JsonObject();
        foreach (KeyValuePair<string, double> pair in pairs) made[pair.Key] = pair.Value;
        return made;
    }

    static JsonArray Numbers(List<double> values) =>
        new(values.Select(static value => double.IsNaN(value) ? null : (JsonNode)Math.Round(value, 3)).ToArray());

    static JsonArray Whole(List<int> values) => new(values.Select(static value => value < 0 ? null : (JsonNode)value).ToArray());
}
