using HarmonyLib;
using Phobos.Framework;
using Phobos.Shared;
using UnityEngine;
using Verse;

namespace Phobos.Farming;

/// <summary>D'thorga Farming's player preferences (docs/development/farming-batch-one.md, "Settings"). Saved keys are stable: never rename.</summary>
public class FarmingSettings : ModSettings
{
    /// <summary>Whether a growing zone newly marked for machines lets colonists sow and harvest it by hand too. Off: machines only.</summary>
    public bool handsMayHelpOnNew;
    /// <summary>Whether a machine's driver can fail a harvest as a colonist by hand can, by the same roll on their harvesting skill.</summary>
    public bool driverCanFail = true;
    /// <summary>Hands use seed too (owner, 19 and 20 Nov 2026: off by default, for players who want more realism): a colonist sowing by hand
    /// takes seed from a stockpile, as a machine does. Off: hands sow free, as the game does.</summary>
    public bool handsUseSeed;
    /// <summary>The Dead Man's Switch - Legion's Agricultural Frame drops its hay only for crops that leave straw or forage (owner, 20 Nov
    /// 2026: on by default, a setting to turn it off). Off: as its author made it. AgriculturalFrameHay.</summary>
    public bool frameHayFromStrawCrops = true;
    /// <summary>How deep the soil rules go (owner's cards of 20 Nov 2026: Field care is the default). Farming 0.9.0, <see cref="SoilCare"/>.</summary>
    public SoilRules soilRules = SoilRules.FieldCare;
    /// <summary>Whether every growing zone has a soil to care for, not paddocks alone (owner: off by default).</summary>
    public bool soilEverywhere;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref handsMayHelpOnNew, "handsMayHelpOnNew");
        Scribe_Values.Look(ref driverCanFail, "driverCanFail", true);
        Scribe_Values.Look(ref handsUseSeed, "handsUseSeed");
        Scribe_Values.Look(ref frameHayFromStrawCrops, "frameHayFromStrawCrops", true);
        Scribe_Values.Look(ref soilRules, "soilRules", SoilRules.FieldCare);
        Scribe_Values.Look(ref soilEverywhere, "soilEverywhere");
    }
}

