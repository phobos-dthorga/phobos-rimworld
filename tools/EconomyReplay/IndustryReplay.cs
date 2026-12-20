using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// World industry's watch-only pass in the replay (Framework 0.772.0; docs/development/world-industry.md, "Replayed before it ships"): after each quadrum's
/// turn, the same <see cref="IndustryWorld"/> the game runs (Signals and Society's <c>WorldIndustry</c>), over the towns' outputs and people as the replay
/// made them. What the history cannot hold is said in its notes: the ground (every town's counts as neutral), relations (all at peace), and town sizes.
/// <para>Its figures are the town sums' (<see cref="GoodsTownFigures"/>), the deals' (<see cref="IndustryDealFigures"/>) and carriage's, set by name with
/// <see cref="Prefix"/> before it (<c>--set industry.partnerTiles=40</c>), so none can be taken for a living-economy figure.</para>
/// </summary>
sealed class IndustryReplay
{
    public const string Prefix = "industry.";

    readonly GoodsTownFigures town = new();
    readonly IndustryDealFigures deals = new();
    readonly Switches switches = new();

    /// <summary>The replay's own switches, set by name as the figures are: <c>industry.feel=0</c> replays without slice 2's piece 6 (deals felt in
    /// fortunes), the run its pass is held against; 1 with it whole; 2 with the goods felt but no spill along deals; 3 with the spill along deals alone.</summary>
    sealed class Switches
    {
        public int feel = 1;
        /// <summary>Slice 2, pieces 4 and 5: the living region's reach from a home, and the longest trip by road, in tiles (the rules Def's
        /// <c>groundTrafficRegionTiles</c> and <c>groundTrafficTripTiles</c>).</summary>
        public double regionTiles = 30, tripTiles = 25;
    }

    /// <summary>The player's homes, in tiles as the towns are (slice 2, pieces 4 and 5); none where the history has none, and nothing is near.</summary>
    readonly List<(double X, double Y, double Z)> homes = new();

    /// <summary>
    /// Slice 2, piece 4 (IN19) each period: the pairs of towns near a home with a deal between them that a party could carry (both towns within the
    /// region's reach of a home, the trip within the longest by road); a deal load's worth in silver, the mean over those pairs; and how many in a
    /// thousand are held to the most a party carries. Set against the old flat 150 silver an arrival counted.
    /// </summary>
    public readonly List<int> NearPairs = new(), LoadsAtMostPerThousand = new();
    public readonly List<double> LoadSilver = new();

    /// <summary>Deals felt in towns' fortunes (slice 2, piece 6) each period: how many towns felt a lack and plenty, and the silver of each, summed.</summary>
    public readonly List<int> FeltShort = new(), FeltPlenty = new();
    public readonly List<double> FeltShortSilver = new(), FeltPlentySilver = new();
    readonly IndustryWorld world = new();
    readonly List<GoodsFamilyFigures> families = new();
    readonly Dictionary<string, double> worth = new(StringComparer.Ordinal);
    readonly Dictionary<string, (string Faction, double X, double Y, double Z, int Place, int Tech)> places = new(StringComparer.Ordinal);
    double[] neutral = Array.Empty<double>();

    /// <summary>What each period's pass did, for the answer.</summary>
    public readonly List<int> Deals = new(), Made = new(), Expired = new(), PassedOn = new(), Unpriced = new(), Partners = new();
    /// <summary>
    /// The price table each period (slice 2, piece 1, Framework 0.779.0), at the ordinary span: in a thousand town-and-family pairs, how many sit within a
    /// hundredth of the span's ends; and the mean distance of a factor from 1, in thousandths. The plan's pass: fewer than 100 at an end in ordinary times,
    /// and nothing moved in the first period.
    /// </summary>
    public readonly List<int> PricesAtEnds = new(), PricesFromOne = new();
    public readonly Dictionary<string, List<int>> Broken = Enum.GetNames<DealBreak>().ToDictionary(static name => name, static _ => new List<int>());

