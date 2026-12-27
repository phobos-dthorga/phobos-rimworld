using Phobos.Framework;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.Setup;
using Verse;

namespace Phobos.Industry;

/// <summary>D'thorga Industry's player preferences (0.2.0; docs/development/world-industry-slice-3.md, "Settings"). Saved keys are stable: never rename.</summary>
public class IndustrySettings : ModSettings
{
    /// <summary>"Towns build halls": towns may build, grow and close halls of their own. Off, those standing stay and work, and nothing new starts.</summary>
    public bool townsBuildHalls = true;

    /// <summary>"How busy towns are": the least time between one town's starts (the owner, 17 Dec 2026: "Up to the player what they desire as a setting").</summary>
    public InitiativePaceKind howBusy = InitiativePaceKind.Ordinary;

    /// <summary>The most "Places on the world map" can be set to.</summary>
    public const int PlacesMost = 100;

    /// <summary>
    /// "Places on the world map": how many mines, farms, mills and salvage yards every faction may have together (0.4.0; the owner: about 40, a setting).
    /// 0: none are opened.
    /// </summary>
    public int placesOnMap = 40;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref townsBuildHalls, "PhobosIndustry_TownsBuildHalls", true);
        Scribe_Values.Look(ref howBusy, "PhobosIndustry_HowBusy", InitiativePaceKind.Ordinary);
        Scribe_Values.Look(ref placesOnMap, "PhobosIndustry_PlacesOnMap", 40);
    }
}

/// <summary>
/// D'thorga Industry (docs/development/world-industry-slice-3.md, "The new mod: D'thorga Industry"): towns' halls, their kinds, texts
/// and choices. The parts every mod can use stay out of it: the initiative kit and the sums go in D'thorga Framework's core, prices and the
/// living economy stay in D'thorga Signals and Society.
/// </summary>
public class IndustryMod : SettingsBookMod
{
    public const string PackageId = "PhobosDthorga.Industry";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published. Nothing is patched yet.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.8.0";
    public const string LogPrefix = "[D'thorga Industry]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Industry");

    public static IndustrySettings Settings { get; private set; } = new();

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosIndustry_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    static readonly InitiativePaceKind[] Paces = { InitiativePaceKind.Off, InitiativePaceKind.Slow, InitiativePaceKind.Ordinary, InitiativePaceKind.Busy };

    /// <summary>The round figures offered for "Places on the world map": as buttons under its slider, and as the setup wizard's answers with none and the most.</summary>
    static readonly int[] PlacesButtons = { 20, 40, 80 };
    static readonly int[] PlacesAnswers = { 0, 20, 40, 80, IndustrySettings.PlacesMost };
    static readonly IndustrySettings Defaults = new();

    public IndustryMod(ModContentPack content) : base(content)
    {
        SettingsPages.Join(this).Add(new SettingsPage("general", 0f, () => "PhobosIndustry_PageGeneral".Translate(), DrawGeneral));
        Settings = GetSettings<IndustrySettings>();
        InitiativePace.Register(static () => Settings.howBusy);
        SetupSettings.Tick("industry.townsBuildHalls", this, () => "PhobosIndustry_SettingTownsBuildHalls".Translate(),
            () => "PhobosIndustry_SettingTownsBuildHallsDesc".Translate(), () => Settings.townsBuildHalls, x => Settings.townsBuildHalls = x, true);
        SetupSettings.Choice("industry.howBusy", this, () => "PhobosIndustry_SettingHowBusy".Translate(),
            () => "PhobosIndustry_SettingHowBusyDesc".Translate(), () => Settings.howBusy, x => Settings.howBusy = x, InitiativePaceKind.Ordinary,
            Paces, x => ("PhobosIndustry_Pace" + x).Translate());
        SetupSettings.Choice("industry.placesOnMap", this, () => "PhobosIndustry_SettingPlacesOnMapName".Translate(),
            () => "PhobosIndustry_SettingPlacesOnMapDesc".Translate(), () => Settings.placesOnMap, x => Settings.placesOnMap = x, Defaults.placesOnMap,
            PlacesAnswers, x => x.ToString());
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("halls in towns").On("places on the world map").On("ground surveys").Log());
    }

    static void DrawGeneral(SettingsList list)
    {
        IndustrySettings s = Settings;
        list.Section("PhobosIndustry_SectionTownsAct".Translate());
        list.Check("PhobosIndustry_SettingTownsBuildHalls".Translate(), ref s.townsBuildHalls, true, "PhobosIndustry_SettingTownsBuildHallsDesc".Translate());
        list.Radio("PhobosIndustry_SettingHowBusy".Translate(), ref s.howBusy, InitiativePaceKind.Ordinary, Paces,
            x => ("PhobosIndustry_Pace" + x).Translate(), x => ("PhobosIndustry_Pace" + x + "Desc").Translate(), "PhobosIndustry_SettingHowBusyDesc".Translate());
        list.Section("PhobosIndustry_SectionPlaces".Translate());
        string tip = "PhobosIndustry_SettingPlacesOnMapDesc".Translate();
        list.SliderInt("PhobosIndustry_SettingPlacesOnMap".Translate(s.placesOnMap.Named("COUNT")), ref s.placesOnMap, Defaults.placesOnMap, 0, IndustrySettings.PlacesMost, tip);
        // Round figures as buttons, beside the slider (the owner's preference for buttons and round values).
        if (list.CustomRow("PhobosIndustry_SettingPlacesOnMapName".Translate(), tip, false, 30f) is not { } row) return;
        float width = (row.width - 8f * (PlacesButtons.Length - 1)) / PlacesButtons.Length;
        for (int i = 0; i < PlacesButtons.Length; i++)
            if (Widgets.ButtonText(new UnityEngine.Rect(row.x + i * (width + 8f), row.y, width, row.height), PlacesButtons[i].ToString())) s.placesOnMap = PlacesButtons[i];
    }
}
