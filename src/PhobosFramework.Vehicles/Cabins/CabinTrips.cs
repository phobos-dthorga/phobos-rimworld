using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rooms;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The cabins that close, as places the round-trip run takes (Framework 0.732.0, rooms that close step 5): kind <c>cabin</c>, every
/// cabin of the player's vehicles standing on a map whose Def says it closes. Each trip closes and opens it as the Osprey's own Close
/// cabin and Open cabin do (<see cref="CabinRooms.TryClose"/>, <see cref="VehicleCabins.Open"/>), so the run tests what players use.
/// </summary>
[StaticConstructorOnStartup]
public static class CabinTrips
{
    /// <summary>The kind the run's trip lines select.</summary>
    public const string Kind = "cabin";

    static CabinTrips() => RoomTrips.Register(Kind, Find);

    static IEnumerable<IPhobosRoomTrip> Find()
    {
        var found = new List<IPhobosRoomTrip>();
        if (Current.Game == null) return found;
        foreach (Map map in Verse.Find.Maps.ToList())
            foreach (VehiclePawn vehicle in map.mapPawns.AllPawnsSpawned.OfType<VehiclePawn>().OrderBy(static v => v.thingIDNumber))
                if (vehicle.Faction == Faction.OfPlayer && VehicleCabins.Of(vehicle) is { } comp && CabinRooms.Closes(comp))
                    found.Add(new Trip(comp));
        return found;
    }

    sealed class Trip : IPhobosRoomTrip
    {
        readonly CompPhobosVehicleCabin comp;

        public Trip(CompPhobosVehicleCabin comp) => this.comp = comp;

        public string Name => "cabin of " + comp.Vehicle.LabelShort + " (" + comp.Vehicle.GetUniqueLoadID() + ")";

        public Map? OpenMap => comp.Cabin;

        public string? Close() => CabinRooms.TryClose(comp, out string? why, "trip") ? null : why ?? "it did not close";

        public Map? Open(out string? why)
        {
            why = VehicleCabins.OpenRefusal(comp);
            return why == null ? VehicleCabins.Open(comp) : null;
        }
    }
}
