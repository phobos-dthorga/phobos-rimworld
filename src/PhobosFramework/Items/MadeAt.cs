using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// Where a thing is made: the first bench whose recipe gives it (Framework 0.536.0; the owner's report of 8 Dec 2026 that broken vehicle
/// glass was never re-glazed while no laminated pane was ever made, and nothing said where one comes from). For a line that names a
/// missing supply, so the player knows which bench to queue it at.
/// <para>Cost: one pass over the recipes the first time a thing is asked about, then a dictionary read.</para>
/// </summary>
public static class MadeAt
{
    static readonly Dictionary<ThingDef, ThingDef?> benches = new();

    /// <summary>The bench a recipe for <paramref name="thing"/> is worked at, or null where none makes it (bought, mined or harvested).</summary>
    public static ThingDef? Bench(ThingDef thing)
    {
        if (benches.TryGetValue(thing, out ThingDef? bench)) return bench;
        bench = null;
        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (recipe.products == null || !recipe.products.Any(product => product.thingDef == thing)) continue;
            foreach (ThingDef user in recipe.AllRecipeUsers)
            {
                bench = user;
                break;
            }
            if (bench != null) break;
        }
        benches[thing] = bench;
        return bench;
    }
}
