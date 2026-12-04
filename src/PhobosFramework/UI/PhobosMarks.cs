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
