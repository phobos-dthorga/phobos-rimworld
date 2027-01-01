using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;
using Phobos.Industry.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// The colony's own halls in the replay (D'thorga Industry 0.25.2; docs/development/world/world-industry.md, IN38, IN62, IN64; slice wi-s5.1): first <b>what the towns near a home could take</b>, what each
/// lacks once its own deals are settled, then so many halls beside that home that buy, make and sell each quadrum, through the same <see cref="OwnHallRule"/> the game runs.
/// <para>Each good is its family here, by the kilogram. What the history cannot hold is said in its notes: every town counts as friendly, every way as overland, and the food of those who work there is left out, as
/// they would eat at home too.</para>
/// </summary>
sealed class OwnHallsReplay
{
    public readonly OwnHallFigures Figures = new();
    public readonly Playing Play = new();

    public sealed class Playing
    {
        /// <summary>How many halls; 0 only measures the towns.</summary>
        public int halls = 0;
        /// <summary>The colony's own in each and their skill, and the hired hands.</summary>
        public int people = 4, skill = 8, hired = 4;
        /// <summary>How many times a hall of those people's makes: 1 for a hall, more for works copied from a pilot plant (docs/development/world/scale-up.md, HM455), whose people are then those it wants.</summary>
        public double times = 1.0;
        /// <summary>The setting "How well your own halls pay", 1 as designed.</summary>
        public double pays = 1.0;
        /// <summary>1: what goods are made from is bought from towns with some to spare, and only the rest brought from home; 0: all of it is brought from home. What is brought counts at its worth.</summary>
        public int buys = 1;
        /// <summary>The quadrum they open in, once the world has settled.</summary>
        public int from = 8;
        /// <summary>A shop's silver in a quadrum: the game gives an outlander or tribal town 800 to 3,000 for 30 days [the trader kinds' Defs, as patched on the owner's list, 28 Dec 2026].</summary>
        public double shopSilver = 950;
        public int days = 15;
        /// <summary>What an outpost's farm gives a person in a year, in silver, which a hall should not pass by much (IN38): 1,800 rice at 1.1 silver from two growers.</summary>
        public double yardstick = 990;
    }

    sealed class Hall
    {
        public HallKindFigures Kind = null!;
        public double Begun, Kilograms;
    }

    readonly List<Hall> halls = new();
    readonly List<double> near = new(), made = new(), sold = new(), paid = new(), wages = new(), kept = new(), worked = new();
    readonly Dictionary<string, double> lackSum = new(StringComparer.Ordinal), lackLeast = new(StringComparer.Ordinal);
    readonly Dictionary<(string, string), (double, double)> traded = new();
    int measured, townsNear;
    double bought;

    /// <summary>What the halls took and brought last quadrum, for the towns' prices, as the colony's own trade book gives it.</summary>
    public IReadOnlyDictionary<(string Town, string Family), (double Took, double Gave)>? Traded => traded.Count == 0 ? null : traded;

