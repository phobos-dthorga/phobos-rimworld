using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using SmashTools;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where a vehicle driving itself leaves a map (Framework 0.694.1; the owner's report of 15 Dec 2026, a tractor on a supply run driven over a
/// radio link that "keeps complaining about how it cannot find a way off the colony map"). Before this, a supply run took one spot from Vehicle
/// Framework's random search (CellFinderExtended.TryFindBestExitSpot) and gave up when that, or the drive there, said no. Now, in order:
///
/// 1. **Already at an edge**: within its own length of the line Vehicle Framework keeps its centre to, with a clear way to the edge, it leaves
///    from where it stands (<see cref="SideAt"/>), as a vehicle arriving at its exit spot does.
/// 2. **Vehicle Framework's own pick**, as before.
/// 3. **A wider search**: every side, the nearest first, a place every few cells along it, each with the tests Vehicle Framework's own caravan
///    window makes of an exit spot (CaravanFormation.ValidVehicleExitSpot: not fogged, the vehicle fits there, and can reach it).
///
/// A place the vehicle already failed to drive to is passed in <c>avoid</c>, so its caller can try another way. Nothing here moves or changes the
/// vehicle; the rules' figures are <see cref="MapExitRule"/>'s. Any faction's vehicle: a town's truck leaving our map uses it too.
/// </summary>
public static class VehicleMapExit
{
    /// <summary>Why no way off the map was found.</summary>
    public enum Failure
    {
        None,
        /// <summary>Vehicle Framework's regions say no edge can be reached from where it stands.</summary>
        NoEdgeInReach,
        /// <summary>An edge is in reach, but no place along any side passed the tests.</summary>
        NoRoomAtEdge,
    }

    /// <summary>How far in from each edge Vehicle Framework keeps this vehicle's centre: its own padding (Ext_Vehicles.PadForHitbox).</summary>
    public static int Padding(VehiclePawn vehicle) => new IntVec3(0, 0, 0).PadForHitbox(vehicle.Map, vehicle.VehicleDef).z;

    static int Length(VehiclePawn vehicle) => System.Math.Max(vehicle.VehicleDef.Size.x, vehicle.VehicleDef.Size.z);

    /// <summary>
    /// The side the vehicle can leave through from where it stands, or Rot4.Invalid: near enough (<see cref="MapExitRule.AtSide"/>), and every
    /// cell straight out from its centre to the edge, beyond its own body, drivable by Vehicle Framework's own test (no wall, no deep water,
    /// no other vehicle). The nearest such side first.
    /// </summary>
    public static Rot4 SideAt(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned) return Rot4.Invalid;
        Map map = vehicle.Map;
        IntVec3 at = vehicle.Position;
        int padding = Padding(vehicle);
        int length = Length(vehicle);
        CellRect body = vehicle.OccupiedRect();
        foreach (int side in MapExitRule.SidesNearestFirst(at.x, at.z, map.Size.x, map.Size.z))
        {
            int distance = MapExitRule.DistanceToSide(side, at.x, at.z, map.Size.x, map.Size.z);
            if (!MapExitRule.AtSide(distance, padding, length)) break;
            if (ClearToEdge(vehicle, map, at, new Rot4(side), distance, body)) return new Rot4(side);
        }
        return Rot4.Invalid;
    }

    static bool ClearToEdge(VehiclePawn vehicle, Map map, IntVec3 from, Rot4 side, int distance, CellRect body)
    {
        IntVec3 step = side.FacingCell;
        IntVec3 cell = from;
        for (int i = 0; i < distance; i++)
        {
            cell += step;
            if (body.Contains(cell)) continue;
            if (!cell.InBounds(map) || cell.Fogged(map) || !vehicle.Drivable(cell)) return false;
        }
        return true;
    }

    /// <summary>
    /// A cell on the map the vehicle can drive to and leave from, or false with why. Where it stands, when it is already at an edge; else Vehicle
    /// Framework's own pick; else the first place along the sides, nearest first, that passes its exit tests. <paramref name="avoid"/> holds
    /// places it failed to drive to; none of them is given again.
    /// </summary>
    public static bool TryFindExit(VehiclePawn vehicle, ICollection<IntVec3>? avoid, out IntVec3 cell, out Failure why)
    {
        cell = IntVec3.Invalid;
        why = Failure.NoEdgeInReach;
        if (!vehicle.Spawned) return false;
        if (SideAt(vehicle).IsValid)
        {
            cell = vehicle.Position;
            why = Failure.None;
            return true;
        }
        Map map = vehicle.Map;
        // One region search says whether any edge can be reached at all, before testing places along each side.
        if (!map.GetCachedMapComponent<VehiclePathingSystem>()[vehicle.VehicleDef].VehicleReachability.CanReachMapEdge(vehicle.Position, TraverseParms.For(vehicle)))
        {
            Debug(vehicle, "no edge in reach of its regions");
            return false;
        }
        if (CellFinderExtended.TryFindBestExitSpot(vehicle, out IntVec3 picked) && picked.IsValid && avoid?.Contains(picked) != true)
        {
            cell = picked;
            why = Failure.None;
            return true;
        }
        int padding = Padding(vehicle);
        IntVec3 at = vehicle.Position;
        foreach (int side in MapExitRule.SidesNearestFirst(at.x, at.z, map.Size.x, map.Size.z))
        {
            bool northSouth = side is 0 or 2;
            int across = northSouth ? at.x : at.z;
            int sideLength = northSouth ? map.Size.x : map.Size.z;
            int line = side switch
            {
                0 => map.Size.z - 1 - padding,
                1 => map.Size.x - 1 - padding,
                _ => padding,
            };
            int tests = 0;
            foreach (int along in MapExitRule.AlongSide(across, padding, sideLength - 1 - padding, MapExitRule.StepCells, MapExitRule.MostTestsPerSide * 2))
            {
                IntVec3 place = northSouth ? new IntVec3(along, 0, line) : new IntVec3(line, 0, along);
                if (avoid?.Contains(place) == true || place.Fogged(map)) continue;
                if (!vehicle.DrivableRectOnCell(place, Ext_Vehicles.DestinationHitboxReq.AnyRotation)) continue;
                if (tests++ >= MapExitRule.MostTestsPerSide) break;
                if (!vehicle.CanReachVehicle(place, PathEndMode.OnCell, Danger.Deadly)) continue;
                cell = place;
                why = Failure.None;
                Debug(vehicle, "wider search found " + place + " on side " + side);
                return true;
            }
        }
        why = Failure.NoRoomAtEdge;
        Debug(vehicle, "an edge is in reach, but no place along any side passed the exit tests");
        return false;
    }

    /// <summary>The words for why, as the end of a sentence a waiting vehicle's message gives.</summary>
    public static string Reason(Failure why) => why == Failure.NoRoomAtEdge
        ? "PhobosMapExit_NoRoomAtEdge".Translate().Resolve()
        : "PhobosMapExit_NoEdgeInReach".Translate().Resolve();

    static void Debug(VehiclePawn vehicle, string what)
    {
        if (VehicleSystemsMod.Logger.DebugEnabled) VehicleSystemsMod.Logger.Debug("Leaving the map, " + vehicle.LabelShort + " at " + vehicle.Position + ": " + what);
    }
}
