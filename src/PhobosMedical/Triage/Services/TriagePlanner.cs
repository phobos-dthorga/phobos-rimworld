using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>One patient as the last pass read them. Derived, never saved.</summary>
public sealed class TriageEntry
{
    public Pawn Pawn = null!;
    public TriageCategory Category;
    public float Score;
    public float HoursToDeath = float.PositiveInfinity;
    public ConditionClass WorstClass;
    /// <summary>The condition that set the tag, or null for a patient with nothing classed.</summary>
    public Hediff? Worst;
    /// <summary>The bill that will fix the worst condition, ours or the player's.</summary>
    public RecipeDef? Queued;
    /// <summary>Why nothing is queued for the worst condition, when it needed something.</summary>
    public Refusal Refusal;
    /// <summary>The worst condition is lethal and field care cannot hold it.</summary>
    public bool NeedsOperation;
    /// <summary>A bill for the worst condition is on the patient, ours or the player's, or would be but for a hold.</summary>
    public bool Feasible;
    /// <summary>The worst condition's operation is held by something another mod registered (a patient in a pressure chamber).</summary>
    public bool Held;
    /// <summary>Why surgery on this patient must wait, already translated by the mod that owns the hold; null when nothing holds it.</summary>
    public string? HoldReason;
}

/// <summary>
/// The one service that decides: reads every patient the doctors look after, classes their conditions by effect, queues the
/// operation the rules choose through the game's own bill, withdraws the mod's own bills once a condition is gone, and tags
/// each patient for the doctors' order of work. The map component calls it on the rules Def's interval; nothing else mutates.
/// </summary>
public static partial class TriagePlanner
{
    static readonly List<OperationCandidate> candidates = new();
    static readonly List<RecipeDef> candidateRecipes = new();
    static readonly List<BodyPartRecord?> candidateParts = new();
    static readonly Dictionary<RecipeDef, bool> ingredientsPresent = new();
    /// <summary>The best surgeon's chance for a recipe, for this pass: reading it asks every colonist for a stat the game does not keep.</summary>
    static readonly Dictionary<RecipeDef, float> bestSurgeon = new();
    static readonly Dictionary<Hediff, ConditionClass> classes = new();
    static readonly List<Bill> ownBills = new();
    /// <summary>Patients and conditions already told about: one "no one can operate" message each. Derived; a reload may repeat one.</summary>
    static readonly HashSet<(int, HediffDef)> told = new();
    /// <summary>Patients and conditions already told their operation must wait. Derived, like the set above.</summary>
    static readonly HashSet<(int, HediffDef)> toldHeld = new();
    /// <summary>Patients and conditions already sent the healer serum's letter (Medical 0.33.0). Derived, like the sets above.</summary>
    static readonly HashSet<(int, HediffDef)> toldSerum = new();

