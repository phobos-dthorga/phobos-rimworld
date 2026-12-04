using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// An SSTV picture's pixels (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS1 to SS4): the scene, portrait or map shot, then the
/// link's spoiling, as real SSTV shows a poor link: noisy lines, a smear where the sync slips, lost lines. Seeded by the picture, so the same
/// picture spoils the same way every time it is shown.
/// <para>Cost: one picture painted the first time it is shown, kept for the session (at most <see cref="Kept"/>); nothing per frame but drawing.</para>
/// </summary>
public static class SstvArt
{
    public const int Width = 256;
    public const int Height = 176;
    const int Kept = 24;
    static readonly Dictionary<int, Texture2D> pictures = new();
    static readonly Dictionary<int, Material> materials = new();
    static readonly Queue<int> order = new();

    public static Texture2D Picture(SstvPicture picture)
    {
        if (pictures.TryGetValue(picture.Id, out var known) && known != null) return known;
        Texture2D made = Paint(picture);
        pictures[picture.Id] = made;
        order.Enqueue(picture.Id);
        while (order.Count > Kept)
        {
            int old = order.Dequeue();
            if (pictures.Remove(old, out var tex) && tex != null) Object.Destroy(tex);
            materials.Remove(old);
        }
        return made;
    }

    /// <summary>A material for drawing the picture in a frame on the map.</summary>
    public static Material? Material(SstvPicture picture)
    {
        if (materials.TryGetValue(picture.Id, out var mat) && mat != null) return mat;
        mat = MaterialPool.MatFrom(new MaterialRequest(Picture(picture), ShaderDatabase.Cutout));
        materials[picture.Id] = mat;
        return mat;
    }

    static Texture2D Paint(SstvPicture picture)
    {
        Color[] pixels = Base(picture);
        if (!picture.Sent) Spoil(pixels, picture.MarginDb, picture.Id * 7919 + picture.Tick);
        var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>The clean picture: the map shot's saved pixels, the portrait, or the place's scene; a scene when anything else fails.</summary>
    static Color[] Base(SstvPicture picture)
    {
        try
        {
            if (picture.Kind == SstvKind.MapShot && picture.Png.Length > 0)
            {
                var shot = new Texture2D(2, 2);
                if (shot.LoadImage(System.Convert.FromBase64String(picture.Png)))
                {
                    Color[] scaled = Scale(shot);
                    Object.Destroy(shot);
                    return scaled;
                }
                Object.Destroy(shot);
            }
            if (picture.Kind == SstvKind.Find) return System.Array.ConvertAll(SkyPainter.Print(picture.FindKind, picture.FindNumber, picture.FindWhat, Width, Height), static point => (Color)point);
            if (picture.Kind == SstvKind.Portrait && picture.Subject is { Destroyed: false } subject)
            {
                RenderTexture rt = PortraitsCache.Get(subject, new Vector2(Width, Height), Rot4.South, default, 1.4f);
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var read = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                read.Apply();
                RenderTexture.active = previous;
                Color[] scaled = Scale(read, new Color(0.18f, 0.2f, 0.24f));
                Object.Destroy(read);
                return scaled;
            }
        }
        catch (System.Exception e)
        {
            RadioMod.Logger.Debug("SSTV picture fell back to a scene: " + e.Message);
        }
        // The QSL card painter's scene, at the same size (both 256 by 176).
        var card = new QslCard { Settlement = picture.Settlement, Tick = picture.Tick, TileId = picture.TileId };
        Color[] scene = QslCardArt.Pixels(card);
        for (int i = 0; i < scene.Length; i++) scene[i].a = 1f;
        return scene;
    }

    /// <summary>Any texture to the picture's size, nearest pixel; a clear pixel takes the backdrop.</summary>
    static Color[] Scale(Texture2D source, Color? backdrop = null)
    {
        var pixels = new Color[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Color c = source.GetPixel(x * source.width / Width, y * source.height / Height);
                if (backdrop is { } back && c.a < 0.5f) c = back;
                c.a = 1f;
                pixels[y * Width + x] = c;
            }
        }
        return pixels;
    }

    /// <summary>
    /// The link's spoiling [authored]: above 15 dB clean; below it noisy lines, more as the margin falls; below 6 dB the sync slips (each line
    /// a little further over) and some lines are lost to static.
    /// </summary>
    static void Spoil(Color[] pixels, float marginDb, int seed)
    {
        if (marginDb >= 15f) return;
        var rand = new System.Random(seed);
        float noisy = Mathf.Clamp01((15f - marginDb) / 20f);
        float slip = marginDb < 6f ? (6f - marginDb) * 0.15f : 0f;
        var row = new Color[Width];
        float shift = 0f;
        for (int y = Height - 1; y >= 0; y--)
        {
            shift += slip;
            int offset = (int)shift % Width;
            for (int x = 0; x < Width; x++) row[x] = pixels[y * Width + (x + offset) % Width];
            bool lost = marginDb < 6f && rand.NextDouble() < noisy * 0.15;
            for (int x = 0; x < Width; x++)
            {
                Color c = row[x];
                if (lost) c = Color.Lerp(c, new Color((float)rand.NextDouble(), (float)rand.NextDouble(), (float)rand.NextDouble()), 0.8f);
                else if (rand.NextDouble() < noisy * 0.25)
                {
                    float n = (float)rand.NextDouble();
                    c = Color.Lerp(c, new Color(n, n, n), noisy);
                }
                c.a = 1f;
                pixels[y * Width + x] = c;
            }
        }
    }
}