    public void After(int period, IndustryWorld world, IReadOnlyList<(double X, double Y, double Z)> homes, IReadOnlyList<HallKindFigures> kinds, IReadOnlyList<GoodsFamilyFigures> families,
        IReadOnlyDictionary<string, double> worth, IndustryDealFigures deals)
    {
        traded.Clear();
        if (homes.Count == 0) return;
        (double x, double y, double z) = homes[0];
        var market = new HallMarket(world, worth, deals);
        var towns = world.Towns.Where(static town => !town.fallen).Select(town => (Key: town.key, Tiles: Math.Sqrt((town.x - x) * (town.x - x) + (town.y - y) * (town.y - y) + (town.z - z) * (town.z - z))))
            .Where(town => town.Tiles <= deals.partnerTiles).OrderBy(static town => town.Tiles).ToList();
        townsNear = towns.Count;
        var index = families.Select(static (family, i) => (family.Key, i)).ToDictionary(static one => one.Key, static one => one.i, StringComparer.Ordinal);
        var silver = towns.ToDictionary(static town => town.Key, _ => Play.shopSilver, StringComparer.Ordinal);
        double Carriage(double tiles) => CarriageRule.PerKilogram(tiles, CarriageWay.Overland, deals.carriage);
        List<HallTown> Buyers(string family) => towns.Select(town => new HallTown(town.Key, world.Prices.Factor(town.Key, index[family]), Carriage(town.Tiles),
            Math.Max(0.0, market.Lack(town.Key, family) - (traded.TryGetValue((town.Key, family), out var had) ? had.Item2 : 0.0)), silver[town.Key])).ToList();
        // What could be sold of a family near here, were there enough of it: the silver its makers would be paid, carriage off.
        double Takes(string family) => worth.TryGetValue(family, out double w) && w > 0.0 ? OwnHallRule.Sell(int.MaxValue / 4, w, 1.0, 0.0, Buyers(family), Figures).Sum(static deal => deal.Silver - deal.Carriage) : 0.0;
        double all = 0.0;
        foreach (GoodsFamilyFigures family in families)
        {
            double takes = Takes(family.Key);
            lackSum[family.Key] = (lackSum.TryGetValue(family.Key, out double before) ? before : 0.0) + takes;
            if (period >= Play.from) lackLeast[family.Key] = Math.Min(lackLeast.TryGetValue(family.Key, out double least) ? least : double.PositiveInfinity, takes);
            all += takes;
        }
        measured++;
        near.Add(all);
        if (Play.halls <= 0 || period < Play.from) return;
        double day = OwnHallRule.DayWorth(Enumerable.Repeat((double)Play.skill, Play.people), Array.Empty<double>(), Play.hired, Figures, Play.pays) * Play.times;
        if (halls.Count == 0) Choose(kinds, Takes, day);
        double madeNow = 0, soldNow = 0, paidNow = 0, wagesNow = 0, busyNow = 0;
        foreach (Hall hall in halls)
        {
            double w = worth.TryGetValue(hall.Kind.Family, out double given) ? given : 0.0, share = hall.Kind.Row!.WorkShare;
            if (w <= 0.0) continue;
            // A batch is a kilogram. It makes what would sell this quadrum and no more, as the game's own "do until you have" bill does, so nothing piles up and no hand is paid to stand about.
            double each = w * share, could = day * Play.days;
            int room = Math.Max(0, OwnHallRule.Sell(int.MaxValue / 4, w, 1.0, w * (1.0 - share), Buyers(hall.Kind.Family), Figures).Sum(static deal => deal.Pieces) - (int)hall.Kilograms);
            HallMade did = OwnHallRule.Make(hall.Begun, could, each, room, room);
            double busy = Math.Clamp((did.Batches * each + did.Begun - hall.Begun) / could, 0.0, 1.0);
            hall.Begun = did.Begun;
            hall.Kilograms += did.Batches;
            madeNow += did.Batches * w;
            paidNow += Inputs(hall.Kind, did.Batches * w * (1.0 - share), towns, market, world, index, worth, Carriage, silver);
            busyNow += busy / halls.Count;
            wagesNow += busy * Play.hired * Figures.payPerDay * Play.days;
            foreach (HallDeal deal in OwnHallRule.Sell((int)hall.Kilograms, w, 1.0, w * (1.0 - share), Buyers(hall.Kind.Family), Figures))
            {
                hall.Kilograms -= deal.Pieces;
                soldNow += deal.Silver - deal.Carriage;
                silver[deal.Town] -= deal.Silver;
                Note(deal.Town, hall.Kind.Family, 0.0, deal.Pieces * w);
            }
        }
        made.Add(madeNow);
        sold.Add(soldNow);
        paid.Add(paidNow);
        wages.Add(wagesNow);
        worked.Add(busyNow);
        kept.Add(halls.Sum(hall => hall.Kilograms * (worth.TryGetValue(hall.Kind.Family, out double w) ? w : 0.0)));
    }

