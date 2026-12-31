using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Medical;
using Phobos.Medical.Care;
using Phobos.Triage.Defs;
using Phobos.Triage.Rules;
using Phobos.Triage.Services;
using Verse;

namespace Phobos.Triage;

/// <summary>Player preferences. Thresholds and bands live in the rules Def, not here. The saved keys never change.</summary>
public class TriageSettings : ModSettings
{
    public bool enabled = true;
    public TriageAuthority defaultColonist = TriageAuthority.LifeSaving;
    public TriageAuthority defaultSlave = TriageAuthority.LifeSaving;
    public TriageAuthority defaultPrisoner = TriageAuthority.LifeSaving;
    public TriageAuthority defaultGuest = TriageAuthority.None;
    /// <summary>The highest chance of death on the table a doctor may accept without orders (authored default).</summary>
    public float maxDeathOnFailureChance = 0.05f;
    /// <summary>The least chance of success, before the bed and the medicine are counted, at which the doctors do an operation nobody
    /// needs: a cure or an upgrade with a new part, or an empty stack (Medical 0.59.0; the owner's card of 30 Dec 2026, "A slider in
    /// Triage's settings, for all three"). 85% is about Medicine 9; none at 0.</summary>
    public float leastSuccess = 0.85f;
    public bool allowRareTools = true;
    public bool allowViolations;
    public bool messages = true;
    public bool triageOrdering = true;
    /// <summary>A far helper leaves a patient to someone clearly nearer (Medical 0.42.0; the owner's report of 2 Dec 2026).</summary>
    public bool nearestHelps = true;
    /// <summary>Beyond this many cells a helper is far (the agent's default).</summary>
    public float nearestHelpsCells = 50f;
    /// <summary>In an emergency the nearer helper is called off ordinary work (the agent's default).</summary>
    public bool nearestHelpsCallOff = true;
    /// <summary>Give an item that mends the worst condition (the healer mech serum) to someone dying whom nothing else can save (Medical
    /// 0.33.0). Off: a costly item at once is a high risk (the owner's card of 27 Nov 2026).</summary>
    public bool healerSerum;
    /// <summary>How far the doctors go with parts, by group; each person may be set on their own. Off for everyone by default (the owner's
    /// cards of 1 Dec 2026, "Own switch, off", and of 30 Dec 2026, "One ladder"). On or off until Medical 0.58.0: on is now the first step.</summary>
    public PartsStep partsStepColonist;
    public PartsStep partsStepSlave;
    public PartsStep partsStepPrisoner;
    public PartsStep partsStepGuest;
    /// <summary>The grade of part each group is given (the owner's card of 30 Dec 2026, "Grade per group, top served first"): the lowest
    /// fitted where a part is missing, and the highest fitted where one is cured or upgraded. One grade for everybody until Medical
    /// 0.58.0; that grade is carried over to every group.</summary>
    public PartGrade partsGradeColonist = PartGrade.Prosthetic;
    public PartGrade partsGradeSlave = PartGrade.Prosthetic;
    public PartGrade partsGradePrisoner = PartGrade.Prosthetic;
    public PartGrade partsGradeGuest = PartGrade.Prosthetic;
    /// <summary>How many people on a map may wait for or have a cure or an upgrade at once (the owner's card: "A number I set, 2 to start").</summary>
    public int partsAtOnce = 2;
    /// <summary>Leave out artificial parts for a patient whose beliefs object to them (the owner's card: on by default).</summary>
    public bool partsRespectBeliefs = true;
    /// <summary>Whether the doctors fit an empty stack in the people of each group who have none (Medical 0.59.0; the owner's cards of 30 Dec
    /// 2026). Off for everyone by default: it is an operation on somebody healthy. Read only where a mod has such an operation.</summary>
    public bool stackColonist;
    public bool stackSlave;
    public bool stackPrisoner;
    public bool stackGuest;
    /// <summary>How many people on a map may wait for or have a stack fitted at once, apart from cures and upgrades (the owner's card: "A
    /// number of its own, 2 to start").</summary>
    public int stacksAtOnce = 2;
    /// <summary>The Healthcare button on the bottom bar, which opens the Healthcare page (Medical 0.64.0; the owner's card of 31 Dec 2026, "Yes, shown at first").</summary>
    public bool careButton = true;

