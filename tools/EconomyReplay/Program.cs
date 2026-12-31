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
/// <para>A town's own turn is the rule's (<see cref="EconomyPlace.Turn"/>), as the game runs it. What stays here is the order <c>LivingEconomy.Turn</c>
/// in the radio mod keeps around it (towns, then their spill, then factions, then the world), which reads the game's towns there and the
/// history here: a change to that order is made in both.</para>
/// <para>One known difference (Framework 0.635.0, WW2): the game adds an occupied town's output to its holder's faction; a save keeps no history of who held
/// what when, so here each town's group is its owner as saved.</para>
/// </summary>
public static class Program
{
    sealed class Town
    {
        public string Key = "", Name = "", Group = "";
        public int Id;
        public JsonObject Measures = new();
        public readonly EconomyPlace Place = new();
        public readonly List<double> Values = new(), Trends = new(), Hardship = new(), People = new(), Cover = new();
        public readonly List<int> States = new(), Causes = new();
        // World industry's figures a period (goodsMet, goodsFall, dealsBought, dealsSold), NaN where the town was not measured.
        public readonly Dictionary<string, List<double>> Industry = new();
        // Its shares (stock-market.md, sx-s1), and their price and payout a share each period.
        public readonly ShareListing Shares = new();
        public readonly List<double> SharePrice = new(), SharePayout = new();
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
        var industry = new IndustryReplay();
        defaults.AddRange(industry.Figures());
        var shares = new ShareFigures();
        defaults.AddRange(ShareSet(shares));
        foreach (KeyValuePair<string, JsonNode?> set in root?["figures"]?.AsObject() ?? new JsonObject())
        {
            if (set.Key.StartsWith(IndustryReplay.Prefix, StringComparison.Ordinal) && set.Value != null && industry.Set(set.Key, set.Value.GetValue<double>())) continue;
            if (set.Key.StartsWith(SharePrefix, StringComparison.Ordinal) && set.Value != null
                && typeof(ShareFigures).GetField(set.Key.Substring(SharePrefix.Length)) is { } own)
            {
                double asked = set.Value.GetValue<double>();
                own.SetValue(shares, own.FieldType == typeof(int) ? (object)(int)Math.Round(asked) : (float)asked);
                continue;
            }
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
        bool industryOn = industry.Read(inputs);
        var groups = new Dictionary<string, Sum>();
        var world = new Sum { Key = "w", Name = "" };
        var arrivals = Events(inputs["arrivals"], periods);
        var robberies = Events(inputs["robberies"], periods);
        var insurance = new List<InsuranceTurn>();

        for (int period = 0; period < periods; period++)
        {
            // What the quadrum gathered: the measures handed in, and the arrivals and robberies on its roads (LivingEconomy.Sample, Arrived, Robbed).
            foreach (Town town in towns)
            {
                EconomyQuadrum q = town.Place.now;
                // Daily temperatures where the history has them: each day through the rule's own Day, frost and all (LivingEconomy.Sample); else the
                // quadrum's growth sums, which know no frost.
                if (town.Measures["daily"] is JsonArray daily && period < daily.Count && daily[period] is JsonArray days)
                    foreach (JsonNode? day in days)
                    {
                        if (day is JsonArray pair && pair.Count >= 2) q.Day(pair[0]!.GetValue<float>(), pair[1]!.GetValue<float>(), figures);
                    }
                else
                {
                    q.realGrowth = At(town, "realGrowth", period, 0);
                    q.ordinaryGrowth = At(town, "ordinaryGrowth", period, 0);
                    q.days = (int)At(town, "days", period, 0);
                }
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

            // The quadrum's turn, in LivingEconomy.Turn's order.
            var spill = new Dictionary<int, double>();
            var sums = new Dictionary<string, double>();
            double all = 0, hard = 0, good = 0;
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
                // Its people as the history gave them, less those who left and with those it hosts (PL1 to PL3, LivingEconomy.PeopleMove).
                double output = place.Turn(PeopleLeavingRule.People(place, (int)At(town, "people", period, figures.peopleUnknown)), figures, spill, Season(inputs, period));
                sums[town.Group] = (sums.TryGetValue(town.Group, out double sum) ? sum : 0) + output;
                all += output;
                if (place.run.Verdict == EconomyVerdict.Recession) hard += output;
                else if (place.run.Verdict == EconomyVerdict.Boom) good += output;
                any = true;
                town.Values.Add(output);
                town.Trends.Add(place.Trend(figures));
                town.States.Add((int)place.run.Verdict);
                town.Causes.Add((int)place.causes[place.causes.Count - 1]);
            }
            foreach (KeyValuePair<int, double> each in spill) towns[each.Key].Place.now.spill += each.Value;
            Insure(towns, groups, period, figures, insurance);
            Move(towns, period, figures);
            if (industryOn) Industry(industry, towns, period, figures);
            Share(towns, period, figures, shares);
            foreach (KeyValuePair<string, double> each in sums)
            {
                if (!groups.TryGetValue(each.Key, out Sum? group)) groups[each.Key] = group = new Sum { Key = each.Key, Name = each.Key };
                Close(group, each.Value, period, figures);
            }
            foreach (Sum group in groups.Values) Pad(group, period);
            if (any) Close(world, all, period, figures, all > 0 ? hard / all : 0, all > 0 ? good / all : 0);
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
            ["figures"] = Object(Figures(figures).Concat(industry.Figures()).Concat(ShareSet(shares)).ToList()),
            ["defaults"] = Object(defaults),
            ["places"] = new JsonArray(towns.Select(static town => (JsonNode)new JsonObject
            {
                ["key"] = town.Key, ["values"] = Numbers(town.Values), ["trends"] = Numbers(town.Trends), ["states"] = Whole(town.States),
                ["causes"] = Whole(town.Causes), ["series"] = Series(town),
                ["insurance"] = new JsonObject { ["insured"] = town.Place.insured, ["paidIn"] = Math.Round(town.Place.paidIn, 1), ["paidOut"] = Math.Round(town.Place.paidOut, 1) },
            }).ToArray()),
            ["groups"] = new JsonArray(groups.Values.OrderBy(static group => group.Key, StringComparer.Ordinal).Select(static group => (JsonNode)new JsonObject
            {
                ["key"] = group.Key, ["name"] = group.Name, ["values"] = Numbers(group.Values), ["trends"] = Numbers(group.Trends), ["states"] = Whole(group.States),
            }).ToArray()),
            ["whole"] = new JsonObject { ["values"] = Numbers(world.Values), ["trends"] = Numbers(world.Trends), ["states"] = Whole(world.States) },
            // Crop insurance (CI1 to CI5): every pool's quadrum summed, so a sweep can be held to "no value from nothing".
            ["industry"] = industryOn ? industry.Summary() : null,
            ["insurance"] = new JsonObject
            {
                ["premiums"] = Numbers(insurance.Select(static turn => turn.Premiums).ToList()), ["claims"] = Numbers(insurance.Select(static turn => turn.Claims).ToList()),
                ["paid"] = Numbers(insurance.Select(static turn => turn.Paid).ToList()),
                ["returned"] = Math.Round(insurance.Sum(static turn => turn.Returned), 1),
                ["paidIn"] = Math.Round(towns.Sum(static town => town.Place.paidIn), 1), ["paidOut"] = Math.Round(towns.Sum(static town => town.Place.paidOut), 1),
                ["reserve"] = Math.Round(groups.Values.Sum(static group => group.Place.reserve), 1),
                ["insured"] = towns.Count(static town => town.Place.insured),
                ["shortQuadrums"] = insurance.Count(static turn => turn.PaidShare < 1),
            },
        };
        Console.Out.WriteLine(result.ToJsonString());
        return 0;
    }

