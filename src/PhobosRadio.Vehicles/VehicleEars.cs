using Phobos.Radio.Traffic;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The vehicles that listen (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI8): every one whose direction-finding set or listening gear works takes down what it hears of other
/// people's talk, with a bearing, wherever it is. What it is, how it hears and where its notes go is the core's (<see cref="Ears"/>); this only says which vehicles do, and where they are now.
/// <para>Cost: the walk over the colony's vehicles that the direction finders take too, every 250 ticks.</para>
/// </summary>
public static class VehicleEars
{
    /// <summary>Called once at start-up.</summary>
    public static void Register() => Ears.AddSource(static ears => CarriedRadarFleet.Each(vehicle =>
    {
        if (!VehicleDirectionFinding.Works(vehicle)) return;
        DevicePlace place = VehicleDevices.PlaceOf(vehicle, 2f);
        if (place.Valid) ears.Add(new CarriedEar(vehicle, place.tile, place.map, place.heightMetres,
            AircraftSensors.Working(vehicle, SensorKind.Listening)?.errorDegrees ?? Services.DirectionFinding.ErrorDegrees));
    }));
}
