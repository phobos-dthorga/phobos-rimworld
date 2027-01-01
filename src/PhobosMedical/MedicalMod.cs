using System.Collections.Generic;
using HarmonyLib;
using Phobos.BurnsAndSmoke;
using Phobos.Dosing;
using Phobos.Dosing.Rules;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Framework.Uninstall;
using Phobos.MedicalSaveBridge;
using Phobos.Shared;
using Phobos.Triage;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Medical;

/// <summary>
/// Every part's player preferences, saved in one file. Each part keeps its own settings class and its own saved keys, written flat
/// into the one file, so the keys the five former mods used carry over unchanged. Balance lives in each part's rules Def.
/// </summary>
public class MedicalSettings : ModSettings
{
    public BurnsAndSmokeSettings burns = new();
    public DosingSettings dosing = new();
    public TriageSettings triage = new();
    public MedicalEquipmentSettings equipment = new();
    public SaveBridgeSettings bridge = new();
    public Phobos.Radiation.RadiationSettings radiation = new();
    public Phobos.Medical.Sunlight.VitaminDSettings vitaminD = new();

    public override void ExposeData()
    {
        base.ExposeData();
        burns.ExposeData();
        dosing.ExposeData();
        triage.ExposeData();
        equipment.ExposeData();
        bridge.ExposeData();
        radiation.ExposeData();
        vitaminD.ExposeData();
    }
}

/// <summary>
/// D'thorga Medical: burns and smoke, emergency dosing, triage, medical equipment and the save bridge, merged into one mod on
/// 7 November 2026 from five (docs/development/mod-consolidation.md). Each part keeps its namespace, classes, Defs and saved keys,
/// so saves made with the five mods load with this one. One settings window with a section per part, one load line per part, one
/// Harmony ID.
/// </summary>
public class MedicalMod : SettingsBookMod
{
    public const string PackageId = "PhobosDthorga.Medical";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.66.0";
    public const string LogPrefix = "[D'thorga Medical]";

    /// <summary>The five mods this one replaced: package ID, name, settings folder and Mod class (for the one-time import).</summary>
    static readonly (string PackageId, string Name, string Folder, string ModClass)[] Former =
    {
        ("PhobosDthorga.BurnsAndSmoke", "D'thorga Burns and Smoke", "PhobosBurnsAndSmoke", "BurnsAndSmokeMod"),
        ("PhobosDthorga.Dosing", "D'thorga Emergency Dosing", "PhobosDosing", "DosingMod"),
        ("PhobosDthorga.Triage", "D'thorga Triage", "PhobosTriage", "TriageMod"),
        ("PhobosDthorga.MedicalEquipment", "D'thorga Medical Equipment", "PhobosMedicalEquipment", "MedicalEquipmentMod"),
        ("PhobosDthorga.MedicalSaveBridge", "D'thorga Medical Save Bridge", "PhobosMedicalSaveBridge", "MedicalSaveBridgeMod"),
    };

    public static MedicalSettings Settings { get; private set; } = new();
    /// <summary>This mod's content pack, for the uninstall sweep (it removes every condition whose Def belongs to it).</summary>
    public static ModContentPack? Pack { get; private set; }
    /// <summary>The one display mode every part follows (it was one setting per mod until 7 November 2026).</summary>
    public static DisplayMode DisplayMode => Settings.equipment.displayMode;

    readonly List<string> imported = new();

    public MedicalMod(ModContentPack content) : base(content)
    {
        Pack = content;
        AddSettingsPages();
        bool fresh = !SettingsImport.HasOwnFile(this);
        Settings = GetSettings<MedicalSettings>();
        if (fresh) ImportFormerSettings();
        Phobos.Framework.Patching.PatchFlags.Register(BurnsAndSmokeMod.ScarringFlag,
            () => Settings.burns.causticGas && Settings.burns.causticEyes && Settings.burns.causticScarring);

        BurnsAndSmokeMod.RegisterBadAir();

        var harmony = new Harmony(HarmonyId);
        HarmonyPatchApplier.ApplyEach(harmony, typeof(MedicalMod).Assembly, LogPrefix);
        MedicalSaveBridgeMod.Start(harmony);
        MedicalEquipmentMod.Start();
        Phobos.Radiation.RadiationPart.Start(harmony);
        Protection.ProtectionPart.Start();
        BroughtBack.BroughtBackPart.Start(harmony);
        Phobos.Triage.Patches.SearchAndRescueNearest.Start(harmony);
        Phobos.Framework.Settling.MindLines.RegisterHeldLine(Phobos.Medical.Sunlight.GameComponent_PhobosVitaminD.HeldLine);
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
        RegisterSetup();
    }

