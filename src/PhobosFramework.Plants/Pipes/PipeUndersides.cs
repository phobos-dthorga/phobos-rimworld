using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The underside of a machine with ports belongs to the machine (Framework 0.775.0; the owner's report of 18 Dec 2026: a machine built over pipes neither
/// displaced them nor joined them). Since 0.760.0 the whole underside of such a machine counts as laid with its pipe, so a pipe of that kind under it can only be
/// in the way: the machine's own underside already carries each of its goods from side to side (Framework 0.852.1, UndersideRule.PassesThrough). So a
/// machine takes up the pipes and valves of each kind it has a port on as building starts, as the game's own power buildings take up the conduits under them:
/// the game's wipe, with the refund a deconstruction gives. A pipe of a kind it has no port on passes beneath it untouched, as a conduit passes under a bed.
/// Only ports open without an upgrade count, since a pipe run through a machine is the player's until the machine has a use for it.
/// <para>A vehicle's own pipes take the other side of the same rule: a parked vehicle never takes up a pipe the player built, because it leaves again
/// (VehiclePipes, PipeUnderlay). A building stays, so it clears its ground, as the game's buildings do.</para>
/// </summary>
public static class PipeUndersides
{
    /// <summary>Each Def's kinds of pipe its always-open ports are on, a bit for each kind. Found once.</summary>
    static readonly Dictionary<ThingDef, int> owned = new();
    /// <summary>Each Def's kind as one of our pipes or valves, or -1. Found once.</summary>
    static readonly Dictionary<ThingDef, int> pipes = new();

    static int Bit(PipeKind kind) => 1 << (int)kind;

    /// <summary>Whether a machine of this Def owns the pipe of this kind beneath it.</summary>
    public static bool Owns(ThingDef machine, PipeKind kind) => (OwnedKinds(machine) & Bit(kind)) != 0;

    /// <summary>Whether a machine of this Def takes up a player's pipe of this kind beneath it (UndersideRule, for a building).</summary>
    public static bool TakesUp(ThingDef machine, PipeKind kind) => UndersideRule.TakesUpPlayersPiece(UndersideHost.Building, Owns(machine, kind));

    static int OwnedKinds(ThingDef def)
    {
        if (owned.TryGetValue(def, out int found)) return found;
        int bits = 0;
        if (def.GetCompProperties<CompProperties_PhobosPlant>()?.plant is { } plant)
        {
            foreach (PlantPort port in plant.ports)
            {
                if (port.needs == "") bits |= Bit(port.Kind);
            }
        }
        // A let-down valve and a radiator are on the heat mains as a plant is (Framework 0.1027.0).
        if (def.comps.Exists(comp => comp is IPhobosHeatJointProperties)) bits |= Bit(PipeKind.Heat);
        owned[def] = bits;
        return bits;
    }

    static int PipeKindOf(ThingDef def)
    {
        if (pipes.TryGetValue(def, out int found)) return found;
        int kind = def.thingClass != null && typeof(Building_PhobosGasPipe).IsAssignableFrom(def.thingClass) ? (int)PlaceWorker_PhobosGasPipe.KindOf(def) : -1;
        pipes[def] = kind;
        return kind;
    }

    /// <summary>
    /// Whether <paramref name="placing"/> takes up <paramref name="existing"/> as it goes on the cell. A machine's plan clears only plans of its pipes, as a
    /// power building's plan clears only plans of conduits; the pipe itself goes when building starts.
    /// </summary>
    public static bool Wipes(ThingDef placing, ThingDef existing)
    {
        bool existingPlanned = existing.IsBlueprint || existing.IsFrame;
        if (placing.IsBlueprint && !existing.IsBlueprint) return false;
        ThingDef? pipe = existingPlanned ? existing.entityDefToBuild as ThingDef : existing;
        if (pipe == null) return false;
        int kind = PipeKindOf(pipe);
        if (kind < 0) return false;
        ThingDef? builds = placing.IsBlueprint || placing.IsFrame ? placing.entityDefToBuild as ThingDef : placing;
        return builds != null && TakesUp(builds, (PipeKind)kind);
    }
}

/// <summary>
/// Adds the rule of <see cref="PipeUndersides"/> to the game's own question of what a new thing takes up on its cell, beside its rule for power buildings
/// and conduits. A postfix that only ever turns a "no" into a "yes", for one of our machines over one of our pipes. It is asked often, so it leaves at once
/// for everything else (two cached lookups).
/// </summary>
[HarmonyPatch(typeof(GenSpawn), nameof(GenSpawn.SpawningWipes), new[] { typeof(BuildableDef), typeof(BuildableDef), typeof(bool) })]
public static class PipeUndersideWipePatch
{
    public static void Postfix(BuildableDef newEntDef, BuildableDef oldEntDef, ref bool __result)
    {
        if (__result || newEntDef is not ThingDef placing || oldEntDef is not ThingDef existing) return;
        try
        {
            if (PipeUndersides.Wipes(placing, existing)) __result = true;
        }
        catch (Exception error)
        {
            Log.ErrorOnce(FrameworkMod.LogPrefix + " Could not say whether " + placing.defName + " takes up " + existing.defName + ": " + error, 0x5055_5744);
        }
    }
}