    public bool StackFor(PatientGroup group) => group switch
    {
        PatientGroup.Slave => stackSlave,
        PatientGroup.Prisoner => stackPrisoner,
        PatientGroup.Guest => stackGuest,
        _ => stackColonist,
    };

    public PartsStep StepFor(PatientGroup group) => group switch
    {
        PatientGroup.Slave => partsStepSlave,
        PatientGroup.Prisoner => partsStepPrisoner,
        PatientGroup.Guest => partsStepGuest,
        _ => partsStepColonist,
    };

    public PartGrade GradeFor(PatientGroup group) => group switch
    {
        PatientGroup.Slave => partsGradeSlave,
        PatientGroup.Prisoner => partsGradePrisoner,
        PatientGroup.Guest => partsGradeGuest,
        _ => partsGradeColonist,
    };

    public TriageAuthority DefaultFor(PatientGroup group) => group switch
    {
        PatientGroup.Slave => defaultSlave,
        PatientGroup.Prisoner => defaultPrisoner,
        PatientGroup.Guest => defaultGuest,
        _ => defaultColonist,
    };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref enabled, "PhobosTriage_Enabled", true);
        Scribe_Values.Look(ref defaultColonist, "PhobosTriage_DefaultColonist", TriageAuthority.LifeSaving);
        Scribe_Values.Look(ref defaultSlave, "PhobosTriage_DefaultSlave", TriageAuthority.LifeSaving);
        Scribe_Values.Look(ref defaultPrisoner, "PhobosTriage_DefaultPrisoner", TriageAuthority.LifeSaving);
        Scribe_Values.Look(ref defaultGuest, "PhobosTriage_DefaultGuest", TriageAuthority.None);
        Scribe_Values.Look(ref maxDeathOnFailureChance, "PhobosTriage_MaxDeathOnFailureChance", 0.05f);
        Scribe_Values.Look(ref leastSuccess, "PhobosTriage_LeastSuccess", 0.85f);
        Scribe_Values.Look(ref allowRareTools, "PhobosTriage_AllowRareTools", true);
        Scribe_Values.Look(ref allowViolations, "PhobosTriage_AllowViolations", false);
        Scribe_Values.Look(ref messages, "PhobosTriage_Messages", true);
        Scribe_Values.Look(ref triageOrdering, "PhobosTriage_TriageOrdering", true);
        Scribe_Values.Look(ref nearestHelps, "PhobosTriage_NearestHelps", true);
        Scribe_Values.Look(ref nearestHelpsCells, "PhobosTriage_NearestHelpsCells", 50f);
        Scribe_Values.Look(ref nearestHelpsCallOff, "PhobosTriage_NearestHelpsCallOff", true);
        Scribe_Values.Look(ref healerSerum, "PhobosTriage_HealerSerum", false);
        Scribe_Values.Look(ref partsStepColonist, "PhobosTriage_PartsStepColonist", PartsStep.Off);
        Scribe_Values.Look(ref partsStepSlave, "PhobosTriage_PartsStepSlave", PartsStep.Off);
        Scribe_Values.Look(ref partsStepPrisoner, "PhobosTriage_PartsStepPrisoner", PartsStep.Off);
        Scribe_Values.Look(ref partsStepGuest, "PhobosTriage_PartsStepGuest", PartsStep.Off);
        Scribe_Values.Look(ref partsGradeColonist, "PhobosTriage_PartsGradeColonist", PartGrade.Prosthetic);
        Scribe_Values.Look(ref partsGradeSlave, "PhobosTriage_PartsGradeSlave", PartGrade.Prosthetic);
        Scribe_Values.Look(ref partsGradePrisoner, "PhobosTriage_PartsGradePrisoner", PartGrade.Prosthetic);
        Scribe_Values.Look(ref partsGradeGuest, "PhobosTriage_PartsGradeGuest", PartGrade.Prosthetic);
        Scribe_Values.Look(ref partsAtOnce, "PhobosTriage_PartsAtOnce", 2);
        Scribe_Values.Look(ref partsRespectBeliefs, "PhobosTriage_PartsRespectBeliefs", true);
        Scribe_Values.Look(ref stackColonist, "PhobosTriage_StackColonist", false);
        Scribe_Values.Look(ref stackSlave, "PhobosTriage_StackSlave", false);
        Scribe_Values.Look(ref stackPrisoner, "PhobosTriage_StackPrisoner", false);
        Scribe_Values.Look(ref stackGuest, "PhobosTriage_StackGuest", false);
        Scribe_Values.Look(ref stacksAtOnce, "PhobosTriage_StacksAtOnce", 2);
        Scribe_Values.Look(ref careButton, "PhobosTriage_CareButton", true);
        if (Scribe.mode == LoadSaveMode.LoadingVars) CarryOlderParts();
    }

    /// <summary>
    /// A settings file from before Medical 0.58.0: a group's "on" becomes the first step, and its one grade becomes every group's, each
    /// only where the file holds no newer answer. The older keys are read where they lie and never written again. Does nothing the second time.
    /// </summary>
    void CarryOlderParts()
    {
        System.Xml.XmlNode? file = Scribe.loader?.curXmlParent;
        if (file == null) return;
        if (OlderOn(file, "PhobosTriage_PartsColonist") && file["PhobosTriage_PartsStepColonist"] == null) partsStepColonist = PartsStep.Missing;
        if (OlderOn(file, "PhobosTriage_PartsSlave") && file["PhobosTriage_PartsStepSlave"] == null) partsStepSlave = PartsStep.Missing;
        if (OlderOn(file, "PhobosTriage_PartsPrisoner") && file["PhobosTriage_PartsStepPrisoner"] == null) partsStepPrisoner = PartsStep.Missing;
        if (OlderOn(file, "PhobosTriage_PartsGuest") && file["PhobosTriage_PartsStepGuest"] == null) partsStepGuest = PartsStep.Missing;
        if (file["PhobosTriage_PartsMinimumGrade"] is { } older && System.Enum.TryParse(older.InnerText, out PartGrade grade))
        {
            if (file["PhobosTriage_PartsGradeColonist"] == null) partsGradeColonist = grade;
            if (file["PhobosTriage_PartsGradeSlave"] == null) partsGradeSlave = grade;
            if (file["PhobosTriage_PartsGradePrisoner"] == null) partsGradePrisoner = grade;
            if (file["PhobosTriage_PartsGradeGuest"] == null) partsGradeGuest = grade;
        }
    }

    static bool OlderOn(System.Xml.XmlNode file, string key) => file[key] is { } node && bool.TryParse(node.InnerText, out bool on) && on;
}

