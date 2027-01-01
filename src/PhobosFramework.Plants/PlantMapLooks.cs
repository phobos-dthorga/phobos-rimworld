using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Draws what a plant shows on the map (Framework 0.432.0; docs/development/building-systems.md, BS11), from its <see cref="PlantMapSpec"/> and what its vessels and devices do now.
/// Looks only, and nothing is saved; how high its smoke stands is what others may see of it from far (<see cref="IPhobosPlume"/>, Framework 0.1021.0). Drawn with the building, and its smoke made by <see cref="MapComponent_PhobosFx"/>, so a machine nobody is
/// looking at costs nothing. Its boxes are measured on the picture facing north; on a building whose picture the game turns, every look turns with it
/// (before, a turned hydrogen cell's fan and gauges stayed where they sit facing north). Puffs are given in the building's own frame, which the effects
/// turn by its facing themselves.
/// </summary>
public sealed class PlantMapLooks : IFxSource, IPhobosPlume
{
    /// <summary>How far under the building's own picture a thing seen through its window lies, and how far over it and its upgrades' pieces the rest do, in this order.</summary>
    const float Behind = -0.02f, HeapOver = 0.012f, FrostOver = 0.036f, GlowOver = 0.038f, FanOver = 0.04f;
    /// <summary>Authored by eye: a glow's halo to its opening, its strength, how much a fire flickers, a fan's turns a minute at full work, and how many heights a heap is drawn at.</summary>
    const float Halo = 3.4f, HaloStrength = 0.75f, Flicker = 0.14f, FanTurns = 38f;
    const int HeapSteps = 24;
    static readonly Color EmptyGauge = new(0.09f, 0.1f, 0.11f), Blades = new(0.7f, 0.74f, 0.78f, 0.3f), Ice = new(0.9f, 0.97f, 1f, 0.8f);
    static readonly Color ColdSmoke = new(0.3f, 0.27f, 0.25f, 0.8f), HotSmoke = new(0.6f, 0.58f, 0.56f, 0.5f), Steam = new(0.95f, 0.97f, 1f, 0.5f);
    static readonly MaterialPropertyBlock block = new();
    static readonly int ColourId = Shader.PropertyToID("_Color");
    static readonly Dictionary<(MapLook, int), Mesh> heaps = new();

    readonly CompPhobosPlant comp;
    readonly PlantMapSpec spec;
    /// <summary>A pixel of the picture in cells, and where the picture's middle lies from the building's.</summary>
    readonly Vector2 pixel;
    /// <summary>How far each end lies nearer the middle than on the picture the boxes are measured on, cells (Framework 0.1050.0).</summary>
    readonly float shorter;
    readonly Vector3 off;
    readonly GraphicData drawn;
    readonly TurningPart?[] fans;

    public PlantMapLooks(CompPhobosPlant comp, PlantMapSpec spec)
    {
        this.comp = comp;
        this.spec = spec;
        drawn = comp.parent.def.graphicData;
        float across = spec.wholeCells > 0 ? (float)spec.wholeCells : drawn.drawSize.x;
        shorter = (across - drawn.drawSize.x) / 2f;
        pixel = new Vector2(across / (float)spec.width, drawn.drawSize.y / (float)spec.height);
        off = drawn.drawOffset;
        fans = spec.looks.Select(look => look.kind == MapLookKind.Fan ? new TurningPart() : null).ToArray();
    }

    /// <summary>Whether any of it is made of puffs.</summary>
    public bool Puffs => spec.looks.Any(Puffing);
    static bool Puffing(MapLook look) => look.kind is MapLookKind.Smoke or MapLookKind.Steam;

    /// <summary>Whether others may see it from far at some time: its smoke, its steam or its fire.</summary>
    public bool SeenFromFar => spec.looks.Any(static look => Puffing(look) || look.kind == MapLookKind.Glow);

    // ---- Its smoke and a stack (Framework 0.1046.0, HM413) ----

    /// <summary>The stack its smoke goes up now, set by <see cref="MapComponent_PhobosStacks"/>; null for its own flue.</summary>
    internal CompPhobosStack? Stack;
    internal ThingWithComps Unit => comp.parent;
    internal string PlainName => comp.PlainName;
    /// <summary>Whether anything on it smokes at some time, so that a stack may serve it.</summary>
    internal bool Smokes => spec.looks.Exists(static look => look.kind == MapLookKind.Smoke);
    internal bool Smoky => spec.smoky;
    internal double SmokePuffs => comp.Run is { } run ? spec.SmokePuffs(run, Fitted) : 0;
    /// <summary>The share of its smoke that comes down near by, against letting it go at its own flue.</summary>
    internal double GroundShare => Stack == null ? 1 : StackRule.GroundShare(TallThings.Of(comp.parent), Stack.Metres);

    Thing IPhobosPlume.Works => comp.parent;
    bool IPhobosPlume.Shines => comp.Shines;
    IEnumerable<Thing> IPhobosPlume.Whole => WorksSheet.Members(comp).Select(static member => member.parent);

