using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>How a <see cref="KitGlobe.Loop"/> is drawn: three patterns told apart without their colours (Framework 0.922.0).</summary>
public enum KitLinePattern { Whole, Dashed, Dotted }

/// <summary>
/// The world map kit (GAT1 and GAT2 in docs/development/frameworks-to-gather-2026-12-06.md; the owner's card of 6 Dec 2026): one way to
/// draw on the globe (arcs, rings, lines from a home, blips, rough patches, labels and hover cards) and one way to go there (a click on a
/// mark selects it; any screen can ask to jump to a world object, a thing, a tile or a point). Part of the UI kit, kept apart as it is.
/// <para><b>How a mark is drawn</b>: a world component of yours calls <see cref="Mark"/> for each mark during its
/// <c>WorldComponentUpdate</c>, each frame the planet is shown; the kit draws the frame's marks, their labels and cards, and handles clicks
/// on them. Lines (<see cref="Arc"/>, <see cref="Ring"/>, <see cref="Line"/>) are drawn at once, from the same update.</para>
/// <para><b>Selecting</b>: a mark that stands for a real thing or world object selects that (<see cref="KitGlobeMark.Real"/>); any other
/// selects the kit's one selected-mark object (<see cref="WorldObject_PhobosKitMark"/>), which follows the mark by its key and shows its
/// inspect text and buttons in the game's own info pane. That object is never saved: its Def says so, and the game leaves such objects out
/// of a save.</para>
/// <para>Cost: nothing while the planet is not shown. While it is, what the callers mark (the kit keeps one list, cleared each frame),
/// one screen projection a mark a GUI event, and the selected object moved once a frame while selected.</para>
/// </summary>
public static class KitGlobe
{
    /// <summary>How far above the globe a line sits, in world units.</summary>
    public const float Lift = 0.06f;

    /// <summary>How long each straight piece of an arc is, in degrees of the globe (authored).</summary>
    public const float DegreesPerPiece = 1.5f;

    /// <summary>How many degrees of the circle each straight piece of a ring covers (authored).</summary>
    public const int RingStepDegrees = 5;

    /// <summary>The render queue the game draws its own world lines at; any lower and the planet is painted over them.</summary>
    public const int LineRenderQueue = 3590;

    /// <summary>
    /// How many labels shown always are drawn in one frame [A]: the lowest <see cref="KitGlobeMark.Order"/> first, so a busy sky does not drown the
    /// map. The rest show on hover.
    /// </summary>
    public const int AlwaysLabelLimit = 12;

    private static readonly Dictionary<Color, Material> lineMaterials = new();
    private static readonly List<KitGlobeMark> frame = new();
    private static int frameNumber = -1;
    private static Texture2D? softDot;