    /// <summary>The settings D'thorga Framework's setup wizard offers (Medical 0.36.0), with the labels this mod's settings window shows.</summary>
    void RegisterSetup()
    {
        var d = new MedicalSettings();
        Tick("medical.causticFast", "PhobosBurns_SettingCausticFast", () => Settings.burns.causticFastActing, x => Settings.burns.causticFastActing = x,
            d.burns.causticFastActing);
        Tick("medical.selfMedication", "PhobosDosing_SettingSelfMedication", () => Settings.dosing.selfMedication, x => Settings.dosing.selfMedication = x,
            d.dosing.selfMedication);
        Tick("medical.fireHeatOutdoors", "PhobosBurns_SettingFireHeat", () => Settings.burns.fireHeatOutdoors, x => Settings.burns.fireHeatOutdoors = x,
            d.burns.fireHeatOutdoors);
        Phobos.Framework.Setup.SetupSettings.Choice("medical.displayMode", this, () => "PhobosFramework_SettingDisplayMode".Translate(), null,
            () => Settings.equipment.displayMode, x => Settings.equipment.displayMode = x, d.equipment.displayMode,
            (DisplayMode[])System.Enum.GetValues(typeof(DisplayMode)), x => ("PhobosFramework_DisplayMode" + x).Translate());

        // Medical 0.53.0: the settings that shape how a colony goes, from the backlog of 18 Dec 2026; the rest stay in the settings window
        // (config/setup-coverage.json says why for each).
        Tick("medical.smoke", "PhobosBurns_SettingSmoke", () => Settings.burns.smoke, x => Settings.burns.smoke = x, d.burns.smoke);
        // Medical 0.61.0 (slice wz-s1): asked with smoke, one question for what a fire puts in the air.
        Tick("medical.carbonMonoxide", "PhobosBurns_SettingCarbonMonoxide", () => Settings.burns.carbonMonoxide, x => Settings.burns.carbonMonoxide = x,
            d.burns.carbonMonoxide);
        Tick("medical.fireHeatIndoors", "PhobosBurns_SettingFireHeatIndoors", () => Settings.burns.fireHeatIndoors, x => Settings.burns.fireHeatIndoors = x,
            d.burns.fireHeatIndoors);
        Tick("medical.dosing", "PhobosDosing_SettingEnabled", () => Settings.dosing.enabled, x => Settings.dosing.enabled = x, d.dosing.enabled);
        Phobos.Framework.Setup.SetupSettings.Choice("medical.cureMode", this, () => "PhobosDosing_SettingCureMode".Translate(),
            () => "PhobosDosing_SettingCureModeDesc".Translate(), () => Settings.dosing.cureMode, x => Settings.dosing.cureMode = x, d.dosing.cureMode,
            DosingMod.CureModes, x => ("PhobosDosing_Mode" + x).Translate());
        Phobos.Framework.Setup.SetupSettings.Choice("medical.preventionMode", this, () => "PhobosDosing_SettingPreventionMode".Translate(),
            () => "PhobosDosing_SettingPreventionModeDesc".Translate(), () => Settings.dosing.preventionMode, x => Settings.dosing.preventionMode = x,
            d.dosing.preventionMode, DosingMod.PreventionModes, x => ("PhobosDosing_Mode" + x).Translate());
        // The radiation part is reached through RadiationPart, whose name the coverage test does not take for another mod's field.
        var rd = new Phobos.Radiation.RadiationSettings();
        // Medical 0.62.0 (slice wz-s4): how much doctors decide is one question of four answers, which the Triage page shows as presets. Each
        // setting an answer sets is registered under the group it is for, so the wizard's list of them says whose it is.
        var t = d.triage;
        Choice("medical.triageColonists", PatientGroup.Colonist, () => Settings.triage.defaultColonist, x => Settings.triage.defaultColonist = x, t.defaultColonist);
        Choice("medical.triageSlaves", PatientGroup.Slave, () => Settings.triage.defaultSlave, x => Settings.triage.defaultSlave = x, t.defaultSlave);
        Choice("medical.triagePrisoners", PatientGroup.Prisoner, () => Settings.triage.defaultPrisoner, x => Settings.triage.defaultPrisoner = x, t.defaultPrisoner);
        Choice("medical.triageGuests", PatientGroup.Guest, () => Settings.triage.defaultGuest, x => Settings.triage.defaultGuest = x, t.defaultGuest);
        Choice("medical.partsColonists", PatientGroup.Colonist, () => Settings.triage.partsStepColonist, x => Settings.triage.partsStepColonist = x, t.partsStepColonist);
        Choice("medical.partsSlaves", PatientGroup.Slave, () => Settings.triage.partsStepSlave, x => Settings.triage.partsStepSlave = x, t.partsStepSlave);
        Choice("medical.partsPrisoners", PatientGroup.Prisoner, () => Settings.triage.partsStepPrisoner, x => Settings.triage.partsStepPrisoner = x, t.partsStepPrisoner);
        Choice("medical.partsGuests", PatientGroup.Guest, () => Settings.triage.partsStepGuest, x => Settings.triage.partsStepGuest = x, t.partsStepGuest);
        Choice("medical.gradeColonists", PatientGroup.Colonist, () => Settings.triage.partsGradeColonist, x => Settings.triage.partsGradeColonist = x, t.partsGradeColonist);
        Choice("medical.gradeSlaves", PatientGroup.Slave, () => Settings.triage.partsGradeSlave, x => Settings.triage.partsGradeSlave = x, t.partsGradeSlave);
        Phobos.Framework.Setup.SetupSettings.Choice("medical.partsAtOnce", this, () => "PhobosTriage_RowPartsAtOnce".Translate(),
            () => "PhobosTriage_SettingPartsAtOnceDesc".Translate(), () => Settings.triage.partsAtOnce, x => Settings.triage.partsAtOnce = x, t.partsAtOnce,
            TriageMod.PartsAtOnceChoices, x => x.ToString());
        Tick("medical.healerSerum", "PhobosTriage_SettingHealerSerum", () => Settings.triage.healerSerum, x => Settings.triage.healerSerum = x, t.healerSerum);
        Choice("medical.strainMode", "PhobosDosing_SettingStrainMode", () => Settings.dosing.strainMode, x => Settings.dosing.strainMode = x, d.dosing.strainMode);
        Choice("medical.addictionMode", "PhobosDosing_SettingAddictionMode", () => Settings.dosing.addictionMode, x => Settings.dosing.addictionMode = x, d.dosing.addictionMode);
        Choice("medical.oldWoundsMode", "PhobosDosing_SettingOldWoundsMode", () => Settings.dosing.oldWoundsMode, x => Settings.dosing.oldWoundsMode = x, d.dosing.oldWoundsMode);
        Choice("medical.missingPartMode", "PhobosDosing_SettingMissingPartMode", () => Settings.dosing.missingPartMode, x => Settings.dosing.missingPartMode = x, d.dosing.missingPartMode);
        Choice("medical.reservoirMode", "PhobosDosing_SettingReservoirMode", () => Settings.dosing.reservoirMode, x => Settings.dosing.reservoirMode = x, d.dosing.reservoirMode);
        Phobos.Framework.Setup.SetupSettings.Tick("medical.nearestHelps", this, () => "PhobosTriage_SettingNearest".Translate(),
            () => "PhobosTriage_SettingNearestDesc".Translate(), () => Settings.triage.nearestHelps, x => Settings.triage.nearestHelps = x,
            d.triage.nearestHelps);
        Tick("medical.radiation", "PhobosRadiation_SettingModel", () => Phobos.Radiation.RadiationPart.Settings.model, x => Phobos.Radiation.RadiationPart.Settings.model = x, rd.model);
        Phobos.Framework.Setup.SetupSettings.Choice("medical.radiationHarshness", this, () => "PhobosRadiation_SettingHarshness".Translate(),
            () => "PhobosRadiation_SettingHarshnessDesc".Translate(), () => Phobos.Radiation.RadiationPart.Settings.harshness, x => Phobos.Radiation.RadiationPart.Settings.harshness = x,
            rd.harshness, (Phobos.Radiation.RadiationHarshness[])System.Enum.GetValues(typeof(Phobos.Radiation.RadiationHarshness)),
            x => ("PhobosRadiation_Harshness" + x).Translate());
        // Medical 0.55.0: vitamin D without sun (slice sub-pe-s7), off unless chosen; the owner's card pe-vitamin-d asked for it on the setup card.
        Tick("medical.vitaminD", "PhobosVitaminD_Setting", () => Settings.vitaminD.enabled, x => Settings.vitaminD.enabled = x, d.vitaminD.enabled);
        Tick("medical.falloutDust", "PhobosRadiation_SettingContamination", () => Phobos.Radiation.RadiationPart.Settings.contamination, x => Phobos.Radiation.RadiationPart.Settings.contamination = x,
            rd.contamination);
    }

