using System;
using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using Phobos.Medical.Care.Rules;
using Phobos.Triage;
using Phobos.Triage.Rules;
using Phobos.Triage.Services;
using RimWorld;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>The rows every colony has, in the order they are served. The names are saved: never rename or remove one.</summary>
public enum CareStanding
{
    Colonist,
    /// <summary>With the colony for now, and going home: a quest's guest, or somebody a client state lent.</summary>
    Staying,
    Slave,
    Prisoner,
    Guest,
}

/// <summary>Where a person stands with one order.</summary>
public enum CareState
{
    /// <summary>It is not for them, or they have it already.</summary>
    None,
    /// <summary>Ordered, or being done.</summary>
    InHand,
    /// <summary>It goes on without the player.</summary>
    Waits,
    /// <summary>Nothing happens until the player does something.</summary>
    NeedsYou,
    /// <summary>They would have it, but for something about them.</summary>
    LeftOut,
}

/// <summary>What one look at one person found, with the reason in words the player reads. Said only where <see cref="State"/> is not None.</summary>
public readonly record struct CareLook(CareState State, string Why = "");

/// <summary>
/// One standing order: a column of the care sheet (SV166). A mod adds one with a Def and a small class. <b>Its defName is saved in colonies: never rename it.</b>
/// </summary>
public class PhobosCareOrderDef : Def
{
    /// <summary>A <see cref="CareOrderWorker"/> of your own.</summary>
    public Type workerClass = null!;
    /// <summary>The column's place from the left.</summary>
    public float order;
    /// <summary>A translation key for each answer, the least first. Saved by number: add at the end only.</summary>
    [NoTranslate] public List<string> answerKeys = new();
    /// <summary>What each answer means, shown under it while it is chosen; as many as there are answers.</summary>
    [NoTranslate] public List<string> hintKeys = new();
    /// <summary>Whether its <see cref="CareOrderWorker.Look"/> says who waits. False for one that only sets something, or whose waiting is not counted yet: then the page says so.</summary>
    public bool countsWaiting = true;

    [Unsaved] CareOrderWorker? worker;

    public CareOrderWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.def = d);

    public string AnswerLabel(int answer) => answerKeys[answer].Translate().Resolve();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<CareOrderWorker>(workerClass) is { } problem) yield return problem;
        if (answerKeys.Count < 2) yield return "needs two answers or more";
        if (hintKeys.Count != 0 && hintKeys.Count != answerKeys.Count) yield return "needs a hint for each answer, or none";
    }
}

/// <summary>What one standing order asks of the game. It only reads: what is done is done by the doctors' own passes.</summary>
public abstract class CareOrderWorker
{
    public PhobosCareOrderDef def = null!;
    /// <summary>False where this game has no such operation: then there is no column.</summary>
    public virtual bool Exists => true;
    /// <summary>What the mod settings say for this standing, until the colony keeps a sheet of its own.</summary>
    public abstract int StartFor(CareStanding standing);
    /// <summary>Why an answer would do nothing now, or null. It may be set all the same.</summary>
    public virtual string? Barred(Func<PhobosCareOrderDef, int> answers) => null;
    /// <summary>The person's own answer to it, where they have one.</summary>
    public virtual PatientPreference? Person => null;
    /// <summary>Where this person stands, with the answer that holds for them. One person at a time, and never writes.</summary>
    public virtual CareLook Look(Pawn pawn, int answer, CareSource from) => default;
    /// <summary>The one item it uses, where there is just one: then the sheet can say how many are short.</summary>
    public virtual ThingDef? OneItem => null;
    /// <summary>How many of that item the doctors may still take.</summary>
    public virtual int Free(Map map) => 0;
    /// <summary>An answer has changed: ends any rest between looks, so it acts at the next one.</summary>
    public virtual void Changed(Map map) { }
    /// <summary>Who else this order is at work for, whom no look at the living finds (Medical 0.66.0): each with <see cref="CareReading.AddOther"/>.</summary>
    public virtual void Others(CareReading reading) { }
    /// <summary>A sentence more under an answer, about the people of the row it is given to, or null.</summary>
    public virtual string? HintFor(int answer, IReadOnlyList<Pawn> people) => null;
    /// <summary>What the list beside its cells is called, and what it says when nobody is on it: translation keys, or null for the page's own.</summary>
    public virtual string? ListKey => null;
    public virtual string? NobodyKey => null;
}

[DefOf]
public static class CareDefOf
{
    public static PhobosCareOrderDef PhobosCare_Operations = null!;
    public static PhobosCareOrderDef PhobosCare_NewParts = null!;
    public static PhobosCareOrderDef PhobosCare_BestPart = null!;
    public static PhobosCareOrderDef PhobosCare_Stack = null!;
    public static PhobosCareOrderDef PhobosCare_BroughtBack = null!;
    public static KeyBindingDef PhobosCare_Open = null!;

    static CareDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CareDefOf));
}

