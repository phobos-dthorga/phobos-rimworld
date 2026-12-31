using HarmonyLib;
using Phobos.Shared;
using Phobos.Framework;
using UnityEngine;
using Verse;

namespace Phobos.VehiclePatches;

/// <summary>
/// D'thorga Patches' Harrier part (D'thorga Vehicle Patches until 7 November 2026; the namespace keeps the old name). Runs in the
/// Mod constructor, not a static constructor: mods are constructed before any static constructor runs, so this is in place
/// before RimPacts and the Harrier's flight framework patch anything, which the sortie setting needs (RimPactsSortieExemption).
/// </summary>
/// <summary>Player preferences for the Harrier part. The saved key never changes.</summary>
public class VehiclePatchesSettings : ModSettings
{
    /// <summary>Aircraft may fly a sortie over a RimPacts battle the player has not joined (RimPacts' own rule says no).</summary>
    public bool sortieOverUnjoinedBattle;


    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sortieOverUnjoinedBattle, "PhobosVehiclePatches_SortieOverUnjoinedBattle", false);
    }
}

public class VehiclePatchesMod : SettingsBookMod
{
    public static VehiclePatchesSettings Settings { get; private set; } = new();

    /// <summary>The Harmony ID is the packageId; never change it once the mod is published.</summary>
    public const string HarmonyId = "PhobosDthorga.Patches";
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Harrier");
    /// <summary>The temporary disassembly trace (DisassemblyTrace): written while this log is ticked under D'thorga Framework's Detailed logs.
    /// It had a tick of its own, on by default, until 20 Nov 2026 (owner's choice: fault-chasing detail belongs behind Detailed logs).</summary>
    public static readonly Phobos.Logging.PhobosLog TraceLog = Phobos.Framework.Logging.Logs.For("D'thorga Patches", "Harrier disassembly");

    public VehiclePatchesMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<VehiclePatchesSettings>();
        AddSettingsPages();
        var harmony = new Harmony(HarmonyId);
        RimPactsSortieExemption.Apply(harmony);
        AirborneCrewKeepsMap.Apply(harmony);
        // The attribute patches: the sortie gate's reason and the flight-control rule. A saved Harrier's new parts are created by
        // D'thorga Framework's vehicle systems (0.10.0), which load whenever Vehicle Framework does.
        HarmonyPatchApplier.ApplyEach(harmony, typeof(VehiclePatchesMod).Assembly, PatchesPart.LogPrefix);
        // Temporary: the disassembly trace's patch on the fixed-wing framework's own Destroy, found by name once every assembly is in.
        LongEventHandler.ExecuteWhenFinished(() => DisassemblyTrace.Apply(harmony));
        // The salvo button on a map (Patches 0.21.0): D'thorga Framework shows it on the vehicles registered here, once the Harrier's types are in.
        LongEventHandler.ExecuteWhenFinished(HarrierSalvo.Register);
        // One step later than the rest: mods' static constructors run in between, and RimPacts puts its landing rule on from one, so only then
        // can the line say what is really in place.
        LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(LogLoaded));
    }

    static void LogLoaded()
    {
        var report = new LoadReport(PatchesPart.LogPrefix, PatchesPart.ModVersion, "Harrier VTOL");
        report.On("sortie maps kept open under the jet");
        report.On("older saves' bomb cases carried over to their new names");
        ReportRimPacts(report);
        report.On("the Harrier's fuller parts list (D'thorga Framework's flight controls rule grounds it when they are too damaged)");
        report.On("pad landings checked against the engine's hover limit (D'thorga Framework's setting: " + Phobos.VehicleSystems.VehicleSystemsMod.Settings.hoverLimit + ")");
        if (TraceLog.DebugEnabled) report.On("a temporary trace of each step when a vehicle is taken apart, to find why the Harrier cannot be");
        else report.Off("a temporary trace of vehicle disassembly", "its detailed log is not ticked");
        report.Log();
    }

    /// <summary>RimPacts' landing rule: whether a refusal says why, and whether the player's setting lifts it for a sortie.</summary>
    static void ReportRimPacts(LoadReport report)
    {
        const string refusal = "a sortie RimPacts refuses says why";
        const string lifted = "sorties over a RimPacts battle not joined";
        if (!OptionalMods.IsActive(RimPactsGate.PackageId))
        {
            report.Off(refusal, "RimPacts is not active");
            return;
        }
        if (RimPactsGate.Found) report.On(refusal);
        else report.Off(refusal, "RimPacts' landing rule has changed");
        RimPactsSortieExemption.CheckAtStartUp();
        if (RimPactsSortieExemption.OffBecause is { } why) report.Off(lifted, why + (Settings.sortieOverUnjoinedBattle ? "; the setting is on, with no effect" : ""));
        else if (Settings.sortieOverUnjoinedBattle) report.On(lifted);
        else report.Off(lifted, "its setting is off");
    }

    static readonly SettingsBook SettingsPages = SettingsBook.For("PhobosDthorga.Patches", () => "PhobosPatches_SettingsBook".Translate());
    static readonly VehiclePatchesSettings Defaults = new();
    protected override SettingsBook Book => SettingsPages;

    /// <summary>One page, only with RimPacts, whose rule its one setting lifts (Patches 0.72.2).</summary>
    void AddSettingsPages()
    {
        if (OptionalMods.IsActive(RimPactsGate.PackageId))
            SettingsPages.Join(this).Add(new SettingsPage("harrier", 20f, () => "PhobosVehiclePatches_Page".Translate(), DrawSettings));
    }

    static void DrawSettings(SettingsList list)
    {
        VehiclePatchesSettings s = Settings, d = Defaults;
        list.Section("PhobosVehiclePatches_SectionSorties".Translate());
        list.Check("PhobosVehiclePatches_SettingOverflight".Translate(), ref s.sortieOverUnjoinedBattle, d.sortieOverUnjoinedBattle,
            "PhobosVehiclePatches_SettingOverflightDesc".Translate());
        list.Warning(!s.sortieOverUnjoinedBattle ? null
            : RimPactsSortieExemption.OffBecause != null ? "PhobosVehiclePatches_OverflightNoEffect".Translate().ToString()
            : "PhobosVehiclePatches_OverflightWarning".Translate().ToString());
    }
}