    /// <summary>What the goods for a quadrum's making cost: bought where a town has them to spare, where the run asks, and the rest brought from home at their worth.</summary>
    double Inputs(HallKindFigures kind, double silverNeeded, List<(string Key, double Tiles)> towns, HallMarket market, IndustryWorld world, Dictionary<string, int> index,
        IReadOnlyDictionary<string, double> worth, Func<double, double> carriage, Dictionary<string, double> silver)
    {
        double spent = silverNeeded;
        if (Play.buys == 0) return spent;
        foreach (KeyValuePair<string, double> input in kind.Row!.Shares)
        {
            if (!worth.TryGetValue(input.Key, out double w) || w <= 0.0 || input.Value <= 0.0) continue;
            foreach (HallDeal deal in OwnHallRule.Buy((int)(silverNeeded * input.Value / w), w, 1.0, double.PositiveInfinity, towns.Select(town => new HallTown(town.Key, world.Prices.Factor(town.Key, index[input.Key]), carriage(town.Tiles),
                Math.Max(0.0, market.Free(town.Key, input.Key) - (traded.TryGetValue((town.Key, input.Key), out var had) ? had.Item1 : 0.0)))), Figures))
            {
                spent += deal.Silver + deal.Carriage - deal.Pieces * w;
                bought += deal.Pieces * w;
                silver[deal.Town] += deal.Silver;
                Note(deal.Town, input.Key, deal.Pieces * w, 0.0);
            }
        }
        return spent;
    }

    void Note(string town, string family, double took, double gave)
    {
        (double Took, double Gave) had = traded.TryGetValue((town, family), out var before) ? before : default;
        traded[(town, family)] = (had.Took + took, had.Gave + gave);
    }

    /// <summary>Each hall goes where most is still wanted after the halls before it, as a player who reads the page would place them.</summary>
    void Choose(IReadOnlyList<HallKindFigures> kinds, Func<string, double> takes, double day)
    {
        List<HallKindFigures> able = kinds.Where(static kind => kind.CanWork).GroupBy(static kind => kind.Family).Select(static same => same.OrderByDescending(static kind => kind.Row!.WorkShare).First()).ToList();
        Dictionary<string, double> left = able.ToDictionary(static kind => kind.Family, kind => takes(kind.Family), StringComparer.Ordinal);
        for (int i = 0; i < Play.halls && able.Count > 0; i++)
        {
            HallKindFigures best = able.OrderByDescending(kind => Math.Min(left[kind.Family], day * Play.days / kind.Row!.WorkShare) * kind.Row!.WorkShare).ThenBy(static kind => kind.Key, StringComparer.Ordinal).First();
            halls.Add(new Hall { Kind = best });
            left[best.Family] -= day * Play.days / best.Row!.WorkShare;
        }
    }

    public JsonObject Summary()
    {
        static double Mean(List<double> values) => values.Count == 0 ? 0.0 : Math.Round(values.Average(), 1);
        static JsonArray Whole(List<double> values) => new(values.Select(static v => (JsonNode)Math.Round(v)).ToArray());
        double net = Mean(sold) - Mean(paid) - Mean(wages);
        int own = halls.Count * Play.people;
        return new JsonObject
        {
            ["townsNear"] = townsNear,
            ["takesPerQuadrum"] = new JsonObject(lackSum.OrderByDescending(static pair => pair.Value).Select(pair => KeyValuePair.Create(pair.Key, (JsonNode?)Math.Round(pair.Value / Math.Max(1, measured), 1)))),
            ["leastPerQuadrum"] = new JsonObject(lackLeast.OrderByDescending(static pair => pair.Value).Select(static pair => KeyValuePair.Create(pair.Key, (JsonNode?)Math.Round(pair.Value, 1)))),
            ["takesInAll"] = Whole(near),
            ["halls"] = halls.Count == 0 ? null : new JsonObject
            {
                ["kinds"] = new JsonArray(halls.Select(static hall => (JsonNode)hall.Kind.Key).ToArray()), ["people"] = own, ["hired"] = halls.Count * Play.hired,
                ["madePerQuadrum"] = Mean(made), ["soldPerQuadrum"] = Mean(sold), ["inputsPerQuadrum"] = Mean(paid), ["boughtFromTownsPerQuadrum"] = Math.Round(bought / Math.Max(1, paid.Count), 1), ["busyPerThousand"] = worked.Count == 0 ? 0 : Math.Round(1000.0 * worked.Average()), ["wagesPerQuadrum"] = Mean(wages), ["netPerQuadrum"] = Math.Round(net, 1),
                ["netPerPersonYear"] = own == 0 ? null : Math.Round(net * 4.0 / own, 1), ["yardstickPerPersonYear"] = Play.yardstick, ["storedAtEnd"] = kept.Count == 0 ? 0 : Math.Round(kept[^1], 1),
                ["sold"] = Whole(sold), ["made"] = Whole(made), ["inputs"] = Whole(paid),
            },
        };
    }
}
