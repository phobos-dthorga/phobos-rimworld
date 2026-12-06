using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The transponder's switch (slice 34 of the 6 Dec 2026 round, FDP14): friends only, or answering everyone. It only asks
/// <see cref="Transponder"/>, which decides. Borrows the radar station's picture until its own icon is drawn.</summary>
public static class TransponderButton
{
    const string Icon = "Phobos/Framework/World/RadarStation";

    public static Gizmo For(CompPhobosVehicleSystems systems) => new Command_Toggle
    {
        defaultLabel = "PhobosTransponder_Button".Translate(),
        defaultDesc = "PhobosTransponder_ButtonDesc".Translate(),
        icon = SystemIcons.For(Icon),
        isActive = () => systems.AnswersEveryone,
        toggleAction = () => Transponder.Set(systems, !systems.AnswersEveryone),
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
            yield return TransponderButton.For(systems);
    }
}