    /// <summary>A line material in this colour, for <see cref="Arc"/>, <see cref="Ring"/> and <see cref="Line"/>, made once per colour.</summary>
    public static Material LineMaterial(Color colour)
    {
        if (lineMaterials.TryGetValue(colour, out Material? material) && material != null) return material;
        return lineMaterials[colour] = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, colour, LineRenderQueue);
    }

    /// <summary>
    /// A line along the globe's surface between two points, in short straight pieces (moved here from the radio's WorldArcs), <paramref name="lift"/>
    /// above it.
    /// </summary>
    public static void Arc(Vector3 a, Vector3 b, Material material, float width, float lift = Lift)
    {
        float radius = a.magnitude + lift;
        float degrees = Vector3.Angle(a, b);
        int pieces = Mathf.Max(1, Mathf.CeilToInt(degrees / DegreesPerPiece));
        Vector3 previous = a.normalized * radius;
        for (int i = 1; i <= pieces; i++)
        {
            Vector3 point = Vector3.Slerp(a, b, i / (float)pieces).normalized * radius;
            GenDraw.DrawWorldLineBetween(previous, point, material, width);
            previous = point;
        }
    }

    /// <summary>A line along the globe from a home's tile to a point.</summary>
    public static void Line(PlanetTile from, Vector3 to, Material material, float width) =>
        Arc(Find.WorldGrid.GetTileCenter(from), to, material, width);

    /// <summary>
    /// A ring on the globe's surface round a point, <paramref name="degrees"/> of the globe across from it, in straight pieces (moved here from
    /// the radio's WorldArcs). The game's own ring floods every tile inside it each time its middle changes tile, which for an aircraft's reach is
    /// a hundred thousand tiles every few seconds.
    /// </summary>
    public static void Ring(Vector3 centre, float degrees, float globeRadius, Material material, float width)
    {
        Vector3 up = centre.normalized;
        Vector3 across = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 edge = Quaternion.AngleAxis(Mathf.Clamp(degrees, 0f, 90f), across) * up * (globeRadius + Lift);
        for (int at = 0; at < 360; at += RingStepDegrees)
        {
            Vector3 next = Quaternion.AngleAxis(RingStepDegrees, up) * edge;
            GenDraw.DrawWorldLineBetween(edge, next, material, width);
            edge = next;
        }
    }

    /// <summary>How many pieces a <see cref="Loop"/> is cut into (authored): both patterns come out even in it.</summary>
    public const int LoopPieces = 150;

    /// <summary>
    /// A closed line round a place whose distance differs with the way you look (Framework 0.922.0; an aircraft's reach where home is not where it
    /// stands, AR29 in docs/development/aircraft-attack-runs.md), in one of three patterns so several can be told apart without their colours.
    /// <paramref name="radiansAt"/> gives the distance for a bearing, both in radians, the bearing measured from the way to <paramref name="towards"/>;
    /// a piece whose distance is 0, or half way round the planet, is left out. Drawn at once, as <see cref="Ring"/> is.
    /// </summary>
    public static void Loop(Vector3 centre, Vector3 towards, System.Func<double, double> radiansAt, Material material, float width, KitLinePattern pattern)
    {
        (int length, int drawn) = pattern switch { KitLinePattern.Dashed => (5, 3), KitLinePattern.Dotted => (3, 1), _ => (1, 1) };
        double before = radiansAt(0);
        Vector3 edge = PointFrom(centre, towards, 0, before);
        for (int i = 0; i < LoopPieces; i++)
        {
            double bearing = 2 * System.Math.PI * (i + 1) / LoopPieces, distance = radiansAt(bearing);
            Vector3 next = PointFrom(centre, towards, bearing, distance);
            if (i % length < drawn && Drawn(before) && Drawn(distance)) GenDraw.DrawWorldLineBetween(edge, next, material, width);
            (edge, before) = (next, distance);
        }
    }

    static bool Drawn(double radians) => radians is > 0 and < System.Math.PI;

    /// <summary>The point so far from another over the ground (radians), on a bearing measured from the way to <paramref name="towards"/>, or from north
    /// when that is the same place; <see cref="Lift"/> above the globe.</summary>
    public static Vector3 PointFrom(Vector3 centre, Vector3 towards, double bearing, double radians)
    {
        Vector3 up = centre.normalized, across = Vector3.Cross(up, towards.normalized);
        if (across.sqrMagnitude < 1e-8f) across = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right);
        Vector3 there = Quaternion.AngleAxis((float)radians * Mathf.Rad2Deg, across.normalized) * up;
        return Quaternion.AngleAxis((float)bearing * Mathf.Rad2Deg, up) * there * (centre.magnitude + Lift);
    }

    /// <summary>
    /// One straight piece between two points (GAT3): for a line its caller has already cut into pieces, or one that runs straight through space,
    /// such as up to a satellite. Drawn at once, as <see cref="Arc"/> is.
    /// </summary>
    public static void Segment(Vector3 a, Vector3 b, Material material, float width) => GenDraw.DrawWorldLineBetween(a, b, material, width);

    /// <summary>
    /// Draws a line described once for both maps (<see cref="KitGlobeLine"/>, Framework 0.844.0; LC41 in docs/development/launch-control.md), at once, as
    /// <see cref="Arc"/> and the others are; <see cref="KitMap.Lines"/> draws the same on a flat map.
    /// </summary>
    public static void Draw(KitGlobeLine line)
    {
        Material material = LineMaterial(line.Colour);
        switch (line.Kind)
        {
            case KitLineKind.Arc: Arc(line.From, line.To, material, line.Width); break;
            case KitLineKind.Straight: Segment(line.From, line.To, material, line.Width); break;
            case KitLineKind.Ring: Ring(line.From, line.Degrees, line.From.magnitude, material, line.Width); break;
        }
    }

    /// <summary>
    /// The game's own ring of tiles round a tile, as its selection overlays draw (GAT3). It floods every tile inside it each time its middle moves
    /// to another tile, so it is for a place that stays put; a moving one takes <see cref="Ring"/>.
    /// </summary>
    public static void TileRing(PlanetTile centre, int radiusTiles) => GenDraw.DrawWorldRadiusRing(centre, radiusTiles);

    /// <summary>Where a point on the globe stands on the screen, in GUI coordinates, for a label or a box drawn beside it (GAT3).</summary>
    public static Vector2 ScreenAt(Vector3 point) => GenWorldUI.WorldToUIPosition(point);

    /// <summary>
    /// Hands the kit a mark to draw this frame, with its label, hover card and click. Call it from a world component's update while the planet
    /// is shown; marks given at any other time are dropped.
    /// </summary>
    public static void Mark(KitGlobeMark mark)
    {
        if (!WorldRendererUtility.WorldSelected) return;
        Begin();
        frame.Add(mark);
    }

    /// <summary>A brief flash on the globe (Framework 0.479.0; ACM8 in docs/development/aircraft-countermeasures.md).</summary>
    internal sealed class GlobeFlash
    {
        public System.Func<Vector3> At = null!;
        public Color Colour;
        public float Born, Seconds;
        public float Pixels;
    }

    private static readonly List<GlobeFlash> flashes = new();

    /// <summary>The most flashes kept at once; the oldest go first (authored).</summary>
    public const int MostFlashes = 32;

    /// <summary>
    /// A brief flash on the globe at a place that may move (a world object's <c>DrawPos</c>), fading over <paramref name="seconds"/> of real time
    /// (Framework 0.479.0; ACM8: an aircraft dispensing flares over the world map). Drawn only while the planet is shown; nothing is saved.
    /// </summary>
    public static void Flash(System.Func<Vector3> at, Color colour, float seconds = 1.2f, float pixels = 28f)
    {
        if (flashes.Count >= MostFlashes) flashes.RemoveAt(0);
        flashes.Add(new GlobeFlash { At = at, Colour = colour, Born = Time.realtimeSinceStartup, Seconds = Mathf.Max(0.1f, seconds), Pixels = pixels });
    }

    /// <summary>The flashes still burning; spent ones are dropped here.</summary>
    internal static List<GlobeFlash> Flashes()
    {
        float now = Time.realtimeSinceStartup;
        flashes.RemoveAll(f => now - f.Born >= f.Seconds);
        return flashes;
    }

    /// <summary>The marks handed over this frame.</summary>
    internal static List<KitGlobeMark> ThisFrame()
    {
        Begin();
        return frame;
    }

    private static void Begin()
    {
        if (Time.frameCount == frameNumber) return;
        frame.Clear();
        frameNumber = Time.frameCount;
    }

    /// <summary>The mark the kit's selected-mark object follows now, or null.</summary>
    public static KitGlobeMark? Selected => Find.World?.GetComponent<WorldComponent_PhobosKitGlobe>()?.SelectedMark;

    /// <summary>Whether the mark with this key is the one selected now.</summary>
    public static bool IsSelected(object key) => Selected is { } mark && Equals(mark.Key, key);

    /// <summary>
    /// Whether the camera stays with the selected mark (RMV13 in docs/development/radar-on-the-move.md): turned each frame to wherever it is now,
    /// until it is turned off or nothing is selected. Only the player's view: never saved.
    /// </summary>
    public static bool Following
    {
        get => Find.World?.GetComponent<WorldComponent_PhobosKitGlobe>()?.Following ?? false;
        set
        {
            if (Find.World?.GetComponent<WorldComponent_PhobosKitGlobe>() is { } globe) globe.Following = value;
        }
    }

    private static Texture2D? followIcon;

    /// <summary>A follow button's picture, drawn once: a sight's rings and cross.</summary>
    public static Texture2D FollowIcon => followIcon ??= MakeFollowIcon();

    private static Texture2D MakeFollowIcon()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "PhobosKitFollowIcon" };
        var pixels = new Color32[size * size];
        float centre = (size - 1) / 2f;
        var ink = new Color(0.85f, 0.9f, 0.85f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - centre, dy = y - centre, r = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = Mathf.Abs(r - 26f) < 2.2f || Mathf.Abs(r - 12f) < 2f;
                bool cross = (Mathf.Abs(dx) < 1.6f || Mathf.Abs(dy) < 1.6f) && r > 16f && r < 31f;
                bool dot = r < 4f;
                pixels[y * size + x] = ring || cross || dot ? ink : Color.clear;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>Shows the world map and turns the camera to a point on the globe.</summary>
    public static void JumpTo(Vector3 point)
    {
        CameraJumper.TryShowWorld();
        Find.WorldCameraDriver.JumpTo(point);
    }

    /// <summary>Shows the world map and turns the camera to a tile.</summary>
    public static void JumpTo(PlanetTile tile)
    {
        CameraJumper.TryShowWorld();
        Find.WorldCameraDriver.JumpTo(tile);
    }

    /// <summary>Goes to a thing, a cell, a world object or a tile, on whichever view holds it, as the game's letters do.</summary>
    public static void JumpTo(GlobalTargetInfo target) => CameraJumper.TryJump(target);

    /// <summary>
    /// Goes to a mark and selects it: its real thing or world object where it has one, otherwise the kit's selected-mark object, which then follows
    /// it. A mark with neither a real target nor a valid tile is only gone to.
    /// </summary>
    public static void Select(KitGlobeMark mark)
    {
        if (mark.Real.IsValid)
        {
            CameraJumper.TryJumpAndSelect(mark.Real);
            return;
        }
        JumpTo(mark.At);
        if (!mark.Tile.Valid || Find.World?.GetComponent<WorldComponent_PhobosKitGlobe>() is not { } globe) return;
        WorldObject_PhobosKitMark shown = globe.Show(mark);
        Find.WorldSelector.ClearSelection();
        Find.WorldSelector.Select(shown);
    }

    /// <summary>A soft white dot, drawn once, which a blip with no picture and a patch are drawn with, in their colour.</summary>
    public static Texture2D SoftDot => softDot ??= MakeSoftDot();

    private static Texture2D MakeSoftDot()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "PhobosKitSoftDot" };
        var pixels = new Color32[size * size];
        float centre = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre)) / centre;
                float alpha = r >= 1f ? 0f : Mathf.Clamp01(1.25f * (1f - r * r));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
