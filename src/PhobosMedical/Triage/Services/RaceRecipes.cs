using System.Collections.Generic;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// Which operations a body's own race lists, as the health tab offers them: a human's bionic leg is not an animal's. Kept for each race,
/// since a person's button asks it every frame while they are selected (Medical 0.59.0; before, only the planner asked).
/// </summary>
public static class RaceRecipes
{
    static readonly Dictionary<ThingDef, HashSet<RecipeDef>> offered = new();

    public static bool Offers(Pawn pawn, RecipeDef recipe)
    {
        if (!offered.TryGetValue(pawn.def, out HashSet<RecipeDef>? recipes))
        {
            recipes = new HashSet<RecipeDef>(pawn.def.AllRecipes);
            offered[pawn.def] = recipes;
        }
        return recipes.Contains(recipe);
    }
}
