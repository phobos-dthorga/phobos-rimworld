using System;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.VehiclePatches.Rules;
using RimWorld.Planet;
using Vehicles;

namespace Phobos.VehiclePatches;

/// <summary>
/// The player's setting that a fixed-wing sortie may fly over a RimPacts battle not yet joined (Patches 0.11.0; off by default).
///
/// RimPacts' rule is a postfix on Vehicle Framework's LaunchProtocol.GetArrivalOptions, RptVehicleBridge.GetArrivalOptions_Postfix,
/// which takes every landing choice off such a map. With the setting on, a fixed-wing aircraft's call skips it (RuleExemption);
/// everything else, and every aircraft with the setting off, still meets it. The postfix is handed only the choices and the target,
/// so the aircraft is read from the LaunchProtocol as its own call starts. Read in RimPacts' build of 26 Dec 2026.
///
/// Until Patches 0.67.1 the setting rode on our replacement for an older RimPacts postfix, one in a generic class that Harmony could not
/// rebuild. RimPacts mended that in its build of 9 Dec 2026, so the replacement found nothing to replace and the setting did nothing.
/// </summary>
public static class RimPactsSortieExemption
{
    const string BridgeType = "RimPacts.RptVehicleBridge";

    static MethodInfo? options;
    static MethodInfo? rule;

    /// <summary>Why the setting has no effect, for the log; null when it works, or when RimPacts is not active.</summary>
    public static string? OffBecause { get; private set; }

    /// <summary>
    /// Called from the Mod constructor. RimPacts puts its rule on from a static constructor, and those run once every mod is constructed.
    /// </summary>
    public static void Apply(Harmony harmony)
    {
        if (!OptionalMods.IsActive(RimPactsGate.PackageId)) return;
        options = AccessTools.Method(typeof(LaunchProtocol), nameof(LaunchProtocol.GetArrivalOptions), new[] { typeof(GlobalTargetInfo) });
        rule = OptionalMods.TypeNamed(BridgeType)?.GetMethod("GetArrivalOptions_Postfix",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (options == null || rule == null)
        {
            OffBecause = options == null ? "Vehicle Framework's arrival choices have changed" : "RimPacts' landing rule for vehicles has changed";
            return;
        }
        try
        {
            RuleExemption.Apply(harmony, options, rule, AccessTools.Method(typeof(RimPactsSortieExemption), nameof(DecidePrefix)));
        }
        catch (Exception error)
        {
            OffBecause = "RimPacts' landing rule for vehicles could not be patched";
            VehiclePatchesMod.Logger.Warn(OffBecause + ": " + error);
        }
    }

    /// <summary>Whether RimPacts put its rule on after all, once every static constructor has run.</summary>
    public static void CheckAtStartUp()
    {
        if (OffBecause == null && options != null && rule != null && !RuleExemption.RuleIsOn(options, rule))
            OffBecause = "RimPacts did not put its landing rule on vehicles, so there is nothing to lift";
    }

    /// <summary>Whether RimPacts' rule is lifted for this vehicle: the setting is on, and it is one of the fixed-wing framework's aircraft.</summary>
    public static bool Exempts(VehiclePawn? vehicle) => VehiclePatchesMod.Settings.sortieOverUnjoinedBattle && FixedWing.Is(vehicle);

    /// <summary>A prefix on LaunchProtocol.GetArrivalOptions: says who is asking before RimPacts' postfix runs. Changes nothing itself.</summary>
    public static void DecidePrefix(LaunchProtocol __instance) => RuleExemption.Decide(Exempts(__instance.Vehicle));
}
