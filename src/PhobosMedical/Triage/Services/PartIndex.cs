using System;
using System.Collections.Generic;
using Phobos.Triage.Defs;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>One operation that fits a replacement part, read once.</summary>
public sealed class PartInfo
{
    public readonly RecipeDef Recipe;
    /// <summary>How well the part works against a natural one: the game's own part efficiency; a natural part counts as 1.</summary>
    public readonly float Efficiency;
    /// <summary>An artificial part, which some beliefs object to; false for a natural organ or limb.</summary>
    public readonly bool Artificial;
    public readonly bool NeedsMedicine;
    public readonly float IngredientCost;

    public PartInfo(RecipeDef recipe, float efficiency, bool artificial, bool needsMedicine, float ingredientCost)
    {
        Recipe = recipe;
        Efficiency = efficiency;
        Artificial = artificial;
        NeedsMedicine = needsMedicine;
        IngredientCost = ingredientCost;
    }
}

/// <summary>
/// Every operation that fits a replacement part into a body part (Medical 0.40.0), by the kind of body part it fits: the game's own
/// artificial and natural part workers and any other mod's worker built on them (Medical System Expansion 2's included), minus
/// recipes that ask never to be queued. Found by what the worker does, never by name. Built once on first use after the Defs load.
/// </summary>
public static class PartIndex
{
    static Dictionary<BodyPartDef, List<PartInfo>>? byPart;
    static Dictionary<RecipeDef, PartInfo>? byRecipe;
    static List<PartInfo>? all;

    /// <summary>Every operation that fits a replacement part, in the order the game lists its recipes.</summary>
    public static IReadOnlyList<PartInfo> All
    {
        get
        {
            if (all == null) Build();
            return all!;
        }
    }

    public static IReadOnlyList<PartInfo> For(BodyPartDef part)
    {
        if (byPart == null) Build();
        return byPart!.TryGetValue(part, out List<PartInfo>? list) ? list : (IReadOnlyList<PartInfo>)Array.Empty<PartInfo>();
    }

    /// <summary>What the index knows of a recipe, or null for one that fits no replacement part.</summary>
    public static PartInfo? Of(RecipeDef recipe)
    {
        if (byRecipe == null) Build();
        return byRecipe!.TryGetValue(recipe, out PartInfo? info) ? info : null;
    }

    public static int Count
    {
        get
        {
            if (byRecipe == null) Build();
            return byRecipe!.Count;
        }
    }

    static void Build()
    {
        var parts = new Dictionary<BodyPartDef, List<PartInfo>>();
        var recipes = new Dictionary<RecipeDef, PartInfo>();
        var list = new List<PartInfo>();
        float rareValue = PhobosTriageRulesDef.Current.rareToolMarketValue;
        List<RecipeDef> all = DefDatabase<RecipeDef>.AllDefsListForReading;
        for (int i = 0; i < all.Count; i++)
        {
            RecipeDef recipe = all[i];
            if (recipe.appliedOnFixedBodyParts.NullOrEmpty()) continue;
            if (recipe.GetModExtension<PhobosTriageExtension>() is { neverAutoQueue: true }) continue;
            float efficiency;
            bool artificial;
            if (recipe.Worker is Recipe_InstallArtificialBodyPart && recipe.addsHediff?.addedPartProps != null)
            {
                efficiency = recipe.addsHediff.addedPartProps.partEfficiency;
                artificial = true;
            }
            else if (recipe.Worker is Recipe_InstallNaturalBodyPart)
            {
                efficiency = 1f;
                artificial = false;
            }
            else continue;
            // The part itself is what the operation is for, so it is never counted as a rare tool: the grade setting governs it.
            OperationIndex.ReadIngredients(recipe, rareValue, out bool needsMedicine, out _, out float cost);
            var info = new PartInfo(recipe, efficiency, artificial, needsMedicine, cost);
            recipes[recipe] = info;
            list.Add(info);
            for (int p = 0; p < recipe.appliedOnFixedBodyParts.Count; p++)
            {
                BodyPartDef part = recipe.appliedOnFixedBodyParts[p];
                if (!parts.TryGetValue(part, out List<PartInfo>? forPart))
                {
                    forPart = new List<PartInfo>();
                    parts[part] = forPart;
                }
                if (!forPart.Contains(info)) forPart.Add(info);
            }
        }
        byPart = parts;
        byRecipe = recipes;
        PartIndex.all = list;
    }
}

/// <summary>
/// Whether a patient objects to artificial parts (Medical 0.40.0): by nature, the game's body purist trait (Medical 0.59.0), or by their
/// beliefs. Those are read from what they do: a belief that makes its
/// holder unhappy while they carry artificial parts, the game's own "has a prosthetic" thoughts, or any unhappy thought of the holder's
/// under the game's body-modification issue (Vanilla Memes Expanded's "only biological" among them). A belief that makes someone
/// unhappy without parts (transhumanists) wants them, and a thought about other people's parts is not about the patient.
/// </summary>
public static class PartBeliefs
{
    static IssueDef? bodyModification;
    static bool looked;

    /// <summary>The game's own trait: someone who hates carrying anything artificial, whatever their beliefs.</summary>
    public static bool IsPurist(Pawn pawn) => pawn.story?.traits?.HasTrait(TraitDefOf.BodyPurist) == true;

    public static bool ObjectsToArtificialParts(Pawn pawn)
    {
        if (IsPurist(pawn)) return true;
        if (!ModsConfig.IdeologyActive) return false;
        Ideo? ideo = pawn.Ideo;
        if (ideo == null) return false;
        if (!looked)
        {
            bodyModification = DefDatabase<IssueDef>.GetNamedSilentFail("BodyModification");
            looked = true;
        }
        List<Precept> precepts = ideo.PreceptsListForReading;
        for (int i = 0; i < precepts.Count; i++)
        {
            List<PreceptComp>? comps = precepts[i].def.comps;
            if (comps == null) continue;
            for (int c = 0; c < comps.Count; c++)
            {
                if (comps[c] is PreceptComp_SituationalThought { thought: { } thought } && Objects(thought, precepts[i].def.issue)) return true;
            }
        }
        return false;
    }

    static bool Objects(ThoughtDef thought, IssueDef? issue)
    {
        Type? worker = thought.workerClass;
        if (worker == null || !Hurts(thought)) return false;
        if (typeof(ThoughtWorker_Precept_Social).IsAssignableFrom(worker)) return false;
        if (typeof(ThoughtWorker_Precept_HasNoProsthetic).IsAssignableFrom(worker)) return false;
        return typeof(ThoughtWorker_Precept_HasProsthetic).IsAssignableFrom(worker)
            || typeof(ThoughtWorker_Precept_HasProsthetic_Count).IsAssignableFrom(worker)
            || (issue != null && issue == bodyModification);
    }

    static bool Hurts(ThoughtDef thought)
    {
        if (thought.stages == null) return false;
        for (int i = 0; i < thought.stages.Count; i++)
        {
            if (thought.stages[i] != null && thought.stages[i].baseMoodEffect < 0f) return true;
        }
        return false;
    }
}
