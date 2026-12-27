using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A place on a dial's rim worth knowing, such as where a machine starts to slow: how far round it stands, and its colour. Promised from Framework 0.910.0.</summary>
public readonly record struct KitDialMark(float Share, Color Colour);

/// <summary>
/// One dial: its name, its figure in words, and how far round its ring that is (0 to 1; no number for a figure there is none of, and the ring
/// stays dark). Promised from Framework 0.910.0.
/// </summary>
public readonly record struct KitDial(string Label, string Value, float Share)
{
    /// <summary>The ring's colour: what the figure means, by the kit's palette.</summary>
    public Color Colour { get; init; } = KitColours.Good;
    /// <summary>A few words under the figure: what it is out of ("of 750 W").</summary>
    public string? Note { get; init; }
    /// <summary>Places on the rim worth knowing.</summary>
    public IReadOnlyList<KitDialMark>? Marks { get; init; }
    /// <summary>What the figure would become by something not done yet: the ring shows the change in the planned colour. Null for none.</summary>
    public float? Next { get; init; }
    /// <summary>The figure in words as it would become; read only with <see cref="Next"/>.</summary>
    public string? NextValue { get; init; }
    /// <summary>What the dial says in full, its marks included, as a tooltip.</summary>
    public string? Tip { get; init; }

    /// <summary>Whether there is a figure to show.</summary>
    public bool Lit => !float.IsNaN(Share);
}

/// <summary>
/// Dials: a figure read at a glance (Framework 0.910.0; docs/development/ui-kit-2026-12-06.md). A ring of short strokes, open at its foot,
/// lights as far as the figure goes; the figure stands in its middle in words, so nothing is said by the ring alone. The sums are
/// <see cref="DialRule"/>'s. A ring is one picture made on first use, so a dial costs a handful of draws. Presentation only. Promised from
/// Framework 0.910.0.
/// </summary>
[StaticConstructorOnStartup]
public static class KitDials
{
    /// <summary>How tall a dial is for its width: the ring, with its name in the gap at the ring's foot.</summary>
    public static float HeightFor(float width) => width * NameAt + NameHeight;

    // ---- The ring's measures, in halves of its width [A] ----
    const float Outer = 0.88f, Inner = 0.70f, GlowReach = 0.12f, GlowMost = 0.30f;
    /// <summary>How much of its place round the ring a stroke fills.</summary>
    const float StrokeFill = 0.68f;
    const float MarkFrom = 0.90f, MarkTo = 1.0f;
    const float NameAt = 0.84f, NameHeight = 20f, NoteHeight = 16f;
    /// <summary>The rings are made this many pixels across and drawn smaller, so their edges are smooth.</summary>
    const int RingPixels = 192;

    static readonly Color Unlit = new(1f, 1f, 1f, 0.09f);

    /// <summary>The ring with this many strokes lit, made when first asked for: a machine's dials only ever ask for a few.</summary>
    static readonly Texture2D?[] rings = new Texture2D?[DialRule.Strokes + 1];
    static readonly Texture2D track = MakeRing(DialRule.Strokes, glow: false);

