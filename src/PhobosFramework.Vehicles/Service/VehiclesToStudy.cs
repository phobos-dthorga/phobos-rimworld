using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Research;
using RimWorld;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle of the player's away from their maps may be studied too (Framework 0.927.0; docs/development/vehicle-f35b-keeping.md, JK21): one in a caravan or in tow,
/// inside another vehicle, or crossing the world in flight.</summary>
[StaticConstructorOnStartup]
static class VehiclesToStudy
{
    static VehiclesToStudy() => ResearchStudy.Elsewhere.Add(Find);

    static Thing? Find(List<ThingDef> kinds)
    {
        if (!kinds.Any(static k => k is VehicleDef)) return null;
        foreach (VehiclePawn vehicle in Contracts.PlayerVehicles().Concat(InFlight()))
        {
            if (kinds.Contains(vehicle.def)) return vehicle;
            foreach (VehiclePawn held in VehicleHolds.Held(vehicle)) if (kinds.Contains(held.def)) return held;
        }
        return null;
    }

    static IEnumerable<VehiclePawn> InFlight() =>
        Verse.Find.WorldObjects.AllWorldObjects.OfType<AerialVehicleInFlight>().Where(static f => f.Faction == Faction.OfPlayer && f.Vehicle != null).Select(static f => f.Vehicle);
}
