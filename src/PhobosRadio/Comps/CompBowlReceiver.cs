using Phobos.Framework.Buildings;
using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// What hangs over the bowl, drawn and moved (Radio 0.193.0): cables from its towers, the platform they hold, the arm that turns under it and the dome that slides along the arm to where the
/// bowl gathers what comes from the place it looks at. Places are cells from the building's middle, measured on its picture.
/// </summary>
public class CompProperties_BowlReceiver : CompProperties
{
    public string platform = "", arm = "", dome = "", cable = "", glow = "", ring = "";
    public float platformSize = 8.7f, domeSize = 3.6f, cableWidth = 0.22f, glowSize = 2.6f;
    public Vector2 armSize = new(2.34f, 16.4f);
    public List<Vector2> towers = new();
    public List<Vector2> lamps = new();
    /// <summary>How far the dome slides for each degree off straight up (its sine × this), in cells.</summary>
    public float slide = 10.85f;
    /// <summary>The lit part's radius, and how far its middle moves by the same sine, in cells.</summary>
    public float litRadius = 8f, litSlide = 6f;
    public float degreesPerTick = 0.05f;
    public Color glowColour = new(1f, 0.78f, 0.45f);

    public CompProperties_BowlReceiver() => compClass = typeof(CompBowlReceiver);
}

/// <summary>
/// Draws it. Cost: nine meshes a frame while the bowl is on screen, twelve more for its lamps by night; nothing while it is not.
/// </summary>
public class CompBowlReceiver : ThingComp
{
    const float Step = 0.006f;
    /// <summary>A cable holds the platform at its corners: up, then down to the right and left, as shares of its drawn size.</summary>
    static readonly Vector2[] corners = { new(0f, 0.416f), new(-0.356f, -0.232f), new(0.356f, -0.232f) };

    readonly TurningPart bearing = new(), down = new();
    Material? platform, arm, dome, cable, glow, ring;

    public CompProperties_BowlReceiver Props => (CompProperties_BowlReceiver)props;

    static Material Picture(ref Material? kept, string path) => kept ??= MaterialPool.MatFrom(path, ShaderDatabase.Cutout);

    public override void PostDraw()
    {
        base.PostDraw();
        (float at, float high) = parent.GetComp<CompTelescope>() is { } telescope ? telescope.Aim : (0f, 90f);
        // A receiver that has stopped stays where it is.
        bool moves = parent.GetComp<CompTelescope>() is { Stopped: null };
        at = moves ? bearing.Follow(parent, at, Props.degreesPerTick) : bearing.Rest(at);
        high = moves ? down.Follow(parent, high, Props.degreesPerTick) : down.Rest(high);
        Vector3 middle = parent.DrawPos;
        middle.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        // The towers, the platform they hold and the lamps are on the picture and turn with the building (Radio 0.507.1); the arm and dome follow the aim.
        float facing = BuildingFacing.Angle(parent);
        for (int i = 0; i < Props.towers.Count && i < corners.Length; i++) Cable(middle, Props.towers[i], corners[i] * Props.platformSize, facing);
        float sine = Mathf.Cos(high * Mathf.Deg2Rad);
        // What comes from one side is gathered on the other.
        Vector3 away = Quaternion.AngleAxis(at + 180f, Vector3.up) * Vector3.forward;
        Plane(middle, 1, Vector3.zero, new Vector2(Props.platformSize, Props.platformSize), facing, Picture(ref platform, Props.platform));
        Plane(middle, 2, Vector3.zero, Props.armSize, at, Picture(ref arm, Props.arm));
        Plane(middle, 3, away * (sine * Props.slide), new Vector2(Props.domeSize, Props.domeSize), at, Picture(ref dome, Props.dome));
        if (parent.Map.skyManager.CurSkyGlow < 0.45f && moves) Lamps(middle, facing);
    }

    void Lamps(Vector3 middle, float facing)
    {
        glow ??= MaterialPool.MatFrom(Props.glow, ShaderDatabase.MoteGlow, Props.glowColour);
        foreach (Vector2 lamp in Props.lamps) Plane(middle, 4, BuildingFacing.Place(new Vector3(lamp.x, 0f, lamp.y), facing), new Vector2(Props.glowSize, Props.glowSize), 0f, glow);
    }

    void Cable(Vector3 middle, Vector2 from, Vector2 to, float facing)
    {
        Vector3 start = BuildingFacing.Place(new Vector3(from.x, 0f, from.y), facing), end = BuildingFacing.Place(new Vector3(to.x, 0f, to.y), facing);
        Vector3 along = end - start;
        Plane(middle, 0, (start + end) / 2f, new Vector2(Props.cableWidth, along.magnitude), Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, Picture(ref cable, Props.cable));
    }

    static void Plane(Vector3 middle, int layer, Vector3 at, Vector2 size, float turned, Material picture)
    {
        Vector3 place = middle + at;
        place.y = middle.y + layer * Step;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(place, Quaternion.AngleAxis(turned, Vector3.up), new Vector3(size.x, 1f, size.y)), picture, 0);
    }

    /// <summary>While selected: which part of the bowl gathers now.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (parent.GetComp<CompTelescope>() is not { Stopped: null } telescope) return;
        ring ??= MaterialPool.MatFrom(Props.ring, ShaderDatabase.MetaOverlay, new Color(1f, 0.82f, 0.4f));
        (float at, float high) = telescope.Aim;
        Vector3 away = Quaternion.AngleAxis(at + 180f, Vector3.up) * Vector3.forward * (Mathf.Cos(high * Mathf.Deg2Rad) * Props.litSlide);
        Vector3 middle = parent.DrawPos;
        middle.y = AltitudeLayer.MetaOverlays.AltitudeFor();
        Plane(middle, 0, away, Vector2.one * (Props.litRadius * 2f), 0f, ring);
    }
}
