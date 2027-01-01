using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.Setup;
using Verse;

namespace Phobos.Industry;

/// <summary>How much halls and places smoke (the setting "Halls and places pollute"). Saved by name: never rename one.</summary>
public enum SmokeLevel
{
    Off,
    /// <summary>The owner's: light, as the kinds' Defs give it.</summary>
    Light,
    /// <summary>Several times that (<see cref="IndustryPlaceFigures.smokeAsMachines"/>), about what the game's own waste does.</summary>
    Machines,
}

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

    /// <summary>"Halls and places pollute" (0.9.0; the owner: light). Off, no more is made, and what there is still fades.</summary>
    public SmokeLevel pollute = SmokeLevel.Light;

    /// <summary>"Smoke warns before reaching your home" (0.9.0): a letter a quadrum before smoke first falls on a home of the colony's.</summary>
    public bool smokeWarns = true;
    /// <summary>Coal faces left bare in a pit can catch fire (0.14.0; docs/development/world/open-cut.md, HM389): on, by the owner's card.</summary>
    public bool bareCoalBurns = true;

    /// <summary>The most and the least "How well your own halls pay" can be set to, in hundredths.</summary>
    public const int PayLeast = 100, PayMost = 350;
    /// <summary>"How well your own halls pay", in hundredths of the modest pay they were designed with (0.27.0; the owner's card wi5-pay, 1 Jan 2027: "Modest, with a setting to raise it").</summary>
    public int hallsPayPercent = 100;
    /// <summary>"War shuts your halls" (0.27.0; world industry IN39 and IN72): on, as the owner has it.</summary>
    public bool warShutsHalls = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref townsBuildHalls, "PhobosIndustry_TownsBuildHalls", true);
        Scribe_Values.Look(ref howBusy, "PhobosIndustry_HowBusy", InitiativePaceKind.Ordinary);
        Scribe_Values.Look(ref placesOnMap, "PhobosIndustry_PlacesOnMap", 40);
        Scribe_Values.Look(ref pollute, "PhobosIndustry_Pollute", SmokeLevel.Light);
        Scribe_Values.Look(ref smokeWarns, "PhobosIndustry_SmokeWarns", true);
        Scribe_Values.Look(ref bareCoalBurns, "PhobosIndustry_BareCoalBurns", true);
        Scribe_Values.Look(ref hallsPayPercent, "PhobosIndustry_HallsPayPercent", 100);
        Scribe_Values.Look(ref warShutsHalls, "PhobosIndustry_WarShutsHalls", true);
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
    public const string ModVersion = "0.30.0";
    public const string LogPrefix = "[D'thorga Industry]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Industry");

    public static IndustrySettings Settings { get; private set; } = new();

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosIndustry_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    static readonly InitiativePaceKind[] Paces = { InitiativePaceKind.Off, InitiativePaceKind.Slow, InitiativePaceKind.Ordinary, InitiativePaceKind.Busy };

    static readonly SmokeLevel[] SmokeLevels = { SmokeLevel.Off, SmokeLevel.Light, SmokeLevel.Machines };

    /// <summary>The round figures offered for "Places on the world map": as buttons under its slider, and as the setup wizard's answers with none and the most.</summary>
    static readonly float[] PlacesFigures = { 20f, 40f, 80f };
    static readonly int[] PlacesAnswers = { 0, 20, 40, 80, IndustrySettings.PlacesMost };
    /// <summary>The round figures for "How well your own halls pay": what somebody of skill 8 adds a day is 24 silver, about 40, and about 80 as at home.</summary>
    static readonly int[] PayAnswers = { 100, 170, 330 };
    static readonly IndustrySettings Defaults = new();

    public IndustryMod(ModContentPack content) : base(content)
    {
        AddSettingsPages();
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
        SetupSettings.Choice("industry.pollute", this, () => "PhobosIndustry_SettingPollute".Translate(), () => "PhobosIndustry_SettingPolluteDesc".Translate(),
            () => Settings.pollute, x => Settings.pollute = x, SmokeLevel.Light, SmokeLevels, x => ("PhobosIndustry_Pollute" + x).Translate());
        SetupSettings.Tick("industry.smokeWarns", this, () => "PhobosIndustry_SettingSmokeWarns".Translate(), () => "PhobosIndustry_SettingSmokeWarnsDesc".Translate(),
            () => Settings.smokeWarns, x => Settings.smokeWarns = x, true);
        SetupSettings.Tick("industry.bareCoalBurns", this, () => "PhobosIndustry_SettingBareCoalBurns".Translate(), () => "PhobosIndustry_SettingBareCoalBurnsDesc".Translate(),
            () => Settings.bareCoalBurns, x => Settings.bareCoalBurns = x, true);
        SetupSettings.Choice("industry.hallsPay", this, () => "PhobosIndustry_SettingHallsPayName".Translate(), () => "PhobosIndustry_SettingHallsPayDesc".Translate(),
            () => Settings.hallsPayPercent, x => Settings.hallsPayPercent = x, Defaults.hallsPayPercent, PayAnswers, x => x + "%");
        SetupSettings.Tick("industry.warShutsHalls", this, () => "PhobosIndustry_SettingWarShutsHalls".Translate(), () => "PhobosIndustry_SettingWarShutsHallsDesc".Translate(),
            () => Settings.warShutsHalls, x => Settings.warShutsHalls = x, true);
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("halls in towns").On("places on the world map").On("ground surveys").On("smoke").On("pits").On("halls of your own").On("plans and works").Log());
    }

    /// <summary>Where the world's industry is switched on: another mod's settings, so its name goes with the page's.</summary>
    static string OtherModsPage() => "PhobosIndustry_SettingsPlaceTrade".Translate("PhobosRadio_PageTrade".Translate().Named("PAGE"));

    void AddSettingsPages() =>
        SettingsPages.Join(this).Add(new SettingsPage("general", 0f, () => "PhobosIndustry_PageGeneral".Translate(), DrawGeneral));

    static void DrawGeneral(SettingsList list)
    {
        IndustrySettings s = Settings;
        // Towns build and dig only while the world has industry at all, a setting of D'thorga Signals and Society's (Industry 0.16.0).
        using (list.Needs(Phobos.Radio.RadioMod.Settings.livingEconomy, "PhobosRadio_SettingLivingEconomy".Translate(), place: OtherModsPage()))
        using (list.Needs(Phobos.Radio.RadioMod.Settings.worldIndustry, "PhobosRadio_SettingWorldIndustry".Translate(), place: OtherModsPage()))
        {
            list.Section("PhobosIndustry_SectionTownsAct".Translate());
            list.Check("PhobosIndustry_SettingTownsBuildHalls".Translate(), ref s.townsBuildHalls, true, "PhobosIndustry_SettingTownsBuildHallsDesc".Translate());
            list.Radio("PhobosIndustry_SettingHowBusy".Translate(), ref s.howBusy, InitiativePaceKind.Ordinary, Paces,
                x => ("PhobosIndustry_Pace" + x).Translate(), x => ("PhobosIndustry_Pace" + x + "Desc").Translate(), "PhobosIndustry_SettingHowBusyDesc".Translate());
            list.Section("PhobosIndustry_SectionPlaces".Translate());
            float places = s.placesOnMap;
            list.Slider("PhobosIndustry_SettingPlacesOnMap".Translate(s.placesOnMap.Named("COUNT")), ref places, Defaults.placesOnMap, 0f, IndustrySettings.PlacesMost,
                "PhobosIndustry_SettingPlacesOnMapDesc".Translate(), UnityEngine.Mathf.Round);
            list.Figures(ref places, PlacesFigures, static x => x.ToString("0"));
            s.placesOnMap = UnityEngine.Mathf.RoundToInt(places);
        }
        list.Section("PhobosIndustry_SectionSmoke".Translate());
        list.Radio("PhobosIndustry_SettingPollute".Translate(), ref s.pollute, SmokeLevel.Light, SmokeLevels,
            x => ("PhobosIndustry_Pollute" + x).Translate(), x => ("PhobosIndustry_Pollute" + x + "Desc").Translate(), "PhobosIndustry_SettingPolluteDesc".Translate());
        list.Check("PhobosIndustry_SettingSmokeWarns".Translate(), ref s.smokeWarns, true, "PhobosIndustry_SettingSmokeWarnsDesc".Translate());
        list.Section("PhobosIndustry_SectionPits".Translate());
        list.Check("PhobosIndustry_SettingBareCoalBurns".Translate(), ref s.bareCoalBurns, true, "PhobosIndustry_SettingBareCoalBurnsDesc".Translate());
        list.Section("PhobosIndustry_SectionOwnHalls".Translate());
        float pays = s.hallsPayPercent;
        list.Slider("PhobosIndustry_SettingHallsPay".Translate(s.hallsPayPercent.Named("PERCENT")), ref pays, Defaults.hallsPayPercent, IndustrySettings.PayLeast, IndustrySettings.PayMost,
            "PhobosIndustry_SettingHallsPayDesc".Translate(), static x => UnityEngine.Mathf.Round(x / 10f) * 10f);
        list.Figures(ref pays, PayAnswers.Select(static x => (float)x).ToArray(), static x => x.ToString("0") + "%");
        s.hallsPayPercent = UnityEngine.Mathf.RoundToInt(pays);
        list.Check("PhobosIndustry_SettingWarShutsHalls".Translate(), ref s.warShutsHalls, true, "PhobosIndustry_SettingWarShutsHallsDesc".Translate());
    }
}
