using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// What a patient's body says about a part still on it (Medical 0.58.0): whether it carries a lasting condition a new part would take
/// away, how well it works now, and whether replacing it would take out anything else fitted. Reads only.
/// </summary>
public static class BetterParts
{
    /// <summary>
    /// A lasting bad condition on this very part: one the game calls chronic (a cataract, asthma, a blocked artery, a bad back), an old
    /// scar, or any other bad condition that never clears and takes something away. Never a scar the person's beliefs asked for, a
    /// drug dependency, an infection or anything else that heals or is fought off, or a condition a bill already on them treats.
    /// </summary>
    public static Hediff? LastingCondition(Pawn pawn, BodyPartRecord part)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff.Part != part || !hediff.Visible || !hediff.def.isBad || hediff is Hediff_MissingPart) continue;
            if (IsFitting(hediff) || ConditionReader.IsChemicalDependency(hediff)) continue;
            // The game's own ritual scar (Ideology): wanted, never mended.
            if (ModsConfig.IdeologyActive && hediff.def == HediffDefOf.Scarification) continue;
            if (!Lasting(pawn, hediff)) continue;
            return hediff;
        }
        return null;
    }

    static bool Lasting(Pawn pawn, Hediff hediff)
    {
        if (hediff.def.chronic) return true;
        if (hediff is Hediff_Injury) return hediff.IsPermanent();
        if (hediff.def.tendable || hediff.def.lethalSeverity > 0f) return false;
        if (hediff is HediffWithComps comps && comps.TryGetComp<HediffComp_Immunizable>() != null) return false;
        ConditionReading reading = ConditionReader.Read(pawn, hediff);
        return !reading.Clears && (reading.PartEfficiencyOffset < 0f || reading.CapacityOffset < 0f || reading.CapacityCap < 1f);
    }

    /// <summary>Something fitted: an artificial part or an implant, by the game's own marks.</summary>
    public static bool IsFitting(Hediff hediff) => hediff is Hediff_AddedPart || hediff is Hediff_Implant || hediff.def.countsAsAddedPartOrImplant;

    /// <summary>How well the part works now, by the game's own figure: its injuries and conditions counted, and what is fitted on it.</summary>
    public static float CurrentEfficiency(Pawn pawn, BodyPartRecord part) => PawnCapacityUtility.CalculatePartEfficiency(pawn.health.hediffSet, part);

    /// <summary>
    /// Whether fitting a new part here would take out anything else fitted: an implant on this part, or an artificial part or implant
    /// anywhere under it. The artificial part on this very part is the one being replaced, and comes back out as an item.
    /// </summary>
    public static bool LosesFittings(Pawn pawn, BodyPartRecord part)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff.Part == null || !IsFitting(hediff)) continue;
            if (hediff.Part == part)
            {
                if (hediff is not Hediff_AddedPart) return true;
                continue;
            }
            if (IsUnder(hediff.Part, part)) return true;
        }
        return false;
    }

    /// <summary>Whether <paramref name="part"/> lies somewhere under <paramref name="above"/>.</summary>
    public static bool IsUnder(BodyPartRecord part, BodyPartRecord above)
    {
        for (BodyPartRecord? up = part.parent; up != null; up = up.parent)
        {
            if (up == above) return true;
        }
        return false;
    }

    /// <summary>A part bill already on the patient for a part under this one: a hand's, when the arm is asked about.</summary>
    public static bool BillUnder(Pawn pawn, BodyPartRecord part)
    {
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] is Bill_Medical { Part: { } billed } medical && PartIndex.Of(medical.recipe) != null && IsUnder(billed, part)) return true;
        }
        return false;
    }
}

public static partial class TriagePlanner
{
    static readonly List<PartInfo> stocked = new();
    static readonly List<BodyPartRecord> wantParts = new();
    static readonly List<PartInfo> wantInfos = new();
    static readonly List<OperationCandidate> wantCandidates = new();
    static readonly List<Hediff?> wantConditions = new();

