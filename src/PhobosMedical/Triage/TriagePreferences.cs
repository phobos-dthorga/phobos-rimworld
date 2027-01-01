using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Medical.Care;
using Phobos.Triage.Rules;
using Phobos.Triage.Services;
using Verse;

namespace Phobos.Triage;

/// <summary>The per-person choice this mod offers, registered with the framework at startup, and the triage line on the pawn.</summary>
[StaticConstructorOnStartup]
public static class TriagePreferences
{
    public static readonly PatientPreference Authority = new(
        "PhobosTriage_Authority", "PhobosTriage_AuthorityLabel", "PhobosTriage_AuthorityDesc",
        new[] { "PhobosTriage_AuthorityNone", "PhobosTriage_AuthorityLifeSaving", "PhobosTriage_AuthorityLifeSavingAndCrippling", "PhobosTriage_AuthorityAnyRepair" },
        DefaultFor, iconPath: AuthorityIconPath);

    /// <summary>The button's own icon, a scalpel across a red cross; a missing texture falls back to the framework's default.</summary>
    public const string AuthorityIconPath = "Phobos/Triage/UI/AuthorityIcon";

    /// <summary>
    /// How far the doctors go with parts for a person: off, a missing part replaced (Medical 0.40.0), a failing part cured too, sound
    /// parts upgraded too (Medical 0.58.0), the default from the care sheet. The saved value is <see cref="PartsStep"/>'s index, and
    /// 1 was "on" before 0.58.0, so nobody's saved answer changes. On every patient (Medical 0.44.0, the owner's answer "Always, on every patient"), so someone can be set before they lose one.
    /// </summary>
    public static readonly PatientPreference Parts = new(
        "PhobosTriage_Parts", "PhobosTriage_PartsLabel", "PhobosTriage_PartsDesc",
        new[] { "PhobosTriage_PartsOff", "PhobosTriage_PartsOn", "PhobosTriage_PartsFailing", "PhobosTriage_PartsUpgrades" },
        PartsDefaultFor, iconPath: PartsIconPath);

    /// <summary>
    /// Whose layer a person is served in for parts (Medical 0.58.0; the owner's card of 30 Dec 2026: "A person can be moved to another
    /// layer with their button"): their own group's, or another group's grade and place in the order. Since Medical 0.64.0 a group of the
    /// player's own does this better, so the button shows only on somebody who has such an answer. The first choice is "their own group", then the groups in
    /// <see cref="PatientGroup"/>'s order: saved by index, never reorder.
    /// </summary>
    public static readonly PatientPreference Layer = new(
        "PhobosTriage_PartsLayer", "PhobosTriage_LayerLabel", "PhobosTriage_LayerDesc",
        new[] { "PhobosTriage_LayerOwn", "PhobosTriage_LayerColonists", "PhobosTriage_LayerSlaves", "PhobosTriage_LayerPrisoners", "PhobosTriage_LayerGuests" },
        _ => 0, pawn => LayerChoice(pawn) > 0, PartsIconPath)
    {
        // Its first choice is already their own group.
        OffersGroupAnswer = false,
    };

    /// <summary>
    /// Whether the doctors fit an empty stack in this person (Medical 0.59.0; the owner's card of 30 Dec 2026, "By group, plus a button"):
    /// no or yes, the default from the person's group. Shown only on someone who could be given one, so nobody keeps a button with nothing left to
    /// decide. Registered only where a mod has such an operation. Saved by index, never reorder.
    /// </summary>
    public static readonly PatientPreference Stack = new(
        "PhobosTriage_Stack", "PhobosTriage_StackLabel", "PhobosTriage_StackDesc",
        new[] { "PhobosTriage_StackNo", "PhobosTriage_StackYes" },
        StackDefaultFor, StackOperations.CouldHave, StackOperations.Exist ? StackOperations.All[0].Extension.buttonIcon : null);

    /// <summary>Whether this person is to have a stack: their own choice, else their group's.</summary>
    public static bool StackWanted(Pawn pawn) => TriageMod.Settings.enabled && PatientPreferences.Choice(pawn, Stack) > 0;

    /// <summary>How far the doctors may go with parts for this person: their own choice, else their group's.</summary>
    public static PartsStep StepOf(Pawn pawn) => TriageMod.Settings.enabled ? (PartsStep)PatientPreferences.Choice(pawn, Parts) : PartsStep.Off;

    static int LayerChoice(Pawn pawn) => PatientPreferences.Choice(pawn, Layer);

    /// <summary>The standing this person is served as for parts: another's by their own old answer, else theirs. For a note only: what they are given and when is <see cref="GradeOf"/>'s and <see cref="PlaceOf"/>'s.</summary>
    public static PatientGroup LayerOf(Pawn pawn) => LayerChoice(pawn) is > 0 and var choice ? (PatientGroup)(choice - 1) : Patients.GroupOf(pawn) ?? PatientGroup.Colonist;

