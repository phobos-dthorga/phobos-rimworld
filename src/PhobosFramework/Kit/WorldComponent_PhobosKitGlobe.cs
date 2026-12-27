using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The world map kit's drawing and clicks (GAT1, GAT2): the frame's marks, their labels and hover cards, a click on one, and the one
/// selected-mark object, which follows its mark while selected and goes once nothing selects it. Holds nothing that is saved.
/// <para>Cost: nothing while the planet is not shown or nothing is marked. Otherwise one screen projection a mark a GUI event, the labels
/// shown always sorted once a frame, and the selected object's mark looked up once a frame.</para>
/// </summary>
public class WorldComponent_PhobosKitGlobe : WorldComponent
{
    private const float LabelGap = 2f, HoverMargin = 4f, PatchAlpha = 0.45f;
    internal const float LeastPatchPixels = 10f;

    private WorldObject_PhobosKitMark? shown;
    private readonly List<KitGlobeMark> always = new();
    private readonly HashSet<KitGlobeMark> labelled = new();
    private int labelledFrame = -1;

    public WorldComponent_PhobosKitGlobe(World world) : base(world) { }

    /// <summary>Whether the camera stays with the selected mark (<see cref="KitGlobe.Following"/>).</summary>
    public bool Following;

    /// <summary>The mark the selected-mark object follows, while it is selected.</summary>
    public KitGlobeMark? SelectedMark => shown is { Destroyed: false } ? shown.Mark : null;

    /// <summary>The selected-mark object, made and placed for this mark if it is not on the globe yet.</summary>
    internal WorldObject_PhobosKitMark Show(KitGlobeMark mark)
    {
        if (shown == null || shown.Destroyed || !Find.WorldObjects.Contains(shown))
        {
            shown = (WorldObject_PhobosKitMark)WorldObjectMaker.MakeWorldObject(KitDefOf.PhobosKitSelectedMark);
            shown.Follow(mark);
            Find.WorldObjects.Add(shown);
        }
        else shown.Follow(mark);
        return shown;
    }

    public override void WorldComponentUpdate()
    {
        if (shown == null)
        {
            Following = false;
            return;
        }
        if (shown.Destroyed || !Find.WorldSelector.IsSelected(shown))
        {
            // Nothing selects it any more: it goes, so the globe never holds a mark nobody is looking at.
            if (!shown.Destroyed && Find.WorldObjects.Contains(shown)) Find.WorldObjects.Remove(shown);
            shown = null;
            Following = false;
            return;
        }
        if (Following && WorldRendererUtility.WorldSelected) Find.WorldCameraDriver.JumpTo(shown.DrawPos);
        // It follows its mark by key; a mark not handed over this frame (the planet not shown, or the thing lost) keeps where it was last.
        object? key = shown.Mark?.Key;
        if (key == null) return;
        foreach (KitGlobeMark mark in KitGlobe.ThisFrame())
            if (Equals(mark.Key, key)) { shown.Follow(mark); break; }
    }

