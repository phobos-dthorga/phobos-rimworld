using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>What placed a good in its family (world industry IN10), strongest first. The report counts goods by it, so a weak placing is never hidden.</summary>
public enum GoodsSortReason
{
    /// <summary>A modder's extension on the good names its family: it wins over everything.</summary>
    Extension,
    /// <summary>A family's Def claims the good by name.</summary>
    Claim,
    /// <summary>One of its categories, or a category above it, is one a family names.</summary>
    Category,
    /// <summary>It is a material, and its kind of material (metallic, woody, fabric...) is one a family names.</summary>
    Stuff,
    /// <summary>Some machine burns it, and nothing above placed it: the fuels family.</summary>
    Fuel,
    /// <summary>It explodes or a turret loads it (a bomb, a shell, a missile), and nothing above placed it: the family for explosives.</summary>
    Explosive,
    /// <summary>Only a broad category placed it, such as "manufactured" or "raw resources".</summary>
    WeakCategory,
    /// <summary>No category of its names a family, and it is made at benches whose other goods are mostly of one family.</summary>
    Bench,
    /// <summary>A building that packs up and that nothing else placed: the family for buildings.</summary>
    Building,
    /// <summary>Nothing placed it: left over.</summary>
    None,
}

/// <summary>
/// One family of goods as the sort and the town sums know it (world industry IN10 to IN14; Framework 0.769.0), from its Def. Game-free: a
/// family's key is its Def's name, a plain string, which is how deals, ground sheets and prices meet it.
/// </summary>
public sealed class GoodsFamilyFigures
{
    public string Key = "";
    /// <summary>The kind of goods ships already reckon in (<see cref="CargoRule"/>), so prices and holds never get a second grouping.</summary>
    public CargoKind Cargo = CargoKind.Made;
    /// <summary>Categories that place a good here, by name; a category below one of them counts too.</summary>
    public List<string> Categories = new();
    /// <summary>Broad categories that place a good here only when nothing better does (a stuff, fuel or bench).</summary>
    public List<string> WeakCategories = new();
    /// <summary>Kinds of material (StuffCategoryDefs, by name) that place a material here.</summary>
    public List<string> StuffCategories = new();
    /// <summary>Goods claimed by name; one no installed mod has is nothing.</summary>
    public List<string> Claims = new();
    /// <summary>The family a fuel goes to when nothing above placed it.</summary>
    public bool Fuels;
    /// <summary>The family an explosive goes to when nothing firmer placed it.</summary>
    public bool Explosives;
    /// <summary>The family a building that packs up goes to when nothing else placed it.</summary>
    public bool Buildings;
    /// <summary>The good a recipe's "any material of this kind" is read as, by kind of material (Metallic: Steel). The agent's picks [A].</summary>
    public Dictionary<string, string> StuffStandIns = new();
    /// <summary>The share of an ordinary town's output this family is [A]. The shares are made to add to 1 across the families.</summary>
    public double MakeShare;
    /// <summary>The share of an ordinary person's needs this family is [A].</summary>
    public double NeedShare;
    /// <summary>The smallest place that makes it in full, as a rank: 0 a village, 1 a town, 2 a large town, 3 a city (IN14).</summary>
    public int LeastPlace;
    /// <summary>The least tech level that makes or wants it in full, as RimWorld's TechLevel numbers it (Neolithic 2, Medieval 3, Industrial 4).</summary>
    public int LeastTech;
    /// <summary>The ground sheet's yields that feed it, by name (Framework 0.772.0); none, and the ground does not matter (<see cref="GoodsTownRule.GroundFactors"/>).</summary>
    public List<string> GroundYields = new();
}

/// <summary>What the sort knows of one good: read from the game by the framework, or from the patched Defs by the report (tools/GoodsReport).</summary>
public sealed class GoodsFacts
{
    public string Name = "";
    /// <summary>The family a modder's extension on the good names, or null.</summary>
    public string? Extension;
    /// <summary>Its own categories, as its Def lists them.</summary>
    public List<string> Categories = new();
    /// <summary>Its kinds of material, as its Def lists them, when it is a material.</summary>
    public List<string> StuffCategories = new();
    /// <summary>Whether some machine or vehicle burns it.</summary>
    public bool Fuel;
    /// <summary>Whether it explodes (the game's explosive part on it), or a vehicle's turret loads it as ammunition.</summary>
    public bool Explosive;
    /// <summary>Whether it is a building that packs up, rather than an item.</summary>
    public bool Building;
    /// <summary>The benches its recipes are made at, by name.</summary>
    public List<string> Benches = new();
}

