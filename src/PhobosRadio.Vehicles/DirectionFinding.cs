using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The vehicles' direction-finding sets (Radio 0.262.0; EW12 in docs/development/electronic-warfare.md). The bearings, fixes and lines are the
/// Radio core's <see cref="Services.DirectionFinding"/> since Radio 0.331.0, which a mast's array shares; this part adds the vehicles whose
/// set works, at their place now, through <see cref="Services.DirectionFinding.AddFinders"/>.
/// </summary>
public static class VehicleDirectionFinding
{
    /// <summary>Whether this vehicle's set works now: fitted on a standing part, switched on and powered, and not tripped by a pulse (UA33); or, since Radio
    /// 0.568.0, the listening gear in an aircraft's own list of sensors (JS11 in docs/development/vehicle-f35b-signature-sensors.md).</summary>
    public static bool Works(VehiclePawn vehicle) =>
        (VehicleDevices.Works(vehicle, Services.DirectionFinding.Grant) || AircraftSensors.Working(vehicle, SensorKind.Listening) != null) && !Services.RadioPulse.Tripped(vehicle);

    /// <summary>Where it listens from, with its own gear's figures where it has any.</summary>
    static FinderPlace From(VehiclePawn vehicle, DevicePlace place)
    {
        if (AircraftSensors.Working(vehicle, SensorKind.Listening) is not { } gear) return new FinderPlace(place.map, place.cell, place.tile, place.heightMetres);
        if (Seen.Wants("radio.aircraft-listens", vehicle)) Seen.Note("radio.aircraft-listens", vehicle, place.OnMap ? "map" : "world");
        return new FinderPlace(place.map, place.cell, place.tile, place.heightMetres, gear.errorDegrees, gear.floorDbm);
    }

    /// <summary>Called once at start-up.</summary>
    public static void Register() => Services.DirectionFinding.AddFinders(static working =>
        CarriedRadarFleet.Each(vehicle =>
        {
            if (!Works(vehicle)) return;
            DevicePlace place = VehicleDevices.PlaceOf(vehicle, 2f);
            if (place.Valid) working.Add((vehicle, From(vehicle, place)));
        }));
}
