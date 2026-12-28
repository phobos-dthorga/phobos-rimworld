using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// What somebody wants of the colony's goods, and how many (Framework 0.550.0; docs/development/mail-and-data-connections.md, "One request,
/// two carriers"): one rule for a trader's call by radio (NR9 1b), a town's production order by mail (MD3) and goods ordered from a town (MD17),
/// so all three ask for goods the same way. Made goods come first where asked (the owner's card for MD3: "both, made goods first"): things some
/// recipe makes. Only goods a trader of that kind would deal in, of a technology their people know, that the colony could sell.
/// <para>Cost: the list of goods that can be wanted is built once, on first use, from the Defs; a pick is a filter over it, run only when a
/// call or a letter is written (rare).</para>
/// </summary>
public static class GoodsWanted
{
    static List<ThingDef>? goods;
    static HashSet<ThingDef>? made;

    /// <summary>Every item that can change hands for silver: tradeable, worth something, not silver itself, not a corpse.</summary>
    public static IReadOnlyList<ThingDef> All => goods ??= DefDatabase<ThingDef>.AllDefsListForReading
        .Where(static def => def.category == ThingCategory.Item && def.tradeability.PlayerCanSell() && def.BaseMarketValue >= 1f
            && def != ThingDefOf.Silver && !def.IsCorpse && !def.destroyOnDrop && def.thingSetMakerTags?.Contains("Unique") != true)
        .ToList();

    /// <summary>Whether some recipe makes it.</summary>
    public static bool IsMade(ThingDef def)
    {
        made ??= new HashSet<ThingDef>(DefDatabase<RecipeDef>.AllDefsListForReading.SelectMany(static recipe => recipe.products ?? new List<ThingDefCountClass>())
            .Select(static product => product.thingDef).Where(static thing => thing != null));
        return made.Contains(def);
    }

    /// <summary>Whether a trader of this kind (any, for null) would deal in it, and people of this technology know it.</summary>
    public static bool Fits(ThingDef def, TraderKindDef? kind, TechLevel tech) =>
        (def.techLevel == TechLevel.Undefined || def.techLevel <= tech) && (kind == null || kind.WillTrade(def));

    /// <summary>
    /// Up to <paramref name="most"/> different goods, each from the made goods with the chance <paramref name="madeShare"/>, else from all that
    /// fit; none twice. Fewer, or none, where nothing fits.
    /// </summary>
    public static List<ThingDef> Pick(TraderKindDef? kind, TechLevel tech, int most, float madeShare, Func<ThingDef, bool>? also = null)
    {
        List<ThingDef> fits = All.Where(def => Fits(def, kind, tech) && (also == null || also(def))).ToList();
        List<ThingDef> fitsMade = fits.Where(IsMade).ToList();
        var picked = new List<ThingDef>();
        for (int i = 0; i < most; i++)
        {
            List<ThingDef> from = fitsMade.Count > 0 && Rand.Chance(madeShare) ? fitsMade : fits;
            if (!from.Where(def => !picked.Contains(def)).TryRandomElement(out ThingDef def)) break;
            picked.Add(def);
        }
        return picked;
    }

    /// <summary>How many make up about <paramref name="worth"/> silver of it, at least one.</summary>
    public static int CountFor(ThingDef def, float worth) => Math.Max(1, (int)Math.Ceiling(worth / Math.Max(0.5f, def.BaseMarketValue)));

    /// <summary>A list of goods as the player reads it: "steel, beer and herbal medicine".</summary>
    public static string Names(IEnumerable<ThingDef> defs) => defs.Select(static def => def.label).ToCommaList(useAnd: true);
}