/// <summary>
/// D'thorga Medical's triage part (D'thorga Triage until 7 November 2026): doctors queue the life-saving operations a patient
/// needs, and take the worst case first. One planning pass per map on an interval, the game's own bills, a per-person authority
/// through the framework's patient comp, and a prioritised copy of the game's operate giver. Its Harmony patches are the tag
/// overlay's postfix on the pawn's name (UI/TriageTagOverlay.cs), which only draws the tag, and the nearest helper's
/// (Patches/NearestHelpsPatches.cs), which names Search and Rescue when it is there. More Injuries and Hospitality are optional
/// and never named: operations are found by what they remove.
/// </summary>
public static class TriageMod
{
    public const string LogPrefix = "[D'thorga Medical: triage]";

    public static TriageSettings Settings => MedicalMod.Settings.triage;

    internal static LoadReport Report(LoadReport report)
    {
        if (!Settings.enabled) report.Off("operations on the doctors' own", "setting");
        else report.On("operations on the doctors' own: colonists " + Word(Settings.defaultColonist) + ", slaves " + Word(Settings.defaultSlave)
            + ", prisoners " + Word(Settings.defaultPrisoner) + ", guests " + Word(Settings.defaultGuest)
            + ", death chance accepted up to " + (Settings.maxDeathOnFailureChance * 100f).ToString("0") + "%");
        int operations = OperationIndex.All.Count;
        report.On(operations + " operation" + (operations == 1 ? "" : "s") + " indexed by the condition they remove");
        if (Settings.triageOrdering) report.On("doctors take the worst case first"); else report.Off("doctors take the worst case first", "setting");
        if (!Settings.nearestHelps) report.Off("the nearest helper goes", "setting");
        else report.On("the nearest helper goes: far is over " + Settings.nearestHelpsCells.ToString("0") + " cells"
            + (Settings.nearestHelpsCallOff ? ", called off ordinary work in an emergency" : ""));
        if (Patches.SearchAndRescueNearest.Applied == true) report.On("Search and Rescue's field care follows it");
        else if (Patches.SearchAndRescueNearest.Applied == false) report.Off("Search and Rescue's field care follows it", Patches.SearchAndRescueNearest.Fault ?? "");
        if (HealerSerum.Recipes.Count == 0) report.Off("a healer serum for the dying", "no such item");
        else if (Settings.healerSerum) report.On("a healer serum for the dying"); else report.Off("a healer serum for the dying", "setting");
        if (!Settings.enabled) report.Off("parts fitted on the doctors' own", "setting");
        else report.On("parts fitted on the doctors' own: colonists " + Word(Settings.partsStepColonist, Settings.partsGradeColonist)
            + ", slaves " + Word(Settings.partsStepSlave, Settings.partsGradeSlave) + ", prisoners " + Word(Settings.partsStepPrisoner, Settings.partsGradePrisoner)
            + ", guests " + Word(Settings.partsStepGuest, Settings.partsGradeGuest) + "; cures and upgrades for " + Settings.partsAtOnce + " at once, at " + Settings.leastSuccess.ToString("0.##") + " success or better"
            + (Settings.partsRespectBeliefs ? ", beliefs respected" : ", beliefs ignored"));
        int parts = PartIndex.Count;
        report.On(parts + " operation" + (parts == 1 ? "" : "s") + " indexed that fit a replacement part");
        if (!StackOperations.Exist) report.Off("empty stacks fitted on the doctors' own", "no such operation");
        else if (!Settings.enabled) report.Off("empty stacks fitted on the doctors' own", "setting");
        else report.On("empty stacks fitted on the doctors' own: colonists " + YesNo(Settings.stackColonist) + ", slaves " + YesNo(Settings.stackSlave)
            + ", prisoners " + YesNo(Settings.stackPrisoner) + ", guests " + YesNo(Settings.stackGuest) + "; " + Settings.stacksAtOnce + " at once");
        report.On("the Healthcare page: " + CareSheet.Orders.Count + " columns" + (Settings.careButton ? "" : ", with no button on the bottom bar"));
        if (Settings.messages) report.On("messages"); else report.Off("messages", "setting");
        return report;
    }