    /// <summary>The grade of part this person is given: by the care sheet, or as another standing's row says where they are served as one of those.</summary>
    public static PartGrade GradeOf(Pawn pawn) => (PartGrade)(LayerChoice(pawn) is > 0 and var choice
        ? CareSheet.CellOf((PatientGroup)(choice - 1), CareDefOf.PhobosCare_BestPart) : CareSheet.AnswerWithoutOwn(pawn, CareDefOf.PhobosCare_BestPart));

    /// <summary>Whose turn comes first for parts, the lowest first: the sheet's order, or another standing's place where they are served as one of those.</summary>
    public static int PlaceOf(Pawn pawn) => LayerChoice(pawn) is > 0 and var choice ? CareSheet.PlaceOf((PatientGroup)(choice - 1)) : CareSheet.PlaceOf(pawn);

    /// <summary>The game's own picture of a body part in its case, as on every prosthetic and bionic item; a missing texture falls back to
    /// the framework's default.</summary>
    public const string PartsIconPath = "Things/Item/Health/HealthItem";

    /// <summary>
    /// Whether they are to live again after a death (Medical 0.66.0): never, ask me or yes, the default from the person's group. Shown only on somebody with a stack, and registered only
    /// where minds can be kept. Saved by index, never reorder.
    /// </summary>
    public static readonly PatientPreference BroughtBack = new(
        "PhobosCare_BroughtBack", "PhobosBack_ButtonLabel", "PhobosBack_ButtonDesc",
        new[] { "PhobosBack_AnswerNever", "PhobosBack_AnswerAsk", "PhobosBack_AnswerYes" },
        static pawn => CareSheet.StandingOf(pawn) == null ? 0 : CareSheet.AnswerWithoutOwn(pawn, CareDefOf.PhobosCare_BroughtBack),
        static pawn => NeuralStacks.In(pawn) != null && !EmptyBodies.IsEmpty(pawn), null);

    static TriagePreferences()
    {
        PatientPreferences.Register(Authority);
        PatientPreferences.Register(Parts);
        PatientPreferences.Register(Layer);
        if (StackOperations.Exist) PatientPreferences.Register(Stack);
        if (Phobos.Medical.BroughtBack.Gestators.Work) PatientPreferences.Register(BroughtBack);
        PatientPreferences.RegisterInspectLine(TriageText.InspectLine);
    }

    static int DefaultFor(Pawn pawn) => CareSheet.AnswerWithoutOwn(pawn, CareDefOf.PhobosCare_Operations);

    static int StackDefaultFor(Pawn pawn) => CareSheet.StandingOf(pawn) == null ? 0 : CareSheet.AnswerWithoutOwn(pawn, CareDefOf.PhobosCare_Stack);

    static int PartsDefaultFor(Pawn pawn) => CareSheet.AnswerWithoutOwn(pawn, CareDefOf.PhobosCare_NewParts);
}

/// <summary>The words a player reads: the triage line and the reasons. Everything comes from Keyed strings; nothing names a mod.</summary>
public static class TriageText
{
    public static string? InspectLine(Pawn pawn)
    {
        TriageEntry? entry = MapComponent_PhobosTriage.For(pawn.Map)?.EntryOf(pawn);
        if (entry == null || entry.Worst == null || entry.Category == TriageCategory.Minor) return null;
        string detail;
        if (entry.WorstClass == ConditionClass.Lethal)
        {
            bool clock = !float.IsInfinity(entry.HoursToDeath) && Phobos.Medical.MedicalMod.DisplayMode != DisplayMode.Plain;
            detail = clock
                ? "PhobosTriage_DetailDyingClock".Translate(entry.Worst.LabelBase.Named("CONDITION"), entry.HoursToDeath.ToString("0").Named("HOURS"))
                : "PhobosTriage_DetailDying".Translate(entry.Worst.LabelBase.Named("CONDITION"));
        }
        else
        {
            detail = "PhobosTriage_DetailCrippled".Translate(entry.Worst.LabelBase.Named("CONDITION"));
        }
        if (entry.Held && entry.HoldReason != null)
        {
            detail += " " + (entry.Queued != null
                ? "PhobosTriage_DetailQueued".Translate(entry.Queued.LabelCap.Named("OPERATION")) + " " + "PhobosTriage_DetailHeldQueued".Translate(entry.HoldReason.Named("WHY"))
                : "PhobosTriage_DetailHeld".Translate(entry.HoldReason.Named("WHY")));
        }
        else if (entry.Queued != null) detail += " " + "PhobosTriage_DetailQueued".Translate(entry.Queued.LabelCap.Named("OPERATION"));
        else if (entry.Refusal != Refusal.None) detail += " " + "PhobosTriage_DetailNoOne".Translate(RefusalText(entry.Refusal).Named("WHY"));
        return "PhobosTriage_InspectLine".Translate(("PhobosTriage_Category" + entry.Category).Translate().Named("CATEGORY"), detail.Named("DETAIL"));
    }

    public static string RefusalText(Refusal refusal) => ("PhobosTriage_Refusal" + refusal).Translate();
}
