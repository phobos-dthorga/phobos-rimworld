using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The transponder's switch (slice 34 of the 6 Dec 2026 round, FDP14): friends only, or answering everyone. It only asks
/// <see cref="Transponder"/>, which decides. Its picture is the owner's pick of night 27 (try 2704).</summary>
public static class TransponderButton
{
    const string Icon = "Phobos/VehicleSystems/Flight/Transponder";

    public static Gizmo For(CompPhobosVehicleSystems systems) => new Command_Toggle
    {
        defaultLabel = "PhobosTransponder_Button".Translate(),
        defaultDesc = "PhobosTransponder_ButtonDesc".Translate().Resolve()
            + (Transponder.HeldBack(systems.Vehicle) ? "\n\n" + "PhobosTransponder_HeldBack".Translate(systems.Vehicle.LabelShort.Named("VEHICLE")).Resolve() : ""),
        icon = SystemIcons.For(Icon),
        isActive = () => systems.AnswersEveryone,
        toggleAction = () => Transponder.Set(systems, !systems.AnswersEveryone),
    };
}

/// <summary>The bluff's switch, beside the transponder's (RD36; the owner's card of 15 Dec 2026: "Toggle, borrowed icon"): on, a crew answers an enemy's call on guard
/// as another faction's aircraft; off, as it comes, it keeps radio silence. It only asks <see cref="GuardBluff"/>, which decides. Its picture is the owner's pick of
/// night 35 (try 3502).</summary>
public static class GuardBluffButton
{
    public static Gizmo For(CompPhobosVehicleSystems systems) => new Command_Toggle
    {
        defaultLabel = "PhobosIff_BluffButton".Translate(),
        defaultDesc = "PhobosIff_BluffButtonDesc".Translate(IffRule.BarIndustrial.Named("INDUSTRIAL"), IffRule.BarSpacer.Named("SPACER"), IffRule.BarUltra.Named("ULTRA"),
            IffRule.BarArmed.Named("ARMED"), IffRule.BarClosing.Named("CLOSING"), GuardBluff.CaughtGoodwill.Named("GOODWILL")),
        icon = SystemIcons.For("Phobos/VehicleSystems/Flight/Bluff"),
        isActive = () => systems.BluffsEnemies,
        toggleAction = () => GuardBluff.Set(systems, !systems.BluffsEnemies),
    };
}

/// <summary>
/// The same switch on an aircraft in flight on the world map (slice 34 of the 6 Dec 2026 round), where the choice matters most: Vehicle
/// Framework offers an aircraft in flight none of its comps' buttons, and has no other way in. A postfix: it only adds the one button.
/// </summary>
[HarmonyPatch(typeof(AerialVehicleInFlight), nameof(AerialVehicleInFlight.GetGizmos))]
public static class TransponderInFlight
{
    public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, AerialVehicleInFlight __instance)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        if (__instance.Vehicle is { } vehicle && Transponder.Offered(vehicle) && vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems)
        {
            yield return TransponderButton.For(systems).In(BarFamilyDefOf.PhobosBar_Switches, "radio.transponder");
            if (GuardBluff.Offered(vehicle)) yield return GuardBluffButton.For(systems).In(BarFamilyDefOf.PhobosBar_Switches, "radio.bluff");
        }
    }
}