    static string YesNo(bool on) => on ? "yes" : "no";

    static string Word(PartsStep step, PartGrade grade) => step switch
    {
        PartsStep.Off => "off",
        PartsStep.Missing => "missing parts (" + grade.ToString().ToLowerInvariant() + ")",
        PartsStep.Failing => "missing and failing parts (" + grade.ToString().ToLowerInvariant() + ")",
        _ => "upgrades too (" + grade.ToString().ToLowerInvariant() + ")",
    };

    static string Word(TriageAuthority authority) => authority switch
    {
        TriageAuthority.None => "never",
        TriageAuthority.LifeSaving => "life-saving",
        TriageAuthority.LifeSavingAndCrippling => "life-saving and crippling",
        _ => "any repair",
    };

    static readonly TriageSettings Defaults = new();

    /// <summary>The "Triage" page (settings pages, 20 Nov 2026).</summary>
    internal static void DrawSettings(SettingsList list)
    {
        TriageSettings s = Settings, d = Defaults;
        if (CareSheet.KeepsOwn)
        {
            list.Note("PhobosCare_SettingsOwn".Translate());
            if (list.Button("PhobosCare_Open".Translate())) Window_PhobosCare.OpenOverSettings();
        }
        list.Check("PhobosCare_SettingButton".Translate(), ref s.careButton, d.careButton, "PhobosCare_SettingButtonDesc".Translate());
        list.Check("PhobosTriage_SettingEnabled".Translate(), ref s.enabled, d.enabled, "PhobosTriage_SettingEnabledDesc".Translate());
        // While the doctors order nothing, everything they would order by is greyed (Medical 0.63.0, slice wz-s3); the tags and the order of work go on.
        using (list.Needs(s.enabled, "PhobosTriage_SettingEnabled".Translate())) DrawOrders(list);
        list.Section("PhobosTriage_SectionWork".Translate());
        list.Check("PhobosTriage_SettingOrdering".Translate(), ref s.triageOrdering, d.triageOrdering, "PhobosTriage_SettingOrderingDesc".Translate());
        list.Check("PhobosTriage_SettingMessages".Translate(), ref s.messages, d.messages, "PhobosTriage_SettingMessagesDesc".Translate());
        list.Section("PhobosTriage_SectionNearest".Translate());
        list.Check("PhobosTriage_SettingNearest".Translate(), ref s.nearestHelps, d.nearestHelps, "PhobosTriage_SettingNearestDesc".Translate());
        using (list.Needs(s.nearestHelps, "PhobosTriage_SettingNearest".Translate()))
        {
            list.Slider("PhobosTriage_SettingNearestCells".Translate(s.nearestHelpsCells.ToString("0").Named("CELLS")), ref s.nearestHelpsCells,
                d.nearestHelpsCells, 20f, 200f, "PhobosTriage_SettingNearestCellsDesc".Translate(), x => UnityEngine.Mathf.Round(x / 10f) * 10f);
            list.Check("PhobosTriage_SettingNearestCallOff".Translate(), ref s.nearestHelpsCallOff, d.nearestHelpsCallOff, "PhobosTriage_SettingNearestCallOffDesc".Translate());
        }
    }

