using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A glowing peak on a spectrum panel: where across the panel (0 to 1), how tall (0 to 1) and in what colour.</summary>
public readonly record struct KitPeak(float At, float Height, Color Colour);

/// <summary>A bar laid over a spectrum panel, from and to (0 to 1 across it), in a colour whose strength (0 to 1) sets how bright it shows.</summary>
public readonly record struct KitBar(float From, float To, Color Colour, float Strength);

/// <summary>One panel of a spectrum strip: its label under it, its peaks, the bars laid over it, and how high its floor line stands (0 to 1).</summary>
public sealed class KitSpectrumPanel
{
    public string Label = "";
    public readonly List<KitPeak> Peaks = new();
    public readonly List<KitBar> Bars = new();
    /// <summary>The floor line's height, 0 to 1: the noise every peak must stand above.</summary>
    public float Floor = 0.12f;
}

/// <summary>
/// A spectrum strip (GAT11, the UI kit's picture pieces; slice 14 of the 6 Dec 2026 round, first for the jammer console): a row of panels,
/// each a stretch of frequencies, with its signals as glowing peaks, its floor as a line, and bars laid over it (a jammer's noise, a chosen
/// slice). One panel may be selected, framed in white. Presentation only: the caller says what each panel, peak and bar stands for, and the
/// strip knows no radio. Drawn with plain boxes, so it costs nothing while its window is shut and a few dozen boxes a frame while open.
/// </summary>
public static class KitSpectrum
{
    /// <summary>A strip's usual height, its labels included.</summary>
    public const float Height = 124f;
    /// <summary>The room under the panels for their labels: two lines of the smallest font.</summary>
    public const float LabelHeight = 28f;

    const float Gap = 3f;
    const float PeakWidth = 6f;

    static readonly Color Back = new(0.03f, 0.05f, 0.07f);
    static readonly Color FloorLine = new(0.45f, 0.55f, 0.62f, 0.55f);
    static readonly Color Frame = new(1f, 1f, 1f, 0.10f);

    /// <summary>
    /// Draws the strip, each panel as wide as the others, and returns the panel clicked this frame (-1 for none), so the caller can select it.
    /// </summary>
    public static int Draw(Rect rect, IReadOnlyList<KitSpectrumPanel> panels, int selected = -1)
    {
        if (panels.Count == 0) return -1;
        int clicked = -1;
        float wide = (rect.width - Gap * (panels.Count - 1)) / panels.Count;
        float tall = rect.height - LabelHeight;
        for (int i = 0; i < panels.Count; i++)
        {
            var panel = new Rect(rect.x + i * (wide + Gap), rect.y, wide, tall);
            DrawPanel(panel, panels[i]);
            if (i == selected) Widgets.DrawBox(panel, 2);
            else DrawFrame(panel);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, i == selected ? Color.white : KitColours.Quiet))
                Widgets.Label(new Rect(panel.x - Gap, panel.yMax + 2f, panel.width + 2f * Gap, LabelHeight), panels[i].Label);
            if (Widgets.ButtonInvisible(new Rect(panel.x, panel.y, panel.width, rect.height))) clicked = i;
        }
        return clicked;
    }

    static void DrawPanel(Rect rect, KitSpectrumPanel panel)
    {
        Widgets.DrawBoxSolid(rect, Back);
        for (int i = 0; i < panel.Bars.Count; i++)
        {
            KitBar bar = panel.Bars[i];
            if (bar.To <= bar.From) continue;
            Color shown = bar.Colour;
            shown.a = Mathf.Lerp(0.15f, 0.7f, Mathf.Clamp01(bar.Strength));
            float from = Mathf.Clamp01(bar.From), to = Mathf.Clamp01(bar.To);
            Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * from, rect.y, rect.width * (to - from), rect.height), shown);
        }
        float floorY = rect.yMax - rect.height * Mathf.Clamp01(panel.Floor);
        Widgets.DrawBoxSolid(new Rect(rect.x, floorY, rect.width, 1f), FloorLine);
        for (int i = 0; i < panel.Peaks.Count; i++)
        {
            KitPeak peak = panel.Peaks[i];
            float x = rect.x + rect.width * Mathf.Clamp01(peak.At);
            float top = rect.yMax - rect.height * Mathf.Clamp01(peak.Height);
            // A glow: a soft wide foot, then the bright line.
            Color glow = peak.Colour;
            glow.a = 0.25f;
            Widgets.DrawBoxSolid(new Rect(x - PeakWidth, top + (floorY - top) * 0.5f, 2f * PeakWidth, floorY - top - (floorY - top) * 0.5f), glow);
            Widgets.DrawBoxSolid(new Rect(x - 1f, top, 2f, Mathf.Max(1f, floorY - top)), peak.Colour);
        }
    }

    static void DrawFrame(Rect rect)
    {
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 1f), Frame);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Frame);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 1f, rect.height), Frame);
        Widgets.DrawBoxSolid(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), Frame);
    }
}
