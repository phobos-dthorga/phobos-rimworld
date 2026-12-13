using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Persistence;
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
        // Framework 0.483.0 (ACM14): another mod's missile batteries (the Radio Framework's) honour countermeasures by the one rule.
        AirTargets.ShotAt = thing =>
        {
            if (thing is VehiclePawn v && v.Spawned && OnMapFlight.Airborne(v)) global::Phobos.VehicleSystems.AirCombat.AutoSalvo(v);
        };
        // Framework 0.662.0 (RD14 on the map): the Radio Framework's enemy batteries tell a working warning receiver of their radar and launches.
        AirTargets.Warns = thing => thing is VehiclePawn v && v.Faction == Faction.OfPlayer && global::Phobos.VehicleSystems.AirCombat.Works(v, global::Phobos.VehicleSystems.AirCombat.WarningQuantity);
        AirTargets.Lure = (thing, seeker) =>
            thing is VehiclePawn v && v.Spawned && global::Phobos.VehicleSystems.AirCombat.SalvoActive(v) ? global::Phobos.VehicleSystems.AirCombat.LureChance(v, seeker, int.MaxValue) : 0.0;
    }

    static bool Hostile(VehiclePawn v) => v.Faction != null && v.Faction.HostileTo(Faction.OfPlayer);

    const int LookEveryTicks = 15;
    static readonly TickCache<int, List<VehiclePawn>> hostileOn = new(LookEveryTicks, 16);

    /// <summary>
    /// The hostile vehicles on the map that are in the air now. Cost: one pass over the map's spawned pawns every <see cref="LookEveryTicks"/>
    /// ticks for the hostile vehicles, however many air defences ask and however often (each asks every tick while it has no target); whether
    /// each is in the air is read at every asking, so one that takes off is seen at once (Framework 0.442.1).
    /// </summary>
    static IEnumerable<Thing> InAirOver(Map map)
    {
        if (!hostileOn.TryGet(map.uniqueID, out List<VehiclePawn> hostile)) hostileOn.Set(map.uniqueID, hostile = HostileOn(map));
        return hostile.Count == 0 ? Enumerable.Empty<Thing>() : hostile.Where(v => v.Spawned && v.Map == map && OnMapFlight.Airborne(v));
    }

    static List<VehiclePawn> HostileOn(Map map)
    {
        var found = new List<VehiclePawn>();
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn is VehiclePawn v && Hostile(v)) found.Add(v);
        }
        return found;
    }
}
