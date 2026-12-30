using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Triage.Defs;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>One operation that fits an empty stack in a living person, read once.</summary>
public sealed class StackOperation
{
    public readonly RecipeDef Recipe;
    public readonly ThingDef Item;
    public readonly PhobosStackOperationExtension Extension;
    public readonly bool NeedsMedicine;
    public readonly float IngredientCost;

    public StackOperation(RecipeDef recipe, ThingDef item, PhobosStackOperationExtension extension, bool needsMedicine, float ingredientCost)
    {
        Recipe = recipe;
        Item = item;
        Extension = extension;
        NeedsMedicine = needsMedicine;
        IngredientCost = ingredientCost;
    }
}

/// <summary>
/// The operations that fit an empty stack in a living person (Medical 0.59.0). Only a recipe marked in XML with
/// <see cref="PhobosStackOperationExtension"/> is one, never a guess from its worker: Altered Carbon 2 fits empty stacks and stacks that
/// hold a mind with the same code, a class and its subclass, and the second kind kills the person it is fitted in. None without a mod that has such a thing, and then
/// no button, setting or look of ours exists. Built once on first use after the Defs load.
/// </summary>
public static class StackOperations
{
    static List<StackOperation>? all;

    public static IReadOnlyList<StackOperation> All => all ??= Build();

    public static bool Exist => All.Count > 0;

    public static StackOperation? Of(RecipeDef recipe)
    {
        IReadOnlyList<StackOperation> operations = All;
        for (int i = 0; i < operations.Count; i++)
        {
            if (operations[i].Recipe == recipe) return operations[i];
        }
        return null;
    }

    static List<StackOperation> Build()
    {
        var built = new List<StackOperation>();
        float rareValue = PhobosTriageRulesDef.Current.rareToolMarketValue;
        List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
        for (int i = 0; i < recipes.Count; i++)
        {
            RecipeDef recipe = recipes[i];
            if (recipe.GetModExtension<PhobosStackOperationExtension>() is not { } extension || PartStock.ItemOf(recipe) is not { } item) continue;
            // The stack is what the operation is for, so it is never counted as a rare tool, as a replacement part is not.
            OperationIndex.ReadIngredients(recipe, rareValue, out bool needsMedicine, out _, out float cost);
            built.Add(new StackOperation(recipe, item, extension, needsMedicine, cost));
        }
        return built;
    }

    /// <summary>
    /// The part this operation would be done on for this person, or null when it does not apply: their race lists no such operation, or
    /// the other mod's own test refuses, for a stack or receiver already there, an empty sleeve or a body that takes none.
    /// </summary>
    public static BodyPartRecord? PartFor(Pawn pawn, RecipeDef recipe)
    {
        if (!RaceRecipes.Offers(pawn, recipe)) return null;
        foreach (BodyPartRecord part in recipe.Worker.GetPartsToApplyOn(pawn, recipe))
        {
            if (recipe.AvailableOnNow(pawn, part)) return part;
        }
        return null;
    }

    /// <summary>
    /// Whether this person could be given one: a mind of their own, and an operation that applies to them. Their button shows only then,
    /// where a greyed one is our rule: an operation of the player's own on the neck, or beliefs, never hides it. It goes for good once
    /// they have a stack or a receiver, because the question is then answered and their health tab shows it; a greyed button left on
    /// everybody would be one more on each of sixty people for ever, the very burden this was asked to take away.
    /// </summary>
    public static bool CouldHave(Pawn pawn)
    {
        if (EmptyBodies.IsEmpty(pawn)) return false;
        IReadOnlyList<StackOperation> operations = All;
        for (int i = 0; i < operations.Count; i++)
        {
            if (PartFor(pawn, operations[i].Recipe) != null) return true;
        }
        return false;
    }

    /// <summary>
    /// Whose doctors' choice a person follows for a stack: their group's, but somebody who is here only for a while (a quest's guest, one
    /// lent by a client state) counts as a guest though the game puts them in the colony, since they leave with the stack. Null for
    /// anyone the doctors do not look after.
    /// </summary>
    public static PatientGroup? GroupOf(Pawn pawn)
    {
        PatientGroup? group = Patients.GroupOf(pawn);
        return group == PatientGroup.Colonist && PeopleStaying.ForAWhile(pawn) ? PatientGroup.Guest : group;
    }

    /// <summary>Whether the person's beliefs ask for a stack.</summary>
    public static bool Wishes(Pawn pawn, StackOperation operation) => Holds(pawn, operation.Extension.wishedForBy);

    /// <summary>
    /// Whether the person objects: a body purist always, whatever their beliefs ask for, since the game makes them unhappy with it all the
    /// same; else by a belief about stacks, or about artificial parts in general unless theirs ask for a stack.
    /// </summary>
    public static bool Objects(Pawn pawn, StackOperation operation) =>
        PartBeliefs.IsPurist(pawn) || Holds(pawn, operation.Extension.objectedToBy) || (!Wishes(pawn, operation) && PartBeliefs.ObjectsToArtificialParts(pawn));

    static bool Holds(Pawn pawn, List<PreceptDef> precepts)
    {
        if (!ModsConfig.IdeologyActive || precepts.Count == 0 || pawn.Ideo is not { } ideo) return false;
        for (int i = 0; i < precepts.Count; i++)
        {
            if (ideo.HasPrecept(precepts[i])) return true;
        }
        return false;
    }
}
