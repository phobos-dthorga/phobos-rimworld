using System.Linq;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A town's road vehicle riding with its traders on the road (Framework 0.561.0; docs/development/living-region.md, LR38, "VehicleRaid's town-sized
/// vehicles may ride with them"). Fills <see cref="RoadParties.Vehicles"/>: the same vehicle MD17's truck would be (<see cref="TownTruckRuns.TruckOf"/>,
/// the first land vehicle of those VehicleRaid Framework says the town keeps, VR11), taken as often as VehicleRaid's own settlement chance says a town
/// keeps vehicles at all. In a fight it stands parked by the goods, empty and theirs, for the player to take (VR4: its hotwire job, our salvage).
/// <para>Cost: one seeded roll of the town's list when a party sets out; one search for a cell when a fight's map is made.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class RoadPartyVehicles
{
    static RoadPartyVehicles() => RoadParties.Vehicles = new Service();

    sealed class Service : IRoadPartyVehicles
    {
        public ThingDef? RideAlong(Settlement town)
        {
            if (!OptionalMods.IsActive(OptionalMods.VehicleRaid)) return null;
            // Framework 0.799.0 (FA37): with the towns' pools kept, it rides along whenever the town has a road vehicle at home; no roll.
            if (MotorPools.On) return TownTruckRuns.TruckOf(town);
            if (TownVehicles.Guess(town) is not { } guess || !Rand.Chance(guess.Chance)) return null;
            return TownTruckRuns.TruckOf(town);
        }

        public int LandAtHome(Settlement town) => TownVehicles.Keeps(town).Count(ByLand);

        public bool ByLand(ThingDef vehicle) => vehicle is VehicleDef { type: VehicleType.Land };

        public bool IsVehicle(Thing thing) => thing is VehiclePawn;

        public Thing? Park(ThingDef vehicle, Faction faction, Map map, IntVec3 near)
        {
            if (vehicle is not VehicleDef def) return null;
            VehiclePawn parked = VehicleSpawner.GenerateVehicle(def, faction);
            if (!CellFinder.TryFindRandomCellNear(near, map, 12, cell => cell.Standable(map) && cell.GetFirstPawn(map) == null
                    && GenAdj.OccupiedRect(cell, Rot4.North, def.size).InBounds(map), out IntVec3 at))
            {
                parked.Destroy();
                return null;
            }
            return GenSpawn.Spawn(parked, at, map, Rot4.North);
        }
    }
}
