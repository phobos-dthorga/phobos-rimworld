using System.Collections.Generic;
using Phobos.Framework.Emitters;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What lights a target for a laser-guided bomb (AR24; Framework 0.919.0; docs/development/aircraft-attack-runs.md): an aircraft of the same side
/// over the map, or a person, that carries a <see cref="PhobosTargetLightExtension"/>, near enough and with a clear line to it; since Framework 0.940.0
/// also an aircraft's camera that carries a light, unless it is kept on another place. Smoke on the
/// target, a roof over it and heavy weather break the line; a person also needs to see it past walls. Asked while a run is laid, as a bomb leaves,
/// and four times a second while one is falling.
/// </summary>
public static class TargetLights
{
    /// <summary>Below this share of the game's own accuracy in the weather, a light does not carry to the target and back (authored; the game
    /// gives fog 0.5 and rain 0.8).</summary>
    public const float LeastSight = 0.65f;

    /// <summary>Snow falling at this rate or more breaks the line as well (authored; the game's hard snow is 1.2, its gentle snow 0.8).</summary>
    public const float HeaviestSnow = 1f;

    /// <summary>Whether something of this side lights the target now, and what is in the way where nothing does.</summary>
    public static bool Lit(Map map, Faction? side, LocalTargetInfo target, out string? why)
    {
        why = null;
        IntVec3 cell = GunLineLanding.CellAt(ReleaseLanding.TargetPoint(target).x, ReleaseLanding.TargetPoint(target).z);
        if (!cell.InBounds(map))
        {
            why = "PhobosAttackRun_LightNone".Translate().Resolve();
            return false;
        }
        StrikeUnseen hidden = StrikeSight.HiddenBy(map, cell);
        if (hidden != StrikeUnseen.None)
        {
            why = (hidden == StrikeUnseen.Weather ? "PhobosAttackRun_LightWeather".Translate(map.weatherManager.CurWeatherPerceived.label.Named("WEATHER"))
                : "PhobosAttackRun_LightSmoke".Translate()).Resolve();
            return false;
        }
        bool any = false, elsewhere = false;
        if (!cell.Roofed(map))
        {
            List<CompPhobosFlight> flights = FlightRegistry.Over(map);
            for (int i = 0; i < flights.Count; i++)
            {
                if (flights[i].Vehicle.Faction != side) continue;
                float reach = flights[i].TargetLightCells(cell, out bool kept);
                elsewhere |= kept;
                if (reach <= 0f) continue;
                any = true;
                if (Near(flights[i].Pose.X - cell.x - 0.5, flights[i].Pose.Z - cell.z - 0.5, reach)) return true;
            }
        }
        if (side != null)
        {
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(side))
            {
                float reach = Carried(pawn);
                if (reach <= 0f || pawn.Downed || !pawn.Awake()) continue;
                any = true;
                if (pawn.Position.InHorDistOf(cell, reach) && GenSight.LineOfSight(pawn.Position, cell, map, skipFirstCell: true)) return true;
            }
        }
        why = (elsewhere ? "PhobosAttackRun_LightElsewhere" : any ? "PhobosAttackRun_LightFar" : "PhobosAttackRun_LightNone").Translate().Resolve();
        return false;
    }

    static bool Near(double dx, double dz, double reach) => dx * dx + dz * dz <= reach * reach;

    /// <summary>How far the light a person holds or wears reaches, cells; 0 without one.</summary>
    static float Carried(Pawn pawn)
    {
        if (pawn.equipment?.Primary?.def.GetModExtension<PhobosTargetLightExtension>() is { } held) return held.reachCells;
        if (pawn.apparel?.WornApparel is not { } worn) return 0f;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i].def.GetModExtension<PhobosTargetLightExtension>() is { } light) return light.reachCells;
        }
        return 0f;
    }
}

/// <summary>
/// What a missile that homes on a transmitter finds on the ground (AR25; radar and air defence RD18; electronic warfare EW13): a radar or a jammer of
/// another side that is sending now, by the one list of everything that sends (<see cref="EmitterList"/>). One switched off is found by nothing.
/// <para>Since Framework 0.944.0 that list holds radars that are buildings too. So a missile in flight, which is in it by its guidance link, is no target
/// (it would draw this one off a battery whose radar fell silent), and neither is a radar marked as spared: the player's own, for an enemy's missile,
/// while the setting that lets enemies hunt them is off.</para>
/// </summary>
public static class GroundSeekers
{
    static bool Sends(in Emitter emitter, Faction? side) =>
        emitter.on && !emitter.spared && (emitter.use & (EmitterUse.Radar | EmitterUse.Jams)) != 0 && emitter.source is Building { Spawned: true } or Pawn { Spawned: true }
        && (side == null || emitter.faction != side);

    /// <summary>Whether this thing is sending now.</summary>
    public static bool Finds(Map map, Faction? side, Thing? target)
    {
        if (target == null || !EmitterList.Any) return false;
        IReadOnlyList<Emitter> emitters = EmitterList.On(map);
        for (int i = 0; i < emitters.Count; i++)
        {
            if (emitters[i].source == target && Sends(emitters[i], side)) return true;
        }
        return false;
    }

    /// <summary>Whether this is one of its own side's that is sending now: never a target, and not for being silent, so a refusal can say which.</summary>
    public static bool OwnSends(Map map, Faction? side, Thing? target)
    {
        if (target == null || side == null || !EmitterList.Any) return false;
        IReadOnlyList<Emitter> emitters = EmitterList.On(map);
        for (int i = 0; i < emitters.Count; i++)
        {
            if (emitters[i].source == target && emitters[i].on && emitters[i].faction == side) return true;
        }
        return false;
    }

    /// <summary>The nearest thing sending within so many cells of a point, or null.</summary>
    public static Thing? Nearest(Map map, Faction? side, Vector3 at, float cells)
    {
        if (!EmitterList.Any) return null;
        IReadOnlyList<Emitter> emitters = EmitterList.On(map);
        Thing? best = null;
        float least = cells * cells;
        for (int i = 0; i < emitters.Count; i++)
        {
            if (!Sends(emitters[i], side)) continue;
            Vector3 there = emitters[i].source!.DrawPos;
            float dx = there.x - at.x, dz = there.z - at.z, off = dx * dx + dz * dz;
            if (off > least) continue;
            (best, least) = (emitters[i].source, off);
        }
        return best;
    }
}
