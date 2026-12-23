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

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref townsBuildHalls, "PhobosIndustry_TownsBuildHalls", true);
        Scribe_Values.Look(ref howBusy, "PhobosIndustry_HowBusy", InitiativePaceKind.Ordinary);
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
    public const string ModVersion = "0.3.0";
    public const string LogPrefix = "[D'thorga Industry]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Industry");

    public static IndustrySettings Settings { get; private set; } = new();

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosIndustry_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    static readonly InitiativePaceKind[] Paces = { InitiativePaceKind.Off, InitiativePaceKind.Slow, InitiativePaceKind.Ordinary, InitiativePaceKind.Busy };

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
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("halls in towns").Log());
    }

    static void DrawGeneral(SettingsList list)
    {
        IndustrySettings s = Settings;
        list.Section("PhobosIndustry_SectionTownsAct".Translate());
        list.Check("PhobosIndustry_SettingTownsBuildHalls".Translate(), ref s.townsBuildHalls, true, "PhobosIndustry_SettingTownsBuildHallsDesc".Translate());
        list.Radio("PhobosIndustry_SettingHowBusy".Translate(), ref s.howBusy, InitiativePaceKind.Ordinary, Paces,
            x => ("PhobosIndustry_Pace" + x).Translate(), x => ("PhobosIndustry_Pace" + x + "Desc").Translate(), "PhobosIndustry_SettingHowBusyDesc".Translate());
    }
}