/// <summary>Where the sort placed one good, and why.</summary>
public readonly record struct GoodsSorted(string? Family, GoodsSortReason Reason);

/// <summary>
/// The sort of goods into families (world industry IN10; Framework 0.769.0), game-free, run once at start-up. No randomness and no names of
/// goods in code: every placing comes from the families' Defs and the good's own categories, materials, fuel use and recipes.
/// <para>The order, strongest first: a modder's extension; a family's claim by name; a category a family names (the nearest wins, so
/// "plant matter" beats the "raw resources" above it, mending the trial's fault of reading hops as metal); its kind of material; being
/// burnt as fuel and exploding (so chemfuel in "manufactured" is a fuel and a bomb there a weapon before either is a component, mending the
/// trial's other fault); a broad category; for a good no category of which names a family, the benches it is made at; a building's family;
/// nothing.</para>
/// </summary>
public sealed class GoodsSort
{
    /// <summary>The least goods a bench must make, sorted by firmer means, before it lends its family [A].</summary>
    public const int BenchLeast = 3;
    /// <summary>The share of a bench's sorted goods one family must have before it lends that family [A].</summary>
    public const double BenchShare = 0.6;

    readonly IReadOnlyList<GoodsFamilyFigures> families;
    readonly IReadOnlyDictionary<string, string?> parents;
    readonly Dictionary<string, (string Family, bool Weak)> byCategory = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> byStuff = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> byClaim = new(StringComparer.Ordinal);
    readonly HashSet<string> keys = new(StringComparer.Ordinal);
    readonly string? fuels, explosives, buildings;

    /// <param name="families">The families, in their Defs' order; on a category or material named by two, the first wins.</param>
    /// <param name="categoryParents">Each category's parent by name (null at the root), to walk up from a good's own category.</param>
    public GoodsSort(IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyDictionary<string, string?> categoryParents)
    {
        this.families = families;
        parents = categoryParents;
        foreach (GoodsFamilyFigures family in families)
        {
            keys.Add(family.Key);
            foreach (string category in family.Categories) byCategory.TryAdd(category, (family.Key, false));
            foreach (string stuff in family.StuffCategories) byStuff.TryAdd(stuff, family.Key);
            foreach (string claim in family.Claims) byClaim.TryAdd(claim, family.Key);
            if (family.Fuels) fuels ??= family.Key;
            if (family.Explosives) explosives ??= family.Key;
            if (family.Buildings) buildings ??= family.Key;
        }
        foreach (GoodsFamilyFigures family in families)
            foreach (string category in family.WeakCategories) byCategory.TryAdd(category, (family.Key, true));
    }

    public IReadOnlyList<GoodsFamilyFigures> Families => families;

