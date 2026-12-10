using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// Words painted into a small picture once, to be laid over a thing's art (Framework 0.590.0; first a boat's name and port on her stern, working boats
/// WB58). The letters are <see cref="PixelLetteringRule"/>'s; the ink is the caller's colour, ringed in dark or light so it reads over any paint.
/// <para>Cost: one pass over a few hundred pixels when painted; nothing per frame. The caller keeps the picture and its material, and lets them go
/// with <see cref="Release"/> when the words change.</para>
/// </summary>
public static class Lettering
{
    /// <summary>How opaque the halo is [A]: enough to part the letters from the paint, not a solid box.</summary>
    const float HaloAlpha = 0.85f;

    /// <summary>The lines painted in <paramref name="ink"/>, crisp at any size, or null where nothing in them can be lettered. Main thread only.</summary>
    public static Texture2D? Paint(IReadOnlyList<string?> lines, Color ink)
    {
        if (!PixelLetteringRule.Layout(lines, out int width, out int height, out bool[] inked, out bool[] ringed)) return null;
        bool dark = PixelLetteringRule.DarkHalo(PixelLetteringRule.Lightness(ink.r, ink.g, ink.b));
        Color halo = dark ? new Color(0.08f, 0.08f, 0.08f, HaloAlpha) : new Color(0.95f, 0.95f, 0.92f, HaloAlpha);
        var pixels = new Color[width * height];
        Color clear = new(0f, 0f, 0f, 0f);
        ink.a = 1f;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = inked[i] ? ink : ringed[i] ? halo : clear;
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PhobosLettering" };
        picture.SetPixels(pixels);
        picture.Apply(false, true);
        return picture;
    }

    /// <summary>A material that draws the picture with its own transparency, as the game draws its overlays.</summary>
    public static Material Material(Texture2D picture) => new(ShaderDatabase.Transparent) { mainTexture = picture, name = "PhobosLettering" };

    /// <summary>Lets a painted picture and its material go.</summary>
    public static void Release(ref Texture2D? picture, ref Material? material)
    {
        if (material != null) Object.Destroy(material);
        if (picture != null) Object.Destroy(picture);
        material = null;
        picture = null;
    }
}
