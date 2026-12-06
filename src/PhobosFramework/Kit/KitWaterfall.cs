using System;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A waterfall (GAT11, the UI kit's picture pieces; slice 14 of the 6 Dec 2026 round, first for the jammer console): across is a stretch of
/// frequencies, down is time with the newest row at the top, and brightness is strength, from dark through blue, green and yellow to white,
/// as a software radio shows its band. A hopping signal shows as a staircase; a jammer's noise as a bright sheet.
/// <para>Presentation only: the caller works out each row's values (0 to 1) and pushes it; the waterfall knows no radio. <b>Cost:</b> one
/// picture of <see cref="Bins"/> by <see cref="Rows"/> sent to the graphics card at each push, and nothing between pushes; a window that owns one
/// pushes a few rows a second while it is open, and calls <see cref="Dispose"/> when it closes. Untested assumption, as for the radio's own
/// waterfall: a picture written this way works under RimWorld 1.7's Unity.</para>
/// <para>A screen whose colours mean something of its own (the radio's, shared with its coverage map) passes its ramp; the kit's own is
/// <see cref="Ramp"/>. Since Framework 0.497.0 the radio's Waterfall tab draws with it too, so there is one waterfall.</para>
/// </summary>
public sealed class KitWaterfall : IDisposable
{
    public readonly int Bins;
    public readonly int Rows;

    readonly Color32[] pixels;
    readonly Func<float, Color> ramp;
    Texture2D? picture;
    bool changed;

    /// <param name="bins">Across: how many strengths a row holds.</param>
    /// <param name="rows">Down: how many rows it keeps.</param>
    /// <param name="ramp">The colour for a strength from 0 to 1; the kit's own (<see cref="Ramp"/>) when null.</param>
    public KitWaterfall(int bins = 192, int rows = 96, Func<float, Color>? ramp = null)
    {
        Bins = Mathf.Max(2, bins);
        Rows = Mathf.Max(2, rows);
        this.ramp = ramp ?? Ramp;
        pixels = new Color32[Bins * Rows];
        Clear();
    }

    /// <summary>Empties it to the ramp's darkest, as when it was made (a screen that starts showing something else).</summary>
    public void Clear()
    {
        var dark = (Color32)ramp(0f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = dark;
        Pushed = 0;
        changed = true;
    }

    /// <summary>How many rows have been pushed since it was made, so a caller can tell an empty waterfall from a quiet one.</summary>
    public int Pushed { get; private set; }

    /// <summary>Adds a row at the top, moving the rest down: <paramref name="values"/> from 0 (nothing) to 1 (strongest), one a bin; fewer
    /// values than bins are stretched across.</summary>
    public void Push(float[] values)
    {
        if (values.Length == 0) return;
        Array.Copy(pixels, Bins, pixels, 0, Bins * (Rows - 1));
        int top = Bins * (Rows - 1);
        for (int i = 0; i < Bins; i++)
            pixels[top + i] = ramp(values[Mathf.Min(values.Length - 1, i * values.Length / Bins)]);
        Pushed++;
        changed = true;
    }

    /// <summary>Draws it in <paramref name="rect"/>, sending the picture to the graphics card first if a row was pushed since.</summary>
    public void Draw(Rect rect)
    {
        if (picture == null)
        {
            picture = new Texture2D(Bins, Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            changed = true;
        }
        if (changed)
        {
            picture.SetPixels32(pixels);
            picture.Apply(false);
            changed = false;
        }
        GUI.DrawTexture(rect, picture);
    }

    /// <summary>Lets the picture go. Call it when the window that drew it closes.</summary>
    public void Dispose()
    {
        if (picture != null) UnityEngine.Object.Destroy(picture);
        picture = null;
    }

    /// <summary>The waterfall's colour for a strength from 0 to 1: dark, blue, green, yellow, white.</summary>
    public static Color Ramp(float strength)
    {
        float s = Mathf.Clamp01(strength);
        if (s < 0.25f) return Color.Lerp(new Color(0.02f, 0.03f, 0.06f), new Color(0.08f, 0.16f, 0.45f), s / 0.25f);
        if (s < 0.5f) return Color.Lerp(new Color(0.08f, 0.16f, 0.45f), new Color(0.15f, 0.65f, 0.35f), (s - 0.25f) / 0.25f);
        if (s < 0.8f) return Color.Lerp(new Color(0.15f, 0.65f, 0.35f), new Color(0.95f, 0.85f, 0.25f), (s - 0.5f) / 0.3f);
        return Color.Lerp(new Color(0.95f, 0.85f, 0.25f), Color.white, (s - 0.8f) / 0.2f);
    }
}
