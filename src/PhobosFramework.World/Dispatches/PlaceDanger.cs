using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Dispatches;

/// <summary>How dangerous a spot is for a given faction's people (Framework 0.454.0; docs/development/faction-dispatches.md, FD11). Worked out when asked for; nothing is kept.</summary>
public static class PlaceDanger
{
    /// <summary>How near an enemy must be to count, cells (authored): further than most guns reach.</summary>
    const float NearCells = 45f;

    /// <summary>The nearest of this faction's enemies that could reach the spot now: people and machines that fight, and guns in place, by their own range. Null when there is none.</summary>
    public static Thing? To(Faction faction, DispatchPlace place)
    {
        if (place.Road != null) return null;
        Thing? nearest = null;
        float least = float.MaxValue;
        foreach (IAttackTarget target in place.Map.attackTargetsCache.TargetsHostileToFaction(faction))
        {
            Thing thing = target.Thing;
            if (thing is not { Spawned: true } || !GenHostility.IsActiveThreatTo(target, faction)) continue;
            float far = thing.Position.DistanceTo(place.Near);
            if (far >= least || far > Reach(thing)) continue;
            nearest = thing;
            least = far;
        }
        return nearest;
    }

    static float Reach(Thing thing)
    {
        try
        {
            return thing is Building_Turret { AttackVerb.verbProps: { } verb } ? Math.Max(NearCells, verb.range) : NearCells;
        }
        catch (Exception)
        {
            // A gun of another mod's that cannot say how far it reaches.
            return NearCells;
        }
    }
}
