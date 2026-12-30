using System.Collections.Generic;
using Phobos.Framework.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What an aircraft's own sensors do for her guns over a map (Framework 0.1009.0; docs/development/aircraft/vehicle-ac130u.md, GS14 to GS18): a camera sees
/// a target in the dark, not through smoke, fog or hard snow; a radar that maps the ground (<see cref="CarriedRadarKind.Strike"/>) sees it through all of
/// those but a smoke discharger's screen, and is heard while it does; a camera with a laser measures how far off it is.
/// Only a camera whose figures say it guides her guns (<see cref="AircraftSensorSpec.guidesGuns"/>), which follows their target wherever its picture is kept.
/// <para>Cost: a walk of her short list of sensors, once a second for each gun (<see cref="TurretPace"/>) and once a burst.</para>
/// </summary>
public static class GunSight
{
    static readonly List<AircraftSensorSpec> cameras = new();

    /// <summary>Whether a camera of hers that works sees this place now; one that measures distances only, where asked.</summary>
    public static bool CameraSees(VehiclePawn vehicle, IntVec3 cell, bool measuring = false)
    {
        AircraftSensors.Carried(vehicle, SensorKind.Camera, cameras);
        if (cameras.Count == 0 || StrikeSight.HiddenBy(vehicle.Map, cell) != StrikeUnseen.None) return false;
        float away = (cell - vehicle.Position).LengthHorizontal;
        for (int i = 0; i < cameras.Count; i++)
        {
            if (!cameras[i].guidesGuns || measuring && !cameras[i].measuresDistance) continue;
            if (away <= cameras[i].ReachNow(vehicle.Map) && AircraftSensors.Works(vehicle, cameras[i])) return true;
        }
        return false;
    }

    /// <summary>Whether her ground-mapping radar sees this place now.</summary>
    public static bool RadarSees(VehiclePawn vehicle, IntVec3 cell) =>
        CarriedRadars.Mapping(vehicle) is { } row && (cell - vehicle.Position).LengthHorizontal <= row.reachCells && !SmokeScreens.Hides(vehicle.Map, cell);

    /// <summary>Whether somebody or something aboard sees a shell land there: a camera, or her crew's own eyes by day in clear air.</summary>
    public static bool SeesLanding(VehiclePawn vehicle, IntVec3 cell) =>
        CameraSees(vehicle, cell) || StrikeSight.Look(vehicle.Map, cell, vehicle).By is StrikeSeenBy.Camera or StrikeSeenBy.Crew;
}
