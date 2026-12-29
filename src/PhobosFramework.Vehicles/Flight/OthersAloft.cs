using System.Collections.Generic;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The aircraft that are in the air on a map by another author's flight (Framework 0.1006.0; docs/development/aircraft-protection.md, GP3; the owner's card gp-height-others:
/// "All, both ways"). They do not say how high they are in metres, so each counts as high as our own fly over a map, by its climb. Derived, never saved: nobody tells us when
/// one takes off, so the maps are looked over again about once a second while something asks. Kept empty while the height rule does not hold.
/// </summary>
static class OthersAloft
{
    /// <summary>How high they count as at full climb, metres: our own aircraft's height over a map (CompProperties_PhobosFlight.flightHeightMetres).</summary>
    const float Metres = 60f;

    const int LookTicks = 60;

    static readonly HashSet<VehiclePawn> aloft = new();
    static Game? forGame;
    static int looked;

    public static bool Any
    {
        get
        {
            Look();
            return aloft.Count > 0;
        }
    }

    /// <summary>How high this one is now, cells: 0 on the ground, and for one of ours.</summary>
    public static float Up(VehiclePawn vehicle) =>
        Any && aloft.Contains(vehicle) && vehicle.Spawned ? OnMapFlight.Climb(vehicle) * Metres / FlightRules.MetresPerCell : 0f;

    public static bool AnyOver(Map map)
    {
        if (!Any) return false;
        foreach (VehiclePawn vehicle in aloft)
        {
            if (vehicle.Spawned && vehicle.Map == map) return true;
        }
        return false;
    }

    static void Look()
    {
        Game? game = Current.Game;
        if (game == null)
        {
            aloft.Clear();
            return;
        }
        int now = Find.TickManager.TicksGame;
        if (game == forGame && now >= looked && now < looked + LookTicks) return;
        forGame = game;
        looked = now;
        aloft.Clear();
        if (!HeightReach.Holds) return;
        List<Map> maps = game.Maps;
        for (int m = 0; m < maps.Count; m++)
        {
            IReadOnlyList<Pawn> pawns = maps[m].mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (pawns[i] is VehiclePawn vehicle && !FlightRegistry.InAir(vehicle) && OnMapFlight.Airborne(vehicle)) aloft.Add(vehicle);
            }
        }
    }
}
