using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// What a patient's body says about replacement parts (Medical 0.40.0): which parts are missing with nothing fitted in their place, and
/// which bill already on them fits one. Reads only.
/// </summary>
public static class PartPlanner
{
    /// <summary>A body part gone with nothing fitted over it: the game marks only the topmost part of what was lost.</summary>
    public static bool Replaceable(Pawn pawn, BodyPartRecord part) => !pawn.health.hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(part);

    /// <summary>Whether this very part is still missing, with nothing fitted over it.</summary>
    public static bool StillMissing(Pawn pawn, BodyPartRecord part)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_MissingPart && hediffs[i].Part == part) return Replaceable(pawn, part);
        }
        return false;
    }

    /// <summary>A bill on the patient, ours or the player's, that fits a part here or on a part above it (an arm where the hand is gone).</summary>
    public static Bill_Medical? FindBill(Pawn pawn, BodyPartRecord part)
    {
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] is not Bill_Medical medical || medical.Part == null || PartIndex.Of(medical.recipe) == null) continue;
            for (BodyPartRecord? up = part; up != null; up = up.parent)
            {
                if (medical.Part == up) return medical;
            }
        }
        return null;
    }
}

public static partial class TriagePlanner
{
    /// <summary>
    /// Queues the operation that fits a replacement part where one is missing (Medical 0.40.0), through the game's own bill: only parts of
    /// the grade the player set or better, natural ones always and artificial ones unless the patient's beliefs object. The grade set comes
    /// first, and a better one only when none of it can be fitted; within a grade, the best part in stock (Medical 0.45.0, the owner's
    /// answers of 3 Dec 2026). Null, with the reason, when none can be. Never a message for a refusal: a missing part is no emergency, and
    /// the inspect line says why.
    /// </summary>
    static Bill_Medical? TryQueuePart(Pawn pawn, Map map, Hediff missing, bool doctorExists, in OperationLimits limits, PhobosTriageRulesDef rules,
        TriageSettings settings, TriageBillLedger? ledger, out Refusal refusal)
    {
        candidates.Clear();
        candidateRecipes.Clear();
        candidateParts.Clear();
        IReadOnlyList<PartInfo> parts = PartIndex.For(missing.Part.def);
        PartGradeThresholds grades = rules.PartGrades;
        // The grade of the layer the person is served in (Medical 0.58.0); one grade for everybody before.
        PartGrade minimum = settings.GradeFor(TriagePreferences.LayerOf(pawn));
        bool belowGrade = false, objected = false;
        int beliefs = -1;
        for (int i = 0; i < parts.Count; i++)
        {
            PartInfo info = parts[i];
            RecipeDef recipe = info.Recipe;
            // Only what the health tab would offer this body: a human's bionic leg is not an animal's.
            if (!RaceRecipes.Offers(pawn, recipe) || !TryPart(pawn, recipe, missing, out BodyPartRecord? part)) continue;
            if (!PartGradeRule.Meets(info.Efficiency, minimum, grades))
            {
                belowGrade = true;
                continue;
            }
            if (info.Artificial && settings.partsRespectBeliefs)
            {
                if (beliefs < 0) beliefs = PartBeliefs.ObjectsToArtificialParts(pawn) ? 1 : 0;
                if (beliefs == 1)
                {
                    objected = true;
                    continue;
                }
            }
            bool careAllows = Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, info.NeedsMedicine);
            bool violation = recipe.Worker.IsViolationOnPawn(pawn, part, Faction.OfPlayer);
            // In stock and not spoken for by somebody served before them (Medical 0.58.0).
            candidates.Add(new OperationCandidate(recipe.AvailableNow, doctorExists, doctorExists ? BestSurgeon(map, recipe, pawn) : -1f,
                recipe.surgerySuccessChanceFactor, recipe.deathOnFailedSurgeryChance, IngredientsPresent(recipe, map) && PartStock.Free(map, recipe) > 0, info.IngredientCost,
                careAllows, violation, false, PartGradeRule.GradeOf(info.Efficiency, grades), info.Efficiency));
            candidateRecipes.Add(recipe);
            candidateParts.Add(part);
        }
        int chosen = OperationChoiceRule.Choose(candidates, limits, out refusal);
        if (chosen < 0)
        {
            if (candidates.Count == 0) refusal = objected ? Refusal.Belief : belowGrade ? Refusal.BelowGrade : Refusal.NoRecipe;
            if (refusal == Refusal.Belief && Medical.Seen.Wants("medical.triage-part-belief", pawn)) Medical.Seen.Note("medical.triage-part-belief", pawn, missing.Part.Label);
            return null;
        }
        RecipeDef chosenRecipe = candidateRecipes[chosen];
        Bill_Medical? bill = HealthCardUtility.CreateSurgeryBill(pawn, chosenRecipe, candidateParts[chosen], null, false);
        if (bill == null) return null;
        ledger?.Add(bill);
        PartStock.Take(map, chosenRecipe);
        if (settings.messages)
        {
            Messages.Message("PhobosTriage_MessagePartQueued".Translate(pawn.LabelShort.Named("PATIENT"), missing.Part.Label.Named("PART"),
                chosenRecipe.LabelCap.Named("OPERATION")), pawn, MessageTypeDefOf.NeutralEvent);
        }
        if (Medical.Seen.Wants("medical.triage-part", pawn))
        {
            Medical.Seen.Note("medical.triage-part", pawn, chosenRecipe.defName + " for " + missing.Part.Label + ", grade " + minimum);
        }
        string choice = BetterGradeKept(chosen, limits) ? "better-kept" : candidates[chosen].Grade > minimum ? "better-used" : "only-grade";
        if (Medical.Seen.Wants("medical.triage-part-grade", pawn, choice))
        {
            Medical.Seen.Note("medical.triage-part-grade", pawn, chosenRecipe.defName + ", " + candidates[chosen].Grade + " with " + minimum + " set", choice);
        }
        return bill;
    }

    /// <summary>Whether a part of a better grade could have been fitted and was left in stock.</summary>
    static bool BetterGradeKept(int chosen, in OperationLimits limits)
    {
        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].Grade > candidates[chosen].Grade && OperationChoiceRule.RefusalOf(candidates[i], limits) == Refusal.None) return true;
        }
        return false;
    }

    /// <summary>
    /// Whether one of our part bills should stay: the part still missing, the person still set to have parts fitted, the part still of the
    /// grade set, and their beliefs not against it. Withdrawn otherwise, so a part that grew back is never cut off for a new one.
    /// </summary>
    static bool PartBillStillWanted(Pawn pawn, Bill_Medical bill, PartInfo info, bool partsWanted)
    {
        if (!partsWanted || !CareStillAllows(pawn, info.NeedsMedicine) || bill.Part == null || !PartPlanner.StillMissing(pawn, bill.Part)) return false;
        TriageSettings settings = TriageMod.Settings;
        if (!PartGradeRule.Meets(info.Efficiency, settings.GradeFor(TriagePreferences.LayerOf(pawn)), PhobosTriageRulesDef.Current.PartGrades)) return false;
        return !(info.Artificial && settings.partsRespectBeliefs && PartBeliefs.ObjectsToArtificialParts(pawn));
    }
}
