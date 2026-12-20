using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much a party carries (world industry slice 2, piece 4, IN19). Every figure is the agent's proposal [A], for the owner to revise.
/// A walking caravan's pack animals carry a few hundred kilograms [A: about what three muffalo carry in the game], and an ordinary trip was counted at
/// 150 silver before (EC1's <see cref="EconomyFigures.arrivalSilver"/>), so a load is held to twice that.
/// </summary>
public sealed class GoodsManifestFigures
{
    /// <summary>How many trips carry one quadrum's delivery of a deal: a weekly run makes about two in a quadrum of fifteen days [A].</summary>
    public double tripsPerQuadrum = 2.0;
    /// <summary>The share of its town's spare a quadrum that a trip with no deal carries [A]: a town sends several.</summary>
    public double spareShare = 0.1;
    /// <summary>The most one party carries, in silver and in kilograms [A].</summary>
    public double mostSilver = 300.0, mostKilograms = 600.0;
    /// <summary>How far a party's load moves the counts of its trading stock, family by family (<see cref="GoodsManifestRule.StockWeights"/>) [A].</summary>
    public double leastStock = 0.5, mostStock = 2.0;
}

/// <summary>One family in a load: its worth in silver and its weight in kilograms.</summary>
public readonly record struct GoodsLoad(string Family, double Silver, double Kilograms);

/// <summary>
/// What a party carries, by family (IN19): worth and weight, one saved line. <see cref="ForDeal"/> says whether it is a deal's delivery, owed to the town it
/// goes to, so a load lost on the road is missing there (<see cref="GoodsManifestRule.Lost"/>); a load from a town's spare is owed to nobody.
/// </summary>
public sealed class GoodsManifest
{
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    const string DealWord = "deal", SpareWord = "spare";

    readonly List<GoodsLoad> loads;

    public GoodsManifest(bool forDeal, IEnumerable<GoodsLoad> loads)
    {
        ForDeal = forDeal;
        this.loads = loads.Where(static l => l.Silver > 0.0 && l.Kilograms > 0.0 && l.Family.Length > 0)
            .GroupBy(static l => l.Family, StringComparer.Ordinal)
            .Select(static g => new GoodsLoad(g.Key, g.Sum(static l => l.Silver), g.Sum(static l => l.Kilograms)))
            .OrderBy(static l => l.Family, StringComparer.Ordinal).ToList();
    }

    public bool ForDeal { get; }
    public IReadOnlyList<GoodsLoad> Loads => loads;
    public double Silver => loads.Sum(static l => l.Silver);
    public double Kilograms => loads.Sum(static l => l.Kilograms);
    /// <summary>Less than a silver's worth: no load at all.</summary>
    public bool Empty => Silver < 1.0;

    /// <summary>One readable line: "deal;Metals=120.5:40;Food=30:25", figures invariant. Family keys hold no ';', '=' or ':' (they are Def names).</summary>
    public string ToLine() => string.Join(";", new[] { ForDeal ? DealWord : SpareWord }.Concat(loads.Select(static l =>
        l.Family + "=" + l.Silver.ToString("R", Invariant) + ":" + l.Kilograms.ToString("R", Invariant))));

    /// <summary>Back from a saved line; null for an empty or unreadable one (a party from an older save, which counts the old 150 silver). A damaged part
    /// costs only itself.</summary>
    public static GoodsManifest? FromLine(string? line)
    {
        if (string.IsNullOrEmpty(line)) return null;
        string[] parts = line!.Split(';');
        if (parts[0] != DealWord && parts[0] != SpareWord) return null;
        var loads = new List<GoodsLoad>();
        for (int i = 1; i < parts.Length; i++)
        {
            int eq = parts[i].IndexOf('='), colon = parts[i].LastIndexOf(':');
            if (eq <= 0 || colon <= eq) continue;
            if (!Number(parts[i].Substring(eq + 1, colon - eq - 1), out double silver) || !Number(parts[i].Substring(colon + 1), out double kg)) continue;
            loads.Add(new GoodsLoad(parts[i].Substring(0, eq), silver, kg));
        }
        return new GoodsManifest(parts[0] == DealWord, loads);
    }

    static bool Number(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, Invariant, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
}

/// <summary>
/// Parties and ships carry real goods (world industry slice 2, piece 4, IN19), game-free, one manifest model for road and sea.
/// <b>Nothing is made from nothing</b>: a deal's load is part of what its seller promised; a load with no deal is part of what its town has to spare,
/// less what its parties already carry. No randomness.
/// </summary>
public static class GoodsManifestRule
{
    const double Least = 1e-6;

    /// <summary>
    /// A deal's load (IN19): one trip's share (<see cref="GoodsManifestFigures.tripsPerQuadrum"/>) of each deal's kilograms a quadrum, between the same two
    /// towns, at the deal's landed price. The whole load is held to the figures' most, silver and kilograms alike, every family shrunk by the same share.
    /// </summary>
    public static GoodsManifest FromDeal(IEnumerable<IndustryDeal> deals, GoodsManifestFigures f)
    {
        double trips = Math.Max(1.0, f.tripsPerQuadrum);
        var loads = deals.Select(d => new GoodsLoad(d.family, Math.Max(0.0, d.kilograms) / trips * Math.Max(0.0, d.landedPerKg), Math.Max(0.0, d.kilograms) / trips));
        return new GoodsManifest(true, Fit(loads.ToList(), f));
    }