    public static void Run(Map map, List<TriageEntry> entries, List<Thing> patientsWithBills)
    {
        entries.Clear();
        patientsWithBills.Clear();
        ingredientsPresent.Clear();
        bestSurgeon.Clear();
        PartStock.Begin();
        medicineFor.Clear();
        TriageSettings settings = TriageMod.Settings;
        PhobosTriageRulesDef rules = PhobosTriageRulesDef.Current;
        TriageBillLedger? ledger = TriageBillLedger.Current;
        ledger?.Prune();
        var limits = new OperationLimits(settings.maxDeathOnFailureChance, settings.allowViolations, settings.allowRareTools);
        ClassThresholds thresholds = rules.Thresholds;
        TriageBands bands = rules.Bands;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        patients.Clear();
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            // A patient something holds from surgery (another mod's registered bar) is left out of the doctors' ordered list.
            if (pawn.BillStack != null && pawn.InBed() && pawn.BillStack.AnyShouldDoNow && !Patients.SurgeryBarred(pawn, out _)) patientsWithBills.Add(pawn);
            if (Patients.GroupOf(pawn) != null) patients.Add(pawn);
        }
        // The top layer first (Medical 0.58.0), so where two people want the one part in stock it goes to the higher layer.
        if (settings.enabled && patients.Count > 1) patients.Sort(ByLayer);
        for (int i = 0; i < patients.Count; i++) entries.Add(Assess(patients[i], map, settings, rules, ledger, limits, thresholds, bands));
        patients.Clear();
    }

    /// <summary>The people of this pass, in the order they are served.</summary>
    static readonly List<Pawn> patients = new();

    static TriageEntry Assess(Pawn pawn, Map map, TriageSettings settings, PhobosTriageRulesDef rules, TriageBillLedger? ledger, in OperationLimits limits,
        in ClassThresholds thresholds, in TriageBands bands)
    {
        var entry = new TriageEntry { Pawn = pawn };
        TriageAuthority authority = settings.enabled ? (TriageAuthority)PatientPreferences.Choice(pawn, TriagePreferences.Authority) : TriageAuthority.None;
        bool careOk = Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, false);
        bool doctorExists = Doctors.AnyAvailableFor(pawn);
        // Replacement parts have their own switch, by group and per person (Medical 0.40.0), apart from how far the doctors may go.
        bool partsWanted = BetterPartRule.MissingWanted(TriagePreferences.StepOf(pawn));
        // While something holds this patient from surgery, nothing new is queued and no bill is withdrawn for it (agent choice, 7 Nov 2026).
        bool barred = Patients.SurgeryBarred(pawn, out string? holdReason);
        entry.HoldReason = holdReason;
        float bleedHours = ConditionDanger.HoursUntilBloodLossDeath(pawn);
        classes.Clear();
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (!hediff.Visible || !hediff.def.isBad) continue;
            // Drug addictions and dependencies are never operated on, tagged or messaged (owner, 6 Nov 2026).
            if (rules.excludeChemicalDependencies && ConditionReader.IsChemicalDependency(hediff)) continue;
            // A missing part with nothing fitted over it: a replacement part, queued on its own switch (Medical 0.40.0).
            Bill_Medical? partBill = null;
            Refusal partRefusal = Refusal.None;
            if (hediff is Hediff_MissingPart && hediff.Part != null && PartPlanner.Replaceable(pawn, hediff.Part))
            {
                partBill = PartPlanner.FindBill(pawn, hediff.Part);
                if (partBill == null && partsWanted && careOk && !barred && pawn.BillStack.Count < rules.maxBillsPerPatient)
                    partBill = TryQueuePart(pawn, map, hediff, doctorExists, limits, rules, settings, ledger, out partRefusal);
            }
            ConditionReading reading = ConditionReader.Read(pawn, hediff);
            ConditionClass conditionClass = ConditionClassRule.Classify(reading, thresholds);
            IReadOnlyList<OperationInfo> operations = OperationIndex.For(hediff.def);
            // A condition that neither kills nor cripples matters only when "any repair" is allowed and an operation fixes it.
            if (conditionClass == ConditionClass.Other && (operations.Count == 0 || !AuthorityRule.Allows(authority, ConditionClass.Other))) continue;
            classes[hediff] = conditionClass;
            float hours = Framework.Rules.ConditionDangerRule.ExpectedHoursToDeath(reading.DeathMtbDays, reading.Severity, reading.LethalSeverity,
                reading.SeverityPerDay, hediff.BleedRate > 0f ? bleedHours : -1f);
            Bill_Medical? existing = FindBill(pawn, hediff) ?? partBill;
            Refusal refusal = partRefusal;
            bool held = false;
            // Only a condition some operation removes is ever queued or reported: oxygen, rest and time are not operations.
            if (existing == null && operations.Count > 0 && careOk && AuthorityRule.Allows(authority, conditionClass) && pawn.BillStack.Count < rules.maxBillsPerPatient)
            {
                if (barred)
                {
                    held = true;
                    TellHeld(pawn, hediff, conditionClass, holdReason!, settings);
                }
                else
                {
                    existing = TryQueue(pawn, map, hediff, conditionClass, operations, doctorExists, limits, rules, settings, ledger, out refusal);
                }
            }
            if (existing != null && barred) held = true;
            bool needsOperation = conditionClass == ConditionClass.Lethal && !hediff.def.tendable && operations.Count > 0;
            // A held operation is waiting, not impossible: the patient is tagged by their clock, never expectant.
            bool feasible = existing != null || held;
            if (conditionClass == ConditionClass.Other) continue;
            if (conditionClass > entry.WorstClass || (conditionClass == entry.WorstClass && hours < entry.HoursToDeath))
            {
                entry.WorstClass = conditionClass;
                entry.HoursToDeath = hours;
                entry.Worst = hediff;
                entry.Queued = existing?.recipe;
                entry.Refusal = refusal;
                entry.NeedsOperation = needsOperation;
                entry.Feasible = feasible;
                entry.Held = held;
            }
        }
        // The healer serum (Medical 0.33.0): only while the switch is on, the patient's care and authority allow a life-saving act, and the
        // game's own choice of what the item mends is the condition killing them, so the item is never spent on something else.
        bool serumWanted = settings.enabled && settings.healerSerum && HealerSerum.Recipes.Count > 0 && careOk && !barred
            && AuthorityRule.Allows(authority, ConditionClass.Lethal) && entry.Worst != null && entry.WorstClass == ConditionClass.Lethal
            && HealerSerum.WouldMend(pawn, entry.Worst);
        if (ledger != null) WithdrawStale(pawn, ledger, authority, serumWanted, partsWanted);
        var reading2 = new PatientReading(entry.HoursToDeath, entry.WorstClass, ConditionReader.LowestVital(pawn), entry.NeedsOperation, entry.Feasible);
        entry.Category = TriageRule.Categorise(reading2, bands);
        if (entry.Category == TriageCategory.Expectant && HealerSerum.Recipes.Count > 0)
        {
            Bill_Medical? serum = HealerSerum.OnBills(pawn);
            if (serum == null && serumWanted && pawn.BillStack.Count < rules.maxBillsPerPatient) serum = TryQueueSerum(pawn, map, entry.Worst!, doctorExists, rules, ledger);
            if (serum != null)
            {
                // Something can be done now: the patient is tagged by their clock, as for any operation on its way.
                entry.Queued = serum.recipe;
                entry.Feasible = true;
                reading2 = new PatientReading(entry.HoursToDeath, entry.WorstClass, ConditionReader.LowestVital(pawn), entry.NeedsOperation, true);
                entry.Category = TriageRule.Categorise(reading2, bands);
            }
        }
        entry.Score = TriageRule.Score(entry.Category, entry.HoursToDeath, bands.UrgentHours);
        return entry;
    }

    /// <summary>
    /// Queues the game's own operation that gives a healer serum, through the game's own bill, and says so in a letter once per patient and
    /// condition (the owner's card of 27 Nov 2026: a letter when one is spent). Null when none is in stock, its research is not done, or no
    /// doctor is free.
    /// </summary>
    static Bill_Medical? TryQueueSerum(Pawn pawn, Map map, Hediff condition, bool doctorExists, PhobosTriageRulesDef rules, TriageBillLedger? ledger)
    {
        if (!doctorExists) return null;
        IReadOnlyList<RecipeDef> recipes = HealerSerum.Recipes;
        for (int i = 0; i < recipes.Count; i++)
        {
            RecipeDef recipe = recipes[i];
            if (!recipe.AvailableNow || !recipe.AvailableOnNow(pawn) || !IngredientsPresent(recipe, map)) continue;
            Bill_Medical? bill = HealthCardUtility.CreateSurgeryBill(pawn, recipe, null, null, false);
            if (bill == null) continue;
            ledger?.Add(bill);
            if (rules.lethalBillsToTop)
            {
                int index = pawn.BillStack.IndexOf(bill);
                if (index > 0) pawn.BillStack.Reorder(bill, -index);
            }
            if (toldSerum.Add((pawn.thingIDNumber, condition.def)))
            {
                ThingDef item = recipe.ingredients[0].FixedIngredient;
                Find.LetterStack.ReceiveLetter("PhobosTriage_LetterSerumLabel".Translate(item.LabelCap.Named("ITEM")),
                    "PhobosTriage_LetterSerum".Translate(pawn.LabelShort.Named("PATIENT"), condition.LabelBase.Named("CONDITION"), item.label.Named("ITEM")),
                    LetterDefOf.NeutralEvent, pawn);
            }
            if (Medical.Seen.Wants("medical.triage-healer-serum", pawn)) Medical.Seen.Note("medical.triage-healer-serum", pawn, condition.def.defName);
            return bill;
        }
        return null;
    }

    /// <summary>Queues the best feasible operation for a condition through the game's own bill, or says why none can be.</summary>
    static Bill_Medical? TryQueue(Pawn pawn, Map map, Hediff hediff, ConditionClass conditionClass, IReadOnlyList<OperationInfo> operations, bool doctorExists,
        in OperationLimits limits, PhobosTriageRulesDef rules, TriageSettings settings, TriageBillLedger? ledger, out Refusal refusal)
    {
        candidates.Clear();
        candidateRecipes.Clear();
        candidateParts.Clear();
        for (int i = 0; i < operations.Count; i++)
        {
            OperationInfo operation = operations[i];
            RecipeDef recipe = operation.Recipe;
            if (!TryPart(pawn, recipe, hediff, out BodyPartRecord? part)) continue;
            bool researchDone = recipe.AvailableNow;
            float best = doctorExists ? BestSurgeon(map, recipe, pawn) : -1f;
            bool present = IngredientsPresent(recipe, map);
            bool careAllows = Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, operation.NeedsMedicine);
            bool violation = recipe.Worker.IsViolationOnPawn(pawn, part, Faction.OfPlayer);
            candidates.Add(new OperationCandidate(researchDone, doctorExists, best, recipe.surgerySuccessChanceFactor, recipe.deathOnFailedSurgeryChance,
                present, operation.IngredientCost, careAllows, violation, operation.NeedsRareTool));
            candidateRecipes.Add(recipe);
            candidateParts.Add(part);
        }
        int chosen = OperationChoiceRule.Choose(candidates, limits, out refusal);
        if (chosen < 0)
        {
            if (conditionClass == ConditionClass.Lethal && settings.messages && told.Add((pawn.thingIDNumber, hediff.def)))
            {
                Messages.Message("PhobosTriage_MessageNoOne".Translate(pawn.LabelShort.Named("PATIENT"), hediff.LabelBase.Named("CONDITION"),
                    TriageText.RefusalText(refusal).Named("WHY")), pawn, MessageTypeDefOf.NegativeEvent);
            }
            return null;
        }
        RecipeDef chosenRecipe = candidateRecipes[chosen];
        Bill_Medical? bill = HealthCardUtility.CreateSurgeryBill(pawn, chosenRecipe, candidateParts[chosen], null, false);
        if (bill == null) return null;
        ledger?.Add(bill);
        if (conditionClass == ConditionClass.Lethal && rules.lethalBillsToTop)
        {
            int index = pawn.BillStack.IndexOf(bill);
            if (index > 0) pawn.BillStack.Reorder(bill, -index);
        }
        if (settings.messages)
        {
            Messages.Message("PhobosTriage_MessageQueued".Translate(pawn.LabelShort.Named("PATIENT"), chosenRecipe.LabelCap.Named("OPERATION"),
                hediff.LabelBase.Named("CONDITION")), pawn, MessageTypeDefOf.NeutralEvent);
        }
        return bill;
    }

    /// <summary>One message per patient and killing condition while its operation must wait, with the reason the hold's owner gave.</summary>
    static void TellHeld(Pawn pawn, Hediff hediff, ConditionClass conditionClass, string reason, TriageSettings settings)
    {
        if (conditionClass != ConditionClass.Lethal || !settings.messages || !toldHeld.Add((pawn.thingIDNumber, hediff.def))) return;
        Messages.Message("PhobosTriage_MessageHeld".Translate(pawn.LabelShort.Named("PATIENT"), hediff.LabelBase.Named("CONDITION"), reason.Named("WHY")),
            pawn, MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>The part the recipe would be billed on for this condition, or false when the recipe does not apply right now.</summary>
    static bool TryPart(Pawn pawn, RecipeDef recipe, Hediff hediff, out BodyPartRecord? part)
    {
        part = null;
        if (!recipe.targetsBodyPart) return recipe.AvailableOnNow(pawn);
        if (hediff.Part == null) return false;
        foreach (BodyPartRecord candidate in recipe.Worker.GetPartsToApplyOn(pawn, recipe))
        {
            if (candidate == hediff.Part && recipe.AvailableOnNow(pawn, candidate))
            {
                part = candidate;
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The best surgeon's chance for this recipe, read once per pass. A patient who could doctor right now is left out of their own
    /// operation, so their answer is worked out for them alone; everyone else, lying down or not a doctor, shares one answer.
    /// </summary>
    static float BestSurgeon(Map map, RecipeDef recipe, Pawn patient)
    {
        if (Doctors.CanDoctorNow(patient)) return Doctors.BestSurgeonSuccess(map, recipe, patient);
        if (!bestSurgeon.TryGetValue(recipe, out float best))
        {
            best = Doctors.BestSurgeonSuccess(map, recipe, null);
            bestSurgeon[recipe] = best;
        }
        return best;
    }

    static bool IngredientsPresent(RecipeDef recipe, Map map)
    {
        if (ingredientsPresent.TryGetValue(recipe, out bool present)) return present;
        present = !recipe.PotentiallyMissingIngredients(null, map).Any();
        ingredientsPresent[recipe] = present;
        return present;
    }

    /// <summary>A bill already on the patient, ours or the player's, that treats this condition on this part.</summary>
    static Bill_Medical? FindBill(Pawn pawn, Hediff hediff)
    {
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] is Bill_Medical medical && OperationIndex.Treats(medical.recipe, hediff.def) && (medical.Part == null || medical.Part == hediff.Part)) return medical;
        }
        return null;
    }

    /// <summary>
    /// Whether the person's medical care still allows an operation already ordered: never under no care, nor under no medicine when it
    /// needs some (every kind of bill of ours since Medical 0.59.0). A bill nobody may do would only keep them in bed.
    /// </summary>
    static bool CareStillAllows(Pawn pawn, bool needsMedicine) => Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, needsMedicine);

    static bool NeedsMedicine(RecipeDef recipe, HediffDef condition)
    {
        IReadOnlyList<OperationInfo> operations = OperationIndex.For(condition);
        for (int i = 0; i < operations.Count; i++)
        {
            if (operations[i].Recipe == recipe) return operations[i].NeedsMedicine;
        }
        return false;
    }

    /// <summary>
    /// Withdraws our bills whose condition is gone, or that the player's care level or the pawn's authority no longer allows. A healer serum
    /// of ours names no condition, so it stays only while it is still wanted: the condition it would mend is still the one killing them. A
    /// replacement part of ours stays only while the part is missing and the person's settings still want it (Medical 0.40.0), and one for
    /// a part still on the body only while the rule would still fit it (Medical 0.58.0); an empty stack of ours in the same way (0.59.0).
    /// </summary>
    static void WithdrawStale(Pawn pawn, TriageBillLedger ledger, TriageAuthority authority, bool serumWanted, bool partsWanted)
    {
        ledger.OnStack(pawn.BillStack, ownBills);
        for (int i = 0; i < ownBills.Count; i++)
        {
            if (ownBills[i] is not Bill_Medical bill) continue;
            if (HealerSerum.IsSerum(bill.recipe))
            {
                if (!serumWanted) ledger.Withdraw(bill);
                continue;
            }
            if (PartIndex.Of(bill.recipe) is { } part)
            {
                bool wanted = IsBetterBill(pawn, bill) ? BetterBillStillWanted(pawn, bill, part) : PartBillStillWanted(pawn, bill, part, partsWanted);
                if (!wanted) ledger.Withdraw(bill);
                continue;
            }
            if (StackOperations.Of(bill.recipe) is { } stack)
            {
                if (!StackBillStillWanted(pawn, bill, stack)) ledger.Withdraw(bill);
                continue;
            }
            Hediff? target = null;
            foreach (KeyValuePair<Hediff, ConditionClass> pair in classes)
            {
                if (OperationIndex.Treats(bill.recipe, pair.Key.def) && (bill.Part == null || bill.Part == pair.Key.Part))
                {
                    target = pair.Key;
                    break;
                }
            }
            if (target == null || !CareStillAllows(pawn, NeedsMedicine(bill.recipe, target.def)) || !AuthorityRule.Allows(authority, classes[target])) ledger.Withdraw(bill);
        }
    }
}