    public override void WorldComponentOnGUI()
    {
        if (!WorldRendererUtility.WorldSelected) return;
        if (Event.current.type == EventType.Repaint) DrawFlashes();
        List<KitGlobeMark> marks = KitGlobe.ThisFrame();
        if (marks.Count == 0) return;
        Event current = Event.current;
        bool repaint = current.type == EventType.Repaint;
        bool click = current.type == EventType.MouseDown && current.button == 0;
        if (!repaint && !click) return;
        Vector2 mouse = current.mousePosition;
        if (repaint) ChooseLabels(marks);
        WorldObject? selectedHome = Find.WorldSelector.FirstSelectedObject;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            foreach (KitGlobeMark mark in marks)
            {
                if (WorldRendererUtility.HiddenBehindTerrainNow(mark.At)) continue;
                Vector2 at = GenWorldUI.WorldToUIPosition(mark.At);
                Rect area = AreaOf(mark, at);
                bool over = area.ExpandedBy(HoverMargin).Contains(mouse);
                if (click)
                {
                    if (!over || mark.ReadOnly || Find.WindowStack.GetWindowAt(mouse) != null) continue;
                    KitGlobe.Select(mark);
                    current.Use();
                    return;
                }
                Draw(mark, area);
                bool label = over || labelled.Contains(mark) || mark.LabelShow == KitLabelShow.ForSelectedHome && mark.Home != null && mark.Home == selectedHome
                    || KitGlobe.IsSelected(mark.Key);
                if (label && mark.LabelShow != KitLabelShow.Never && !mark.Label.NullOrEmpty()) Label(mark.Label!, area, at);
                if (over && mark.Hover != null) TooltipHandler.TipRegion(area, new TipSignal(mark.Hover, mark.Key.GetHashCode()));
            }
        }
    }

    /// <summary>The kit's flashes (<see cref="KitGlobe.Flash"/>): a soft dot that swells a little and fades.</summary>
    private static void DrawFlashes()
    {
        List<KitGlobe.GlobeFlash> flashes = KitGlobe.Flashes();
        if (flashes.Count == 0) return;
        float now = Time.realtimeSinceStartup;
        foreach (KitGlobe.GlobeFlash flash in flashes)
        {
            Vector3 at;
            try { at = flash.At(); }
            catch { continue; }
            if (WorldRendererUtility.HiddenBehindTerrainNow(at)) continue;
            float t = Mathf.Clamp01((now - flash.Born) / flash.Seconds);
            float size = flash.Pixels * (0.6f + 0.6f * t);
            Vector2 ui = GenWorldUI.WorldToUIPosition(at);
            Color colour = flash.Colour;
            colour.a *= 1f - t;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(ui.x - size / 2f, ui.y - size / 2f, size, size), KitGlobe.SoftDot);
        }
        GUI.color = Color.white;
    }

    /// <summary>Which marks shown always get their label this frame: the lowest order first, up to the kit's limit.</summary>
    private void ChooseLabels(List<KitGlobeMark> marks)
    {
        if (labelledFrame == Time.frameCount) return;
        labelledFrame = Time.frameCount;
        labelled.Clear();
        always.Clear();
        foreach (KitGlobeMark mark in marks)
            if (mark.LabelShow == KitLabelShow.Always && !WorldRendererUtility.HiddenBehindTerrainNow(mark.At)) always.Add(mark);
        if (always.Count > KitGlobe.AlwaysLabelLimit) always.Sort((a, b) => a.Order.CompareTo(b.Order));
        for (int i = 0; i < always.Count && i < KitGlobe.AlwaysLabelLimit; i++) labelled.Add(always[i]);
    }

    /// <summary>Where a mark stands on the screen: a blip's fixed square, or a patch as wide as its tiles look from here.</summary>
    private static Rect AreaOf(KitGlobeMark mark, Vector2 at)
    {
        float size = mark.Size;
        if (mark.Shape == KitMarkShape.Patch)
        {
            Vector3 up = mark.At.normalized;
            Vector3 across = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector2 edge = GenWorldUI.WorldToUIPosition(mark.At + across * (Find.WorldGrid.AverageTileSize * mark.Tiles * 0.5f));
            size = Mathf.Max(LeastPatchPixels, 2f * Vector2.Distance(at, edge));
        }
        return new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
    }

    /// <summary>A mark's own look, on the globe and on a flat map (<see cref="KitMap.Marks"/>) alike.</summary>
    internal static void Draw(KitGlobeMark mark, Rect area)
    {
        Color colour = mark.Colour;
        if (mark.Shape == KitMarkShape.Beside) return;
        if (mark.Shape == KitMarkShape.Blip && mark.Face is { } face)
        {
            KitFaces.Draw(area, face, colour);
            return;
        }
        if (mark.Shape == KitMarkShape.Patch) colour.a *= PatchAlpha;
        GUI.color = colour;
        GUI.DrawTexture(area, mark.Shape == KitMarkShape.Blip && mark.Icon != null ? mark.Icon : KitGlobe.SoftDot);
        GUI.color = Color.white;
    }

    /// <summary>A label beside a mark, on the game's grey label ground; to its left where it would pass <paramref name="right"/>.</summary>
    internal static void Label(string text, Rect area, Vector2 at, float right = float.MaxValue)
    {
        Vector2 size = Text.CalcSize(text);
        var back = new Rect(area.xMax + LabelGap, at.y - size.y / 2f, size.x + 6f, size.y);
        if (back.xMax > right) back.x = area.x - LabelGap - back.width;
        GUI.DrawTexture(back, TexUI.GrayTextBG);
        Widgets.Label(new Rect(back.x + 3f, back.y, back.width, back.height), text);
    }
}
