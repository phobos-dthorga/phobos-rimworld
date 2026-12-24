using System.Collections.Generic;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>
/// Something that holds vehicles off any map. On a world object, such as a garage, its vehicles appear in the world-map vehicle tabs. On a
/// vehicle's comp (the hitch, the sling, the hold; Framework 0.898.1), the people inside them are kept alive and counted in the convoy by
/// <see cref="HeldRiders"/>; such a comp also ticks a <see cref="HeldRiders.Watch"/> while its vehicle stands on a map with somebody inside.
/// </summary>
public interface IPhobosVehicleHolder
{
    /// <summary>The vehicles it holds now, not what those hold in turn.</summary>
    IEnumerable<VehiclePawn> HeldVehicles { get; }
}