/// <summary>
/// D'thorga Farming (docs/development/farming-machines.md, farming-batch-one.md): machine-worked paddocks and the machines that work them.
/// Batch one: paddocks, the combine harvester with its grain fronts, the chaser bin, the field bin and the silo. One settings window,
/// one load line, one Harmony ID.
/// </summary>
public class FarmingMod : SettingsBookMod
{
    public const string PackageId = "PhobosDthorga.Farming";
    /// <summary>The Dead Man's Switch - Legion, whose Agricultural Frame's hay a setting here limits.</summary>
    const string DmsLegionPackageId = "srxf.deadmanswitch.legion";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.22.0";
    public const string LogPrefix = "[D'thorga Farming]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Farming");

    public static FarmingSettings Settings { get; private set; } = new();

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosFarming_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    public FarmingMod(ModContentPack content) : base(content)
    {
        SettingsPages.Join(this).Add(new SettingsPage("general", 0f, () => "PhobosFarming_PageGeneral".Translate(), DrawGeneral));
        Settings = GetSettings<FarmingSettings>();
        HarmonyPatchApplier.ApplyEach(new Harmony(HarmonyId), typeof(FarmingMod).Assembly, LogPrefix);
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion)
            .On("paddocks").On("combine harvester").On("bulk bins").On("field care").Log());
        LongEventHandler.ExecuteWhenFinished(AgriculturalFrameHay.Apply);
        RegisterSetup();
        // Farming 0.12.0 (docs/development/radio-mail-answers.md, MA21): what letters can carry of the fields, for D'thorga Radio Framework's soil and seed by post.
        Phobos.Framework.Soil.FieldAdvice.ReadingsOn = SoilCare.RecentReadings;
    }

    /// <summary>The settings D'thorga Framework's setup wizard offers (Farming 0.8.0), with the labels this mod's settings window shows.</summary>
    void RegisterSetup()
    {
        var d = new FarmingSettings();
        Tick("farming.handsMayHelp", "PhobosFarming_SettingHandsMayHelp", () => Settings.handsMayHelpOnNew, x => Settings.handsMayHelpOnNew = x,
            d.handsMayHelpOnNew);
        Tick("farming.driverCanFail", "PhobosFarming_SettingDriverCanFail", () => Settings.driverCanFail, x => Settings.driverCanFail = x,
            d.driverCanFail);
        Tick("farming.handsUseSeed", "PhobosFarming_SettingHandsUseSeed", () => Settings.handsUseSeed, x => Settings.handsUseSeed = x,
            d.handsUseSeed);
        Framework.Setup.SetupSettings.Choice("farming.soilRules", this, () => "PhobosFarming_SettingSoilRules".Translate(),
            () => "PhobosFarming_SettingSoilRulesDesc".Translate(), () => Settings.soilRules, x => Settings.soilRules = x, d.soilRules,
            (SoilRules[])System.Enum.GetValues(typeof(SoilRules)), x => ("PhobosFarming_SoilRules" + x).Translate());
        Tick("farming.soilEverywhere", "PhobosFarming_SettingSoilEverywhere", () => Settings.soilEverywhere, x => Settings.soilEverywhere = x,
            d.soilEverywhere);
        // Farming 0.21.0: asked only while Dead Man's Switch - Legion is loaded (its question's whenMods).
        Tick("farming.frameHayFromStrawCrops", "PhobosFarming_SettingFrameHay", () => Settings.frameHayFromStrawCrops,
            x => Settings.frameHayFromStrawCrops = x, d.frameHayFromStrawCrops);
    }

    void Tick(string id, string key, System.Func<bool> get, System.Action<bool> set, bool byDefault) =>
        Framework.Setup.SetupSettings.Tick(id, this, () => key.Translate(), () => (key + "Desc").Translate(), get, set, byDefault);

    /// <summary>Saves the settings, then applies the one that changes other mods' Defs, so it takes effect without a restart.</summary>
    public override void WriteSettings()
    {
        base.WriteSettings();
        AgriculturalFrameHay.Apply();
    }

    static void DrawGeneral(SettingsList list)
    {
        FarmingSettings s = Settings;
        list.Section("PhobosFarming_SectionPaddocks".Translate());
        list.Check("PhobosFarming_SettingHandsMayHelp".Translate(), ref s.handsMayHelpOnNew, false, "PhobosFarming_SettingHandsMayHelpDesc".Translate());
        list.Section("PhobosFarming_SectionHarvest".Translate());
        list.Check("PhobosFarming_SettingDriverCanFail".Translate(), ref s.driverCanFail, true, "PhobosFarming_SettingDriverCanFailDesc".Translate());
        list.Section("PhobosFarming_SectionSeed".Translate());
        list.Check("PhobosFarming_SettingHandsUseSeed".Translate(), ref s.handsUseSeed, false, "PhobosFarming_SettingHandsUseSeedDesc".Translate());
        list.Section("PhobosFarming_SectionSoil".Translate());
        list.Radio("PhobosFarming_SettingSoilRules".Translate(), ref s.soilRules, SoilRules.FieldCare, (SoilRules[])System.Enum.GetValues(typeof(SoilRules)),
            x => ("PhobosFarming_SoilRules" + x).Translate(), x => ("PhobosFarming_SoilRules" + x + "Desc").Translate(), "PhobosFarming_SettingSoilRulesDesc".Translate());
        list.Check("PhobosFarming_SettingSoilEverywhere".Translate(), ref s.soilEverywhere, false, "PhobosFarming_SettingSoilEverywhereDesc".Translate(),
            enabled: s.soilRules != SoilRules.Off);
        if (ModsConfig.IsActive(DmsLegionPackageId))
        {
            list.Section("PhobosFarming_SectionOtherMods".Translate());
            list.Check("PhobosFarming_SettingFrameHay".Translate(), ref s.frameHayFromStrawCrops, true, "PhobosFarming_SettingFrameHayDesc".Translate());
        }
    }
}