    /// <summary>
    /// Failing parts cured and sound parts upgraded from stock (Medical 0.58.0; the owner's cards of 30 Dec 2026), after the pass that
    /// reads every patient. Only people whose step reaches it, the top layer first; a few patients a pass, so a large colony costs
    /// little; never more patients at once than the player's number, and never while a part is wanted only where none is in stock.
    /// </summary>
    public static void PlanBetterParts(Map map, MapComponent_PhobosTriage comp)
    {
        TriageSettings settings = TriageMod.Settings;
        if (!settings.enabled) return;
        PhobosTriageRulesDef rules = PhobosTriageRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        if (comp.BetterCursor >= comp.BetterSweep.Count)
        {
            if (now < comp.BetterRestUntil) return;
            BuildSweep(map, comp);
            if (comp.BetterSweep.Count == 0)
            {
                comp.BetterRestUntil = now + rules.betterPartsRestTicks;
                return;
            }
        }
        TriageBillLedger? ledger = TriageBillLedger.Current;
        int busy = CountBetterPatients(map, ledger);
        if (!BetterPartRule.RoomFor(busy, settings.partsAtOnce)) return;
        Stocked(map);
        if (stocked.Count == 0)
        {
            // Nothing to fit: this sweep is over, and the next one waits.
            comp.BetterCursor = comp.BetterSweep.Count;
            comp.BetterRestUntil = now + rules.betterPartsRestTicks;
            return;
        }
        var limits = new OperationLimits(settings.maxDeathOnFailureChance, settings.allowViolations, settings.allowRareTools);
        int looked = 0;
        while (comp.BetterCursor < comp.BetterSweep.Count && looked < rules.betterPartsPatientsPerPass && BetterPartRule.RoomFor(busy, settings.partsAtOnce))
        {
            Pawn pawn = comp.BetterSweep[comp.BetterCursor++];
            looked++;
            if (!pawn.Spawned || pawn.Map != map || pawn.Dead || pawn.BillStack == null) continue;
            if (PlanBetterFor(pawn, map, comp.EntryOf(pawn), settings, rules, ledger, limits)) busy++;
        }
        if (comp.BetterCursor >= comp.BetterSweep.Count) comp.BetterRestUntil = now + rules.betterPartsRestTicks;
    }

