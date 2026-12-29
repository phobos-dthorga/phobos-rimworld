using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// Hard Burn's burns and collisions as jolts of the ship (Framework 0.993.0; docs/development/secured-aboard.md, SA2). It throws people about itself, in two
/// routines of its own; after each, this tells <see cref="ShipJolts"/> the same g, the same direction and the same reach. Read by name through this one file, and
/// nothing of it is changed: its own setting for g-forces off, or its staged burns that hurt nobody, and nothing is told.
/// <para>It names no licence, so nothing of it is copied; it was read to know which names to ask for.</para>
/// </summary>
public static class HardBurnJolts
{
    static readonly bool active = OptionalMods.IsActive(OptionalMods.HardBurn);
    static bool looked;
    static MethodInfo? fight, fighting, tuning;
    static FieldInfo? ourMap, theirMap, settings, gForces, nearCells, nearFactor, gPerCell, mostCells, leastG;
    static FieldInfo? x, y;

    internal static bool Active => active;

    static void Look()
    {
        if (looked) return;
        looked = true;
        var missing = new List<string>();
        fight = Need(AccessTools.PropertyGetter("HardBurn.GameComponent_HBEngagement:Instance"), "GameComponent_HBEngagement.Instance");
        fighting = Need(AccessTools.PropertyGetter("HardBurn.GameComponent_HBEngagement:Active"), "GameComponent_HBEngagement.Active");
        ourMap = Need(AccessTools.Field("HardBurn.GameComponent_HBEngagement:playerMap"), "GameComponent_HBEngagement.playerMap");
        theirMap = Need(AccessTools.Field("HardBurn.GameComponent_HBEngagement:enemyMap"), "GameComponent_HBEngagement.enemyMap");
        settings = Need(AccessTools.Field("HardBurn.HardBurnMod:Settings"), "HardBurnMod.Settings");
        gForces = Need(AccessTools.Field("HardBurn.HardBurnSettings:gForces"), "HardBurnSettings.gForces");
        tuning = Need(AccessTools.PropertyGetter("HardBurn.HB_TacticalTuningDef:Get"), "HB_TacticalTuningDef.Get");
        nearCells = Need(AccessTools.Field("HardBurn.HB_TacticalTuningDef:impactNearCells"), "HB_TacticalTuningDef.impactNearCells");
        nearFactor = Need(AccessTools.Field("HardBurn.HB_TacticalTuningDef:impactNearFactor"), "HB_TacticalTuningDef.impactNearFactor");
        gPerCell = Need(AccessTools.Field("HardBurn.HB_TacticalTuningDef:impactGPerThrowCell"), "HB_TacticalTuningDef.impactGPerThrowCell");
        mostCells = Need(AccessTools.Field("HardBurn.HB_TacticalTuningDef:collisionThrowMaxCells"), "HB_TacticalTuningDef.collisionThrowMaxCells");
        leastG = Need(AccessTools.Field("HardBurn.HB_TacticalTuningDef:throwJerkG"), "HB_TacticalTuningDef.throwJerkG");
        x = Need(AccessTools.Field("HardBurn.Core.Maths.Vec2d:X"), "Vec2d.X");
        y = Need(AccessTools.Field("HardBurn.Core.Maths.Vec2d:Y"), "Vec2d.Y");
        if (missing.Count > 0)
            FrameworkMod.Logger.Warn(OptionalMods.NameOf(OptionalMods.HardBurn) + " has changed, and these names are no longer found in it: " + string.Join(", ", missing)
                + ". Its burns and collisions may not reach the vehicles and machines of ours aboard a ship.");

        T? Need<T>(T? found, string name) where T : class
        {
            if (found == null) missing.Add(name);
            return found;
        }
    }

    /// <summary>Whether a fight of its is on aboard this map's ship, with its g-forces on.</summary>
    internal static bool Expected(Map map)
    {
        if (!active) return false;
        Look();
        if (fight?.Invoke(null, null) is not { } now || fighting?.Invoke(now, null) is not true) return false;
        if (settings?.GetValue(null) is not { } chosen || gForces?.GetValue(chosen) is not true) return false;
        return ourMap?.GetValue(now) == map || theirMap?.GetValue(now) == map;
    }

    /// <summary>One cell along a direction of its own, as it rounds it: straight, or on the diagonal.</summary>
    static IntVec3 StepOf(object direction, bool against)
    {
        if (x?.GetValue(direction) is not double dx || y?.GetValue(direction) is not double dy) return IntVec3.Zero;
        (int sx, int sz) = against ? JoltRule.Step(-dx, -dy) : JoltRule.Step(dx, dy);
        return new IntVec3(sx, 0, sz);
    }

    /// <summary>A burn jerked the ship: everybody loose was thrown <paramref name="cells"/> cells this way.</summary>
    internal static void Burned(Map map, object direction, int cells, double g)
    {
        Look();
        IntVec3 step = StepOf(direction, against: false);
        if (step == IntVec3.Zero) return;
        ShipJolts.Tell(new ShipJolt(map, JoltCause.Burn, step, _ => g, _ => cells));
    }

    /// <summary>A ship ran into this one: the g is greatest where she was struck.</summary>
    internal static void Rammed(Map map, object change, double peakG, object struckAt)
    {
        Look();
        if (tuning?.Invoke(null, null) is not { } figures) return;
        double cells = Figure(nearCells, figures, 10), factor = Figure(nearFactor, figures, 3), each = Figure(gPerCell, figures, JoltRule.ImpactGPerCell);
        int most = (int)Figure(mostCells, figures, JoltRule.ImpactMostCells);
        // It throws nobody in a collision gentler than half of what a burn needs; what is felt is still told, for a machine.
        bool throws = peakG >= Figure(leastG, figures, 2) * 0.5;
        IntVec3 step = throws ? StepOf(change, against: true) : IntVec3.Zero;
        double px = x?.GetValue(struckAt) is double sx ? sx : 0, pz = y?.GetValue(struckAt) is double sz ? sz : 0;
        ShipJolts.Tell(new ShipJolt(map, JoltCause.Ramming, step, GAt, g => JoltRule.CellsThrown(g, each, most)));

        double GAt(IntVec3 cell)
        {
            double ax = cell.x + 0.5 - px, az = cell.z + 0.5 - pz;
            return JoltRule.Ramming(peakG, Math.Sqrt(ax * ax + az * az), cells, factor);
        }
    }

    static double Figure(FieldInfo? field, object of, double without) => field?.GetValue(of) is { } value ? Convert.ToDouble(value) : without;
}

/// <summary>After a hard burn of Hard Burn's has thrown the crew, the same jolt is told to what of ours is aboard. A postfix: its throw is not touched.</summary>
[HarmonyPatch]
public static class HardBurnThrowPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => HardBurnJolts.Active ? AccessTools.Method("HardBurn.GForceEffects:Throw") : null;

    // Its direction is a type of its own, which only the arguments as they came can hand over.
    public static void Postfix(Map map, int cells, double jerkG, bool harmless, object[] __args)
    {
        if (!harmless && map != null) HardBurnJolts.Burned(map, __args[1], cells, jerkG);
    }
}

/// <summary>After a collision of Hard Burn's has shaken the crew, the same blow is told to what of ours is aboard. A postfix: its own work is not touched.</summary>
[HarmonyPatch]
public static class HardBurnImpactPatch
{
    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => HardBurnJolts.Active ? AccessTools.Method("HardBurn.GForceEffects:Impact") : null;

    public static void Postfix(Map map, double peakG, object[] __args)
    {
        if (map != null) HardBurnJolts.Rammed(map, __args[1], peakG, __args[3]);
    }
}
