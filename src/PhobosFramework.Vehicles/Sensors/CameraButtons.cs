using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The camera's two buttons on an aircraft in the air (Framework 0.940.0; JS9): keep it on a place, and let it go. They only ask
/// <see cref="CompPhobosFlight"/>, which decides.</summary>
public static class CameraButtons
{
    const string Icon = "Phobos/VehicleSystems/Flight/CameraKeep", FreeIcon = "Phobos/VehicleSystems/Flight/CameraFree";

    public static IEnumerable<Gizmo> For(CompPhobosFlight flight)
    {
        if (!flight.Airborne || (flight.Camera ?? AircraftSensors.First(flight.Vehicle, SensorKind.Camera)) is not { } camera) yield break;
        var keep = new Command_Target
        {
            defaultLabel = "PhobosCamera_Keep".Translate(),
            defaultDesc = "PhobosCamera_KeepDesc".Translate(((int)camera.ReachNow(flight.Vehicle.Map)).Named("CELLS")).Resolve()
                + (flight.LightsTargets ? "\n\n" + "PhobosCamera_KeepDescLight".Translate().Resolve() : ""),
            icon = SystemIcons.For(Icon),
            targetingParams = new TargetingParameters { canTargetLocations = true, canTargetPawns = true, canTargetBuildings = true, mapObjectTargetsMustBeAutoAttackable = false },
            action = target => flight.KeepCameraOn(target),
        };
        if (flight.CameraRefusal() is { } why) keep.Disable(why);
        yield return keep.In(BarFamilyDefOf.PhobosBar_Radio, "camera.keep");
        if (!flight.CameraOn.IsValid) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosCamera_Free".Translate(),
            defaultDesc = "PhobosCamera_FreeDesc".Translate(),
            icon = SystemIcons.For(FreeIcon),
            action = flight.FreeCamera,
        }.In(BarFamilyDefOf.PhobosBar_Radio, "camera.free");
    }
}
