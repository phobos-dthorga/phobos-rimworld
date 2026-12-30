using Phobos.Framework;
using Phobos.Framework.Health;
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
    /// parts upgraded too (Medical 0.58.0), the default from the person's group. The saved value is <see cref="PartsStep"/>'s index, and
    /// 1 was "on" before 0.58.0, so nobody's saved answer changes. On every patient (Medical 0.44.0, the owner's answer "Always, on every patient"), so someone can be set before they lose one.
    /// </summary>
    public static readonly PatientPreference Parts = new(
        "PhobosTriage_Parts", "PhobosTriage_PartsLabel", "PhobosTriage_PartsDesc",
        new[] { "PhobosTriage_PartsOff", "PhobosTriage_PartsOn", "PhobosTriage_PartsFailing", "PhobosTriage_PartsUpgrades" },
        PartsDefaultFor, iconPath: PartsIconPath);

    /// <summary>
    /// Whose layer a person is served in for parts (Medical 0.58.0; the owner's card of 30 Dec 2026: "A person can be moved to another
    /// layer with their button"): their own group's, or another group's grade and place in the order. Shown only on someone whose parts
    /// are switched on, so nobody gains a button they have no use for. The first choice is "their own group", then the groups in
    /// <see cref="PatientGroup"/>'s order: saved by index, never reorder.
    /// </summary>
    public static readonly PatientPreference Layer = new(
        "PhobosTriage_PartsLayer", "PhobosTriage_LayerLabel", "PhobosTriage_LayerDesc",
        new[] { "PhobosTriage_LayerOwn", "PhobosTriage_LayerColonists", "PhobosTriage_LayerSlaves", "PhobosTriage_LayerPrisoners", "PhobosTriage_LayerGuests" },
        _ => 0, pawn => StepOf(pawn) > PartsStep.Off, PartsIconPath)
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

    /// <summary>The group whose grade and place in the order this person has for parts.</summary>
    public static PatientGroup LayerOf(Pawn pawn)
    {
        int choice = PatientPreferences.Choice(pawn, Layer);
        return choice > 0 ? (PatientGroup)(choice - 1) : Patients.GroupOf(pawn) ?? PatientGroup.Colonist;
    }

    /// <summary>The game's own picture of a body part in its case, as on every prosthetic and bionic item; a missing texture falls back to
    /// the framework's default.</summary>
    public const string PartsIconPath = "Things/Item/Health/HealthItem";

    static TriagePreferences()
    {
        PatientPreferences.Register(Authority);
        PatientPreferences.Register(Parts);
        PatientPreferences.Register(Layer);
        if (StackOperations.Exist) PatientPreferences.Register(Stack);
        PatientPreferences.RegisterInspectLine(TriageText.InspectLine);
    }

    static int DefaultFor(Pawn pawn) => (int)TriageMod.Settings.DefaultFor(Patients.GroupOf(pawn) ?? PatientGroup.Colonist);

    static int StackDefaultFor(Pawn pawn) => StackOperations.GroupOf(pawn) is { } group && TriageMod.Settings.StackFor(group) ? 1 : 0;

    static int PartsDefaultFor(Pawn pawn) => (int)TriageMod.Settings.StepFor(Patients.GroupOf(pawn) ?? PatientGroup.Colonist);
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
