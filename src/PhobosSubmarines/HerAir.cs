using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Breathing;
using Phobos.Framework.Rooms;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Everyone aboard her breathes one air (Submarines 0.21.0; PE33 of docs/development/strategic-submarine-people.md, slice sub-pe-s6; her air
/// budget is one figure for the boat, SB28). Her open rooms' people and anyone seated in her are one group of shared air, looked at once a game
/// hour by the Framework, so a sickness that passes by breath spreads through her by the hours shared, with nothing rolled. People held in her
/// closed rooms do not breathe: they do not tick. Only a boat that dives and has rooms counts. Behind the setting "Sickness spreads in her shared
/// air". Filters wait for her air plant's filter upgrade, so her air is unfiltered for now.
/// </summary>
public static class HerAir
{
    public static void Register() => GameComponent_PhobosSharedAir.RegisterGroups(Groups);

    static IEnumerable<SharedAirGroup> Groups()
    {
        if (!SubmarinesMod.Settings.sicknessInSharedAir) yield break;
        foreach (IPhobosRoomHost host in RoomHosts.All.ToList())
        {
            if (host is not CompPhobosHullRooms rooms || rooms.parent is not VehiclePawn vehicle || vehicle.Destroyed) continue;
            if (Submersibles.CompOf(vehicle) == null) continue;
            var people = new List<Pawn>();
            foreach ((string _, Map map) in rooms.OpenRooms())
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                    if (Breathes(pawn)) people.Add(pawn);
            foreach (Pawn pawn in vehicle.AllPawnsAboard)
                if (Breathes(pawn) && !people.Contains(pawn)) people.Add(pawn);
            if (people.Count >= 2) yield return new SharedAirGroup(people, vehicle.LabelShort, Filtered: false);
        }
    }

    static bool Breathes(Pawn pawn) => !pawn.Dead && pawn.RaceProps.IsFlesh && pawn is not VehiclePawn;
}