    /// <summary>Everybody whose step reaches failing parts, the top layer first, then in a fixed order.</summary>
    static void BuildSweep(Map map, MapComponent_PhobosTriage comp)
    {
        comp.BetterSweep.Clear();
        comp.BetterCursor = 0;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (Patients.GroupOf(pawn) == null || TriagePreferences.StepOf(pawn) < PartsStep.Failing) continue;
            comp.BetterSweep.Add(pawn);
        }
        InTurn(comp.BetterSweep);
    }

    static readonly List<(int Place, Pawn Pawn)> turns = new();

    /// <summary>Puts people in the order they are served: the care sheet's rows from the top (the owner's card, "top served first"), then a fixed order. Each is asked once.</summary>
    static void InTurn(List<Pawn> people)
    {
        if (people.Count < 2) return;
        turns.Clear();
        for (int i = 0; i < people.Count; i++) turns.Add((TriagePreferences.PlaceOf(people[i]), people[i]));
        turns.Sort(static (a, b) => a.Place != b.Place ? a.Place.CompareTo(b.Place) : a.Pawn.thingIDNumber.CompareTo(b.Pawn.thingIDNumber));
        for (int i = 0; i < turns.Count; i++) people[i] = turns[i].Pawn;
        turns.Clear();
    }

    /// <summary>Whether a part bill is for a part still on the body: a cure or an upgrade, never a missing part's.</summary>
    static bool IsBetterBill(Pawn pawn, Bill_Medical bill) =>
        bill.Part != null && PartIndex.Of(bill.recipe) != null && !pawn.health.hediffSet.PartIsMissing(bill.Part);

    /// <summary>How many patients on the map hold one of our bills for a part still on the body.</summary>
    static int CountBetterPatients(Map map, TriageBillLedger? ledger)
    {
        if (ledger == null || ledger.Count == 0) return 0;
        int patients = 0;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (HasBetterBill(pawns[i], ledger)) patients++;
        }
        return patients;
    }

    static bool HasBetterBill(Pawn pawn, TriageBillLedger ledger)
    {
        BillStack? stack = pawn.BillStack;
        if (stack == null || stack.Count == 0) return false;
        List<Bill> bills = stack.Bills;
        for (int b = 0; b < bills.Count; b++)
        {
            if (bills[b] is Bill_Medical medical && ledger.IsOurs(medical) && IsBetterBill(pawn, medical)) return true;
        }
        return false;
    }

    /// <summary>The operations whose part is in stock and not spoken for.</summary>
    static void Stocked(Map map)
    {
        stocked.Clear();
        IReadOnlyList<PartInfo> all = PartIndex.All;
        for (int i = 0; i < all.Count; i++)
        {
            if (PartStock.ItemOf(all[i].Recipe) != null && all[i].Recipe.AvailableNow && PartStock.Free(map, all[i].Recipe) > 0) stocked.Add(all[i]);
        }
    }

    /// <summary>
    /// Queues, for one person, every cure and upgrade the stock allows: for each part still on the body the best part of their grade
    /// the rule lets through, failing parts first. True when at least one bill was queued. Someone dying, held from surgery, under no
    /// care, or already waiting for such an operation is left for a later sweep.
    /// </summary>
    static bool PlanBetterFor(Pawn pawn, Map map, TriageEntry? entry, TriageSettings settings, PhobosTriageRulesDef rules, TriageBillLedger? ledger,
        in OperationLimits limits)
    {
        PartsStep step = TriagePreferences.StepOf(pawn);
        if (step < PartsStep.Failing) return false;
        if (entry != null && entry.WorstClass == ConditionClass.Lethal) return false;
        if (ledger != null && HasBetterBill(pawn, ledger)) return false;
        if (!Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, false) || Patients.SurgeryBarred(pawn, out _) || !Doctors.AnyAvailableFor(pawn)) return false;
        PartGrade layerGrade = TriagePreferences.GradeOf(pawn);
        PartGradeThresholds grades = rules.PartGrades;
        int beliefs = -1;
        wantParts.Clear();
        wantInfos.Clear();
        wantCandidates.Clear();
        wantConditions.Clear();
        for (int s = 0; s < stocked.Count; s++)
        {
            PartInfo info = stocked[s];
            RecipeDef recipe = info.Recipe;
            PartGrade grade = PartGradeRule.GradeOf(info.Efficiency, grades);
            if (grade > layerGrade || PartStock.Free(map, recipe) <= 0 || !RaceRecipes.Offers(pawn, recipe)) continue;
            bool beliefObjects = false;
            if (info.Artificial && settings.partsRespectBeliefs)
            {
                if (beliefs < 0) beliefs = PartBeliefs.ObjectsToArtificialParts(pawn) ? 1 : 0;
                beliefObjects = beliefs == 1;
            }
            if (beliefObjects) continue;
            foreach (BodyPartRecord part in recipe.Worker.GetPartsToApplyOn(pawn, recipe))
            {
                if (pawn.health.hediffSet.PartIsMissing(part) || !recipe.AvailableOnNow(pawn, part)) continue;
                Hediff? condition = BetterParts.LastingCondition(pawn, part);
                // A condition some bill already treats is that bill's: it is no reason for a new part.
                if (condition != null && FindBill(pawn, condition) != null) condition = null;
                var reading = new BetterPartReading(step, condition != null, layerGrade, grade, info.Efficiency, BetterParts.CurrentEfficiency(pawn, part),
                    BetterParts.LosesFittings(pawn, part));
                if (BetterPartRule.Judge(reading) != BetterPartVerdict.Fit) continue;
                bool careAllows = Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, info.NeedsMedicine);
                bool violation = recipe.Worker.IsViolationOnPawn(pawn, part, Faction.OfPlayer);
                var candidate = new OperationCandidate(true, true, BestSurgeon(map, recipe, pawn), recipe.surgerySuccessChanceFactor,
                    recipe.deathOnFailedSurgeryChance, IngredientsPresent(recipe, map), info.IngredientCost, careAllows, violation, false, grade, info.Efficiency);
                // Nobody needs this operation to live, so a poor surgeon is refused it (Medical 0.59.0).
                if (OperationChoiceRule.RefusalOf(candidate, limits) != Refusal.None || OperationChoiceRule.ExpectedSuccess(candidate) < settings.leastSuccess) continue;
                int at = wantParts.IndexOf(part);
                if (at < 0)
                {
                    wantParts.Add(part);
                    wantInfos.Add(info);
                    wantCandidates.Add(candidate);
                    wantConditions.Add(condition);
                }
                else if (OperationChoiceRule.Better(candidate, wantCandidates[at], bestGradeFirst: true))
                {
                    wantInfos[at] = info;
                    wantCandidates[at] = candidate;
                }
            }
        }
        bool any = false;
        // Failing parts first, then sound ones: two turns over a short list.
        for (int turn = 0; turn < 2; turn++)
        {
            for (int i = 0; i < wantParts.Count; i++)
            {
                if ((wantConditions[i] != null) != (turn == 0)) continue;
                if (QueueBetter(pawn, map, wantParts[i], wantInfos[i], wantCandidates[i], wantConditions[i], layerGrade, rules, settings, ledger, entry)) any = true;
            }
        }
        return any;
    }

    static bool QueueBetter(Pawn pawn, Map map, BodyPartRecord part, PartInfo info, in OperationCandidate candidate, Hediff? condition, PartGrade layerGrade,
        PhobosTriageRulesDef rules, TriageSettings settings, TriageBillLedger? ledger, TriageEntry? entry)
    {
        RecipeDef recipe = info.Recipe;
        if (pawn.BillStack.Count >= rules.maxBillsPerPatient || PartStock.Free(map, recipe) <= 0) return false;
        // One bill for an arm and its hand would fit the hand and then take it out with the arm.
        if (PartPlanner.FindBill(pawn, part) != null || BetterParts.BillUnder(pawn, part)) return false;
        int level = Surgeons.LeastLevel(map, recipe, pawn, settings.leastSuccess);
        if (level < 0 || !MedicineInStock(map, recipe, pawn, CountBetterPatients(map, ledger))) return false;
        Bill_Medical? bill = HealthCardUtility.CreateSurgeryBill(pawn, recipe, part, null, false);
        if (bill == null) return false;
        bill.allowedSkillRange.min = level;
        ledger?.Add(bill);
        PartStock.Take(map, recipe);
        if (entry != null && condition != null && entry.Worst == condition)
        {
            entry.Queued = recipe;
            entry.Feasible = true;
        }
        if (settings.messages)
        {
            Messages.Message(condition != null
                ? "PhobosTriage_MessageCureQueued".Translate(pawn.LabelShort.Named("PATIENT"), part.Label.Named("PART"), condition.LabelBase.Named("CONDITION"), recipe.LabelCap.Named("OPERATION"))
                : "PhobosTriage_MessageUpgradeQueued".Translate(pawn.LabelShort.Named("PATIENT"), part.Label.Named("PART"), recipe.LabelCap.Named("OPERATION")),
                pawn, MessageTypeDefOf.NeutralEvent);
        }
        if (Medical.Seen.On)
        {
            // Read back from the body and the bill, never from what was just decided.
            string variant = condition != null ? "cure" : "upgrade";
            float before = BetterParts.CurrentEfficiency(pawn, part);
            PartGrade grade = PartGradeRule.GradeOf(info.Efficiency, rules.PartGrades);
            int waiting = CountBetterPatients(map, ledger);
            bool held = bill.recipe == recipe && bill.Part == part && info.Efficiency > before && grade <= layerGrade && !pawn.health.hediffSet.PartIsMissing(part)
                && (condition != null || grade == layerGrade) && waiting <= System.Math.Max(1, settings.partsAtOnce);
            if (Medical.Seen.WantsResult("medical.triage-better-part", held, pawn, variant)) Medical.Seen.Result("medical.triage-better-part", held, pawn, recipe.defName + " for " + part.Label + (condition != null ? ", for " + condition.def.defName : ""), variant,
                new[]
                {
                    new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", info.Efficiency),
                    new KeyValuePair<string, double>("grade", (int)grade), new KeyValuePair<string, double>("layerGrade", (int)layerGrade),
                    new KeyValuePair<string, double>("layer", (int)TriagePreferences.LayerOf(pawn)),
                    new KeyValuePair<string, double>("waiting", waiting), new KeyValuePair<string, double>("atOnce", settings.partsAtOnce),
                });
        }
        return true;
    }

    /// <summary>
    /// Whether one of our bills for a part still on the body should stay: the rule still says fit it, with the person's step, layer and
    /// beliefs as they are now and the body as it is now, their care allows it, and everything for it is still on the map. Withdrawn otherwise, so a cured eye is never replaced a second time.
    /// </summary>
    static bool BetterBillStillWanted(Pawn pawn, Bill_Medical bill, PartInfo info)
    {
        if (bill.Part == null || !CareStillAllows(pawn, info.NeedsMedicine) || !ElectiveStillPossible(pawn, bill)) return false;
        TriageSettings settings = TriageMod.Settings;
        Hediff? condition = BetterParts.LastingCondition(pawn, bill.Part);
        bool beliefObjects = info.Artificial && settings.partsRespectBeliefs && PartBeliefs.ObjectsToArtificialParts(pawn);
        var reading = new BetterPartReading(TriagePreferences.StepOf(pawn), condition != null, TriagePreferences.GradeOf(pawn),
            PartGradeRule.GradeOf(info.Efficiency, PhobosTriageRulesDef.Current.PartGrades), info.Efficiency, BetterParts.CurrentEfficiency(pawn, bill.Part),
            BetterParts.LosesFittings(pawn, bill.Part), beliefObjects);
        return BetterPartRule.Judge(reading) == BetterPartVerdict.Fit;
    }
}