    double IPhobosPlume.RiseMetres
    {
        get
        {
            if (comp.Run is not { } run) return 0;
            double most = 0;
            foreach (MapLook look in spec.looks)
            {
                if (!Puffing(look) || !Fitted(look)) continue;
                double rise = look.Rise(run);
                // Out of a stack it starts from the stack's top, and a washed plume stands half as high.
                if (Stack != null && look.kind == MapLookKind.Smoke) rise = StackRule.Rise(TallThings.Of(comp.parent), Stack.Metres, rise * (Stack.Passes < 1 ? 0.5 : 1));
                most = Math.Max(most, rise);
            }
            return most;
        }
    }

    bool Fitted(MapLook look) => (look.with == "" || comp.Fitted(look.with)) && (look.without == "" || !comp.Fitted(look.without));

    public void Draw(PlantRun run)
    {
        for (int i = 0; i < spec.looks.Count; i++)
        {
            MapLook look = spec.looks[i];
            if (Puffing(look) || !Fitted(look)) continue;
            float shown = (float)look.Shown(run);
            switch (look.kind)
            {
                case MapLookKind.Gauge:
                    Gauge(look, shown, run.VesselOf(look.vessel));
                    break;
                case MapLookKind.Heap when shown > 0.004f:
                    Heap(look, shown);
                    break;
                case MapLookKind.Frost when shown > 0f:
                    Plane(PlantPictures.Of(ScenePicture.Frost), Middle(look.box, FrostOver), Size(look.box), Angle, Faded(Ice, shown));
                    break;
                case MapLookKind.Glow when shown > 0f:
                    Glow(look, shown, look.Cold ? Own(look) : PlantScene.HotColour(run.VesselOf(look.vessel).Kelvin), i);
                    break;
                case MapLookKind.Fan:
                    float turn = shown > 0f ? fans[i]!.Spin(comp.parent, 0f, FanTurns * (0.3f + 0.7f * shown)) : fans[i]!.Rest(0f);
                    Plane(PlantPictures.Of(ScenePicture.Wheel), Middle(look.box, FanOver), Size(look.box), turn + Angle, Blades);
                    break;
            }
        }
    }

    public void Emit(Map map, int ticks)
    {
        if (comp.Run is not { } run || MapComponent_PhobosFx.For(map) is not { } fx) return;
        foreach (MapLook look in spec.looks)
        {
            if (!Puffing(look) || !Fitted(look)) continue;
            double shown = look.Shown(run);
            // A works' smoke and steam are signs of work: thinned at Light, none at Off (Framework 0.806.0, slice fx-s6).
            CompPhobosStack? stack = look.kind == MapLookKind.Smoke ? Stack : null;
            int count = shown <= 0 ? 0 : FxRule.Count(look.puffs * (stack?.Passes ?? 1) * (0.35 + 0.65 * shown) * BuildingFx.Share(FxRank.Work), ticks, Rand.Value);
            if (count == 0) continue;
            Vector3 at = off + Local(look.box, 0f);
            FxEmission puff = FxEmission.Of(FleckDefOf.Smoke, 0f, Size(look.box).x * (look.kind == MapLookKind.Smoke ? 2.6f : 1.9f));
            puff.colour = look.kind == MapLookKind.Steam ? Steam : Color.Lerp(ColdSmoke, HotSmoke, look.vessel == "" ? 1f : (float)PlantScene.Glow(run.VesselOf(look.vessel).Kelvin) * 1.6f);
            puff.forward = at.z;
            puff.right = at.x;
            puff.spread = Size(look.box).x * 0.2f;
            puff.speed = 0.35f;
            puff.drift = true;
            puff.rank = FxRank.Work;
            if (stack != null)
            {
                // It leaves by the stack, at the top of the stack's picture, which never turns.
                Vector3 mouth = stack.Mouth;
                puff.forward = mouth.z;
                puff.right = mouth.x;
                puff.scale = stack.Props.mouth * 2.6f;
                puff.spread = stack.Props.mouth * 0.2f;
            }
            for (int i = 0; i < count; i++) fx.Make(stack?.parent ?? comp.parent, puff);
        }
    }

    void Gauge(MapLook look, float full, ProcessVessel vessel)
    {
        Vector3 at = Middle(look.box, Behind);
        Vector2 size = Size(look.box);
        Quaternion turned = Turned;
        Bar(at, size, turned, EmptyGauge);
        if (full <= 0f || GaugeColour(look, vessel) is not { } colour) return;
        Bar(at + turned * new Vector3((full - 1f) * size.x / 2f, 0.005f, 0f), new Vector2(size.x * full, size.y), turned, colour);
    }

    /// <summary>
    /// A gauge's colour: the good of our pipes its vessel holds; else the look's own (Framework 0.744.0); else that of the substance it holds most of, as lime in a
    /// silo. None for an empty vessel.
    /// </summary>
    Color? GaugeColour(MapLook look, ProcessVessel vessel)
    {
        if (PhobosPipedDef.AnyOf(vessel) is { } good) return good.colour;
        if (look.colour != "") return ParseHelper.FromString<Color>(look.colour);
        int most = -1;
        for (int i = 0; i < vessel.Moles.Length; i++)
        {
            if (vessel.Moles[i] > PipeNetRule.Dregs && (most < 0 || vessel.Moles[i] > vessel.Moles[most])) most = i;
        }
        return most < 0 ? null : DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(vessel.Substances[most].Key)?.colour;
    }

