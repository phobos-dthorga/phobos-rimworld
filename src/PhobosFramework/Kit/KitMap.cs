using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A flat map of part of the planet, in a rectangle of any window (the mail's map since Radio 0.184.0, moved by hand since 0.218.0; in the UI kit since
/// Framework 0.844.0, LC40 and LC41 in docs/development/launch-control.md). Laid round a middle by default, or as a strip of the whole planet
/// (<see cref="FlatMapLayout.Strip"/>, Framework 0.847.0: launch control's).
/// <para>The player moves it: a click on empty ground brings that to the middle, a drag pulls it along, and the wheel or the buttons under it bring it
/// closer or take it further off. It then stays there until <b>Fit</b>.</para>
/// <para><b>How to use it</b>: make one when your window opens, <see cref="Show"/> it the tiles it must hold, <see cref="Draw"/> it with your marks over
/// it, and <see cref="Free"/> it when the window shuts. <see cref="Lines"/> and <see cref="Marks"/> draw what the globe takes
/// (<see cref="KitGlobeLine"/>, <see cref="KitGlobeMark"/>); <see cref="At"/> and <see cref="Towards(PlanetTile, Rect)"/> say where a tile is, for marks
/// of your own.</para>
/// <para>Cost: the ground's (<see cref="KitMapPicture"/>), and what is drawn over it: an arc is a stroke for each <see cref="KitGlobe.DegreesPerPiece"/>
/// degrees, a ring 72 at most. Nothing while it is not drawn.</para>
/// </summary>
public sealed class KitMap
{
    /// <summary>The strip under the map, with the caller's legend and the buttons.</summary>
    public const float FootHigh = 26f;
    /// <summary>How far the mouse goes, held down, before it is a drag and no longer a click (authored): twice the game's own, so that an unsteady hand can still click.</summary>
    const float DragStart = 9f;
    /// <summary>How many times closer a step of the wheel brings it, and a press of a button (authored).</summary>
    const double WheelStep = 1.25, ButtonStep = 1.6;
    /// <summary>How far round a mark the mouse still counts as over it, in pixels, as on the globe.</summary>
    const float HoverMargin = 4f;

    static readonly Color Edge = new(0.28f, 0.33f, 0.38f), Empty = new(0.035f, 0.047f, 0.063f), Shade = new(0f, 0f, 0f, 0.72f);

    readonly KitMapPicture picture;
    readonly List<KitGlobeMark> labelled = new();
    /// <summary>Where on the map the mouse was pressed, and where on the screen it was pressed and last seen, while it is held down.</summary>
    Vector2? pressed;
    Vector2 pressedAt, lastAt;
    bool dragging;

    /// <param name="aspect">How much wider than high the map is, without its foot (<see cref="FootHigh"/>).</param>
    /// <param name="width">How wide its ground is painted, in pixels: a small map needs fewer.</param>
    /// <param name="layout">How it lays the planet flat (<see cref="FlatMapLayout"/>).</param>
    public KitMap(float aspect, int width = KitMapPicture.FullWidth, FlatMapLayout layout = FlatMapLayout.Round) => picture = new KitMapPicture(aspect, width, layout);

    /// <summary>What the Fit button's tooltip says, where it should name what the map holds; the kit's own words with none.</summary>
    public string? FitTip { get; set; }

    /// <summary>Told each time its ground is painted.</summary>
    public Action<KitMapPainted>? Painted
    {
        get => picture.Painted;
        set => picture.Painted = value;
    }

    /// <summary>Whether the player has moved it, and it has not been fitted since.</summary>
    public bool ByHand => picture.ByHand;

    /// <summary>Lets its pictures go: call it once the window is shut.</summary>
    public void Free() => picture.Free();

    /// <summary>Settles the stretch of the planet it shows: every one of these tiles, until the player moves it.</summary>
    public void Show(IEnumerable<PlanetTile> tiles) => picture.Show(tiles.ToList());

    /// <summary>Your own colours for the ground (<see cref="KitMapPicture.Colours"/>), or none for the biomes'.</summary>
    public void Colours(Func<PlanetTile, Color?>? ofTile, int version = 0) => picture.Colours(ofTile, version);

    /// <summary>Back to the tiles it was shown.</summary>
    public void Fit() => picture.Fit();

    /// <summary>Where a tile is in the map's rectangle, or null when it is not seen.</summary>
    public Vector2? At(PlanetTile place, Rect inside) => picture.At(place, inside);

    /// <summary>The same for a place outside what is seen as well: where a line to it goes.</summary>
    public Vector2? Towards(PlanetTile place, Rect inside) => picture.Towards(place, inside);

    /// <summary>The same for any point on the globe.</summary>
    public Vector2? Towards(Vector3 point, Rect inside) => picture.Towards(KitGlobeLine.DirectionOf(point), inside);

    /// <summary>
    /// Draws it all, with its strip along the bottom of <paramref name="whole"/>. Where the player has clicked on open ground, in the map's own
    /// rectangle, or null.
    /// </summary>
    /// <param name="over">Draws your marks over the ground, in a group of the map's own: given the map's rectangle, and where the player has clicked, if
    /// they have. It says whether a mark took the click; open ground clicked is brought to the middle.</param>
    /// <param name="legend">Draws at the left of the strip, under the map.</param>
    public Vector2? Draw(Rect whole, Func<Rect, Vector2?, bool>? over = null, Action<Rect>? legend = null)
    {
        var rect = new Rect(whole.x, whole.y, whole.width, whole.height - FootHigh);
        Widgets.DrawBoxSolid(whole, Empty);
        var inside = new Rect(0f, 0f, rect.width, rect.height);
        Vector2? click;
        Widgets.BeginGroup(rect);
        try
        {
            click = Moved(inside);
            picture.Draw(inside);
            if (over != null && over(inside, click)) click = null;
            if (click is { } ground) picture.Centre(ground.x / inside.width, ground.y / inside.height);
            if (picture.Slow is { } done) KitSlowBox.Draw(inside, done);
        }
        finally
        {
            Widgets.EndGroup();
        }
        Foot(new Rect(rect.x, rect.yMax, rect.width, FootHigh), legend);
        GUI.color = Edge;
        Widgets.DrawBox(whole);
        GUI.color = Color.white;
        return click;
    }

    /// <summary>The tile seen at a place in the map's rectangle, or invalid off the planet's edge (Framework 0.852.0): for a click that picks a place and no
    /// mark. A walk over the tiles between: for a click, never a frame.</summary>
    public PlanetTile TileAt(Vector2 at, Rect inside) => picture.TileAt((at.x - inside.x) / inside.width, (at.y - inside.y) / inside.height);

    // ---- Moving it ----

    /// <summary>The wheel, and the mouse held down. Where the player has clicked, as the button is let go without a drag; or null.</summary>
    Vector2? Moved(Rect inside)
    {
        Event now = Event.current;
        if (now.type == EventType.ScrollWheel && Mouse.IsOver(inside))
        {
            if (now.delta.y != 0f) picture.Closer(now.delta.y < 0f ? WheelStep : 1.0 / WheelStep, now.mousePosition.x / inside.width, now.mousePosition.y / inside.height);
            now.Use();
            return null;
        }
        if (now.type == EventType.MouseDown && now.button == 0 && Mouse.IsOver(inside))
        {
            // Taken here, or the window would be dragged along instead.
            pressed = now.mousePosition;
            pressedAt = lastAt = Verse.UI.MousePositionOnUIInverted;
            dragging = false;
            now.Use();
            return null;
        }
        if (pressed is not { } down) return null;
        // Read from the mouse itself, as the game's own drags are: it may be let go outside the window.
        Vector2 at = Verse.UI.MousePositionOnUIInverted;
        if (!dragging && (at - pressedAt).magnitude > DragStart)
        {
            dragging = true;
            lastAt = pressedAt;
        }
        if (dragging && at != lastAt)
        {
            picture.Drag((at.x - lastAt.x) / inside.width, (at.y - lastAt.y) / inside.height);
            lastAt = at;
        }
        if (Input.GetMouseButton(0)) return null;
        pressed = null;
        return dragging ? null : down;
    }

    void Foot(Rect foot, Action<Rect>? legend)
    {
        Widgets.DrawBoxSolid(foot, Shade);
        legend?.Invoke(foot);
        float x = foot.xMax;
        bool Button(string label, string tip, float wide, bool lit = false)
        {
            x -= wide + 4f;
            return KitRows.Toggle(new Rect(x, foot.y + 2f, wide, foot.height - 4f), label, lit, tip);
        }
        if (Button("PhobosKit_MapFit".Translate().Resolve(), FitTip ?? "PhobosKit_MapFitTip".Translate().Resolve(), 60f, lit: !picture.ByHand)) picture.Fit();
        if (Button("PhobosKit_MapCloser".Translate().Resolve(), "PhobosKit_MapCloserTip".Translate().Resolve(), 40f)) picture.Closer(ButtonStep, 0.5, 0.5);
        if (Button("PhobosKit_MapFurther".Translate().Resolve(), "PhobosKit_MapFurtherTip".Translate().Resolve(), 40f)) picture.Closer(1.0 / ButtonStep, 0.5, 0.5);
    }

    // ---- What the globe takes, on the flat map ----

    /// <summary>Whether a stroke lies wholly to one side of what is seen: moved by hand, the map may show only the middle of a line.</summary>
    public static bool Off(Vector2 from, Vector2 to, Rect inside) =>
        Mathf.Max(from.x, to.x) < inside.x || Mathf.Min(from.x, to.x) > inside.xMax || Mathf.Max(from.y, to.y) < inside.y || Mathf.Min(from.y, to.y) > inside.yMax;

    /// <summary>Draws the lines the globe would show (<see cref="KitGlobe.Draw(KitGlobeLine)"/>); call it from <see cref="Draw"/>'s <c>over</c>.</summary>
    public void Lines(IEnumerable<KitGlobeLine> lines, Rect inside)
    {
        if (Event.current.type != EventType.Repaint) return;
        foreach (KitGlobeLine line in lines)
        {
            Globe3 from = KitGlobeLine.DirectionOf(line.From);
            float wide = Mathf.Max(1f, line.Width * KitGlobeLine.PixelsPerWidth);
            if (line.Kind == KitLineKind.Straight)
            {
                Stroke(from, KitGlobeLine.DirectionOf(line.To), inside, line.Colour, wide);
                continue;
            }
            List<Globe3> points = line.Kind == KitLineKind.Ring
                ? GlobePathRule.Ring(from, line.Degrees, KitGlobe.RingStepDegrees)
                : GlobePathRule.Arc(from, KitGlobeLine.DirectionOf(line.To), KitGlobe.DegreesPerPiece);
            for (int i = 1; i < points.Count; i++)
                if (picture.Whole(points[i - 1], points[i])) Stroke(points[i - 1], points[i], inside, line.Colour, wide);
        }
    }

    void Stroke(Globe3 from, Globe3 to, Rect inside, Color colour, float wide)
    {
        if (picture.Towards(from, inside) is { } a && picture.Towards(to, inside) is { } b && !Off(a, b, inside)) Widgets.DrawLine(a, b, colour, wide);
    }

    /// <summary>
    /// Draws the marks the globe would show, with their labels by the globe's own rules and their hover cards; call it from <see cref="Draw"/>'s
    /// <c>over</c>. The mark the player has clicked, or null: <see cref="KitGlobe.Select"/> goes to it on the globe, if that is what a click should do.
    /// </summary>
    /// <param name="click">Where the player has clicked, as <c>over</c> was told.</param>
    public KitGlobeMark? Marks(IReadOnlyList<KitGlobeMark> marks, Rect inside, Vector2? click)
    {
        bool repaint = Event.current.type == EventType.Repaint;
        if (!repaint && click == null) return null;
        if (repaint) ChooseLabels(marks);
        WorldObject? home = Find.WorldSelector.FirstSelectedObject;
        KitGlobeMark? clicked = null;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            foreach (KitGlobeMark mark in marks)
            {
                // A mark's point is the truth on the globe; a mark given only a tile stands in its middle.
                if ((mark.At != Vector3.zero ? Towards(mark.At, inside) : picture.Towards(mark.Tile, inside)) is not { } at) continue;
                float size = mark.Shape == KitMarkShape.Patch ? Mathf.Max(WorldComponent_PhobosKitGlobe.LeastPatchPixels, picture.TileWidth(inside) * mark.Tiles) : mark.Size;
                var area = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
                if (!area.Overlaps(inside)) continue;
                Rect near = area.ExpandedBy(HoverMargin);
                if (click is { } point && near.Contains(point)) clicked ??= mark;
                if (!repaint) continue;
                WorldComponent_PhobosKitGlobe.Draw(mark, area);
                bool over = Mouse.IsOver(near);
                bool label = over || labelled.Contains(mark) || mark.LabelShow == KitLabelShow.ForSelectedHome && mark.Home != null && mark.Home == home || KitGlobe.IsSelected(mark.Key);
                if (label && mark.LabelShow != KitLabelShow.Never && !mark.Label.NullOrEmpty()) WorldComponent_PhobosKitGlobe.Label(mark.Label!, area, at, inside.xMax);
                if (over && mark.Hover != null) TooltipHandler.TipRegion(near, new TipSignal(mark.Hover, mark.Key.GetHashCode()));
            }
        }
        return clicked;
    }

    /// <summary>Which marks shown always get their label: the lowest order first, up to the kit's limit, as on the globe.</summary>
    void ChooseLabels(IReadOnlyList<KitGlobeMark> marks)
    {
        labelled.Clear();
        foreach (KitGlobeMark mark in marks)
            if (mark.LabelShow == KitLabelShow.Always) labelled.Add(mark);
        if (labelled.Count <= KitGlobe.AlwaysLabelLimit) return;
        labelled.Sort((a, b) => a.Order.CompareTo(b.Order));
        labelled.RemoveRange(KitGlobe.AlwaysLabelLimit, labelled.Count - KitGlobe.AlwaysLabelLimit);
    }
}
