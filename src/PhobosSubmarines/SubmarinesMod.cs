using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Submarines;

/// <summary>D'thorga Submarines' player preferences (0.6.0; docs/development/strategic-submarine-yard.md, "Settings with their risk"). Saved keys are stable: never rename.</summary>
public class SubmarinesSettings : ModSettings
{
    /// <summary>
    /// "Submarine build work": how much work her stages take, half, as authored or double (the owner's card yd-build-scale of 17 Dec 2026, "About
    /// two quadrums for ten people, with a setting"). A pace, never a risk.
    /// </summary>
    public BuildPace buildPace = BuildPace.Normal;

    /// <summary>
    /// "Months below weigh on her crew" (0.14.0; docs/development/strategic-submarine-people.md, PE18, "Settings with their risk": low risk,
    /// on): her riders below the surface get her deck's air for the need for the outdoors, not the game's open sky. Mood, slowly, never life.
    /// </summary>
    public bool monthsBelow = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref buildPace, "PhobosSubmarines_BuildPace", BuildPace.Normal);
        Scribe_Values.Look(ref monthsBelow, "PhobosSubmarines_MonthsBelow", true);
    }
}

/// <summary>
/// D'thorga Submarines (docs/development/strategic-submarine.md, "Her own mod"): the strategic submarine, a Typhoon-inspired boat of
/// our own with rooms that close. Anything another mod could use lives in D'thorga Framework's core (rooms that close, the ledger and
/// census, walk-in machines, finding a vessel, a build in stages); this mod keeps her Defs, her policy and her text.
/// </summary>
public class SubmarinesMod : SettingsBookMod
{
    public const string PackageId = "PhobosDthorga.Submarines";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published. Nothing is patched yet.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.16.0";
    public const string LogPrefix = "[D'thorga Submarines]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Submarines");

    public static SubmarinesSettings Settings { get; private set; } = new();

    static readonly SettingsBook SettingsPages = SettingsBook.For(PackageId, () => "PhobosSubmarines_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    readonly ModContentPack content;

    public SubmarinesMod(ModContentPack content) : base(content)
    {
        this.content = content;
        SettingsPages.Join(this).Add(new SettingsPage("general", 0f, () => "PhobosSubmarines_PageGeneral".Translate(), DrawGeneral));
        Settings = GetSettings<SubmarinesSettings>();
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("measuring hull").On("her tubes").On("her stages").Log());
        LongEventHandler.ExecuteWhenFinished(ApplyPace);
        HerDeck.Register();
        Framework.Setup.SetupSettings.Choice("submarines.buildPace", this, () => "PhobosSubmarines_SettingBuildPace".Translate(),
            () => "PhobosSubmarines_SettingBuildPaceDesc".Translate(), () => Settings.buildPace, x => Settings.buildPace = x, BuildPace.Normal,
            (BuildPace[])System.Enum.GetValues(typeof(BuildPace)), x => ("PhobosSubmarines_BuildPace" + x).Translate());
        Framework.Setup.SetupSettings.Tick("submarines.monthsBelow", this, () => "PhobosSubmarines_SettingMonthsBelow".Translate(),
            () => "PhobosSubmarines_SettingMonthsBelowDesc".Translate(), () => Settings.monthsBelow, x => Settings.monthsBelow = x, true);
    }

    /// <summary>Saves the settings, then gives her stages the pace chosen, so it takes effect without a restart.</summary>
    public override void WriteSettings()
    {
        base.WriteSettings();
        ApplyPace();
    }

    /// <summary>Writes the pace into every staged build of this mod's (her frame): the Framework's frame reads it from its Def.</summary>
    void ApplyPace()
    {
        float scale = StagedBuildRule.Scale(Settings.buildPace);
        foreach (ThingDef def in content.AllDefs.OfType<ThingDef>())
            if (def.GetModExtension<PhobosStagedBuildExtension>() is { } stages) stages.workScale = scale;
    }

    static void DrawGeneral(SettingsList list)
    {
        SubmarinesSettings s = Settings;
        list.Section("PhobosSubmarines_SectionYard".Translate());
        list.Radio("PhobosSubmarines_SettingBuildPace".Translate(), ref s.buildPace, BuildPace.Normal, (BuildPace[])System.Enum.GetValues(typeof(BuildPace)),
            x => ("PhobosSubmarines_BuildPace" + x).Translate(), x => ("PhobosSubmarines_BuildPace" + x + "Desc").Translate(),
            "PhobosSubmarines_SettingBuildPaceDesc".Translate());
        list.Section("PhobosSubmarines_SectionCrew".Translate());
        list.Check("PhobosSubmarines_SettingMonthsBelow".Translate(), ref s.monthsBelow, true, "PhobosSubmarines_SettingMonthsBelowDesc".Translate());
    }
}
