using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Care;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>The first thing between a person and an empty stack, in the doctors' own order.</summary>
public enum StackHold
{
    None,
    /// <summary><see cref="StackVerdict"/> says why.</summary>
    Verdict,
    /// <summary>They are dying of something, which comes first.</summary>
    Dying,
    /// <summary>They have as many operations ordered as the doctors order for one person.</summary>
    OrdersFull,
    Care,
    /// <summary>Another mod holds them from surgery.</summary>
    Barred,
    Medicine,
    /// <summary>No doctor reaches the chance of success the player asks for.</summary>
    Doctors,
    /// <summary><see cref="Refusal"/> says why.</summary>
    Refused,
}

/// <summary>What stands between one person and an empty stack, and the least Medicine level to ask of the surgeon where nothing does.</summary>
public readonly record struct StackReach(StackHold Hold, int Level = -1, StackVerdict Verdict = StackVerdict.Fit, Refusal Refusal = Refusal.None, string? Reason = null);

/// <summary>
/// The doctors' judgement as a look that only reads (Medical 0.64.0; SV163 in docs/development/medical/care-sheet.md): the care sheet asks what the doctors' own pass
/// asks, so the two cannot disagree. What was counted on one map is never used for another.
/// </summary>
public static partial class TriagePlanner
{
    /// <summary>How old a page's counts may grow before they are made again, in ticks (authored).</summary>
    const int CountsLast = 60;

    static System.WeakReference<Map>? countedOn;
    static int countedAt;
    /// <summary>For the page alone: the level to ask for and the best surgeon, for everybody who is not a doctor themself.</summary>
    static readonly Dictionary<RecipeDef, (int Level, float Best)> ableFor = new();

    static void ReadAfresh(Map map)
    {
        ingredientsPresent.Clear();
        bestSurgeon.Clear();
        medicineFor.Clear();
        ableFor.Clear();
        PartStock.Begin();
        countedOn = new System.WeakReference<Map>(map);
        countedAt = Find.TickManager.TicksGame;
    }

    /// <summary>Before a page reads anybody: counts the map's goods and doctors again where they were counted on another map, or too long ago.</summary>
    internal static void BeginReading(Map map)
    {
        int age = Find.TickManager.TicksGame - countedAt;
        if (countedOn == null || !countedOn.TryGetTarget(out Map? counted) || counted != map || age < 0 || age > CountsLast) ReadAfresh(map);
    }

    /// <summary>The next page to read counts everything again.</summary>
    internal static void ForgetReading() => countedOn = null;

    /// <summary>How many more of this operation's item the doctors may take on this map.</summary>
    internal static int FreeToDoctors(Map map, RecipeDef recipe)
    {
        BeginReading(map);
        return PartStock.Free(map, recipe);
    }

    /// <summary>
    /// Everything about this person that stands between them and an empty stack; what is in stock and which doctor is up are the caller's. The doctors' pass asks for the
    /// best surgeon who is up; the page, which must not say at night that nobody is good enough, counts those asleep as well.
    /// </summary>
    static StackReach HoldOnStack(Pawn pawn, Map map, StackOperation operation, BodyPartRecord? part, TriageEntry? entry, in OperationLimits limits, int othersWaiting, bool forPage = false)
    {
        RecipeDef recipe = operation.Recipe;
        StackVerdict verdict = JudgeStack(pawn, operation, part, null, Hurt(pawn));
        if (verdict != StackVerdict.Fit) return new StackReach(StackHold.Verdict, Verdict: verdict);
        if (entry != null && entry.WorstClass == ConditionClass.Lethal) return new StackReach(StackHold.Dying);
        if (pawn.BillStack.Count >= PhobosTriageRulesDef.Current.maxBillsPerPatient) return new StackReach(StackHold.OrdersFull);
        if (!CareStillAllows(pawn, operation.NeedsMedicine)) return new StackReach(StackHold.Care);
        if (Patients.SurgeryBarred(pawn, out string? reason)) return new StackReach(StackHold.Barred, Reason: reason);
        if (!MedicineInStock(map, recipe, pawn, othersWaiting)) return new StackReach(StackHold.Medicine);
        // Nobody needs this operation, so a poor surgeon is refused it and the bill asks for a good one.
        (int level, float best) = forPage ? AbleFor(map, recipe, pawn)
            : (Surgeons.LeastLevel(map, recipe, pawn, TriageMod.Settings.leastSuccess), BestSurgeon(map, recipe, pawn));
        if (level < 0) return new StackReach(StackHold.Doctors);
        var candidate = new OperationCandidate(recipe.AvailableNow, true, best, recipe.surgerySuccessChanceFactor, recipe.deathOnFailedSurgeryChance,
            true, operation.IngredientCost, true, recipe.Worker.IsViolationOnPawn(pawn, part, Faction.OfPlayer), false);
        Refusal refusal = OperationChoiceRule.RefusalOf(candidate, limits);
        return refusal != Refusal.None ? new StackReach(StackHold.Refused, Refusal: refusal) : new StackReach(StackHold.None, level);
    }