    /// <summary>
    /// A load with no deal (IN19): <see cref="GoodsManifestFigures.spareShare"/> of what the town has to spare in each family, less what its parties on the
    /// road already carry from it (<paramref name="carried"/>, kilograms by family), at its own price, held to the figures' most.
    /// </summary>
    public static GoodsManifest FromSpare(IndustryTown town, IReadOnlyDictionary<string, double> worthPerKg, IReadOnlyDictionary<string, double>? carried,
        GoodsManifestFigures f)
    {
        var loads = new List<GoodsLoad>();
        foreach (string family in town.spare.Keys.OrderBy(static k => k, StringComparer.Ordinal))
        {
            if (!worthPerKg.TryGetValue(family, out double worth) || worth <= 0.0) continue;
            double left = town.Spare(family) - (carried != null && carried.TryGetValue(family, out double gone) ? Math.Max(0.0, gone) : 0.0);
            double kg = Math.Max(0.0, left) * Math.Clamp(f.spareShare, 0.0, 1.0);
            if (kg > Least) loads.Add(new GoodsLoad(family, kg * worth * town.PriceShare(family), kg));
        }
        return new GoodsManifest(false, Fit(loads, f));
    }

    /// <summary>Every family shrunk by one share, so the load is within the most silver and the most kilograms.</summary>
    static List<GoodsLoad> Fit(List<GoodsLoad> loads, GoodsManifestFigures f)
    {
        double silver = loads.Sum(static l => l.Silver), kg = loads.Sum(static l => l.Kilograms);
        double share = 1.0;
        if (silver > f.mostSilver && silver > 0.0) share = Math.Min(share, Math.Max(0.0, f.mostSilver) / silver);
        if (kg > f.mostKilograms && kg > 0.0) share = Math.Min(share, Math.Max(0.0, f.mostKilograms) / kg);
        return share >= 1.0 ? loads : loads.Select(l => l with { Silver = l.Silver * share, Kilograms = l.Kilograms * share }).ToList();
    }

    /// <summary>
    /// A load lost on the road (robbed, struck or lost; IN19, IN22): a deal's load is missing at its buyer, family by family, from the quadrum
    /// <paramref name="due"/>, passed on as any shortage. A load with no deal was owed to nobody: nothing.
    /// </summary>
    public static List<IndustryShortfall> Lost(GoodsManifest manifest, string buyer, int due) => !manifest.ForDeal || buyer.Length == 0
        ? new List<IndustryShortfall>()
        : manifest.Loads.Where(static l => l.Kilograms > Least).Select(l => new IndustryShortfall(buyer, l.Family, l.Kilograms, due)).ToList();

    /// <summary>
    /// A load as a ship's five holds (living region LR47; the owner's card <c>wi2-ship-holds</c>): each family's silver into its own ship kind
    /// (<see cref="GoodsFamilyFigures.Cargo"/>), so there is one grouping. A family not listed goes to made goods, as a family's own default does.
    /// </summary>
    public static CargoManifest ToCargo(GoodsManifest manifest, IReadOnlyList<GoodsFamilyFigures> families)
    {
        var kinds = families.ToDictionary(static fam => fam.Key, static fam => fam.Cargo, StringComparer.Ordinal);
        var cargo = new CargoManifest();
        foreach (GoodsLoad load in manifest.Loads)
        {
            CargoKind kind = kinds.TryGetValue(load.Family, out CargoKind k) ? k : CargoKind.Made;
            cargo[kind] += load.Silver;
        }
        return cargo;
    }

    /// <summary>
    /// How a party's load weighs its trading stock (IN19: "a party carrying metals sells metals"), family by family: the family's share of the load
    /// against its share of the stock as made, held between the figures' least and most. A family in the stock and not in the load takes the least; a
    /// family in the load and not in the stock gets nothing (it has no goods to weigh). An empty load or stock weighs nothing: every weight is 1.
    /// </summary>
    public static Dictionary<string, double> StockWeights(GoodsManifest manifest, IReadOnlyDictionary<string, double> stockSilver, GoodsManifestFigures f)
    {
        var weights = new Dictionary<string, double>(StringComparer.Ordinal);
        double load = manifest.Silver, stock = stockSilver.Values.Where(static v => v > 0.0).Sum();
        double least = Math.Max(0.0, f.leastStock), most = Math.Max(least, f.mostStock);
        foreach (var pair in stockSilver)
        {
            if (load < 1.0 || stock <= 0.0 || pair.Value <= 0.0) { weights[pair.Key] = 1.0; continue; }
            double carried = manifest.Loads.Where(l => l.Family == pair.Key).Sum(static l => l.Silver);
            weights[pair.Key] = Math.Clamp(carried / load / (pair.Value / stock), least, most);
        }
        return weights;
    }

    /// <summary>A stack's count weighed: never below one of a good that had some, so no mod's added goods vanish.</summary>
    public static int Weighed(int count, double weight) => count <= 0 ? count : Math.Max(1, (int)Math.Round(count * Math.Max(0.0, weight)));

    /// <summary>The families that make up a fifth of the load or more (the largest always), largest first, at most <paramref name="most"/>: what a panel names.</summary>
    public static List<string> Leading(GoodsManifest manifest, int most = 3)
    {
        double total = manifest.Silver;
        if (total < 1.0) return new List<string>();
        List<GoodsLoad> order = manifest.Loads.OrderByDescending(static l => l.Silver).ThenBy(static l => l.Family, StringComparer.Ordinal).ToList();
        // Where no family is a fifth of it, the largest still names it.
        return order.Where((l, i) => i == 0 || l.Silver >= total / 5.0).Take(Math.Max(1, most)).Select(static l => l.Family).ToList();
    }
}