    // How far the doctors go for one group: operations, parts, and the grade of part, by the setting's own type.
    void Choice(string id, PatientGroup group, System.Func<Phobos.Triage.Rules.TriageAuthority> get, System.Action<Phobos.Triage.Rules.TriageAuthority> set, Phobos.Triage.Rules.TriageAuthority byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Choice(id, this, () => TriageMod.GroupRow(group, "PhobosTriage_RowOperations"), () => "PhobosTriage_SettingDefaultsDesc".Translate(), get, set,
            byDefault, (Phobos.Triage.Rules.TriageAuthority[])System.Enum.GetValues(typeof(Phobos.Triage.Rules.TriageAuthority)), x => ("PhobosTriage_Authority" + x).Translate().Resolve());

    void Choice(string id, PatientGroup group, System.Func<Phobos.Triage.Rules.PartsStep> get, System.Action<Phobos.Triage.Rules.PartsStep> set, Phobos.Triage.Rules.PartsStep byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Choice(id, this, () => TriageMod.GroupRow(group, "PhobosTriage_RowParts"), () => "PhobosTriage_SettingPartsGroupDesc".Translate(), get, set,
            byDefault, (Phobos.Triage.Rules.PartsStep[])System.Enum.GetValues(typeof(Phobos.Triage.Rules.PartsStep)), TriageMod.StepLabel);

    void Choice(string id, PatientGroup group, System.Func<Phobos.Triage.Rules.PartGrade> get, System.Action<Phobos.Triage.Rules.PartGrade> set, Phobos.Triage.Rules.PartGrade byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Choice(id, this, () => TriageMod.GroupRow(group, "PhobosTriage_RowGrade"), () => "PhobosTriage_SettingPartsGradeDesc".Translate(), get, set,
            byDefault, (Phobos.Triage.Rules.PartGrade[])System.Enum.GetValues(typeof(Phobos.Triage.Rules.PartGrade)), TriageMod.GradeLabel);

    /// <summary>Who gives one of the long-term medicines.</summary>
    void Choice(string id, string key, System.Func<CareMode> get, System.Action<CareMode> set, CareMode byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Choice(id, this, () => key.Translate(), () => (key + "Desc").Translate(), get, set, byDefault, DosingMod.PreventionModes,
            x => ("PhobosDosing_Mode" + x).Translate());

    void Tick(string id, string key, System.Func<bool> get, System.Action<bool> set, bool byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Tick(id, this, () => key.Translate(), () => (key + "Desc").Translate(), get, set, byDefault);

    /// <summary>Writes the one settings file. Parts call this rather than writing their own settings object, which has no Mod.</summary>
    public static void WriteAll() => LoadedModManager.GetMod<MedicalMod>()?.WriteSettings();

    /// <summary>The first start after the merge: each part reads the settings file its former mod left, once.</summary>
    void ImportFormerSettings()
    {
        if (SettingsImport.ImportInto(Settings.burns, Former[0].Folder, Former[0].ModClass)) imported.Add(Former[0].Name);
        if (SettingsImport.ImportInto(Settings.dosing, Former[1].Folder, Former[1].ModClass)) imported.Add(Former[1].Name);
        if (SettingsImport.ImportInto(Settings.triage, Former[2].Folder, Former[2].ModClass)) imported.Add(Former[2].Name);
        if (SettingsImport.ImportInto(Settings.equipment, Former[3].Folder, Former[3].ModClass)) imported.Add(Former[3].Name);
        if (imported.Count > 0) LongEventHandler.ExecuteWhenFinished(WriteSettings);
    }

    void LogLoaded()
    {
        foreach (var former in Former)
        {
            if (ModsConfig.IsActive(former.PackageId))
            {
                Log.Error(LogPrefix + " " + former.Name + " is switched on beside D'thorga Medical, which replaces it. Switch it off in the mod list: "
                    + "running both loads the same parts twice.");
            }
        }
        if (imported.Count > 0) Log.Message(LogPrefix + " Settings carried over from " + string.Join(", ", imported) + ".");
        BurnsAndSmokeMod.Report(Part("burns and smoke")).Log();
        DosingMod.Report(Part("emergency dosing")).Log();
        TriageMod.Report(Part("triage")).Log();
        MedicalEquipmentMod.Report(Part("equipment")).Log();
        Protection.ProtectionPart.Report(Part("protective gear")).Log();
        Phobos.Radiation.RadiationPart.Report(Part("radiation")).Log();
    }

    static LoadReport Part(string name) => new(LogPrefix, ModVersion, name);

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosMedical_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    /// <summary>A page per part (owner's choice of 20 Nov 2026: pages with search, docs/development/settings-pages.md).</summary>
    void AddSettingsPages()
    {
        SettingsPages.Join(this)
            .Add(new SettingsPage("general", 0f, () => "PhobosMedical_PageGeneral".Translate(), DrawGeneral))
            .Add(new SettingsPage("burns", 10f, () => "PhobosMedical_SectionBurns".Translate(), BurnsAndSmokeMod.DrawSettings))
            .Add(new SettingsPage("dosing", 30f, () => "PhobosMedical_SectionDosing".Translate(), DosingMod.DrawSettings))
            .Add(new SettingsPage("triage", 40f, () => "PhobosMedical_SectionTriage".Translate(), TriageMod.DrawSettings))
            .Add(new SettingsPage("radiation", 45f, () => "PhobosMedical_PageRadiation".Translate(), Phobos.Radiation.RadiationPart.DrawSettings))
            .Add(new SettingsPage("bridge", 50f, () => "PhobosMedical_SectionSaveBridge".Translate(), MedicalSaveBridgeMod.DrawSettings))
            .Add(new SettingsPage("removing", 60f, () => "PhobosMedical_SectionRemoving".Translate(), DrawRemoving));
        // Only Biotech brings tox gas (Medical 0.61.1): without it the page held ten rows that did nothing.
        if (ModsConfig.BiotechActive)
            SettingsPages.Add(new SettingsPage("caustic", 20f, () => "PhobosMedical_PageCaustic".Translate(), BurnsAndSmokeMod.DrawCausticSettings));
    }

    static void DrawGeneral(SettingsList list)
    {
        SettingsUi.DisplayModeRow(list, ref Settings.equipment.displayMode);
        list.Section("PhobosMedical_SectionEquipment".Translate());
        MedicalEquipmentMod.DrawSettings(list);
        list.Section("PhobosVitaminD_Section".Translate());
        list.Check("PhobosVitaminD_Setting".Translate(), ref Settings.vitaminD.enabled, false, "PhobosVitaminD_SettingDesc".Translate());
    }

    static void DrawRemoving(SettingsList list)
    {
        list.Note("PhobosMedical_SettingRemoveAllDesc".Translate());
        if (list.Button("PhobosMedical_SettingRemoveAll".Translate(), "PhobosMedical_SettingRemoveAllDesc".Translate())) RemoveEveryCondition();
    }

    /// <summary>The one uninstall button: every condition whose Def belongs to this mod, from every pawn, alive or dead.</summary>
    static void RemoveEveryCondition()
    {
        if (Current.Game == null || Pack == null)
        {
            Messages.Message("PhobosMedical_RemoveNeedsGame".Translate(), MessageTypeDefOf.RejectInput, false);
            return;
        }
        int removed = CleanupService.RemoveHediffsOf(Pack);
        Messages.Message("PhobosMedical_RemoveDone".Translate(removed.Named("COUNT")), MessageTypeDefOf.TaskCompletion, false);
    }
}