    /// <summary>Round chances of death offered as buttons: none, the default, and up to one in four.</summary>
    static readonly float[] DeathFigures = { 0f, 0.05f, 0.1f, 0.25f };

    /// <summary>What the doctors may order by themselves, for whom and how far.</summary>
    static void DrawOrders(SettingsList list)
    {
        TriageSettings s = Settings, d = Defaults;
        // The wizard's own answers as presets (Medical 0.62.0, slice wz-s4), and every setting they set beneath, by whose doctors they are.
        SetupPresets.Draw(list, DoctorsQuestion);
        list.Section("PhobosTriage_SettingDefaults".Translate());
        list.Note("PhobosTriage_SettingDefaultsDesc".Translate());
        if (StackOperations.Exist) list.Note("PhobosTriage_SectionStacksDesc".Translate());
        GroupRows(list, PatientGroup.Colonist, ref s.stackColonist, d.stackColonist);
        GroupRows(list, PatientGroup.Slave, ref s.stackSlave, d.stackSlave);
        GroupRows(list, PatientGroup.Prisoner, ref s.stackPrisoner, d.stackPrisoner);
        GroupRows(list, PatientGroup.Guest, ref s.stackGuest, d.stackGuest);
        list.Section("PhobosTriage_SectionLimits".Translate());
        list.Slider("PhobosTriage_SettingMaxDeath".Translate((s.maxDeathOnFailureChance * 100f).ToString("0").Named("PERCENT")),
            ref s.maxDeathOnFailureChance, d.maxDeathOnFailureChance, 0f, 0.5f, "PhobosTriage_SettingMaxDeathDesc".Translate(), x => UnityEngine.Mathf.Round(x * 100f) / 100f);
        list.Figures(ref s.maxDeathOnFailureChance, DeathFigures, static x => x.ToStringPercent());
        list.Slider("PhobosTriage_SettingLeastSuccess".Translate((s.leastSuccess * 100f).ToString("0").Named("PERCENT")),
            ref s.leastSuccess, d.leastSuccess, 0f, 0.95f, "PhobosTriage_SettingLeastSuccessDesc".Translate(), x => UnityEngine.Mathf.Round(x * 20f) / 20f);
        list.SliderInt("PhobosTriage_SettingPartsAtOnce".Translate(s.partsAtOnce.Named("COUNT")), ref s.partsAtOnce, d.partsAtOnce, 1, MostPartsAtOnce,
            "PhobosTriage_SettingPartsAtOnceDesc".Translate());
        if (StackOperations.Exist)
            list.SliderInt("PhobosTriage_SettingStacksAtOnce".Translate(s.stacksAtOnce.Named("COUNT")), ref s.stacksAtOnce, d.stacksAtOnce, 1, 20,
                "PhobosTriage_SettingStacksAtOnceDesc".Translate());
        list.Check("PhobosTriage_SettingPartsBeliefs".Translate(), ref s.partsRespectBeliefs, d.partsRespectBeliefs, "PhobosTriage_SettingPartsBeliefsDesc".Translate());
        list.Check("PhobosTriage_SettingRareTools".Translate(), ref s.allowRareTools, d.allowRareTools, "PhobosTriage_SettingRareToolsDesc".Translate());
        list.Check("PhobosTriage_SettingViolations".Translate(), ref s.allowViolations, d.allowViolations, "PhobosTriage_SettingViolationsDesc".Translate());
        list.Check("PhobosTriage_SettingHealerSerum".Translate(), ref s.healerSerum, d.healerSerum, "PhobosTriage_SettingHealerSerumDesc".Translate());
    }