    /// <summary>
    /// Draws <paramref name="dial"/> across the top of <paramref name="rect"/>, the ring as wide as fits. <paramref name="shown"/> is how far round
    /// to draw it while it moves to its figure (<see cref="KitEase"/>); the figure itself for none.
    /// </summary>
    public static void Draw(Rect rect, KitDial dial, float? shown = null)
    {
        float size = Mathf.Min(rect.width, (rect.height - NameHeight) / NameAt);
        var ring = new Rect(rect.x + (rect.width - size) / 2f, rect.y, size, size);
        bool planned = dial.Next.HasValue && dial.NextValue != null;
        if (Event.current.type == EventType.Repaint)
        {
            GUI.color = Unlit;
            GUI.DrawTexture(ring, track);
            float at = shown ?? dial.Share;
            // A figure that would change: as far as both agree in the figure's own colour, and the difference in the planned one.
            if (planned)
            {
                float next = float.IsNaN(dial.Next!.Value) ? 0f : dial.Next.Value, now = dial.Lit ? at : 0f;
                Arc(ring, Mathf.Max(now, next), KitColours.Planned);
                Arc(ring, Mathf.Min(now, next), dial.Lit ? dial.Colour : KitColours.Planned);
            }
            else if (dial.Lit) Arc(ring, at, dial.Colour);
            GUI.color = Color.white;
            if (dial.Marks != null)
            {
                foreach (KitDialMark mark in dial.Marks) Mark(ring, mark);
            }
        }

        // The figure in the middle, as large as fits between the strokes.
        string value = planned ? dial.NextValue! : dial.Value;
        string? note = planned ? "PhobosKit_DialNow".Translate(dial.Value.Named("VALUE")).Resolve() : dial.Note;
        float room = size * Inner - 4f, middle = ring.y + size * 0.47f;
        GameFont font;
        using (new TextBlock(GameFont.Medium)) font = Text.CalcSize(value).x <= room ? GameFont.Medium : GameFont.Small;
        using (new TextBlock(font, TextAnchor.MiddleCenter, planned ? KitColours.Planned : dial.Lit ? Color.white : KitColours.Dim))
        {
            Text.WordWrap = false;
            Widgets.Label(new Rect(ring.x, middle - 15f - (note == null ? 0f : size * 0.045f), size, 30f), Text.CalcSize(value).x <= room ? value : value.Truncate(room));
            Text.WordWrap = true;
        }
        if (note != null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet))
                Widgets.Label(new Rect(ring.x + (size - room) / 2f, middle + size * 0.065f, room, NoteHeight + 2f), note.Truncate(room));
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet))
            Widgets.Label(new Rect(rect.x, ring.y + size * NameAt, rect.width, NameHeight), dial.Label.Truncate(rect.width));
        if (dial.Tip != null) TooltipHandler.TipRegion(new Rect(rect.x, rect.y, rect.width, HeightFor(size)), dial.Tip);
    }

    static void Arc(Rect ring, float share, Color colour)
    {
        int lit = DialRule.Lit(share);
        if (lit == 0) return;
        GUI.color = colour;
        GUI.DrawTexture(ring, rings[lit] ??= MakeRing(lit, glow: true));
    }

    static void Mark(Rect ring, KitDialMark mark)
    {
        float turn = (float)DialRule.DegreesAt(mark.Share) * Mathf.Deg2Rad, half = ring.width / 2f;
        var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        Widgets.DrawLine(ring.center + way * (half * MarkFrom), ring.center + way * (half * MarkTo), mark.Colour, 2f);
    }

    static Texture2D MakeRing(int lit, bool glow)
    {
        var texture = new Texture2D(RingPixels, RingPixels, TextureFormat.RGBA32, mipChain: true) { name = "PhobosKit_Ring", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[RingPixels * RingPixels];
        const float half = RingPixels / 2f;
        double strokeWide = DialRule.SweepDegrees / DialRule.Strokes * Math.PI / 180;
        double end = DialRule.SweepDegrees * lit / DialRule.Strokes;
        for (int row = 0; row < RingPixels; row++)
        {
            // A texture's rows run up; the ring is worked out with y down, as it is drawn.
            float y = (RingPixels - 1 - row + 0.5f) / half - 1f;
            for (int column = 0; column < RingPixels; column++)
            {
                float x = (column + 0.5f) / half - 1f;
                float radius = Mathf.Sqrt(x * x + y * y);
                float across = Mathf.Min(Outer - radius, radius - Inner);
                if (across < -GlowReach) continue;
                double degrees = Math.Atan2(y, x) * 180 / Math.PI;
                (int stroke, double from) = DialRule.StrokeAt(degrees);
                float alpha = 0f;
                if (stroke >= 0 && stroke < lit)
                {
                    float along = (float)((StrokeFill / 2 - from) * strokeWide * radius);
                    alpha = Mathf.Clamp01(Mathf.Min(across, along) * half + 0.5f);
                }
                if (glow)
                {
                    double past = (degrees - DialRule.StartDegrees) % 360;
                    if (past < 0) past += 360;
                    // How far beyond the lit arc's two ends, along the ring.
                    double over = past <= end ? 0 : Math.Min(past - end, 360 - past);
                    float beyond = (float)(over * Math.PI / 180 * radius);
                    float away = Mathf.Sqrt(beyond * beyond + Mathf.Min(across, 0f) * Mathf.Min(across, 0f));
                    float near = Mathf.Clamp01(1f - away / GlowReach);
                    alpha = Mathf.Max(alpha, GlowMost * near * near);
                }
                pixels[row * RingPixels + column] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return texture;
    }
}
