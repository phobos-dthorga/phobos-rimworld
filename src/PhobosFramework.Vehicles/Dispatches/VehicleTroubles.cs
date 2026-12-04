using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The player's vehicles and aircraft that cannot go on, on any map and in any convoy (Framework 0.452.0; docs/development/faction-dispatches.md, FD8), for a faction to be asked about. What stops
/// one, and what it takes, is <see cref="VehicleStoppage"/>'s.
/// </summary>
public sealed class DispatchTroubleSource_Vehicles : DispatchTroubleSource
{
    public override IEnumerable<DispatchTrouble> Find()
    {
        foreach (Map map in Verse.Find.Maps)
            foreach (VehiclePawn vehicle in MapVehicles.Players(map).ToList())
                if (On(vehicle) is { } trouble) yield return trouble;
        foreach (Caravan caravan in Verse.Find.WorldObjects.Caravans)
        {
            if (caravan is not VehicleCaravan convoy || convoy.Faction != Faction.OfPlayer) continue;
            foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
                if (On(vehicle) is { } trouble) yield return trouble;
        }
    }

    static DispatchTrouble? On(VehiclePawn vehicle)
    {
        if (VehicleStoppage.Of(vehicle) is not { } stoppage) return null;
        // Less what is aboard already; on a map, less what lies there too.
        List<ThingDefCountClass> lacking = stoppage.Lacking().Select(n => new ThingDefCountClass(n.def, n.count)).ToList();
        return new DispatchTrouble(vehicle, DispatchTarget_Thing.NameOf(vehicle), stoppage.Causes, DispatchTroubles.Lacking(vehicle.Spawned ? vehicle.Map : null, lacking), stoppage.Beyond)
        {
            // On the road there is no ground to get out on.
            Tasks = vehicle.Spawned ? stoppage.Tasks : new List<DispatchTask>(),
            WorkGoods = lacking,
            OnlyWork = stoppage.OnlyWork,
        };
    }
}