    static void Bar(Vector3 at, Vector2 size, Quaternion turned, Color colour) =>
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, turned, new Vector3(size.x, 1f, size.y)), SolidColorMaterials.SimpleSolidColorMaterial(colour), 0);

    /// <summary>The heat itself in the opening, seen by day too, and its light on what is round it, over the night's darkness.</summary>
    void Glow(MapLook look, float glow, SceneColour hot, int seed)
    {
        float flicker = 1f - Flicker * Mathf.PerlinNoise(Find.TickManager.TicksGame * 0.035f, comp.parent.thingIDNumber % 997 + seed * 7.3f);
        float strength = Mathf.Sqrt(glow) * flicker;
        Vector2 size = Size(look.box);
        Plane(PlantPictures.Of(ScenePicture.GlowRound), Middle(look.box, GlowOver), size, Angle, Colour(hot, strength));
        PhobosGlow.Draw(Middle(look.box, 0f), Mathf.Sqrt(size.x * size.y) * Halo, Colour(hot, strength * HaloStrength));
    }

    /// <summary>The heap as high as the vessel is full, with its own rough top: the picture's upper part, set down on the floor of its box.</summary>
    void Heap(MapLook look, float full)
    {
        int step = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(full) * HeapSteps), 1, HeapSteps);
        if (!heaps.TryGetValue((look, step), out Mesh? mesh)) heaps[(look, step)] = mesh = HeapMesh(look.box, (float)step / HeapSteps);
        block.SetColor(ColourId, Color.white);
        Vector2 size = Size(look.box);
        Graphics.DrawMesh(mesh, Matrix4x4.TRS(Middle(look.box, HeapOver), Turned, new Vector3(size.x, 1f, size.y)), MaterialPool.MatFrom(look.picture, ShaderDatabase.Transparent), 0, null, 0, block);
    }

    /// <summary>A flat piece of a box a cell across, as high as the share, with that much of the top of the box's part of the picture on it.</summary>
    Mesh HeapMesh(ViewBox box, float share)
    {
        float left = (float)(box.x / spec.width), right = (float)((box.x + box.w) / spec.width);
        float top = 1f - (float)(box.y / spec.height), foot = 1f - (float)((box.y + box.h * share) / spec.height), high = share - 0.5f;
        var mesh = new Mesh { name = "PhobosPlantHeap" };
        mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, high), new Vector3(0.5f, 0f, high), new Vector3(0.5f, 0f, -0.5f) };
        mesh.uv = new[] { new Vector2(left, foot), new Vector2(left, top), new Vector2(right, top), new Vector2(right, foot) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static void Plane(Texture2D picture, Vector3 at, Vector2 size, float turn, Color colour)
    {
        block.SetColor(ColourId, colour);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(size.x, 1f, size.y)), MaterialPool.MatFrom(picture, ShaderDatabase.Transparent, Color.white), 0, null, 0, block);
    }

    static Color Colour(SceneColour own, float alpha) => new((float)own.R, (float)own.G, (float)own.B, Mathf.Clamp01(alpha));
    static SceneColour Own(MapLook look)
    {
        Color own = ParseHelper.FromString<Color>(look.colour);
        return new SceneColour(own.r, own.g, own.b);
    }
    static Color Faded(Color own, float by) => new(own.r, own.g, own.b, own.a * by);

    Vector2 Size(ViewBox box) => new((float)box.w * pixel.x, (float)box.h * pixel.y);

    /// <summary>How far the building's picture is turned, in degrees: its facing where the game turns its picture, else none.</summary>
    float Angle => Phobos.Framework.Buildings.BuildingFacing.Angle(comp.parent);
    Quaternion Turned => Quaternion.AngleAxis(Angle, Vector3.up);

    /// <summary>Where the middle of a box of the picture lies from the picture's middle, on the picture facing north.</summary>
    Vector3 Local(ViewBox box, float above)
    {
        float along = (float)(box.x + box.w / 2 - spec.width / 2) * pixel.x;
        return new Vector3(along - Mathf.Sign(along) * shorter, above, (float)(spec.height / 2 - box.y - box.h / 2) * pixel.y);
    }

    /// <summary>Where the middle of a box of the picture lies on the map, turned with the picture and offset as the game offsets it for that facing.</summary>
    Vector3 Middle(ViewBox box, float above) => comp.parent.DrawPos + drawn.DrawOffsetForRot(comp.parent.Rotation) + Turned * Local(box, above);
}

/// <summary>
/// The light a plant sheds while it glows (Framework 0.433.0): the game's own glower, lit by the plant's heat. The game's own would go out with the building's power or
/// its switch, and a fire does not.
/// </summary>
public class CompPhobosPlantGlower : CompGlower
{
    protected override bool ShouldBeLitNow => parent.Spawned && parent.GetComp<CompPhobosPlant>() is { Shines: true };
}
