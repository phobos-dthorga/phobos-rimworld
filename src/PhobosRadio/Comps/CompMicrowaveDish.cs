using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.WorldMap;
using Phobos.Framework.Effects;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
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
public class CompProperties_MicrowaveDish : CompProperties, IPhobosTallProps
{
    double IPhobosTallProps.TallMetres => heightMetres;

    /// <summary>How wide the reflector is, in metres.</summary>
    public float diameterMetres = 0.6f;
    /// <summary>How high it stands on its own mount, in metres; on a mast or at a post, the mast's height counts instead.</summary>
    public float heightMetres = 6f;
    /// <summary>The turning head's picture, drawn over the mount; none draws nothing. It faces north as drawn.</summary>
    public string? headTexPath;
    public Vector2 headDrawSize = new(2f, 2f);
    /// <summary>The laser beside the head (Radio 0.194.0), drawn over the head's picture at the same size and turning with it.</summary>
    public string? laserTexPath;
    /// <summary>Where the head turns, from the dish's centre, in cells.</summary>
    public Vector3 headOffset = Vector3.zero;
    /// <summary>Where the head turns once it stands on a taller tower (Radio 0.187.0), from the dish's centre, in cells.</summary>
    public Vector3 towerHeadOffset = new(0f, 0f, 4.3f);
    /// <summary>What it draws while a troposcatter set sends, in watts, its own besides (Radio 0.187.0).</summary>
    public float scatterDrawWatts = 1000f;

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
public class CompMicrowaveDish : ThingComp, IPhobosUpgradePicture, IPhobosUpgradeNote, IPhobosTall
{
    /// <summary>How fast the head turns, in degrees a tick (authored, for looks).</summary>
    const float TurnDegreesPerTick = 0.35f;

    CompPowerTrader? power;
    bool roofed;
    Material? headMat, laserMat;
    readonly TurningPart turning = new();

    public CompProperties_MicrowaveDish Props => (CompProperties_MicrowaveDish)props;

    // Radio 0.618.0 (HM411): its own mount, or the taller tower it is fitted on.
    Thing IPhobosTall.TallThing => parent;
    double IPhobosTall.TallMetres => RadioUpgrades.Figure(parent, RadioUpgrades.HeightMetres, Props.heightMetres);

    /// <summary>What keeps it from working, or null.</summary>
    public BackboneState? Fault => roofed ? BackboneState.Roofed : parent.IsBrokenDown() ? BackboneState.Broken
        : power is { PowerOn: false } ? BackboneState.NoPower : null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        LookAtRoof();
        Backbone.MarkDirty();
        TallThings.Join(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Backbone.MarkDirty();
        TallThings.Leave(this, map);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        LookAtRoof();
        LookAtPower();
    }

    /// <summary>A troposcatter set asks for its power for as long as a link is set to its band, whether or not anything crosses; a laser for as long as it is fitted.</summary>
    void LookAtPower()
    {
        if (power is not { PowerOn: true }) return;
        float output = -power.Props.PowerConsumption - (Backbone.LinkOf(parent)?.band is { scatter: true } ? Props.scatterDrawWatts : 0f)
            - RadioUpgrades.Figure(parent, RadioUpgrades.ExtraWatts, 0f);
        if (power.PowerOutput != output) power.PowerOutput = output;
        // Test row 1269: what a pad with a troposcatter set draws, by whether its link is on that band.
        if (!Seen.On || !DishFit.Of(parent).Scatter) return;
        string now = Backbone.LinkOf(parent)?.band is { scatter: true } ? "troposcatter" : "otherwise";
        if (Seen.Wants("radio.scatter-power", parent, now)) Seen.Note("radio.scatter-power", parent, null, now, new[] { new KeyValuePair<string, double>("watts", -power.PowerOutput) });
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
        ? SpacePath.Heading(parent.Map.Tile, far.Tile) : null;

    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.headTexPath.NullOrEmpty()) return;
        headMat ??= MaterialPool.MatFrom(Props.headTexPath, ShaderDatabase.Cutout);
        // A free dish rests where its own number says, so a row of them does not stand in step.
        float shown = Bearing is { } wanted ? turning.Follow(parent, wanted, TurnDegreesPerTick) : turning.Rest(parent.thingIDNumber * 37f);
        UpgradeView view = UpgradeView.Now(parent);
        bool tower = OnTower(view);
        Vector3 pos = parent.DrawPos + (tower ? Props.towerHeadOffset : Props.headOffset);
        pos.y = tower ? AltitudeLayer.MetaOverlays.AltitudeFor() - 0.01f : AltitudeLayer.BuildingOnTop.AltitudeFor();
        Draw(headMat);
        if (LaserOn(view) is { } laser)
        {
            pos.y += 0.005f;
            Draw(laser);
        }
        void Draw(Material picture) => Graphics.DrawMesh(MeshPool.plane10,
            Matrix4x4.TRS(pos, Quaternion.AngleAxis(shown, Vector3.up), new Vector3(Props.headDrawSize.x, 1f, Props.headDrawSize.y)), picture, 0);
    }

    /// <summary>The laser's picture with a set of upgrades, or null without one.</summary>
    Material? LaserOn(UpgradeView view) => Props.laserTexPath.NullOrEmpty() || view.Figure(RadioUpgrades.LaserHead, 0f) < 1f ? null
        : laserMat ??= MaterialPool.MatFrom(Props.laserTexPath, ShaderDatabase.Cutout);

    bool OnTower(UpgradeView view) => view.Figure(RadioUpgrades.HeightMetres, Props.heightMetres) > Props.heightMetres;

    /// <summary>The head for the upgrades' window, facing north (Radio 0.187.0).</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Props.headTexPath.NullOrEmpty()) return false;
        headMat ??= MaterialPool.MatFrom(Props.headTexPath, ShaderDatabase.Cutout);
        Vector3 at = OnTower(view) ? Props.towerHeadOffset : Props.headOffset;
        pieces.Add(new UpgradePiece(headMat.mainTexture, new Vector2(at.x, at.z), Props.headDrawSize, 0f, Color.white));
        if (LaserOn(view) is { } laser) pieces.Add(new UpgradePiece(laser.mainTexture, new Vector2(at.x, at.z), Props.headDrawSize, 0f, Color.white));
        return false;
    }

    /// <summary>What a taller tower does here: how far off a dish as built could stand over flat ground, with and without it.</summary>
    public string? UpgradeNote(PhobosBuildingUpgradeDef def, UpgradeView without, UpgradeView with)
    {
        float before = without.Figure(RadioUpgrades.HeightMetres, Props.heightMetres), after = with.Figure(RadioUpgrades.HeightMetres, Props.heightMetres);
        if (before == after || parent.MapHeld is not { } map) return null;
        double site = RelayNode.SiteOf(map.Tile), tile = RadioRulesDef.Current.metresPerWorldTile;
        string Tiles(float metres) => (Propagation.RadioHorizonMetres(metres + site, Props.heightMetres) / tile).ToString("0");
        return "PhobosRadioMw_TowerNote".Translate(Tiles(before).Named("BEFORE"), Tiles(after).Named("AFTER")).Resolve();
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
        if (parent.Spawned && parent.Faction is { IsPlayer: true } && WorldPlaces.PlayersPlace(parent.Map)) yield return BackboneButtons.Open(parent.Map.Parent);
    }
}
