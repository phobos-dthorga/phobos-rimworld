using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// How many of each replacement part, or empty stack (Medical 0.59.0), are in stock and not yet spoken for, for one planning pass (Medical 0.58.0): what lies on the
/// map and is not forbidden, less one for every bill already on anybody that would use it, the player's own included. So one eye in
/// stock gets one bill, and the person served first is the one who gets it. Derived, counted when first asked in a pass.
/// </summary>
public static class PartStock
{
    static readonly Dictionary<RecipeDef, ThingDef?> itemOf = new();
    static readonly Dictionary<ThingDef, int> free = new();
    static readonly Dictionary<ThingDef, int> spoken = new();
    static bool spokenCounted;

    /// <summary>Forgets the last pass's counts.</summary>
    public static void Begin()
    {
        free.Clear();
        spoken.Clear();
        spokenCounted = false;
    }

    /// <summary>The part an operation fits, as an item: its one fixed ingredient that is not medicine. Null where it names none.</summary>
    public static ThingDef? ItemOf(RecipeDef recipe)
    {
        if (itemOf.TryGetValue(recipe, out ThingDef? item)) return item;
        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Count && item == null; i++)
            {
                IngredientCount ingredient = recipe.ingredients[i];
                if (ingredient.IsFixedIngredient && !ingredient.FixedIngredient.IsMedicine) item = ingredient.FixedIngredient;
            }
        }
        itemOf[recipe] = item;
        return item;
    }

    /// <summary>How many more bills this operation's part could fill now. An operation that names no part item is never held back here.</summary>
    public static int Free(Map map, RecipeDef recipe)
    {
        ThingDef? item = ItemOf(recipe);
        if (item == null) return int.MaxValue;
        if (free.TryGetValue(item, out int count)) return count;
        if (!spokenCounted) CountSpoken(map);
        count = OnMap(map, item);
        if (spoken.TryGetValue(item, out int taken)) count -= taken;
        if (count < 0) count = 0;
        free[item] = count;
        return count;
    }

    /// <summary>How many of an item lie on the map where the player's people may take them.</summary>
    public static int OnMap(Map map, ThingDef item)
    {
        int count = 0;
        List<Thing> things = map.listerThings.ThingsOfDef(item);
        for (int i = 0; i < things.Count; i++)
        {
            Thing thing = things[i];
            if (thing.Spawned && !thing.IsForbidden(Faction.OfPlayer) && !thing.Position.Fogged(map)) count += thing.stackCount;
        }
        return count;
    }

    /// <summary>One of the part is now spoken for by a bill queued in this pass.</summary>
    public static void Take(Map map, RecipeDef recipe)
    {
        ThingDef? item = ItemOf(recipe);
        if (item == null) return;
        int left = Free(map, recipe);
        free[item] = left > 0 ? left - 1 : 0;
    }

    static void CountSpoken(Map map)
    {
        spokenCounted = true;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            BillStack? stack = pawns[i].BillStack;
            if (stack == null || stack.Count == 0) continue;
            List<Bill> bills = stack.Bills;
            for (int b = 0; b < bills.Count; b++)
            {
                if (bills[b] is not Bill_Medical medical || (PartIndex.Of(medical.recipe) == null && StackOperations.Of(medical.recipe) == null) || ItemOf(medical.recipe) is not { } item) continue;
                spoken.TryGetValue(item, out int taken);
                spoken[item] = taken + 1;
            }
        }
    }
}
