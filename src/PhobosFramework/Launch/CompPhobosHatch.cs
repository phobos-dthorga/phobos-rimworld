using System.Collections.Generic;
using Phobos.Framework.Upgrades;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Launch;

/// <summary>A launcher's hatch: two leaves that slide apart (Framework 0.634.0; docs/development/launch-kit.md, LK7). Every figure authored.</summary>
public class CompProperties_PhobosHatch : CompProperties
{
    /// <summary>One leaf's picture, drawn as the right-hand leaf; the left is the same picture turned half round.</summary>
    [NoTranslate] public string leafTexPath = "";
    /// <summary>One leaf's drawn size, in cells.</summary>
    public Vector2 leafSize = new(1.5f, 3f);
    /// <summary>How far each leaf's centre stands from the building's centre while shut, in cells east (the left leaf west).</summary>
    public float shutOffset = 0.75f;
    /// <summary>How far each leaf slides out as it opens, in cells.</summary>
    public float slide = 1.4f;
    public int openTicks = 60;
    /// <summary>How long it stays open after a launch before it shuts.</summary>
    public int staysOpenTicks = 240;
    /// <summary>The upgrade that brings the hatch; none: the building always has it.</summary>
    public PhobosBuildingUpgradeDef? onlyWith;
    public SoundDef? moveSound;

    public CompProperties_PhobosHatch() => compClass = typeof(CompPhobosHatch);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (leafTexPath.NullOrEmpty()) yield return "a hatch needs a leafTexPath";
        if (openTicks <= 0) yield return "openTicks must be above 0";
        if (parentDef.drawerType == DrawerType.MapMeshOnly) yield return "a hatch is drawn each frame, so its building needs drawerType MapMeshAndRealTime";
    }
}

/// <summary>
/// A launcher's hatch (LK7): shut until a launch asks for it, then its leaves slide apart, and it shuts again a while after. How open it is follows
/// from two saved ticks, so it needs no tick of its own. A launch waits for it (<see cref="LaunchKit.Play"/>'s ready). With <c>onlyWith</c>, the
/// building has it only while that upgrade is fitted, and the upgrades' window draws its leaves when that upgrade is shown (the shared rule: an
/// upgrade is seen before it is paid for).
/// <para>Cost: nothing a tick; two meshes a frame while its building is drawn.</para>
/// </summary>
public class CompPhobosHatch : ThingComp, IPhobosUpgradePicture
{
    int openFrom = -99999, shutFrom = -99999;
    [Unsaved] Material? leaf;

    public CompProperties_PhobosHatch Props => (CompProperties_PhobosHatch)props;

    Material Leaf => leaf ??= MaterialPool.MatFrom(Props.leafTexPath, ShaderDatabase.Cutout);

    /// <summary>Whether the building has the hatch now.</summary>
    public bool Fitted => Props.onlyWith == null || parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Has(Props.onlyWith) == true;

    /// <summary>How open it is, from 0 shut to 1 open.</summary>
    public float Openness
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            float opening = Mathf.Clamp01((now - openFrom) / (float)Props.openTicks);
            if (now < shutFrom) return opening;
            return Mathf.Min(opening, 1f - Mathf.Clamp01((now - shutFrom) / (float)Props.openTicks));
        }
    }

    public bool IsOpen => !Fitted || Openness >= 1f;

    /// <summary>Opens it for a launch (or keeps it open), and shuts it a while after it has fully opened.</summary>
    public void OpenForLaunch()
    {
        if (!Fitted) return;
        int now = Find.TickManager.TicksGame;
        if (Openness <= 0f || now >= shutFrom)
        {
            openFrom = now - (int)(Openness * Props.openTicks);
            Props.moveSound?.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
        }
        // A later launch keeps it open its full while from now, never shutting sooner than an earlier launch asked (it shut on the first's time before).
        shutFrom = System.Math.Max(shutFrom, System.Math.Max(openFrom + Props.openTicks, now) + Props.staysOpenTicks);
        // FX13 (Framework 0.811.0, slice fx-s2): amber beacons turn from the doors' first move until a while after they have shut. The hatch has
        // no tick, so the beacons are held once for that whole span, and a later launch holds them again.
        int until = shutFrom + Props.openTicks + Effects.PhobosBuildingFxRulesDef.Rules.beaconAfterShutTicks;
        Effects.BuildingFx.Beacons(parent, BeaconKeys, until - now);
        if (Seen.Wants("framework.silo-beacons", parent)) Seen.Note("framework.silo-beacons", parent, null, parent.def.defName);
    }

    static readonly object[] BeaconKeys = Effects.BuildingFx.BeaconKeys();

    public override void PostDraw()
    {
        base.PostDraw();
        if (!Fitted) return;
        Vector3 centre = parent.DrawPos;
        centre.y += 0.03f;
        float out_ = Props.shutOffset + Props.slide * Openness;
        // The leaves slide across the picture's width, which turns with the building (Framework 0.753.1).
        float facing = Phobos.Framework.Buildings.BuildingFacing.Angle(parent);
        DrawLeaf(centre + Phobos.Framework.Buildings.BuildingFacing.Place(new Vector3(out_, 0f, 0f), facing), facing);
        DrawLeaf(centre + Phobos.Framework.Buildings.BuildingFacing.Place(new Vector3(-out_, 0f, 0f), facing), facing + 180f);
    }

    void DrawLeaf(Vector3 at, float angle) =>
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(Props.leafSize.x, 1f, Props.leafSize.y)), Leaf, 0);

    /// <summary>The leaves, shut, in the upgrades' window, when the view has the hatch's upgrade.</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Props.onlyWith != null && !view.Has(Props.onlyWith)) return false;
        Texture texture = Leaf.mainTexture;
        pieces.Add(new UpgradePiece(texture, new Vector2(Props.shutOffset, 0f), Props.leafSize, 0f, Color.white));
        pieces.Add(new UpgradePiece(texture, new Vector2(-Props.shutOffset, 0f), Props.leafSize, 180f, Color.white));
        return false;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref openFrom, "PhobosHatchOpenFrom", -99999);
        Scribe_Values.Look(ref shutFrom, "PhobosHatchShutFrom", -99999);
    }
}
