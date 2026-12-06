using System.Collections.Generic;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A vehicle's weather mast (Framework 0.495.0; FDP8 of docs/development/vehicle-fittings-depth.md, slice 28 of the 6 Dec 2026 round; the owner's card
/// "A new weather-mast mount on every loadout"): its fitting, in D'thorga Weather's Vehicle Framework folder, grants <see cref="Grant"/>. While one of
/// the player's vehicles with it working stands on a map, that map's weather station counts it as its barometer, so a camp, a raid site or a
/// caravan's stop gets the colony's forecast card. **On the road between tiles nothing has weather of its own** (the game makes a map's weather
/// only when the map opens), so a convoy on the world map reads nothing [observed in the game's code].
/// <para>Cost: asked by the station's hourly look, and as an instrument is built or taken away: a pass over the map's spawned pawns.</para>
/// </summary>
public static class WeatherMasts
{
    /// <summary>What the weather mast's fitting grants.</summary>
    public const string Grant = "WeatherMast";

    /// <summary>Whether one of the player's vehicles stands on this map with its weather mast working.</summary>
    public static bool OnMap(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is not VehiclePawn vehicle || vehicle.Faction != Faction.OfPlayer || !Feeds.Works(vehicle, Grant)) continue;
            if (Seen.Wants("vehicles.weather-mast", vehicle)) Seen.Note("vehicles.weather-mast", vehicle, vehicle.LabelShort + " on " + map);
            return true;
        }
        return false;
    }
}
