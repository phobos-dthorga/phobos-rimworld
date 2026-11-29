using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Fills the Framework core's hooks for other mods' air defence (Framework 0.297.0; docs/development/airdrop.md, "Air defence against
/// drops"): a parachute load of ours shot down lands on our own terms, and enemy aircraft in the air over a map can be named, checked and hit.
/// The tie-ins that call them live in D'thorga Patches.
/// </summary>
[StaticConstructorOnStartup]
public static class AirdropHooks
{
    static AirdropHooks()
    {
        ShotDownFallers.Handler = thing =>
        {
            if (thing is not PhobosParachuteFaller faller) return false;
            faller.ShootDown();
            return true;
        };
        // Framework 0.388.0: every hostile vehicle in the air over the map, on our own flight or another flight mod's (the Harrier's, the
        // Hind's), as OnMapFlight tells it; before, only aircraft on our own flight were named, so air defence never saw the others.
        AirTargets.Over = map => InAirOver(map);
        AirTargets.IsHostileInAir = thing => thing is VehiclePawn v && v.Spawned && OnMapFlight.Airborne(v) && Hostile(v);
        AirTargets.Hit = (thing, amount) =>
        {
            if (thing is not VehiclePawn v || !v.Spawned) return;
            v.TakeDamage(new DamageInfo(DamageDefOf.Bullet, amount, armorPenetration: 0.5f));
            Seen.Note("airdrop.aircraft-hit", v);
        };
    }

    static bool Hostile(VehiclePawn v) => v.Faction != null && v.Faction.HostileTo(Faction.OfPlayer);

    /// <summary>Cost: one pass over the map's spawned pawns, asked only when an air defence looks (every 15 ticks at most while one works).</summary>
    static List<Thing> InAirOver(Map map)
    {
        var found = new List<Thing>();
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn is VehiclePawn v && Hostile(v) && OnMapFlight.Airborne(v)) found.Add(v);
        }
        return found;
    }
}