    /// <summary>
    /// People leaving hard times and coming back (LivingEconomy.PeopleMove), through the rule's own Leave, Return and Rebase. The history keeps no town's place,
    /// so a town's leavers go to every town of its faction in better times alike, not the nearest three by nearness, and none to the colony.
    /// <summary>World industry's pass after the quadrum's turn (Framework 0.772.0), for every town measured this quadrum; its figures go in each town's
    /// series. Since slice 2's piece 6 (Framework 0.783.0) what its deals did to each town is felt in its next output, through the rule's own
    /// <see cref="IndustryTownFelt.ApplyTo"/>, as WorldIndustry's step 4 does in the game; <c>industry.feel=0</c> leaves it out.</summary>
    static void Industry(IndustryReplay industry, List<Town> towns, int period, EconomyFigures f)
    {
        var measured = towns.Where(town => town.Values.Count > period && !double.IsNaN(town.Values[period]))
            .Select(town => (town.Key, town.Place.Output, PeopleLeavingRule.People(town.Place, (int)At(town, "people", period, f.peopleUnknown)))).ToList();
        var verdicts = towns.ToDictionary(static town => town.Key, static town => town.Place.run.Verdict);
        var answer = industry.Turn(period, measured, f, out var felt, verdicts);
        var byKey = towns.ToDictionary(static town => town.Key);
        int? IdOf(string key) => byKey.TryGetValue(key, out Town? other) ? other.Id : null;
        foreach (var each in felt)
            if (byKey.TryGetValue(each.Key, out Town? town)) each.Value.ApplyTo(town.Place, IdOf);
        foreach (Town town in towns)
        {
            bool has = answer.TryGetValue(town.Key, out var each);
            Add(town, "goodsMet", has ? each.Met : double.NaN);
            Add(town, "goodsFall", has ? each.Fall : double.NaN);
            Add(town, "dealsBought", has ? each.Buys : double.NaN);
            Add(town, "dealsSold", has ? each.Sells : double.NaN);
        }
    }

