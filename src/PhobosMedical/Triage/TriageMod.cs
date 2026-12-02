using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Medical;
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
    /// <summary>Fit a replacement part where a body part is missing (Medical 0.40.0), by group; each person may be set on their own. Off for
    /// everyone by default (the owner's card of 1 Dec 2026: "Own switch, off").</summary>
    public bool partsColonist;
    public bool partsSlave;
    public bool partsPrisoner;
    public bool partsGuest;
    /// <summary>The lowest grade of part fitted without orders (the owner's card: "a minimum grade you set"; the agent's default).</summary>
    public PartGrade partsMinimumGrade = PartGrade.Prosthetic;
    /// <summary>Leave out artificial parts for a patient whose beliefs object to them (the owner's card: on by default).</summary>
    public bool partsRespectBeliefs = true;

    public bool PartsDefaultFor(PatientGroup group) => group switch
    {
        PatientGroup.Slave => partsSlave,
        PatientGroup.Prisoner => partsPrisoner,
        PatientGroup.Guest => partsGuest,
        _ => partsColonist,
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
        Scribe_Values.Look(ref allowRareTools, "PhobosTriage_AllowRareTools", true);
        Scribe_Values.Look(ref allowViolations, "PhobosTriage_AllowViolations", false);
        Scribe_Values.Look(ref messages, "PhobosTriage_Messages", true);
        Scribe_Values.Look(ref triageOrdering, "PhobosTriage_TriageOrdering", true);
        Scribe_Values.Look(ref nearestHelps, "PhobosTriage_NearestHelps", true);
        Scribe_Values.Look(ref nearestHelpsCells, "PhobosTriage_NearestHelpsCells", 50f);
        Scribe_Values.Look(ref nearestHelpsCallOff, "PhobosTriage_NearestHelpsCallOff", true);
        Scribe_Values.Look(ref healerSerum, "PhobosTriage_HealerSerum", false);
        Scribe_Values.Look(ref partsColonist, "PhobosTriage_PartsColonist", false);
        Scribe_Values.Look(ref partsSlave, "PhobosTriage_PartsSlave", false);
        Scribe_Values.Look(ref partsPrisoner, "PhobosTriage_PartsPrisoner", false);
        Scribe_Values.Look(ref partsGuest, "PhobosTriage_PartsGuest", false);
        Scribe_Values.Look(ref partsMinimumGrade, "PhobosTriage_PartsMinimumGrade", PartGrade.Prosthetic);
        Scribe_Values.Look(ref partsRespectBeliefs, "PhobosTriage_PartsRespectBeliefs", true);
    }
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
        if (!Settings.enabled) report.Off("replacement parts for missing body parts", "setting");
        else report.On("replacement parts for missing body parts: colonists " + OnOff(Settings.partsColonist) + ", slaves " + OnOff(Settings.partsSlave)
            + ", prisoners " + OnOff(Settings.partsPrisoner) + ", guests " + OnOff(Settings.partsGuest) + ", " + Settings.partsMinimumGrade.ToString().ToLowerInvariant()
            + " grade or better" + (Settings.partsRespectBeliefs ? ", beliefs respected" : ", beliefs ignored"));
        int parts = PartIndex.Count;
        report.On(parts + " operation" + (parts == 1 ? "" : "s") + " indexed that fit a replacement part");
        if (Settings.messages) report.On("messages"); else report.Off("messages", "setting");
        return report;
    }

    static string OnOff(bool on) => on ? "on" : "off";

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
        list.Check("PhobosTriage_SettingEnabled".Translate(), ref s.enabled, d.enabled, "PhobosTriage_SettingEnabledDesc".Translate());
        list.Section("PhobosTriage_SettingDefaults".Translate());
        list.Note("PhobosTriage_SettingDefaultsDesc".Translate());
        AuthorityRow(list, "PhobosTriage_GroupColonists", s.defaultColonist, d.defaultColonist);
        AuthorityRow(list, "PhobosTriage_GroupSlaves", s.defaultSlave, d.defaultSlave);
        AuthorityRow(list, "PhobosTriage_GroupPrisoners", s.defaultPrisoner, d.defaultPrisoner);
        AuthorityRow(list, "PhobosTriage_GroupGuests", s.defaultGuest, d.defaultGuest);
        list.Section("PhobosTriage_SectionLimits".Translate());
        list.Slider("PhobosTriage_SettingMaxDeath".Translate((s.maxDeathOnFailureChance * 100f).ToString("0").Named("PERCENT")),
            ref s.maxDeathOnFailureChance, d.maxDeathOnFailureChance, 0f, 0.5f, "PhobosTriage_SettingMaxDeathDesc".Translate());
        list.Check("PhobosTriage_SettingRareTools".Translate(), ref s.allowRareTools, d.allowRareTools, "PhobosTriage_SettingRareToolsDesc".Translate());
        list.Check("PhobosTriage_SettingViolations".Translate(), ref s.allowViolations, d.allowViolations, "PhobosTriage_SettingViolationsDesc".Translate());
        list.Check("PhobosTriage_SettingHealerSerum".Translate(), ref s.healerSerum, d.healerSerum, "PhobosTriage_SettingHealerSerumDesc".Translate());
        list.Check("PhobosTriage_SettingOrdering".Translate(), ref s.triageOrdering, d.triageOrdering, "PhobosTriage_SettingOrderingDesc".Translate());
        list.Check("PhobosTriage_SettingMessages".Translate(), ref s.messages, d.messages, "PhobosTriage_SettingMessagesDesc".Translate());
        list.Section("PhobosTriage_SectionNearest".Translate());
        list.Check("PhobosTriage_SettingNearest".Translate(), ref s.nearestHelps, d.nearestHelps, "PhobosTriage_SettingNearestDesc".Translate());
        list.Slider("PhobosTriage_SettingNearestCells".Translate(s.nearestHelpsCells.ToString("0").Named("CELLS")), ref s.nearestHelpsCells,
            d.nearestHelpsCells, 20f, 200f, "PhobosTriage_SettingNearestCellsDesc".Translate(), x => UnityEngine.Mathf.Round(x / 10f) * 10f);
        list.Check("PhobosTriage_SettingNearestCallOff".Translate(), ref s.nearestHelpsCallOff, d.nearestHelpsCallOff, "PhobosTriage_SettingNearestCallOffDesc".Translate());
        list.Section("PhobosTriage_SectionParts".Translate());
        list.Note("PhobosTriage_SectionPartsDesc".Translate());
        list.Check("PhobosTriage_GroupColonists".Translate(), ref s.partsColonist, d.partsColonist, "PhobosTriage_SettingPartsGroupDesc".Translate());
        list.Check("PhobosTriage_GroupSlaves".Translate(), ref s.partsSlave, d.partsSlave, "PhobosTriage_SettingPartsGroupDesc".Translate());
        list.Check("PhobosTriage_GroupPrisoners".Translate(), ref s.partsPrisoner, d.partsPrisoner, "PhobosTriage_SettingPartsGroupDesc".Translate());
        list.Check("PhobosTriage_GroupGuests".Translate(), ref s.partsGuest, d.partsGuest, "PhobosTriage_SettingPartsGroupDesc".Translate());
        list.Radio("PhobosTriage_SettingPartsGrade".Translate(), ref s.partsMinimumGrade, d.partsMinimumGrade, (PartGrade[])System.Enum.GetValues(typeof(PartGrade)),
            GradeLabel, GradeTip, "PhobosTriage_SettingPartsGradeDesc".Translate());
        list.Check("PhobosTriage_SettingPartsBeliefs".Translate(), ref s.partsRespectBeliefs, d.partsRespectBeliefs, "PhobosTriage_SettingPartsBeliefsDesc".Translate());
    }

    static string GradeLabel(PartGrade grade) => grade switch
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

    static void AuthorityRow(SettingsList list, string groupKey, TriageAuthority current, TriageAuthority byDefault) =>
        list.Choice(groupKey.Translate(), current, byDefault, (TriageAuthority[])System.Enum.GetValues(typeof(TriageAuthority)),
            authority => ("PhobosTriage_Authority" + authority).Translate().Resolve(), chosen => SetDefault(groupKey, chosen));


    /// <summary>A float menu outlives the settings frame, so the choice lands by group name rather than by reference.</summary>
    static void SetDefault(string groupKey, TriageAuthority authority)
    {
        switch (groupKey)
        {
            case "PhobosTriage_GroupSlaves": Settings.defaultSlave = authority; break;
            case "PhobosTriage_GroupPrisoners": Settings.defaultPrisoner = authority; break;
            case "PhobosTriage_GroupGuests": Settings.defaultGuest = authority; break;
            default: Settings.defaultColonist = authority; break;
        }
    }
}