    /// <summary>The setup question whose answers are this page's presets.</summary>
    internal const string DoctorsQuestion = "PhobosSetupQ_MedicalDoctors";
    const int MostPartsAtOnce = 20;
    /// <summary>Every number the slider stops at, so the wizard shows whichever is set.</summary>
    internal static readonly int[] PartsAtOnceChoices = System.Linq.Enumerable.Range(1, MostPartsAtOnce).ToArray();

    /// <summary>One group's rows: how far operations and parts go, the grade of part, and a neural stack where there is a mod that has them.</summary>
    static void GroupRows(SettingsList list, PatientGroup group, ref bool stack, bool stackByDefault)
    {
        TriageSettings s = Settings, d = Defaults;
        list.Section(GroupKey(group).Translate());
        AuthorityRow(list, group, s.DefaultFor(group), d.DefaultFor(group));
        StepRow(list, group, s.StepFor(group), d.StepFor(group));
        GradeRow(list, group, s.GradeFor(group), d.GradeFor(group));
        if (StackOperations.Exist)
            list.Check("PhobosTriage_RowStack".Translate().CapitalizeFirst(), ref stack, stackByDefault,
                (group == PatientGroup.Guest ? "PhobosTriage_SettingStackGuestDesc" : "PhobosTriage_SettingStackGroupDesc").Translate());
    }

    /// <summary>A row's words with whose it is before them, for a list where the groups stand side by side (the wizard's).</summary>
    internal static string GroupRow(PatientGroup group, string rowKey) =>
        "PhobosTriage_GroupRow".Translate(GroupKey(group).Translate().Named("GROUP"), rowKey.Translate().Named("WHAT"));

