using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

public static partial class TriagePlanner
{
    static readonly List<(Pawn Pawn, int Group, bool Wishes)> stackless = new();

    /// <summary>
    /// Empty stacks fitted in living people from stock (Medical 0.59.0; the owner's cards of 30 Dec 2026), after the passes for conditions
    /// and parts. Never more people at once than the player's number. The people are gathered afresh each time there is room, so someone
    /// newly chosen takes their proper turn; when nobody can be given one, the next look waits an hour in game.
    /// </summary>
    public static void PlanStacks(Map map, MapComponent_PhobosTriage comp)
    {
        TriageSettings settings = TriageMod.Settings;
        int now = Find.TickManager.TicksGame;
        if (!settings.enabled || !StackOperations.Exist || now < comp.StackRestUntil) return;
        TriageBillLedger? ledger = TriageBillLedger.Current;
        int busy = CountStackPatients(map, ledger);
        if (!BetterPartRule.RoomFor(busy, settings.stacksAtOnce)) return;
        PhobosTriageRulesDef rules = PhobosTriageRulesDef.Current;
        var limits = new OperationLimits(settings.maxDeathOnFailureChance, settings.allowViolations, settings.allowRareTools);
        bool any = false;
        IReadOnlyList<StackOperation> operations = StackOperations.All;
        for (int o = 0; o < operations.Count; o++)
        {
            StackOperation operation = operations[o];
            if (!operation.Recipe.AvailableNow || PartStock.Free(map, operation.Recipe) <= 0) continue;
            GatherStackless(map, operation);
            for (int i = 0; i < stackless.Count && BetterPartRule.RoomFor(busy, settings.stacksAtOnce); i++)
            {
                Pawn pawn = stackless[i].Pawn;
                if (!TryQueueStack(pawn, map, operation, comp.EntryOf(pawn), settings, rules, ledger, limits, busy)) continue;
                busy++;
                any = true;
            }
        }
        stackless.Clear();
        if (!any) comp.StackRestUntil = now + rules.betterPartsRestTicks;
    }