/// <summary>How far the doctors may operate without orders.</summary>
public sealed class CareOrder_Operations : CareOrderWorker
{
    public override PatientPreference Person => TriagePreferences.Authority;

    public override int StartFor(CareStanding standing) =>
        (int)TriageMod.Settings.DefaultFor(standing == CareStanding.Staying ? PatientGroup.Colonist : CareSheet.PatientGroupOf(standing));

    /// <summary>
    /// From the doctors' last pass, which keeps each person's worst condition only: so it says how many wait, never how many operations there are. A part that is gone
    /// is the next column's.
    /// </summary>
    public override CareLook Look(Pawn pawn, int answer, CareSource from)
    {
        if (MapComponent_PhobosTriage.For(pawn.Map)?.EntryOf(pawn) is not { Worst: { } worst } entry || worst is Hediff_MissingPart) return default;
        if (entry.Held) return new CareLook(CareState.Waits, entry.HoldReason ?? "");
        if (entry.Queued != null) return new CareLook(CareState.InHand, "PhobosCare_WhyOrdered".Translate().Resolve());
        if (entry.NeedsOperation && !AuthorityRule.Allows((TriageAuthority)answer, entry.WorstClass))
            return from == CareSource.Own ? new CareLook(CareState.LeftOut, "PhobosCare_WhyOwnAnswer".Translate().Resolve()) : default;
        return entry.Refusal switch
        {
            Refusal.None => default,
            // Awake doctors only are counted there: at night it would say that nobody is good enough.
            Refusal.NoDoctor => new CareLook(CareState.Waits, "PhobosCare_WhyDoctorsBusy".Translate().Resolve()),
            Refusal.CareLevel or Refusal.Belief => new CareLook(CareState.LeftOut, TriageText.RefusalText(entry.Refusal)),
            _ => new CareLook(CareState.NeedsYou, TriageText.RefusalText(entry.Refusal)),
        };
    }
}

/// <summary>How far they go with parts from stock.</summary>
public sealed class CareOrder_NewParts : CareOrderWorker
{
    public override PatientPreference Person => TriagePreferences.Parts;

    public override int StartFor(CareStanding standing)
    {
        TriageSettings s = TriageMod.Settings;
        return (int)(standing == CareStanding.Staying ? CareStayingRule.StepFor(s.partsStepColonist, s.partsStepGuest) : s.StepFor(CareSheet.PatientGroupOf(standing)));
    }

    public override void Changed(Map map) => MapComponent_PhobosTriage.For(map)?.EndBetterRest();
}

/// <summary>The best grade of part they are given.</summary>
public sealed class CareOrder_BestPart : CareOrderWorker
{
    public override int StartFor(CareStanding standing)
    {
        TriageSettings s = TriageMod.Settings;
        return (int)(standing == CareStanding.Staying ? CareStayingRule.GradeFor(s.partsGradeColonist, s.partsStepGuest, s.partsGradeGuest) : s.GradeFor(CareSheet.PatientGroupOf(standing)));
    }

    public override string? Barred(Func<PhobosCareOrderDef, int> answers) =>
        answers(CareDefOf.PhobosCare_NewParts) == (int)PartsStep.Off ? "PhobosCare_BarredNoParts".Translate().Resolve() : null;

    public override void Changed(Map map) => MapComponent_PhobosTriage.For(map)?.EndBetterRest();
}

/// <summary>An empty stack for whoever has none, beside a mod that has them.</summary>
public sealed class CareOrder_Stack : CareOrderWorker
{
    public override bool Exists => StackOperations.Exist;

    public override PatientPreference Person => TriagePreferences.Stack;

    public override int StartFor(CareStanding standing) =>
        TriageMod.Settings.StackFor(standing == CareStanding.Staying ? PatientGroup.Guest : CareSheet.PatientGroupOf(standing)) ? 1 : 0;

    public override string? Barred(Func<PhobosCareOrderDef, int> answers)
    {
        IReadOnlyList<StackOperation> all = StackOperations.All;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Recipe.AvailableNow) return null;
        }
        return TriageText.RefusalText(Refusal.Research);
    }

    public override ThingDef? OneItem => StackOperations.All.Count == 1 ? StackOperations.All[0].Item : null;

    public override int Free(Map map) => TriagePlanner.FreeToDoctors(map, StackOperations.All[0].Recipe);

    public override CareLook Look(Pawn pawn, int answer, CareSource from)
    {
        if (answer > 0) return TriagePlanner.LookAtStack(pawn);
        return from == CareSource.Own && CareSheet.AnswerWithoutOwn(pawn, def) > 0 && StackOperations.CouldHave(pawn)
            ? new CareLook(CareState.LeftOut, "PhobosCare_WhyOwnAnswer".Translate().Resolve()) : default;
    }

    public override void Changed(Map map) => MapComponent_PhobosTriage.For(map)?.EndStackRest();
}
