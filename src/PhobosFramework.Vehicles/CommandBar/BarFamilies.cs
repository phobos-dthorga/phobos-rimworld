using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A family of buttons that share one tile on the command bar (Framework 0.1035.0; docs/development/screens-and-first-steps/gizmo-crowding.md, GB2
/// and GB4). A Def, so another modder may add one; a button joins it with <see cref="CommandBar.In"/>.
/// </summary>
public class PhobosBarFamilyDef : Def
{
    /// <summary>The tile's picture.</summary>
    public string iconPath = "";
    /// <summary>Where the tile stands on the bar. The game puts lower numbers first; a button nobody orders is at 0, the game's Copy at 10.</summary>
    public float order = 1f;
    /// <summary>The standing switches: this one tile opens the Dashboard, and has a setting of its own.</summary>
    public bool switches;

    Texture2D? icon;
    public Texture2D Icon => icon ??= SystemIcons.For(iconPath);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (iconPath.NullOrEmpty()) yield return "has no iconPath";
        if (order <= 0f || order >= 10f) yield return "order must lie between 0 and 10, after the plain buttons and before the game's Copy";
    }
}

/// <summary>
/// A preset of ours for a vehicle's switches (the owner's card gb-presets, 31 Dec 2026). A Def, so its lists can be patched. A switch is named by its id:
/// "load." and the load's own name for a switched load, or the id its button is given.
/// </summary>
public class PhobosSwitchPresetDef : Def
{
    public List<string> on = new();
    public List<string> off = new();
    /// <summary>Left as they are when <see cref="restOff"/> would turn them off.</summary>
    public List<string> keep = new();
    /// <summary>Every switched load not named above goes off.</summary>
    public bool restOff;
    public int order;
}

[DefOf]
public static class BarFamilyDefOf
{
    public static PhobosBarFamilyDef PhobosBar_Switches = null!;
    public static PhobosBarFamilyDef PhobosBar_AttackRuns = null!;
    public static PhobosBarFamilyDef PhobosBar_FlightPlanning = null!;
    public static PhobosBarFamilyDef PhobosBar_Drops = null!;
    public static PhobosBarFamilyDef PhobosBar_Cargo = null!;
    public static PhobosBarFamilyDef PhobosBar_Radio = null!;
    public static PhobosBarFamilyDef PhobosBar_Errands = null!;
    public static PhobosBarFamilyDef PhobosBar_Gear = null!;
    public static PhobosBarFamilyDef PhobosBar_Tank = null!;
    public static PhobosBarFamilyDef PhobosBar_Camp = null!;
    public static PhobosBarFamilyDef PhobosBar_Aboard = null!;
    public static PhobosBarFamilyDef PhobosBar_RoadWork = null!;
    public static PhobosBarFamilyDef PhobosBar_Business = null!;
    public static PhobosBarFamilyDef PhobosBar_Workshop = null!;

    static BarFamilyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BarFamilyDefOf));
}
