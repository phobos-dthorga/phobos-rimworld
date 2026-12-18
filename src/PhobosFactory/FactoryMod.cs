using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Phobos.Factory;

public class FactoryMod : Mod
{
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published.</summary>
    public const string HarmonyId = "PhobosDthorga.FactoryAdditions";

    /// <summary>The only mod these settings concern so far; without it the mod shows no options page.</summary>
    private const string HygienePackageId = "Dubwise.DubsBadHygiene";

    public static FactorySettings Settings { get; private set; } = null!;

    /// <summary>The mod's log, through the shared logger (0.21.0; the older lines through the game's Log move when next touched).</summary>
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Factory Additions");

    public FactoryMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<FactorySettings>();
        // Mods are constructed before the game loads Defs, so the patches are in place for DefGeneratorPatch.
        ApplyPatches(new Harmony(HarmonyId), typeof(FactoryMod).Assembly);
        RegisterSetup();
    }

    /// <summary>The settings D'thorga Framework's setup wizard offers (0.22.0); its question is asked only while Dubs Bad Hygiene is loaded.</summary>
    void RegisterSetup()
    {
        var d = new FactorySettings();
        Phobos.Framework.Setup.SetupSettings.Tick("factory.waterRequired", this, () => "PhobosFactory_SettingWaterRequired".Translate(),
            () => "PhobosFactory_SettingWaterRequiredDesc".Translate(), () => Settings.waterRequired, x => Settings.waterRequired = x, d.waterRequired);
        Phobos.Framework.Setup.SetupSettings.Tick("factory.dirtyWaterPoisons", this, () => "PhobosFactory_SettingDirtyWaterPoisons".Translate(),
            () => "PhobosFactory_SettingDirtyWaterPoisonsDesc".Translate(), () => Settings.dirtyWaterPoisons, x => Settings.dirtyWaterPoisons = x,
            d.dirtyWaterPoisons);
    }

    /// <summary>
    /// Applies an assembly's patch classes one at a time. The output guard patches a private Pipe System method,
    /// and if an update renames it, the bills and the menu filter should still work. Tie-in assemblies use this too.
    /// </summary>
    public static void ApplyPatches(Harmony harmony, Assembly assembly)
    {
        foreach (var type in AccessTools.GetTypesFromAssembly(assembly))
        {
            if (!type.IsDefined(typeof(HarmonyPatch), inherit: false)) continue;
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception error)
            {
                Log.Error($"[D'thorga Factory Additions] Could not apply {type.Name}; that part is switched off. {error}");
            }
        }
    }

    public override string SettingsCategory() =>
        ModsConfig.IsActive(HygienePackageId) ? "PhobosFactory_SettingsCategory".Translate().Resolve() : "";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.CheckboxLabeled("PhobosFactory_SettingWaterRequired".Translate(), ref Settings.waterRequired);
        listing.Label("PhobosFactory_SettingWaterRequiredDesc".Translate().Resolve());
        listing.Gap();
        if (Settings.waterRequired)
        {
            listing.CheckboxLabeled("PhobosFactory_SettingDirtyWaterPoisons".Translate(), ref Settings.dirtyWaterPoisons);
            listing.Label("PhobosFactory_SettingDirtyWaterPoisonsDesc".Translate().Resolve());
        }
        listing.End();
    }
}