    internal static string GradeLabel(PartGrade grade) => grade switch
    {
        PartGrade.Prosthetic => "PhobosTriage_PartGradeProsthetic".Translate(),
        PartGrade.Bionic => "PhobosTriage_PartGradeBionic".Translate(),
        PartGrade.Archotech => "PhobosTriage_PartGradeArchotech".Translate(),
        _ => "PhobosTriage_PartGradeMakeshift".Translate(),
    };

    /// <summary>The figure behind each grade, from the rules Def: the settings window may show it whatever the display mode.</summary>
    static string? GradeTip(PartGrade grade)
    {
        if (grade == PartGrade.Makeshift) return "PhobosTriage_PartGradeMakeshiftDesc".Translate();
        float minimum = PartGradeRule.MinimumEfficiency(grade, PhobosTriageRulesDef.Current.PartGrades);
        return "PhobosTriage_PartGradeDesc".Translate((minimum * 100f).ToString("0").Named("PERCENT"));
    }

    static string GroupKey(PatientGroup group) => group switch
    {
        PatientGroup.Slave => "PhobosTriage_GroupSlaves",
        PatientGroup.Prisoner => "PhobosTriage_GroupPrisoners",
        PatientGroup.Guest => "PhobosTriage_GroupGuests",
        _ => "PhobosTriage_GroupColonists",
    };

    /// <summary>The words of a step, as the person's own button has them.</summary>
    internal static string StepLabel(PartsStep step) => TriagePreferences.Parts.OptionKeys[(int)step].Translate().Resolve();

    // A float menu outlives the settings frame, so each choice lands by group rather than by reference.
    static void StepRow(SettingsList list, PatientGroup group, PartsStep current, PartsStep byDefault) =>
        list.Choice("PhobosTriage_RowParts".Translate().CapitalizeFirst(), current, byDefault, (PartsStep[])System.Enum.GetValues(typeof(PartsStep)), StepLabel, chosen =>
        {
            switch (group)
            {
                case PatientGroup.Slave: Settings.partsStepSlave = chosen; break;
                case PatientGroup.Prisoner: Settings.partsStepPrisoner = chosen; break;
                case PatientGroup.Guest: Settings.partsStepGuest = chosen; break;
                default: Settings.partsStepColonist = chosen; break;
            }
        }, "PhobosTriage_SettingPartsGroupDesc".Translate());

    static void GradeRow(SettingsList list, PatientGroup group, PartGrade current, PartGrade byDefault) =>
        list.Choice("PhobosTriage_RowGrade".Translate().CapitalizeFirst(), current, byDefault, (PartGrade[])System.Enum.GetValues(typeof(PartGrade)), GradeLabel, chosen =>
        {
            switch (group)
            {
                case PatientGroup.Slave: Settings.partsGradeSlave = chosen; break;
                case PatientGroup.Prisoner: Settings.partsGradePrisoner = chosen; break;
                case PatientGroup.Guest: Settings.partsGradeGuest = chosen; break;
                default: Settings.partsGradeColonist = chosen; break;
            }
        }, GradeTip(current) + "\n\n" + "PhobosTriage_SettingPartsGradeDesc".Translate());

    static void AuthorityRow(SettingsList list, PatientGroup group, TriageAuthority current, TriageAuthority byDefault) =>
        list.Choice("PhobosTriage_RowOperations".Translate().CapitalizeFirst(), current, byDefault, (TriageAuthority[])System.Enum.GetValues(typeof(TriageAuthority)),
            authority => ("PhobosTriage_Authority" + authority).Translate().Resolve(), chosen =>
            {
                switch (group)
                {
                    case PatientGroup.Slave: Settings.defaultSlave = chosen; break;
                    case PatientGroup.Prisoner: Settings.defaultPrisoner = chosen; break;
                    case PatientGroup.Guest: Settings.defaultGuest = chosen; break;
                    default: Settings.defaultColonist = chosen; break;
                }
            }, "PhobosTriage_SettingDefaultsDesc".Translate());
}
