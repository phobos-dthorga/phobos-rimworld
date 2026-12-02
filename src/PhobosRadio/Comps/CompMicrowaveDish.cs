using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A microwave dish (Radio 0.151.0; docs/development/radio-data-links.md, DL22): its size decides its gain on every band, and its height the horizon. The
/// radio behind it is its band's (<see cref="BandDef.microwaveRadio"/>). XML first, so another modder adds a dish with a Def. Figures authored.
/// </summary>
public class CompProperties_MicrowaveDish : CompProperties
{
    /// <summary>How wide the reflector is, in metres.</summary>
    public float diameterMetres = 0.6f;
    /// <summary>How high it stands on its own mount, in metres; on a mast or at a post, the mast's height counts instead.</summary>
    public float heightMetres = 6f;
    /// <summary>The turning head's picture, drawn over the mount; none draws nothing. It faces north as drawn.</summary>
    public string? headTexPath;
    public Vector2 headDrawSize = new(2f, 2f);
    /// <summary>Where the head turns, from the dish's centre, in cells.</summary>
    public Vector3 headOffset = Vector3.zero;

    public CompProperties_MicrowaveDish() => compClass = typeof(CompMicrowaveDish);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (diameterMetres <= 0) yield return $"{parentDef.defName}: CompProperties_MicrowaveDish needs a positive diameterMetres";
        if (!parentDef.Minifiable) yield return $"{parentDef.defName}: a microwave dish must pack up (minifiedDef), so a caravan can carry it to a mast or a post";
    }
}

/// <summary>
/// A dish on a home map: it works while it has power and open sky, turns its head toward the place it is aimed at, and opens the links window. The links
/// are <see cref="Backbone"/>'s.
/// <para>Cost: a roof look over its footprint once a rare tick; one mesh a frame while on screen.</para>
/// </summary>
public class CompMicrowaveDish : ThingComp
{
    /// <summary>How fast the head turns, in degrees a tick (authored, for looks).</summary>
    const float TurnDegreesPerTick = 0.35f;

    CompPowerTrader? power;
    bool roofed;
    Material? headMat;
    float shown = float.NaN;
    int shownTick;

    public CompProperties_MicrowaveDish Props => (CompProperties_MicrowaveDish)props;

    /// <summary>What keeps it from working, or null.</summary>
    public BackboneState? Fault => roofed ? BackboneState.Roofed : parent.IsBrokenDown() ? BackboneState.Broken
        : power is { PowerOn: false } ? BackboneState.NoPower : null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        LookAtRoof();
        Backbone.MarkDirty();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Backbone.MarkDirty();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        LookAtRoof();
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        Backbone.MarkDirty();
    }

    void LookAtRoof()
    {
        if (!parent.Spawned) return;
        bool was = roofed;
        roofed = false;
        foreach (IntVec3 cell in parent.OccupiedRect())
        {
            if (!parent.Map.roofGrid.Roofed(cell)) continue;
            roofed = true;
            break;
        }
        if (was != roofed) Backbone.MarkDirty();
    }

    /// <summary>The bearing it is aimed along, in degrees clockwise from north, or null while it is free.</summary>
    float? Bearing => Backbone.LinkOf(parent) is { } link && parent.Map.Parent is { } home && link.Other(home).place is { } far && far.Tile.Valid && far.Tile != parent.Map.Tile
        ? Find.WorldGrid.GetHeadingFromTo(parent.Map.Tile, far.Tile) : null;

    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.headTexPath.NullOrEmpty()) return;
        headMat ??= MaterialPool.MatFrom(Props.headTexPath, ShaderDatabase.Cutout);
        int now = Find.TickManager.TicksGame;
        // A free dish rests where its own number says, so a row of them does not stand in step.
        float wanted = Bearing ?? (float.IsNaN(shown) ? parent.thingIDNumber * 37f % 360f : shown);
        shown = float.IsNaN(shown) ? wanted : Mathf.MoveTowardsAngle(shown, wanted, Mathf.Max(0, now - shownTick) * TurnDegreesPerTick);
        shownTick = now;
        Vector3 pos = parent.DrawPos + Props.headOffset;
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.AngleAxis(shown, Vector3.up), new Vector3(Props.headDrawSize.x, 1f, Props.headDrawSize.y)), headMat, 0);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true }) return string.Empty;
        return Backbone.LinkOf(parent) is { } link ? BackboneText.Line(link, parent.Map.Parent)
            : Fault is { } fault ? BackboneText.Reason(fault, parent.Map.Parent.LabelCap)
            : "PhobosRadioMw_InspectFree".Translate().Resolve();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Spawned && parent.Faction is { IsPlayer: true } && parent.Map.IsPlayerHome) yield return BackboneButtons.Open(parent.Map.Parent);
    }
}
