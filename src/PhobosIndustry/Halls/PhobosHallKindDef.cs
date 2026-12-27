using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;

// The mod's root namespace, not Halls: other mods' XML names these types.
namespace Phobos.Industry;

/// <summary>One of the families a kind of hall is made from, and its share of the whole.</summary>
public sealed class HallInput
{
    public PhobosGoodsFamilyDef? family;
    public float share = 1f;
}

/// <summary>
/// A kind of hall a town may build inside its walls (D'thorga Industry 0.2.0; world industry IN9, IN14): the family of goods it makes, the least town
/// that holds one, and what it turns out and costs at each size. What it is made from and what its work adds come from the game's own recipes
/// (<see cref="GoodsFamilies.InputsOf"/>) unless the Def says otherwise. Another mod adds a kind in XML alone.
/// </summary>
public class PhobosHallKindDef : Def
{
    public PhobosGoodsFamilyDef? family;
    /// <summary>The smallest town that holds one, and the least tech level.</summary>
    public TownSize leastPlace = TownSize.Village;
    public TechLevel leastTech = TechLevel.Undefined;
    /// <summary>Only a town by the sea, a lake or a river builds one (0.11.0).</summary>
    public bool needsWater;
    /// <summary>The worth in silver of what it turns out a quadrum with all its inputs met, small, medium and large.</summary>
    public List<float> goods = new();
    /// <summary>What a town pays from its purse to reach each size from the one before.</summary>
    public List<int> cost = new();
    /// <summary>The share of its goods' worth its work adds; 0 for what the recipes of its family say.</summary>
    public float workShare;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work, small, medium and large (0.9.0); none given: it is clean.</summary>
    public List<float> smoke = new();
    /// <summary>The share of its smoke that is metals, which stay in the soil until somebody pays to clean it.</summary>
    public float metalsShare;
    /// <summary>What it is made from; empty for what the recipes of its family say.</summary>
    public List<HallInput> inputs = new();

    static List<HallKindFigures>? kinds;
    static Dictionary<string, HallKindFigures>? byKey;

    /// <summary>Every kind as the game-free rules know it, in defName order, worked out once the goods families are sorted.</summary>
    public static IReadOnlyList<HallKindFigures> Kinds
    {
        get
        {
            if (kinds != null) return kinds;
            if (GoodsFamilies.Figures.Count == 0) return Array.Empty<HallKindFigures>();
            byKey = new Dictionary<string, HallKindFigures>(StringComparer.Ordinal);
            kinds = new List<HallKindFigures>();
            foreach (PhobosHallKindDef def in DefDatabase<PhobosHallKindDef>.AllDefsListForReading.OrderBy(static d => d.defName, StringComparer.Ordinal))
            {
                if (def.family == null) continue;
                HallKindFigures made = def.ToFigures();
                kinds.Add(made);
                byKey[made.Key] = made;
            }
            return kinds;
        }
    }

    /// <summary>A kind's figures by its Def's name, or null for one no longer installed.</summary>
    public static HallKindFigures? Of(string key) => Kinds.Count > 0 && byKey!.TryGetValue(key, out HallKindFigures? kind) ? kind : null;

    /// <summary>A kind's label, by its Def's name.</summary>
    public static string LabelOf(string key) => DefDatabase<PhobosHallKindDef>.GetNamedSilentFail(key)?.label ?? key;

    HallKindFigures ToFigures() => new()
    {
        Key = defName, Family = family!.defName, LeastPlace = (int)leastPlace, LeastTech = (int)leastTech, NeedsWater = needsWater,
        Goods = goods.Select(static g => (double)g).ToArray(), Cost = cost.ToArray(),
        Smoke = smoke.Select(static s => (double)s).ToArray(), MetalsShare = metalsShare,
        Row = HallRule.RowOf(family.defName, GoodsFamilies.InputsOf(family.defName), workShare,
            inputs.Where(static i => i.family != null).GroupBy(static i => i.family!.defName).ToDictionary(static g => g.Key, static g => (double)g.Sum(static i => i.share))),
    };

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (family == null) yield return "has no family of goods to make";
        int sizes = Enum.GetValues(typeof(HallSize)).Length;
        if (goods.Count != sizes || goods.Any(static g => g <= 0f)) yield return "goods needs " + sizes + " figures above 0, one for each size";
        if (cost.Count != sizes || cost.Any(static c => c < 0)) yield return "cost needs " + sizes + " figures of 0 or more, one for each size";
        if (smoke.Count != 0 && smoke.Count != sizes || smoke.Any(static s => s is < 0f or > 1f)) yield return "smoke needs " + sizes + " figures from 0 to 1, one for each size, or none";
        if (metalsShare is < 0f or > 1f) yield return "metalsShare " + metalsShare + " is not a share from 0 to 1";
        if (workShare is < 0f or >= 1f) yield return "workShare " + workShare + " is not a share from 0 to below 1";
        foreach (HallInput input in inputs)
        {
            if (input.family == null || input.share <= 0f) yield return "an input has no family, or a share of nothing";
            else if (input.family == family) yield return "is made from its own family: what a hall makes for itself is not an input";
        }
    }
}
