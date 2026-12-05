using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Icon lookups that never fall back to the game's red X (Framework 0.475.0; the rule in src/AGENTS.md: "a lookup that can fail falls back
/// to a visible icon of ours, never the game's red X"; the census found seventeen that did). A picture that cannot be found shows
/// <see cref="Missing"/>: a dark tile with an amber frame and a slash, plainly ours and plainly a missing picture. Lookups by path are
/// cached, so asking every frame costs a dictionary read.
/// </summary>
[StaticConstructorOnStartup]
public static class KitIcons
{
    /// <summary>How large the missing picture is, in pixels.</summary>
    const int MissingSize = 64;
    /// <summary>How thick its frame and slash are, in pixels.</summary>
    const int MissingStroke = 4;

    /// <summary>The kit's own picture for one that cannot be found.</summary>
    public static readonly Texture2D Missing = MakeMissing();

    static readonly Dictionary<string, Texture2D> byPath = new();

    /// <summary>The picture at <paramref name="path"/>, else at <paramref name="fallbackPath"/>, else <see cref="Missing"/>. Cached by path.</summary>
    public static Texture2D Get(string path, string? fallbackPath = null)
    {
        if (byPath.TryGetValue(path, out Texture2D? found)) return found;
        found = ContentFinder<Texture2D>.Get(path, reportFailure: false)
            ?? (fallbackPath != null ? ContentFinder<Texture2D>.Get(fallbackPath, reportFailure: false) : null)
            ?? Missing;
        byPath[path] = found;
        return found;
    }

    /// <summary><paramref name="icon"/>, unless it is missing or the game's red X: then <paramref name="fallback"/>, else <see cref="Missing"/>.</summary>
    public static Texture2D Or(Texture2D? icon, Texture2D? fallback = null) =>
        icon != null && icon != BaseContent.BadTex ? icon : fallback != null && fallback != BaseContent.BadTex ? fallback : Missing;

    static Texture2D MakeMissing()
    {
        var texture = new Texture2D(MissingSize, MissingSize, TextureFormat.RGBA32, mipChain: false) { name = "PhobosKit_Missing" };
        var fill = new Color(0.18f, 0.21f, 0.24f, 0.9f);
        Color ink = KitColours.Caution;
        var pixels = new Color[MissingSize * MissingSize];
        for (int y = 0; y < MissingSize; y++)
        {
            for (int x = 0; x < MissingSize; x++)
            {
                bool frame = x < MissingStroke || y < MissingStroke || x >= MissingSize - MissingStroke || y >= MissingSize - MissingStroke;
                bool slash = Mathf.Abs(x - y) < MissingStroke / 2 + 1;
                pixels[y * MissingSize + x] = frame || slash ? ink : fill;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }
}
