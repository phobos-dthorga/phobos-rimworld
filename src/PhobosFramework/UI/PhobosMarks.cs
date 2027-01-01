using System;
using UnityEngine;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// Small white marks drawn by sums, for a list's rows (Framework 0.464.0): a star for a favourite. Made once, when first drawn, and tinted where they are drawn;
/// they are no picture files, so nothing has to be loaded or encoded.
/// </summary>
public static class PhobosMarks
{
    static Texture2D? star;

    public static readonly Color StarLit = new(0.95f, 0.78f, 0.28f), StarDim = new(1f, 1f, 1f, 0.22f);

    /// <summary>A five-pointed star, its point upwards.</summary>
    public static Texture2D Star => star ??= Make(64, (x, y) =>
    {
        const float Tip = 30f, Inner = 12.6f, Step = Mathf.PI * 2f / 5f;
        float fromX = x - 31.5f, fromY = y - 29.5f;
        // Each edge runs straight from a tip to the hollow beside it: how far out it is at this angle.
        float turn = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(fromX, fromY) + Step / 2f, Step) - Step / 2f);
        float edge = Tip * Inner * Mathf.Sin(Step / 2f) / (Tip * Mathf.Sin(turn) + Inner * Mathf.Sin(Step / 2f - turn));
        return edge - Mathf.Sqrt(fromX * fromX + fromY * fromY);
    });

    static Texture2D? dot, diamond, square, ring;

    /// <summary>A round dot (Framework 0.505.0, for the marks of what came of a letter).</summary>
    public static Texture2D Dot => dot ??= Make(32, static (x, y) => 14.5f - Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)));

    /// <summary>A square stood on its corner.</summary>
    public static Texture2D Diamond => diamond ??= Make(32, static (x, y) => 14.5f - (Mathf.Abs(x - 15.5f) + Mathf.Abs(y - 15.5f)));

    /// <summary>A square, a little rounded.</summary>
    public static Texture2D Square => square ??= Make(32, static (x, y) => 12.5f - Mathf.Max(Mathf.Abs(x - 15.5f), Mathf.Abs(y - 15.5f)));

    /// <summary>A ring.</summary>
    public static Texture2D Ring => ring ??= Make(32, static (x, y) => 2.6f - Mathf.Abs(Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) - 11.5f));

    static Texture2D? page;

    /// <summary>A page with lines of writing (Framework 0.1064.0, for a home's files).</summary>
    public static Texture2D Page => page ??= Make(64, static (x, y) =>
    {
        float side = Mathf.Abs(x - 31.5f), high = Mathf.Abs(y - 31.5f);
        float edge = 2.2f - Mathf.Abs(Mathf.Max(side - 19f, high - 26f));
        float line = side <= 12f ? 1.9f - Mathf.Min(Mathf.Abs(y - 44f), Mathf.Min(Mathf.Abs(y - 35.5f), Mathf.Min(Mathf.Abs(y - 27f), Mathf.Abs(y - 18.5f)))) : -1f;
        return Mathf.Max(edge, line);
    });

    static Texture2D? pages;

    /// <summary>A page before another (Framework 0.1064.0, for the copies of a home's files).</summary>
    public static Texture2D Pages => pages ??= Make(64, static (x, y) =>
    {
        float side = Mathf.Abs(x - 25.5f), high = Mathf.Abs(y - 26.5f);
        float front = Mathf.Max(side - 16f, high - 21f), behind = Mathf.Max(Mathf.Abs(x - 37.5f) - 16f, Mathf.Abs(y - 37.5f) - 21f);
        float line = side <= 9f ? 1.9f - Mathf.Min(Mathf.Abs(y - 37f), Mathf.Min(Mathf.Abs(y - 26.5f), Mathf.Abs(y - 16f))) : -1f;
        float back = front > 3.5f ? 2.2f - Mathf.Abs(behind) : -1f;
        return Mathf.Max(back, Mathf.Max(2.2f - Mathf.Abs(front), line));
    });

    static Texture2D Make(int size, Func<int, int, float> alpha)
    {
        var made = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosMark" };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
        made.SetPixels32(pixels);
        made.Apply();
        return made;
    }
}
