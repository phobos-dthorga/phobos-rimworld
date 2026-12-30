using System.Collections.Generic;
using Phobos.Radio.Recon;
using Phobos.VehicleSystems;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// An aircraft's camera over the world map (Radio 0.569.0; JS9 in docs/development/vehicle-f35b-signature-sensors.md): each aircraft of the player's in flight whose
/// camera works and whose pictures are switched on pictures the places it passes (<see cref="AircraftPictures"/>), and one that stands at a home hands them over.
/// <para>Cost: nothing while no aircraft's pictures are switched on and none has any aboard. Then a walk over the world's objects for the flights every
/// <see cref="LookTicks"/> ticks, and over the player's vehicles every <see cref="HomeTicks"/>.</para>
/// </summary>
public static class AircraftCamera
{
    /// <summary>A jet at 900 km/h crosses a tile in some 80 ticks, so none is missed.</summary>
    const int LookTicks = 60, HomeTicks = 250;

    static int lastTick = -1;

    /// <summary>Hung on each map's radio net tick, so it runs once a tick whatever the number of maps.</summary>
    public static void Tick(Services.RadioNet _)
    {
        int now = Find.TickManager.TicksGame;
        if (now == lastTick) return;
        lastTick = now;
        if (now % LookTicks == 0 && AircraftPictures.AnyOn) Look();
        if (now % HomeTicks == 0 && AircraftPictures.AnyAboard) CarriedRadarFleet.Each(HandOver);
    }

    static void Look()
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (thing is not AerialVehicleInFlight { Flying: true, Vehicle: { Faction.IsPlayer: true } vehicle } || !AircraftPictures.On(vehicle)) continue;
            if (AircraftSensors.Working(vehicle, SensorKind.Camera) != null) AircraftPictures.Pass(vehicle, VehicleDevices.PlaceOf(vehicle, 0f).tile);
        }
    }

    static void HandOver(VehiclePawn vehicle)
    {
        if (vehicle is { Spawned: true, Map.IsPlayerHome: true } && !OnMapFlight.Airborne(vehicle)) AircraftPictures.BringHome(vehicle, vehicle.Map);
    }

    // ---- Its switch ----

    static readonly Texture2D Icon = ContentFinder<Texture2D>.Get("Phobos/VehicleSystems/Flight/CameraPictures", reportFailure: false) ?? BaseContent.WhiteTex;

    /// <summary>The switch, on an aircraft that carries a camera: on the ground, over a map and in flight.</summary>
    public static IEnumerable<Gizmo> Buttons(VehiclePawn vehicle)
    {
        if (vehicle.Faction is not { IsPlayer: true } || AircraftSensors.First(vehicle, SensorKind.Camera) == null) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadioRecon_AirSwitch".Translate(),
            defaultDesc = "PhobosRadioRecon_AirSwitchDesc".Translate(AircraftPictures.Aboard(vehicle).Named("COUNT"), AircraftPictures.Most.Named("MOST")).Resolve(),
            icon = Icon,
            isActive = () => AircraftPictures.On(vehicle),
            toggleAction = () => AircraftPictures.Switch(vehicle, !AircraftPictures.On(vehicle)),
        }.In(BarFamilyDefOf.PhobosBar_Switches, "radio.pictures");
    }

    /// <summary>What it has aboard, for the inspect pane; null for none.</summary>
    public static string? Inspect(VehiclePawn vehicle) =>
        AircraftPictures.Aboard(vehicle) is > 0 and var count ? "PhobosRadioRecon_AirAboard".Translate(count.Named("COUNT"), AircraftPictures.Most.Named("MOST")).Resolve() : null;
}