    /// <summary>Every doctor is asked once for an operation, and again only for a patient who is one of them.</summary>
    static (int Level, float Best) AbleFor(Map map, RecipeDef recipe, Pawn patient)
    {
        if (Surgeons.MightDo(patient)) return (Surgeons.LeastLevel(map, recipe, patient, TriageMod.Settings.leastSuccess, out float own), own);
        if (ableFor.TryGetValue(recipe, out (int, float) known)) return known;
        int level = Surgeons.LeastLevel(map, recipe, patient, TriageMod.Settings.leastSuccess, out float best);
        return ableFor[recipe] = (level, best);
    }

    /// <summary>Where one person who should have an empty stack stands, for the care sheet. Nothing, for somebody who has one or can take none.</summary>
    public static CareLook LookAtStack(Pawn pawn)
    {
        if (pawn.BillStack == null) return default;
        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (IsStackBill(bills[i])) return new CareLook(CareState.InHand, "PhobosCare_WhyOrdered".Translate().Resolve());
        }
        IReadOnlyList<StackOperation> operations = StackOperations.All;
        for (int i = 0; i < operations.Count; i++)
        {
            if (StackOperations.PartFor(pawn, operations[i].Recipe) is { } part) return LookAtStack(pawn, operations[i], part);
        }
        return default;
    }

    static CareLook LookAtStack(Pawn pawn, StackOperation operation, BodyPartRecord part)
    {
        TriageSettings settings = TriageMod.Settings;
        Map map = pawn.Map;
        var limits = new OperationLimits(settings.maxDeathOnFailureChance, settings.allowViolations, settings.allowRareTools);
        StackReach reach = HoldOnStack(pawn, map, operation, part, MapComponent_PhobosTriage.For(map)?.EntryOf(pawn), limits, 0, forPage: true);
        return reach.Hold switch
        {
            StackHold.Verdict => reach.Verdict switch
            {
                StackVerdict.PlayersBill => Waits("PhobosCare_WhyYourOrder".Translate()),
                StackVerdict.Healing => Waits("PhobosCare_WhyHealing".Translate()),
                StackVerdict.Belief => new CareLook(CareState.LeftOut, "PhobosCare_WhyBelief".Translate().Resolve()),
                _ => default,
            },
            StackHold.Dying => Waits("PhobosCare_WhyDying".Translate()),
            StackHold.OrdersFull => Waits("PhobosCare_WhyOrdersFull".Translate()),
            StackHold.Barred => new CareLook(CareState.Waits, reach.Reason ?? ""),
            StackHold.Care => new CareLook(CareState.LeftOut, TriageText.RefusalText(Refusal.CareLevel)),
            StackHold.Medicine => new CareLook(CareState.NeedsYou, "PhobosCare_WhyMedicine".Translate().Resolve()),
            StackHold.Doctors => new CareLook(CareState.NeedsYou, Surgeons.MightDo(pawn)
                ? "PhobosCare_WhyNoOtherDoctor".Translate().Resolve() : TriageText.RefusalText(Refusal.Skill)),
            StackHold.Refused => new CareLook(CareState.NeedsYou, TriageText.RefusalText(reach.Refusal)),
            _ => Waits(Doctors.AnyAvailableFor(pawn) ? "PhobosCare_WhyNext".Translate(settings.stacksAtOnce.Named("COUNT")) : "PhobosCare_WhyDoctorsBusy".Translate()),
        };
    }

    static CareLook Waits(TaggedString why) => new(CareState.Waits, why.Resolve());
}
