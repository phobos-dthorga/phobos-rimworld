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

    /// <summary>
    /// "A short watch tires her crew" (0.21.0; docs/development/strategic-submarine-people.md, PE11 and PE22, "Settings with their risk": low risk,
    /// on): people held in her closed rooms on a short watch bill come out as tired as their watches left them. Off, they come out as rested as a
    /// full bill would leave them. Rest and mood, never life.
    /// </summary>
    public bool shortWatchTires = true;

    /// <summary>
    /// "Sickness spreads in her shared air" (0.21.0; docs/development/strategic-submarine-people.md, PE33, "Settings with their risk": moderate
    /// risk, on): a disease that passes by breath, flu or plague, spreads to everyone aboard her by the hours they share her air with someone who
    /// has it. Health, and a life if nobody tends it; each person's exposure shows in their Health tab.
    /// </summary>
    public bool sicknessInSharedAir = true;

    /// <summary>
    /// "Dives tire her hull" (0.31.0; docs/development/strategic-submarine-yard.md, YD18, card yd-hull-fatigue, "Settings with their risk": low risk, on):
    /// each dive uses some of what her last inspection allows, and past it she keeps one rung above her deepest until she is inspected in a dry
    /// dock. Off, only her systems wear.
    /// </summary>
    public bool divesTireHull = true;

    /// <summary>
    /// "A yard may keep a boat you ordered" (0.43.0; docs/development/strategic-submarine-order.md, SO12, the owner's card so-war-keeps, "Settings and risk":
    /// moderate risk, on): a boat bought or ordered from a faction that becomes an enemy is held for a year, and is theirs after it with what was paid.
    /// Off, she waits for peace however long that takes. Silver, never life.
    /// </summary>
    public bool yardMayKeep = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref buildPace, "PhobosSubmarines_BuildPace", BuildPace.Normal);
        Scribe_Values.Look(ref monthsBelow, "PhobosSubmarines_MonthsBelow", true);
        Scribe_Values.Look(ref shortWatchTires, "PhobosSubmarines_ShortWatchTires", true);
        Scribe_Values.Look(ref sicknessInSharedAir, "PhobosSubmarines_SicknessInSharedAir", true);
        Scribe_Values.Look(ref divesTireHull, "PhobosSubmarines_DivesTireHull", true);
        Scribe_Values.Look(ref yardMayKeep, "PhobosSubmarines_YardMayKeep", true);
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
    public const string ModVersion = "0.48.0";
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
        HerAir.Register();
        KnownToOthers.Register();
        TubeList.Register();
        VesselSales.Register();
        Framework.Setup.SetupSettings.Choice("submarines.buildPace", this, () => "PhobosSubmarines_SettingBuildPace".Translate(),
            () => "PhobosSubmarines_SettingBuildPaceDesc".Translate(), () => Settings.buildPace, x => Settings.buildPace = x, BuildPace.Normal,
            (BuildPace[])System.Enum.GetValues(typeof(BuildPace)), x => ("PhobosSubmarines_BuildPace" + x).Translate());
        Framework.Setup.SetupSettings.Tick("submarines.monthsBelow", this, () => "PhobosSubmarines_SettingMonthsBelow".Translate(),
            () => "PhobosSubmarines_SettingMonthsBelowDesc".Translate(), () => Settings.monthsBelow, x => Settings.monthsBelow = x, true);
        Framework.Setup.SetupSettings.Tick("submarines.shortWatchTires", this, () => "PhobosSubmarines_SettingShortWatch".Translate(),
            () => "PhobosSubmarines_SettingShortWatchDesc".Translate(), () => Settings.shortWatchTires, x => Settings.shortWatchTires = x, true);
        Framework.Setup.SetupSettings.Tick("submarines.sicknessInSharedAir", this, () => "PhobosSubmarines_SettingSharedAir".Translate(),
            () => "PhobosSubmarines_SettingSharedAirDesc".Translate(), () => Settings.sicknessInSharedAir, x => Settings.sicknessInSharedAir = x, true);
        Framework.Setup.SetupSettings.Tick("submarines.divesTireHull", this, () => "PhobosSubmarines_SettingDivesTire".Translate(),
            () => "PhobosSubmarines_SettingDivesTireDesc".Translate(), () => Settings.divesTireHull, x => Settings.divesTireHull = x, true);
        Framework.Setup.SetupSettings.Tick("submarines.yardMayKeep", this, () => "PhobosSubmarines_SettingYardMayKeep".Translate(),
            () => "PhobosSubmarines_SettingYardMayKeepDesc".Translate(), () => Settings.yardMayKeep, x => Settings.yardMayKeep = x, true);
    }

    /// <summary>Saves the settings, then gives her stages the pace chosen and her hull its choice, so both take effect without a restart.</summary>
    public override void WriteSettings()
    {
        base.WriteSettings();
        ApplyPace();
    }

    /// <summary>Writes the pace into every staged build of this mod's (her frame, and the stages worked round her), and whether dives tire her hull: the
    /// Framework reads both from their Defs.</summary>
    void ApplyPace()
    {
        float scale = StagedBuildRule.Scale(Settings.buildPace);
        foreach (ThingDef def in content.AllDefs.OfType<ThingDef>())
        {
            if (def.GetModExtension<PhobosStagedBuildExtension>() is { } stages) stages.workScale = scale;
            if (def.GetCompProperties<VehicleSystems.CompProperties_PhobosHullYard>() is not { } yard) continue;
            yard.workScale = scale;
            yard.divesTire = Settings.divesTireHull;
        }
    }

    static void DrawGeneral(SettingsList list)
    {
        SubmarinesSettings s = Settings;
        list.Section("PhobosSubmarines_SectionYard".Translate());
        list.Radio("PhobosSubmarines_SettingBuildPace".Translate(), ref s.buildPace, BuildPace.Normal, (BuildPace[])System.Enum.GetValues(typeof(BuildPace)),
            x => ("PhobosSubmarines_BuildPace" + x).Translate(), x => ("PhobosSubmarines_BuildPace" + x + "Desc").Translate(),
            "PhobosSubmarines_SettingBuildPaceDesc".Translate());
        list.Check("PhobosSubmarines_SettingDivesTire".Translate(), ref s.divesTireHull, true, "PhobosSubmarines_SettingDivesTireDesc".Translate());
        list.Section("PhobosSubmarines_SectionBuying".Translate());
        list.Check("PhobosSubmarines_SettingYardMayKeep".Translate(), ref s.yardMayKeep, true, "PhobosSubmarines_SettingYardMayKeepDesc".Translate());
        list.Section("PhobosSubmarines_SectionCrew".Translate());
        list.Check("PhobosSubmarines_SettingMonthsBelow".Translate(), ref s.monthsBelow, true, "PhobosSubmarines_SettingMonthsBelowDesc".Translate());
        list.Check("PhobosSubmarines_SettingShortWatch".Translate(), ref s.shortWatchTires, true, "PhobosSubmarines_SettingShortWatchDesc".Translate());
        list.Check("PhobosSubmarines_SettingSharedAir".Translate(), ref s.sicknessInSharedAir, true, "PhobosSubmarines_SettingSharedAirDesc".Translate());
    }
}
