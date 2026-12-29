using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A full tank aboard a ship feels a ramming (Framework 0.994.0; docs/development/secured-aboard.md, SA13; the owner's words, 29 Dec 2026: "start a tank
/// leaking"). It loses part of its hit points by how hard the ramming is where it stands and how full its fullest store is (<see cref="MachineTripRule.TankShare"/>);
/// an empty one rides it out. Then the rule that was there does the rest: below half, it leaks (<see cref="CompPhobosPlantBreaches"/>). There is no second kind
/// of leak here. Under the same setting as the trips; nothing until a ramming, then one walk over the map's few tanks.
/// </summary>
public static class TankJolts
{
    static bool listening;

    public static void Listen()
    {
        if (listening) return;
        listening = true;
        ShipJolts.Listen("Full tanks aboard", Jolted);
    }

    static void Jolted(ShipJolt jolt)
    {
        if (jolt.Cause != JoltCause.Ramming || !MachineTrips.On) return;
        // A copy: a tank already badly hurt may be destroyed by it, and leaves the list.
        foreach (CompPhobosPlantBreaches tank in MapRegistry<CompPhobosPlantBreaches>.On(jolt.Map).ToList())
        {
            ThingWithComps building = tank.parent;
            if (!building.Spawned || !ShipJolts.Aboard(jolt.Map, building.Position)) continue;
            double g = jolt.GAt(building.Position), full = tank.Fullest;
            float damage = (float)Math.Floor(MachineTripRule.TankShare(g, full) * building.MaxHitPoints);
            if (damage < 1f) continue;
            building.TakeDamage(new DamageInfo(DamageDefOf.Blunt, damage));
            if (Seen.Wants("framework.tank-rammed", building))
            {
                Seen.Note("framework.tank-rammed", building, building.def.defName, null, new KeyValuePair<string, double>[]
                {
                    new("g", g), new("full", full), new("damage", damage), new("share", building.HitPoints / (double)building.MaxHitPoints),
                });
            }
        }
    }
}