    /// <summary>Each figure by its name as set: the object holding it, and its field.</summary>
    IEnumerable<(string Name, object Owner, FieldInfo Field)> Fields() =>
        Of(town).Concat(Of(deals)).Concat(Of(deals.carriage)).Concat(Of(deals.manifest)).Concat(Of(switches));

    static IEnumerable<(string, object, FieldInfo)> Of(object owner) => owner.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)
        .Where(static f => f.FieldType == typeof(double) || f.FieldType == typeof(int)).OrderBy(static f => f.MetadataToken)
        .Select(f => (Prefix + char.ToLowerInvariant(f.Name[0]) + f.Name.Substring(1), owner, f));

    public List<KeyValuePair<string, double>> Figures() =>
        Fields().Where(static f => f.Field.Name != nameof(IndustryDealFigures.seed))
            .Select(f => KeyValuePair.Create(f.Name, Convert.ToDouble(f.Field.GetValue(f.Owner)))).ToList();

    /// <summary>Sets a figure by its name; false for a name it does not have.</summary>
    public bool Set(string name, double value)
    {
        foreach (var (each, owner, field) in Fields())
        {
            if (each != name) continue;
            field.SetValue(owner, field.FieldType == typeof(int) ? (int)Math.Round(value) : (object)value);
            return true;
        }
        return false;
    }

    /// <summary>The history's industry: its families, each family's worth a kilogram, and each town's place, faction, size and tech; none, no pass.</summary>
    public bool Read(JsonObject inputs)
    {
        if (inputs["industry"] is not JsonObject given) return false;
        foreach (JsonNode? node in given["families"]?.AsArray() ?? new JsonArray())
        {
            if (node is not JsonObject f) continue;
            families.Add(new GoodsFamilyFigures
            {
                Key = (string?)f["key"] ?? "", MakeShare = (double?)f["makeShare"] ?? 0, NeedShare = (double?)f["needShare"] ?? 0,
                LeastPlace = (int?)f["leastPlace"] ?? 0, LeastTech = (int?)f["leastTech"] ?? 0,
                GroundYields = f["groundYields"]?.AsArray().Select(static y => (string?)y ?? "").Where(static y => y.Length > 0).ToList() ?? new List<string>(),
            });
        }
        foreach (var pair in given["worthPerKg"]?.AsObject() ?? new JsonObject())
            if (pair.Value != null) worth[pair.Key] = pair.Value.GetValue<double>();
        foreach (var pair in given["towns"]?.AsObject() ?? new JsonObject())
        {
            if (pair.Value is not JsonObject t || t["centre"] is not JsonArray c || c.Count < 3) continue;
            places[pair.Key] = ((string?)t["faction"] ?? "", c[0]!.GetValue<double>(), c[1]!.GetValue<double>(), c[2]!.GetValue<double>(),
                (int?)t["place"] ?? 1, (int?)t["tech"] ?? 4);
        }
        foreach (JsonNode? node in given["homes"]?.AsArray() ?? new JsonArray())
            if (node is JsonArray c && c.Count >= 3) homes.Add((c[0]!.GetValue<double>(), c[1]!.GetValue<double>(), c[2]!.GetValue<double>()));
        // The replay has no ground sheets: every family's ground factor is 1, as for a family no ground feeds. Learning goes on as in the game.
        neutral = Enumerable.Repeat(1.0, families.Count).ToArray();
        return families.Count > 0;
    }

    /// <summary>
    /// One quadrum's pass, all four steps at once (the game spreads them over four hours): the towns measured this quadrum, by key, with their output and
    /// people. Answers each town's series figures: its share met weighed by need, its largest fall from the usual, and the deals it buys and sells by.
    /// </summary>
    public Dictionary<string, (double Met, double Fall, int Buys, int Sells)> Turn(int period, IEnumerable<(string Key, double Output, int People)> measured,
        EconomyFigures economy) => Turn(period, measured, economy, out _);

    /// <summary>As the other <c>Turn</c>, with what the deals did to each town's fortunes (slice 2, piece 6), none with the switch <c>industry.feel</c> off.</summary>
    public Dictionary<string, (double Met, double Fall, int Buys, int Sells)> Turn(int period, IEnumerable<(string Key, double Output, int People)> measured,
        EconomyFigures economy, out Dictionary<string, IndustryTownFelt> felt)
    {
        var facts = new List<IndustryTownFacts>();
        foreach (var (key, output, people) in measured)
        {
            if (!places.TryGetValue(key, out var at)) continue;
            facts.Add(new IndustryTownFacts
            {
                Key = key, Faction = at.Faction, X = at.X, Y = at.Y, Z = at.Z, Output = output, People = people, Place = at.Place, Tech = at.Tech, Ground = neutral,
            });
        }
        world.SumTowns(facts, families, worth, period, town);
        world.UpdatePartners(static (a, b) => false, null, 0, deals);
        IndustrySettled settled = world.Settle(worth, period, deals);
        IndustryDelivered delivered = world.Deliver(static (a, b) => false, null, period, economy, deals);
        GoodsPriceSpan span = GoodsPriceRule.Span(GoodsPriceStrength.Ordinary);
        world.UpdatePrices(families, span);
        double[] all = world.Sums.Keys.SelectMany(key => world.Prices.Of(key) ?? Array.Empty<double>()).ToArray();
        // Within a hundredth of an end: where a factor's target sits at the end and it has had time to get there.
        int ends = all.Count(f => f <= 1.0 - span.Down * 0.99 || f >= 1.0 + span.Up * 0.99);
        PricesAtEnds.Add(all.Length == 0 ? 0 : (int)Math.Round(1000.0 * ends / all.Length));
        PricesFromOne.Add(all.Length == 0 ? 0 : (int)Math.Round(1000.0 * all.Average(f => Math.Abs(f - 1.0))));
        Partners.Add(facts.Count == 0 ? 0 : (int)Math.Round(facts.Average(f => world.Partners.Of(f.Key).Count)));
        Loads();
        Deals.Add(world.Deals.Deals.Count);
        Made.Add(settled.made.Count);
        Expired.Add(settled.expired.Count);
        PassedOn.Add(delivered.passedOn.Count);
        Unpriced.Add(settled.unpriced.Count);
        foreach (var each in Broken) each.Value.Add(delivered.broken.Count(b => b.Reason.ToString() == each.Key));
        // Piece 6, as WorldIndustry's step 4 runs it after the deliveries.
        felt = switches.feel != 0 ? world.Felt(families, worth, town) : new Dictionary<string, IndustryTownFelt>();
        // The two halves apart, to tell which moves the world: 2 the goods felt alone, 3 the spill along deals alone.
        foreach (IndustryTownFelt each in felt.Values)
            if (switches.feel == 2) each.Partners.Clear();
            else if (switches.feel == 3) each.Silver = 0;
        FeltShort.Add(felt.Values.Count(static t => t.Silver < 0));
        FeltPlenty.Add(felt.Values.Count(static t => t.Silver > 0));
        FeltShortSilver.Add(felt.Values.Where(static t => t.Silver < 0).Sum(static t => -t.Silver));
        FeltPlentySilver.Add(felt.Values.Where(static t => t.Silver > 0).Sum(static t => t.Silver));

        var buys = world.Deals.Deals.GroupBy(static d => d.buyer).ToDictionary(static g => g.Key, static g => g.Count());
        var sells = world.Deals.Deals.GroupBy(static d => d.seller).ToDictionary(static g => g.Key, static g => g.Count());
        var answer = new Dictionary<string, (double, double, int, int)>(StringComparer.Ordinal);
        foreach (var pair in world.Sums)
        {
            IndustryTownSums s = pair.Value;
            double need = s.Needs.Sum();
            double met = need <= 0 ? 1.0 : s.Needs.Select((n, i) => n * s.Met[i]).Sum() / need;
            double fall = s.Change.Length == 0 ? 0.0 : Math.Max(0.0, -s.Change.Min());
            answer[pair.Key] = (met, fall, buys.TryGetValue(pair.Key, out int b) ? b : 0, sells.TryGetValue(pair.Key, out int c) ? c : 0);
        }
        return answer;
    }

    /// <summary>Whether a town lies within the region's reach of a home.</summary>
    bool NearHome(string key) => places.TryGetValue(key, out var at)
        && homes.Exists(h => Math.Sqrt((at.X - h.X) * (at.X - h.X) + (at.Y - h.Y) * (at.Y - h.Y) + (at.Z - h.Z) * (at.Z - h.Z)) <= switches.regionTiles);

    /// <summary>The deals near a home a party could carry, by seller and buyer (slice 2, pieces 4 and 5).</summary>
    List<List<IndustryDeal>> NearDeals() => world.Deals.Deals.Where(d => d.tiles <= switches.tripTiles && NearHome(d.seller) && NearHome(d.buyer))
        .GroupBy(static d => (d.seller, d.buyer)).Select(static g => g.ToList()).ToList();

    /// <summary>Piece 4's figures for the period: what a deal's load near home is worth (<see cref="GoodsManifestRule.FromDeal"/>).</summary>
    void Loads()
    {
        List<GoodsManifest> loads = NearDeals().Select(pair => GoodsManifestRule.FromDeal(pair, deals.manifest)).ToList();
        NearPairs.Add(loads.Count);
        LoadSilver.Add(loads.Count == 0 ? 0.0 : loads.Average(static l => l.Silver));
        LoadsAtMostPerThousand.Add(loads.Count == 0 ? 0 : (int)Math.Round(1000.0 * loads.Count(l => l.Silver >= deals.manifest.mostSilver - 1e-6
            || l.Kilograms >= deals.manifest.mostKilograms - 1e-6) / loads.Count));
    }

    static JsonArray Counts(List<int> values) => new(values.Select(static v => (JsonNode)v).ToArray());

    /// <summary>The pass over the whole history, for the answer's "industry" block.</summary>
    public JsonObject Summary() => new()
    {
        ["families"] = families.Count,
        ["priced"] = families.Count(f => worth.ContainsKey(f.Key)),
        ["towns"] = places.Count,
        ["partners"] = Counts(Partners), ["deals"] = Counts(Deals), ["made"] = Counts(Made), ["expired"] = Counts(Expired),
        ["passedOn"] = Counts(PassedOn), ["unpriced"] = Counts(Unpriced),
        ["pricesAtEndsPerThousand"] = Counts(PricesAtEnds), ["pricesFromOnePerThousand"] = Counts(PricesFromOne),
        ["feltShort"] = Counts(FeltShort), ["feltPlenty"] = Counts(FeltPlenty),
        ["feltShortSilver"] = new JsonArray(FeltShortSilver.Select(static v => (JsonNode)Math.Round(v, 1)).ToArray()),
        ["feltPlentySilver"] = new JsonArray(FeltPlentySilver.Select(static v => (JsonNode)Math.Round(v, 1)).ToArray()),
        ["broken"] = new JsonObject(Broken.Select(pair => KeyValuePair.Create(pair.Key, (JsonNode?)Counts(pair.Value)))),
        ["homes"] = homes.Count,
        ["nearPairs"] = Counts(NearPairs), ["loadSilver"] = new JsonArray(LoadSilver.Select(static v => (JsonNode)Math.Round(v, 1)).ToArray()),
        ["loadsAtMostPerThousand"] = Counts(LoadsAtMostPerThousand),
    };
}