    const string SharePrefix = "shares.";

    /// <summary>The share market's figures, named with <see cref="SharePrefix"/> before them (<c>--set shares.livingShare=0.7</c>).</summary>
    static List<KeyValuePair<string, double>> ShareSet(ShareFigures f) =>
        typeof(ShareFigures).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(static field => field.MetadataToken)
            .Select(field => new KeyValuePair<string, double>(SharePrefix + field.Name, Math.Round(Convert.ToDouble(field.GetValue(f), CultureInfo.InvariantCulture), 6))).ToList();

    /// <summary>The share market's turn at the quadrum's end (Market.Turn), through the rule's own <see cref="ShareListing.Turn"/>: what each measured town
    /// had left over, its price, and what one share was paid. Public news between turns is not replayed: each price here is the one the turn wrote.</summary>
    static void Share(List<Town> towns, int period, EconomyFigures economy, ShareFigures f)
    {
        foreach (Town town in towns)
        {
            if (town.Values.Count <= period || double.IsNaN(town.Values[period]))
            {
                town.SharePrice.Add(double.NaN);
                town.SharePayout.Add(double.NaN);
                continue;
            }
            town.Shares.Turn(town.Place.Output, town.Place.Trend(economy), town.Causes[period], f);
            town.SharePrice.Add(town.Shares.Last);
            town.SharePayout.Add(ShareRule.Payout(1, town.Shares.Leftover, town.Shares.shares));
        }
    }

    static void Add(Town town, string name, double value)
    {
        if (!town.Industry.TryGetValue(name, out List<double>? list)) town.Industry[name] = list = new List<double>();
        list.Add(value);
    }

    /// <summary>A town's series: the economy's, and world industry's where it ran.</summary>
    static JsonObject Series(Town town)
    {
        var series = new JsonObject { ["hardship"] = Numbers(town.Hardship), ["people"] = Numbers(town.People), ["cover"] = Numbers(town.Cover),
            ["sharePrice"] = Numbers(town.SharePrice), ["sharePayout"] = Numbers(town.SharePayout) };
        foreach (var pair in town.Industry) series[pair.Key] = Numbers(pair.Value);
        return series;
    }

