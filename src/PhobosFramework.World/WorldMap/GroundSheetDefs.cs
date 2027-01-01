using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>Something a rock or a feature gives: what for, a plain key, and how much, 0 to about 1.</summary>
public class PhobosGroundGives
{
    public GroundUse use;
    [NoTranslate] public string yield = "";
    public float share = 1f;
}

/// <summary>How much a rock leans the ore toward one ore, by the ore's defName (the thing mined, such as Steel): above 1 more, below 1 less.</summary>
public class PhobosGroundOreLean
{
    [NoTranslate] public string ore = "";
    public float by = 1f;
}

/// <summary>A rock type (a ThingDef) or a tile feature (a TileMutatorDef), by defName, so that one no mod has is nothing, as <c>PowerGround</c> does.</summary>
public class PhobosGroundEntry
{
    [NoTranslate] public string defName = "";
    /// <summary>How much it raises the ore a tile's hills give, 1 for none.</summary>
    public float digging = 1f;
    public List<PhobosGroundGives> gives = new();
    public List<PhobosGroundOreLean> ores = new();

    internal GroundListing ToListing() => new(defName,
        gives.Select(one => (one.use, one.yield, (double)one.share)).ToList(),
        ores.GroupBy(one => one.ore).ToDictionary(group => group.Key, group => group.Aggregate(1.0, (product, one) => product * one.by)),
        digging);
}

/// <summary>
/// What rocks and tile features give a world tile's ground sheet (Framework 0.770.0; docs/development/world-industry.md, IN27). Every such Def is read
/// together, so another mod adds its own rocks and features in XML with a Def of its own. A name listed twice keeps its first entry, in load order.
/// </summary>
public class PhobosGroundSheetDef : Def
{
    public List<PhobosGroundEntry> rocks = new();
    public List<PhobosGroundEntry> features = new();
    /// <summary>Ores that lie deep in great bodies, or only in a few veins, by the thing drilled (Framework 0.1062.0, PR23), where how common the game makes them says otherwise.</summary>
    [NoTranslate] public List<string> bodies = new(), veins = new();

    static Dictionary<string, DeepKind>? deepKinds;

    /// <summary>What a Def says of how an ore lies deep; null where none names it. One named in both lists is a body.</summary>
    internal static DeepKind? DeepKindOf(string ore)
    {
        if (deepKinds == null)
        {
            deepKinds = new Dictionary<string, DeepKind>();
            foreach (PhobosGroundSheetDef def in DefDatabase<PhobosGroundSheetDef>.AllDefsListForReading)
            {
                foreach (string name in def.veins) deepKinds.TryAdd(name, DeepKind.Vein);
                foreach (string name in def.bodies) deepKinds[name] = DeepKind.Body;
            }
        }
        return deepKinds.TryGetValue(ore, out DeepKind kind) ? kind : null;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (PhobosGroundEntry entry in rocks.Concat(features))
        {
            if (entry.defName.NullOrEmpty()) yield return "a ground entry needs a defName";
            if (entry.digging < 1f) yield return $"{entry.defName}: digging must be 1 or more";
            foreach (PhobosGroundGives gives in entry.gives)
                if (gives.yield.NullOrEmpty() || gives.share <= 0f) yield return $"{entry.defName}: each of gives needs a yield and a share above 0";
            foreach (PhobosGroundOreLean lean in entry.ores)
                if (lean.ore.NullOrEmpty() || lean.by <= 0f) yield return $"{entry.defName}: each of ores needs an ore and a by above 0";
        }
    }

    /// <summary>Every Def's rocks, by name.</summary>
    public static IReadOnlyDictionary<string, GroundListing> Rocks => All().rocks;

    /// <summary>Every Def's features, by name.</summary>
    public static IReadOnlyDictionary<string, GroundListing> Features => All().features;

    static (Dictionary<string, GroundListing> rocks, Dictionary<string, GroundListing> features)? all;

    static (Dictionary<string, GroundListing> rocks, Dictionary<string, GroundListing> features) All()
    {
        if (all is { } known) return known;
        var rocks = new Dictionary<string, GroundListing>();
        var features = new Dictionary<string, GroundListing>();
        foreach (PhobosGroundSheetDef def in DefDatabase<PhobosGroundSheetDef>.AllDefsListForReading)
        {
            foreach (PhobosGroundEntry entry in def.rocks) rocks.TryAdd(entry.defName, entry.ToListing());
            foreach (PhobosGroundEntry entry in def.features) features.TryAdd(entry.defName, entry.ToListing());
        }
        all = (rocks, features);
        return all.Value;
    }
}