    /// <summary>The family a category places a good in, by itself or the nearest category above it that a family names, and whether that is a weak placing.</summary>
    public (string? Family, bool Weak, int Steps) OfCategory(string category)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int steps = 0;
        for (string? at = category; !string.IsNullOrEmpty(at) && seen.Add(at!); at = parents.TryGetValue(at!, out string? up) ? up : null, steps++)
            if (byCategory.TryGetValue(at!, out var found)) return (found.Family, found.Weak, steps);
        return (null, false, 0);
    }

    /// <summary>Whether a category is the given one or lies below it.</summary>
    public bool Within(string category, string ancestor)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? at = category; !string.IsNullOrEmpty(at) && seen.Add(at!); at = parents.TryGetValue(at!, out string? up) ? up : null)
            if (string.Equals(at, ancestor, StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>The family a kind of material places a material in, or null.</summary>
    public string? OfStuff(IEnumerable<string> stuffCategories)
    {
        foreach (string stuff in stuffCategories)
            if (byStuff.TryGetValue(stuff, out string? family)) return family;
        return null;
    }

    /// <summary>
    /// Sorts every good. Two passes: the firm means first (extension, claim, category, material), then fuel, explosives, a broad category, the
    /// benches learned from the first pass and a building's family. A family an extension names that no Def has is no family: the good is sorted as if it had none.
    /// </summary>
    public Dictionary<string, GoodsSorted> Sort(IEnumerable<GoodsFacts> goods)
    {
        var list = goods.ToList();
        var sorted = new Dictionary<string, GoodsSorted>(StringComparer.Ordinal);
        var later = new List<GoodsFacts>();
        foreach (GoodsFacts good in list)
        {
            GoodsSorted? firm = Firm(good);
            if (firm.HasValue) sorted[good.Name] = firm.Value;
            else later.Add(good);
        }
        Dictionary<string, string> benches = BenchFamilies(list, sorted);
        foreach (GoodsFacts good in later) sorted[good.Name] = Late(good, benches);
        return sorted;
    }

    GoodsSorted? Firm(GoodsFacts good)
    {
        if (good.Extension != null && keys.Contains(good.Extension)) return new GoodsSorted(good.Extension, GoodsSortReason.Extension);
        if (byClaim.TryGetValue(good.Name, out string? claimed)) return new GoodsSorted(claimed, GoodsSortReason.Claim);
        string? best = null;
        int bestSteps = int.MaxValue;
        foreach (string category in good.Categories)
        {
            var (family, weak, steps) = OfCategory(category);
            if (family != null && !weak && steps < bestSteps)
            {
                best = family;
                bestSteps = steps;
            }
        }
        if (best != null) return new GoodsSorted(best, GoodsSortReason.Category);
        string? stuff = OfStuff(good.StuffCategories);
        if (stuff != null) return new GoodsSorted(stuff, GoodsSortReason.Stuff);
        return null;
    }

    GoodsSorted Late(GoodsFacts good, Dictionary<string, string> benches)
    {
        if (good.Fuel && fuels != null) return new GoodsSorted(fuels, GoodsSortReason.Fuel);
        if (good.Explosive && explosives != null) return new GoodsSorted(explosives, GoodsSortReason.Explosive);
        foreach (string category in good.Categories)
        {
            var (family, weak, _) = OfCategory(category);
            if (family != null && weak) return new GoodsSorted(family, GoodsSortReason.WeakCategory);
        }
        // A bench only places a good no category of which names a family: a fabrication bench that mostly makes bionics would otherwise
        // make its advanced components body parts.
        string? fromBench = good.Benches
            .Select(bench => benches.TryGetValue(bench, out string? family) ? family : null)
            .Where(family => family != null)
            .GroupBy(family => family!, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group.Key).FirstOrDefault();
        if (fromBench != null) return new GoodsSorted(fromBench, GoodsSortReason.Bench);
        if (good.Building && buildings != null) return new GoodsSorted(buildings, GoodsSortReason.Building);
        return new GoodsSorted(null, GoodsSortReason.None);
    }

    /// <summary>Each bench whose goods, sorted by the firm means, are mostly of one family (<see cref="BenchShare"/> of at least <see cref="BenchLeast"/>).</summary>
    static Dictionary<string, string> BenchFamilies(IEnumerable<GoodsFacts> goods, IReadOnlyDictionary<string, GoodsSorted> firm)
    {
        var counts = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        foreach (GoodsFacts good in goods)
        {
            if (!firm.TryGetValue(good.Name, out GoodsSorted placed) || placed.Family == null) continue;
            foreach (string bench in good.Benches.Distinct(StringComparer.Ordinal))
            {
                if (!counts.TryGetValue(bench, out var byFamily)) counts[bench] = byFamily = new Dictionary<string, int>(StringComparer.Ordinal);
                byFamily[placed.Family] = byFamily.TryGetValue(placed.Family, out int n) ? n + 1 : 1;
            }
        }
        var lends = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (bench, byFamily) in counts)
        {
            int total = byFamily.Values.Sum();
            var top = byFamily.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First();
            if (total >= BenchLeast && top.Value >= BenchShare * total) lends[bench] = top.Key;
        }
        return lends;
    }

    /// <summary>Whether a thing is a good the families sort: anything traders may deal in that is an item or packs up, never a corpse or a packed-up wrapper.</summary>
    public static bool IsGood(bool tradeable, bool item, bool packs, bool corpse, bool wrapper) => tradeable && (item || packs) && !corpse && !wrapper;
}
