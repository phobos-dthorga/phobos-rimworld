using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// How a gantry crane is drawn (HM231, HM232, HM234): a carriage on each rail, the bridge between them, what hangs, and the winch over it. Every load hangs a little south of the
/// winch, so it can be seen, and stands a little larger while it is up. Its shadow lies on the ground beneath. Nothing here changes the game.
/// </summary>
public partial class CompPhobosGantryCrane
{
    /// <summary>How far from the seam the bridge stands while a ring hangs over it, so the ring is not hidden under the bridge.</summary>
    const float RingAside = 2.8f;
    /// <summary>How far south of the winch the hook hangs while it is up, bare and with a load.</summary>
    const float BareUp = 1.7f, LoadUp = 2.3f;
    private protected const float LampPeriod = 50f, LampSize = 0.35f;

    static readonly Color Cable = new(0.2f, 0.2f, 0.22f), Shade = new(0f, 0f, 0f, 0.16f), LampColour = new(1f, 0.6f, 0.05f, 0.9f);

    private protected Vector3 aim; // where on the map its hook goes down

    [Unsaved] Mesh? ringMesh;
    [Unsaved] int ringMeshOf = -1;

    static Material? shadow;
    private protected static Material Shadow => shadow ??= MaterialPool.MatFrom("Things/Skyfaller/SkyfallerShadowCircle", ShaderDatabase.Transparent, new Color(1f, 1f, 1f, 0.45f));

    /// <summary>What hangs from its hook, or null.</summary>
    private protected virtual Thing? Hanging => Load;
    private protected virtual float HangsUp(bool loaded) => loaded ? LoadUp : BareUp;

    private protected Vector3 HookAt(int now)
    {
        Vector3 up = At(along.At(now), across.At(now)) - new Vector3(0f, 0f, HangsUp(Hanging != null));
        return Vector3.Lerp(up, new Vector3(aim.x, 0f, aim.z), (float)hook.At(now));
    }

    public CellRect Covers
    {
        get
        {
            if (track.Length == 0) return CellRect.SingleCell(parent.Position);
            int now = Now;
            CellRect low = CellRect.CenteredOn(At(along.At(now), 0).ToIntVec3(), 5), high = CellRect.CenteredOn(At(along.At(now), track.Gauge).ToIntVec3(), 5);
            return low.Encapsulate(high);
        }
    }

    public void Emit(Map map, int ticks) { }