    /// </summary>
    static void Move(List<Town> towns, int period, EconomyFigures f)
    {
        var places = towns.ToDictionary(static town => town.Id, static town => town.Place);
        int Born(Town town) => (int)At(town, "people", period, f.peopleUnknown);
        var before = towns.ToDictionary(static town => town.Id, town => PeopleLeavingRule.People(town.Place, Born(town)));
        foreach (Town town in towns.Where(static town => town.Place.run.Verdict == EconomyVerdict.Recession && town.Place.outputs.Count > 0))
        {
            var to = towns.Where(other => other != town && other.Group == town.Group && other.Place.outputs.Count > 0 && other.Place.run.Verdict != EconomyVerdict.Recession)
                .Select(static other => new LeavingDestination(other.Id, 1)).ToList();
            PeopleLeavingRule.Leave(town.Id, town.Place, Born(town), to, places, f);
        }
        foreach (Town town in towns) PeopleLeavingRule.Return(town.Id, town.Place, places, f);
        foreach (Town town in towns)
        {
            int after = PeopleLeavingRule.People(town.Place, Born(town));
            PeopleLeavingRule.Rebase(town.Place, before[town.Id], after);
            town.People.Add(town.Place.outputs.Count > 0 ? after : double.NaN);
        }
    }

    /// <summary>
    /// The towns' crop insurance (LivingEconomy.Insure, CI5), through the rule's own <see cref="InsuranceRule.Towns"/>: each town measured this quadrum,
    /// its people as founded, insured in its group's pool. The pools are the groups' places, made here when a group has none yet. A period's pools are
    /// summed into one turn.
    /// </summary>
    static void Insure(List<Town> towns, Dictionary<string, Sum> groups, int period, EconomyFigures f, List<InsuranceTurn> turns)
    {
        var measured = towns.Where(static town => town.Place.outputs.Count > 0 && town.States.Count > 0 && town.States[^1] >= 0)
            .Select(town => new InsuredTown(town.Place, PeopleLeavingRule.People(town.Place, (int)At(town, "people", period, f.peopleUnknown)), town.Group)).ToList();
        EconomyPlace Pool(string key)
        {
            if (!groups.TryGetValue(key, out Sum? group)) groups[key] = group = new Sum { Key = key, Name = key };
            return group.Place;
        }
        Dictionary<string, InsuranceTurn> pools = InsuranceRule.Towns(measured, Pool, f);
        turns.Add(new InsuranceTurn(pools.Values.Sum(static t => t.Premiums), pools.Values.Sum(static t => t.Claims), pools.Values.Sum(static t => t.Paid),
            pools.Count == 0 ? 1 : pools.Values.Min(static t => t.PaidShare), pools.Values.Sum(static t => t.Returned)));
        foreach (Town town in towns) town.Cover.Add(town.Place.outputs.Count > 0 ? town.Place.now.cover : double.NaN);
    }

    /// <summary>A faction's or the world's quadrum (LivingEconomy.Close, without its news); the world's by breadth too, given its shares.</summary>
    static void Close(Sum sum, double output, int period, EconomyFigures f, double hard = -1, double good = -1)
    {
        Pad(sum, period - 1);
        if (hard >= 0) sum.Place.CloseWorld(output, hard, good, f.historyQuadrums, f);
        else sum.Place.Close(output, EconomyCause.None, f.historyQuadrums, f);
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

    /// <summary>Which quadrum of the year a period is (0 to 3), from the history's <c>seasons</c>; -1 where it has none.</summary>
    static int Season(JsonNode? inputs, int period) =>
        inputs?["seasons"] is JsonArray seasons && period < seasons.Count && seasons[period] is { } item ? item.GetValue<int>() : -1;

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
