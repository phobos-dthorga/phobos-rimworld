using System.Collections.Generic;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The vehicles standing on a map (Framework 0.399.0; docs/development/code-tidy-2026-12-01.md, round two: about 25 loops each walked the
/// faction's pawns and picked out the vehicles). The player's by default; a feature that means "its own side" (a vehicle's tanks, its jump
/// start, its convoy) passes the vehicle's own faction. Read from the game's live list of spawned pawns: nothing is kept.
/// </summary>
public static class MapVehicles
{
    /// <summary>The player's vehicles spawned on this map.</summary>
    public static IEnumerable<VehiclePawn> Players(Map map) => Of(map, Faction.OfPlayer);

    /// <summary>This faction's vehicles spawned on this map.</summary>
    public static IEnumerable<VehiclePawn> Of(Map map, Faction faction)
    {
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(faction))
        {
            if (pawn is VehiclePawn vehicle) yield return vehicle;
        }
    }
}