    /// <summary>Everybody who should have a stack and has none coming, in the order they are served.</summary>
    static void GatherStackless(Map map, StackOperation operation)
    {
        stackless.Clear();
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn.BillStack == null || StackOperations.GroupOf(pawn) is not { } group || !TriagePreferences.StackWanted(pawn)) continue;
            stackless.Add((pawn, (int)group, StackOperations.Wishes(pawn, operation)));
        }
        if (stackless.Count > 1) stackless.Sort((a, b) => StackRule.Order(a.Group, a.Wishes, a.Pawn.thingIDNumber, b.Group, b.Wishes, b.Pawn.thingIDNumber));
    }

    /// <summary>Someone with a wound to tend or still healing: the doctors wait until they are well. So nobody is operated on again at once
    /// after an operation that failed, with nothing to remember about it.</summary>
    static bool Hurt(Pawn pawn)
    {
        if (pawn.health.HasHediffsNeedingTend()) return true;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_Injury injury && injury.Visible && !injury.IsPermanent()) return true;
        }
        return false;
    }

    static bool IsStackBill(Bill bill) => bill is Bill_Medical medical && StackOperations.Of(medical.recipe) != null;

    /// <summary>How many people on the map hold one of our bills for a stack.</summary>
    static int CountStackPatients(Map map, TriageBillLedger? ledger)
    {
        if (ledger == null || ledger.Count == 0) return 0;
        int count = 0;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            List<Bill>? bills = pawns[i].BillStack?.Bills;
            if (bills == null) continue;
            for (int b = 0; b < bills.Count; b++)
            {
                if (!IsStackBill(bills[b]) || !ledger.IsOurs(bills[b])) continue;
                count++;
                break;
            }
        }
        return count;
    }

    /// <summary>
    /// A bill on this part that is not our own stack bill: the player's own stack, a receiver, or anything else on the neck. It goes first,
    /// so a body meant for a receiver is never given a stack that would shut the receiver out.
    /// </summary>
    static bool OtherBillOn(Pawn pawn, BodyPartRecord part, Bill? ours)
    {
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] != ours && bills[i] is Bill_Medical medical && medical.Part == part) return true;
        }
        return false;
    }

    static StackVerdict JudgeStack(Pawn pawn, StackOperation operation, BodyPartRecord? part, Bill? ours, bool hurt = false) => StackRule.Judge(new StackReading(
        TriagePreferences.StackWanted(pawn), EmptyBodies.IsEmpty(pawn), part != null, part != null && OtherBillOn(pawn, part, ours),
        TriageMod.Settings.partsRespectBeliefs && StackOperations.Objects(pawn, operation), hurt));

    /// <summary>What the rule says of this person now, for the dev log. Our own bill, when there is one, does not count as somebody else's.</summary>
    public static StackVerdict StackVerdictOf(Pawn pawn)
    {
        StackOperation operation = StackOperations.All[0];
        Bill? ours = null;
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count && ours == null; i++)
        {
            if (IsStackBill(bills[i]) && TriageBillLedger.Current?.IsOurs(bills[i]) == true) ours = bills[i];
        }
        return JudgeStack(pawn, operation, StackOperations.PartFor(pawn, operation.Recipe), ours, ours == null && Hurt(pawn));
    }

    static bool TryQueueStack(Pawn pawn, Map map, StackOperation operation, TriageEntry? entry, TriageSettings settings, PhobosTriageRulesDef rules,
        TriageBillLedger? ledger, in OperationLimits limits, int othersWaiting)
    {
        RecipeDef recipe = operation.Recipe;
        if (entry != null && entry.WorstClass == ConditionClass.Lethal) return false;
        if (PartStock.Free(map, recipe) <= 0 || pawn.BillStack.Count >= rules.maxBillsPerPatient) return false;
        if (!Patients.CareAllows(pawn, MedicalCareCategory.NoMeds, operation.NeedsMedicine) || Patients.SurgeryBarred(pawn, out _) || !Doctors.AnyAvailableFor(pawn)) return false;
        BodyPartRecord? part = StackOperations.PartFor(pawn, recipe);
        if (JudgeStack(pawn, operation, part, null, Hurt(pawn)) != StackVerdict.Fit || !MedicineInStock(map, recipe, pawn, othersWaiting)) return false;
        // Nobody needs this operation, so a poor surgeon is refused it and the bill asks for a good one.
        int level = Surgeons.LeastLevel(map, recipe, pawn, settings.leastSuccess);
        if (level < 0) return false;
        var candidate = new OperationCandidate(true, true, BestSurgeon(map, recipe, pawn), recipe.surgerySuccessChanceFactor, recipe.deathOnFailedSurgeryChance,
            IngredientsPresent(recipe, map), operation.IngredientCost, true, recipe.Worker.IsViolationOnPawn(pawn, part, Faction.OfPlayer), false);
        if (OperationChoiceRule.RefusalOf(candidate, limits) != Refusal.None) return false;
        Bill_Medical? bill = HealthCardUtility.CreateSurgeryBill(pawn, recipe, part, null, false);
        if (bill == null) return false;
        bill.allowedSkillRange.min = level;
        ledger?.Add(bill);
        PartStock.Take(map, recipe);
        if (settings.messages)
        {
            Messages.Message("PhobosTriage_MessageStackQueued".Translate(pawn.LabelShort.Named("PATIENT"), recipe.LabelCap.Named("OPERATION")), pawn,
                MessageTypeDefOf.NeutralEvent);
        }
        if (Medical.Seen.On)
        {
            // Read back from the person and the bill, never from what was just decided.
            PatientGroup group = StackOperations.GroupOf(pawn) ?? PatientGroup.Guest;
            bool groupOn = settings.StackFor(group);
            bool objects = StackOperations.Objects(pawn, operation);
            string variant = objects ? "beliefs object" : groupOn ? group.ToString() : group + " by button";
            int waiting = CountStackPatients(map, ledger);
            bool held = bill.recipe == recipe && bill.Part == part && recipe.AvailableOnNow(pawn, bill.Part) && !EmptyBodies.IsEmpty(pawn)
                && TriagePreferences.StackWanted(pawn) && waiting <= System.Math.Max(1, settings.stacksAtOnce) && !(objects && settings.partsRespectBeliefs);
            if (Medical.Seen.WantsResult("medical.triage-stack", held, pawn, variant)) Medical.Seen.Result("medical.triage-stack", held, pawn, recipe.defName, variant,
                new[]
                {
                    new KeyValuePair<string, double>("waiting", waiting), new KeyValuePair<string, double>("atOnce", settings.stacksAtOnce),
                    new KeyValuePair<string, double>("groupOn", groupOn ? 1 : 0), new KeyValuePair<string, double>("objects", objects ? 1 : 0),
                    new KeyValuePair<string, double>("respected", settings.partsRespectBeliefs ? 1 : 0),
                    new KeyValuePair<string, double>("asksMedicine", bill.allowedSkillRange.min),
                    new KeyValuePair<string, double>("stockLeft", PartStock.Free(map, recipe)),
                });
        }
        return true;
    }

    /// <summary>
    /// Whether one of our stack bills should stay: the person still set to have one, still without one, nobody's bill of another kind on
    /// the same part, their beliefs not against it, their care allowing it, and everything for it still on the map. Never withdrawn for a
    /// wound: that may be the operation itself, under way.
    /// </summary>
    static bool StackBillStillWanted(Pawn pawn, Bill_Medical bill, StackOperation operation) =>
        CareStillAllows(pawn, operation.NeedsMedicine) && ElectiveStillPossible(pawn, bill)
        && JudgeStack(pawn, operation, StackOperations.PartFor(pawn, bill.recipe), bill) == StackVerdict.Fit;
}