    private protected static void Plane(Vector3 at, float height, Vector2 size, float turned, Material material) =>
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(at.x, height, at.z), Quaternion.AngleAxis(turned, Vector3.up), new Vector3(size.x, 1f, size.y)), material, 0);

    private protected static void Picture(GraphicData picture, Vector3 at, float height, float turned, float grown = 1f) => Plane(at, height, picture.drawSize * grown, turned, picture.Graphic.MatSingle);

    private protected static void Rope(Vector3 a, Vector3 b, float height)
    {
        a.y = b.y = height;
        GenDraw.DrawLineBetween(a, b, SolidColorMaterials.SimpleSolidColorMaterial(Cable), 0.09f);
    }

    public void Draw(Map map)
    {
        if (!looked) LookAtRails(Now);
        if (track.Length > 0) DrawNow(Now);
    }

    private protected virtual void DrawNow(int now)
    {
        if (Props.bridge == null || Props.trolley == null || Props.carriage == null || Props.hook == null) return;
        float high = AltitudeLayer.Skyfaller.AltitudeFor(), turned = track.AlongX ? 90f : 0f, down = (float)hook.At(now);
        double place = along.At(now);
        Vector3 winch = At(place, across.At(now)), middle = At(place, track.Gauge / 2.0), low = At(place, 0), far = At(place, track.Gauge);
        Vector3 fall = new(0.5f, 0f, -0.7f), ropes = winch - new Vector3(0f, 0f, 0.9f);

        Plane(middle + fall, high, new Vector2(track.Gauge + 1f, 2.4f), turned, SolidColorMaterials.SimpleSolidColorMaterial(Shade));
        Picture(Props.carriage, low, high + 0.01f, turned);
        Picture(Props.carriage, far, high + 0.01f, turned);
        bool ring = RingHangs(now, high + 0.02f, ropes);
        Picture(Props.bridge, middle, high + 0.03f, turned);
        if (!ring)
        {
            Vector3 hangs = HookAt(now);
            if (Load is { } held)
            {
                float grown = 1f + 0.12f * (1f - down);
                Vector2 size = held.Graphic.drawSize;
                Plane(hangs + fall * (1f - down), high + 0.035f, size * 1.1f, 0f, Shadow);
                Plane(hangs, high + 0.04f, size * grown, 0f, held.Graphic.MatSingleFor(held));
                foreach (float side in Sides) Rope(ropes + new Vector3(side * 0.25f, 0f, 0f), hangs + new Vector3(side * size.x * 0.35f, 0f, size.y * 0.3f), high + 0.05f);
            }
            Vector3 block = Load == null ? hangs : hangs + new Vector3(0f, 0f, 0.35f);
            foreach (float side in Sides) Rope(ropes + new Vector3(side * 0.12f, 0f, 0f), block + new Vector3(side * 0.12f, 0f, 0.4f), high + 0.055f);
            Picture(Props.hook, block, high + 0.06f, 0f);
        }
        Picture(Props.trolley, winch, high + 0.07f, turned);
        if (Moving(now)) Lamps(low, far, now);
    }

    private protected static readonly float[] Sides = { -1f, 1f };

    /// <summary>An amber lamp at each end of each carriage, in turn, while anything of it moves.</summary>
    void Lamps(Vector3 low, Vector3 far, int now)
    {
        if (!BuildingFx.Shown) return;
        float reachOut = Props.carriage!.drawSize.y * 0.42f;
        Vector3 end = track.AlongX ? new Vector3(reachOut, 0f, 0f) : new Vector3(0f, 0f, reachOut);
        for (int i = 0; i < 2; i++)
        {
            if (!FxRule.LampLit(true, now, LampPeriod, i * 0.5, 0.4)) continue;
            foreach (Vector3 rail in new[] { low, far })
            {
                Lamp(i == 0 ? rail + end : rail - end, LampSize);
            }
        }
    }

    private protected static void Lamp(Vector3 at, float size)
    {
        PhobosGlow.DrawHalo(at, size * 3f, new Color(LampColour.r, LampColour.g, LampColour.b, LampColour.a * 0.45f));
        PhobosGlow.DrawCore(at, size, LampColour);
    }

    /// <summary>The next ring of a build it stands by, over its place and coming down as the builders' work on it goes on (slice dl-s5, DL30).</summary>
    bool RingHangs(int now, float height, Vector3 ropes)
    {
        if (standsBy is not { Spawned: true } build || step != Step.Idle || Moving(now) || !Bound(now) || !build.NextRing(StandByTicks, out ComingRing ring) || ring.Number != ringNumber) return false;
        if (ringMesh == null || ringMeshOf != ring.Number)
        {
            if (ringMesh != null) Object.Destroy(ringMesh);
            ringMesh = Cut(ring);
            ringMeshOf = ring.Number;
        }
        float lift = 1.1f * (1f - ring.Share);
        Vector3 at = ring.At + new Vector3(0f, 0f, lift);
        Quaternion turn = Quaternion.AngleAxis(ring.Turned, Vector3.up);
        Graphics.DrawMesh(ringMesh, Matrix4x4.TRS(new Vector3(at.x, height, at.z), turn, Vector3.one * (1f + 0.04f * (1f - ring.Share))), ring.Material, 0);
        bool wide = ring.Size.x > ring.Size.y;
        foreach (float side in Sides) Rope(ropes, at + turn * (wide ? new Vector3(side * ring.Size.x * 0.3f, 0f, 0f) : new Vector3(0f, 0f, side * ring.Size.y * 0.3f)), height + 0.03f);
        return true;
    }

    static Mesh Cut(ComingRing ring) => Cut(ring.Size, ring.Region);

    /// <summary>A flat piece of this size that shows a part of a picture.</summary>
    private protected static Mesh Cut(Vector2 size, Rect r)
    {
        float x = size.x / 2f, z = size.y / 2f;
        var mesh = new Mesh
        {
            name = "PhobosCraneRing",
            vertices = new[] { new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z) },
            uv = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (HasTrack && reach.Count > 0) GenDraw.DrawFieldEdges(reach);
    }
}
