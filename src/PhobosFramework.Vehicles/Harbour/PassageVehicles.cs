using Phobos.Framework.WorldMap;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Passage by sea (Framework 0.599.0; working boats WB18) for a caravan with vehicles: a town's skipper takes people, animals and goods, never a
/// vehicle, so a caravan with any waits for a ferry that can hold one (WB57). Tells D'thorga Framework's passage why.
/// </summary>
[StaticConstructorOnStartup]
public static class PassageVehicles
{
    static PassageVehicles() => Passages.Refusal = static caravan =>
        caravan is VehicleCaravan { VehiclesListForReading.Count: > 0 } ? "PhobosPassage_NoVehicles".Translate().Resolve() : null;
}
