using System.Collections.Generic;
using Phobos.Framework.Health;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// What every operation nobody needs has in common (Medical 0.59.0): a cure or an upgrade with a new part, and an empty stack. A bill for
/// one sends somebody healthy to bed for as long as a doctor is up, whether or not it can be done, so it is ordered only when
/// everything for it is here, and taken back as soon as something is not.
/// </summary>
public static partial class TriagePlanner
{
    static readonly Dictionary<RecipeDef, IngredientCount?> medicineOf = new();
    /// <summary>How much medicine the map holds for an operation at a care level, for this pass.</summary>
    static readonly Dictionary<(RecipeDef, MedicalCareCategory), float> medicineFor = new();

    /// <summary>Whether this person waits for such an operation of ours.</summary>
    internal static bool AwaitsElective(Pawn pawn)
    {
        if (TriageBillLedger.Current is not { } ledger || pawn.BillStack is not { } stack) return false;
        List<Bill> bills = stack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] is Bill_Medical bill && ledger.IsOurs(bill) && (StackOperations.Of(bill.recipe) != null || IsBetterBill(pawn, bill))) return true;
        }
        return false;
    }

    /// <summary>
    /// Whether an elective bill of ours can still be done: its part or stack and enough medicine are on the map, and so is a surgeon good
    /// enough. The level it asks for is worked out afresh each time, so it follows the player's slider and the doctors as they are. A
    /// bill is left alone while a surgeon has the patient: what is missing then is in the surgeon's hands.
    /// </summary>
    static bool ElectiveStillPossible(Pawn pawn, Bill_Medical bill)
    {
        Map map = pawn.Map;
        if (map.reservationManager.IsReservedByAnyoneOf(pawn, Faction.OfPlayer)) return true;
        if (PartStock.ItemOf(bill.recipe) is { } item && PartStock.OnMap(map, item) <= 0) return false;
        if (!MedicineInStock(map, bill.recipe, pawn, 0)) return false;
        int level = Surgeons.LeastLevel(map, bill.recipe, pawn, TriageMod.Settings.leastSuccess);
        if (level < 0) return false;
        bill.allowedSkillRange.min = level;
        return true;
    }

    /// <summary>
    /// Whether the map holds enough medicine that this person's care level allows, beside what others already waiting will use. The game's
    /// own list of an operation's missing goods asks for any medicine at all, so a slave kept to herbs would be given a bill nobody
    /// could ever do.
    /// </summary>
    static bool MedicineInStock(Map map, RecipeDef recipe, Pawn pawn, int othersWaiting)
    {
        if (MedicineOf(recipe) is not { } medicine) return true;
        MedicalCareCategory care = Patients.CareLevel(pawn);
        var key = (recipe, care);
        if (!medicineFor.TryGetValue(key, out float held))
        {
            foreach (ThingDef def in medicine.filter.AllowedThingDefs)
            {
                if (!def.IsMedicine || !care.AllowsMedicine(def)) continue;
                int count = PartStock.OnMap(map, def);
                // Without mixing, the whole amount must be of one kind.
                if (recipe.allowMixingIngredients) held += count;
                else if (count > held) held = count;
            }
            medicineFor[key] = held;
        }
        return held >= medicine.GetBaseCount() * (1 + othersWaiting);
    }

    static IngredientCount? MedicineOf(RecipeDef recipe)
    {
        if (medicineOf.TryGetValue(recipe, out IngredientCount? medicine)) return medicine;
        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Count && medicine == null; i++)
            {
                foreach (ThingDef def in recipe.ingredients[i].filter.AllowedThingDefs)
                {
                    if (!def.IsMedicine) continue;
                    medicine = recipe.ingredients[i];
                    break;
                }
            }
        }
        medicineOf[recipe] = medicine;
        return medicine;
    }
}
