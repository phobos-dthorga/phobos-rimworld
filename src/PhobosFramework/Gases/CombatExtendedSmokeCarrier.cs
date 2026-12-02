using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// Combat Extended's black smoke as a carrier (Framework 0.403.0): how thick it is at a cell, for what reads the air rather than a person
/// (the smoke alarm, the rooms people keep out of, and insects, which Combat Extended's own smoke inhalation leaves out). Read only: its
/// fires make the smoke. By name (CE 16.7.4, read 2 Dec 2026): the thing Gas_BlackSmoke, class CombatExtended.Smoke, its private density
/// of 0 to 12,800. Stands down while its smoke effects are off or if a name goes.
/// </summary>
public sealed class CombatExtendedSmokeCarrier : IGasCarrier
{
    const string SmokeDefName = "Gas_BlackSmoke";
    /// <summary>Combat Extended's own MaxDensity: a full cell.</summary>
    const float FullCell = 12800f;

    static bool looked;
    static ThingDef? smokeDef;
    static AccessTools.FieldRef<Thing, float>? densityOf;

    public string Name => "Combat Extended's black smoke";

    /// <summary>The black smoke's Def while its density can be read, or null.</summary>
    public static ThingDef? SmokeDef
    {
        get
        {
            if (!looked) Look();
            return densityOf == null ? null : smokeDef;
        }
    }

    static void Look()
    {
        looked = true;
        if (!CombatExtendedSmoke.Active) return;
        smokeDef = OptionalMods.ThingDefNamed(SmokeDefName);
        try
        {
            FieldInfo? field = OptionalMods.TypeNamed("CombatExtended.Smoke")?.GetField("density", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (smokeDef != null && field != null && field.FieldType == typeof(float) && field.DeclaringType!.IsAssignableFrom(smokeDef.thingClass))
                densityOf = AccessTools.FieldRefAccess<Thing, float>(field);
        }
        catch (Exception exception)
        {
            FrameworkMod.Logger.Warn("Could not read how thick Combat Extended's smoke is: " + exception.Message);
            return;
        }
        if (densityOf == null)
            FrameworkMod.Logger.Warn("Could not find how thick Combat Extended's smoke is; smoke alarms and people keeping out of smoke go by carbon monoxide alone.");
    }

    /// <summary>How thick one of its smoke clouds is, 0 to 1; 0 for anything else.</summary>
    public static float ShareOf(Thing smoke)
    {
        if (densityOf == null || smoke.def != smokeDef) return 0f;
        float share = densityOf(smoke) / FullCell;
        return share < 0f ? 0f : share > 1f ? 1f : share;
    }

    public float Density(IntVec3 cell, Map map, GasKind kind)
    {
        if (kind != GasKind.Smoke || SmokeDef is not { } def || !CombatExtendedSmoke.InUse || !cell.InBounds(map)) return 0f;
        return cell.GetFirstThing(map, def) is { } smoke ? ShareOf(smoke) : 0f;
    }

    public bool CanWrite(GasKind kind) => false;

    public void Add(IntVec3 cell, Map map, GasKind kind, float fraction) { }
}
