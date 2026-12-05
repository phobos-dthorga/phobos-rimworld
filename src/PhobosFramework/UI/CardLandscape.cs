using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// A place's landscape on a card (moved from the radio's QSL cards, Radio 0.59.0, into the Framework at 0.472.0; docs/development/identity-cards.md,
/// ID15): the place as layered ridges, the sky at an hour, ridges by its hills, the ground by its biome, the sea if it is coastal. The rules are
/// game-free in <see cref="CardArtRule"/>; this only reads the tile and paints. The radio's QSL cards, the Identity cards and other modders' cards
/// all draw through it, so the same seed, tile and hour draw the same picture wherever it is shown.
/// <para>Cost: one pass over the picture's pixels when it is painted; nothing per frame. Keep what it paints in <see cref="CardPictures"/>.</para>
/// </summary>
public static class CardLandscape
{
    public const int Width = 256;
    public const int Height = 176;
    /// <summary>The nearest ridge's trees: one each this many pixels (authored).</summary>
    const int TreeSpacing = 7;

    static readonly Color Rock = new(0.36f, 0.38f, 0.45f);

    static Color GroundColour(CardGround ground) => ground switch
    {
        CardGround.Trees => new Color(0.17f, 0.31f, 0.15f),
        CardGround.Dunes => new Color(0.78f, 0.65f, 0.42f),
        CardGround.Snow => new Color(0.86f, 0.89f, 0.93f),
        CardGround.Swamp => new Color(0.24f, 0.31f, 0.21f),
        _ => new Color(0.33f, 0.46f, 0.22f),
    };

    /// <summary>A picture from its pixels, as a texture that is not kept readable.</summary>
    public static Texture2D Texture(Color[] pixels, int width = Width, int height = Height)
    {
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        picture.SetPixels(pixels);
        picture.Apply(false, true);
        return picture;
    }

    /// <summary>
    /// The landscape at <paramref name="tile"/>, <see cref="Width"/> by <see cref="Height"/>, bottom row first: ridges seeded by
    /// <paramref name="seed"/>, the sky at the local hour of <paramref name="tick"/>. An invalid tile draws gentle grassland.
    /// </summary>
    public static Color[] Pixels(int seed, PlanetTile tile, int tick)
    {
        int hills = 1;
        CardGround ground = CardGround.Grass;
        bool coast = false;
        float longitude = 0f;
        if (tile.Valid)
        {
            if (BiomeGround.TryRead(tile, out TileGround read))
            {
                hills = (int)read.Hilliness;
                ground = CardArtRule.Ground(read.Biome.defName);
            }
            longitude = Find.WorldGrid.LongLatOf(tile).x;
            coast = Find.World.CoastDirectionAt(tile).IsValid;
        }
        double hour = GenDate.HourFloat(tick, longitude);
        (float[] top, float[] low) = CardArtRule.Sky(hour);
        var pixels = new Color[Width * Height];
        var skyTop = new Color(top[0], top[1], top[2]);
        var skyLow = new Color(low[0], low[1], low[2]);
        for (int y = 0; y < Height; y++)
        {
            Color c = Color.Lerp(skyLow, skyTop, (float)y / (Height - 1));
            for (int x = 0; x < Width; x++) pixels[y * Width + x] = c;
        }

        // The sun by day, the moon by night.
        (float lx, float ly) = CardArtRule.Light(hour);
        bool day = hour % 24 > 6 && hour % 24 < 18;
        Disc(pixels, (int)(lx * Width), (int)(ly * Height), 9, day ? new Color(1f, 0.93f, 0.65f) : new Color(0.85f, 0.87f, 0.92f));

        // Three ridges, far to near: the far ones in the haze of the sky, the nearest in the biome's own colour.
        Color groundColour = GroundColour(ground);
        float[]? nearest = null;
        for (int layer = 0; layer < 3; layer++)
        {
            float[] ridge = CardArtRule.Ridge(seed, hills, Width, layer);
            Color colour = layer switch
            {
                0 => Color.Lerp(skyLow, Rock, 0.55f),
                1 => Color.Lerp(Rock, groundColour, 0.45f) * 0.85f,
                _ => groundColour,
            };
            colour.a = 1f;
            for (int x = 0; x < Width; x++)
            {
                int top2 = (int)(ridge[x] * Height);
                for (int y = 0; y < top2 && y < Height; y++)
                {
                    Color c = colour;
                    // Snow on the far peaks of a cold place, and on the highest of any mountains.
                    if (layer == 0 && (ground == CardGround.Snow || hills >= 4) && y > top2 - 4) c = Color.white;
                    pixels[y * Width + x] = c;
                }
            }
            nearest = ridge;
        }

        if (ground == CardGround.Trees && nearest != null)
        {
            var tree = new Color(0.09f, 0.20f, 0.09f);
            for (int x = 3; x < Width - 3; x += TreeSpacing)
            {
                int foot = (int)(nearest[x] * Height);
                int tall = 6 + CardArtRule.Pick(seed + x, 5);
                for (int dy = 0; dy < tall; dy++)
                {
                    int half = (tall - dy) / 3;
                    for (int dx = -half; dx <= half; dx++) Set(pixels, x + dx, foot + dy, tree);
                }
            }
        }

        if (coast)
        {
            var sea = new Color(0.14f, 0.33f, 0.52f);
            int line = (int)(Height * 0.16f);
            for (int y = 0; y < line; y++)
                for (int x = 0; x < Width; x++)
                    pixels[y * Width + x] = (y + x / 9) % 11 == 0 ? Color.Lerp(sea, Color.white, 0.35f) : sea;
        }
        return pixels;
    }

    /// <summary>
    /// Lays a colour over the picture, <paramref name="share"/> of the way (0 leaves it, 1 paints it over): an Identity card's tint from a
    /// favourite colour (Framework 0.472.0, ID5).
    /// </summary>
    public static void Tint(Color[] pixels, Color colour, float share)
    {
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.Lerp(pixels[i], colour, share);
    }

    /// <summary>Cuts a stamp's perforations out of the picture (<see cref="CardArtRule.Perforated"/>), showing the paper behind.</summary>
    public static void Perforate(Color[] pixels, Color paper, int hole, int width = Width, int height = Height)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (CardArtRule.Perforated(x, y, width, height, hole)) pixels[y * width + x] = paper;
    }

    /// <summary>A border of <paramref name="thick"/> pixels in the card stock's colour, so the picture reads as printed on it.</summary>
    public static void Border(Color[] pixels, Color edge, int thick, int width = Width, int height = Height)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (x < thick || y < thick || x >= width - thick || y >= height - thick) pixels[y * width + x] = edge;
    }

    /// <summary>Turns the picture over left to right, as a copy's card is (Framework 0.473.0, DU1).</summary>
    public static void Mirror(Color[] pixels, int width = Width, int height = Height)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0, row = y * width; x < width / 2; x++)
                (pixels[row + x], pixels[row + width - 1 - x]) = (pixels[row + width - 1 - x], pixels[row + x]);
    }

    /// <summary>Fine dark cracks across the picture (<see cref="CardArtRule.Cracks"/>), more as <paramref name="amount"/> grows to 1 (DU3).</summary>
    public static void Crack(Color[] pixels, int seed, float amount, int width = Width, int height = Height)
    {
        foreach ((int x, int y) in CardArtRule.Cracks(seed, amount, width, height))
            pixels[y * width + x] = Color.Lerp(pixels[y * width + x], new Color(0.05f, 0.04f, 0.04f), 0.75f);
    }

    /// <summary>Takes the colour out of the picture by <paramref name="share"/> and fades it a little: a dead person's card, kept (KS9).</summary>
    public static void Mute(Color[] pixels, float share)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            float grey = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            pixels[i] = Color.Lerp(c, new Color(grey * 0.9f + 0.05f, grey * 0.88f + 0.05f, grey * 0.84f + 0.04f), share);
        }
    }

    static void Disc(Color[] pixels, int cx, int cy, int r, Color colour)
    {
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r) Set(pixels, cx + x, cy + y, colour);
    }

    static void Set(Color[] pixels, int x, int y, Color colour)
    {
        if (x >= 0 && x < Width && y >= 0 && y < Height) pixels[y * Width + x] = colour;
    }
}

/// <summary>
/// Card pictures painted on first view and kept for the session (Framework 0.472.0; ID4): at most <see cref="Kept"/>, the oldest let go (and its
/// texture destroyed) when another is painted, and painted again when next shown. Nothing is saved.
/// <para>Cost: a dictionary look-up a frame for each card on screen; a paint only on a card's first showing since it was let go.</para>
/// </summary>
public sealed class CardPictures
{
    /// <summary>Pictures kept at once by each cache: the QSL cards' figure (agent's).</summary>
    public const int Kept = 48;

    readonly Dictionary<string, Texture2D> pictures = new();
    readonly Queue<string> order = new();
    readonly int kept;

    public CardPictures(int kept = Kept) => this.kept = Math.Max(1, kept);

    /// <summary>The picture by its key, painted by <paramref name="paint"/> the first time.</summary>
    public Texture2D Get(string key, Func<Texture2D> paint)
    {
        if (pictures.TryGetValue(key, out Texture2D? known) && known != null) return known;
        Texture2D picture = paint();
        pictures[key] = picture;
        order.Enqueue(key);
        while (order.Count > kept && pictures.Remove(order.Dequeue(), out Texture2D? old) && old != null) UnityEngine.Object.Destroy(old);
        return picture;
    }

    /// <summary>Lets every picture go, as when a game is left.</summary>
    public void Clear()
    {
        foreach (Texture2D picture in pictures.Values)
            if (picture != null) UnityEngine.Object.Destroy(picture);
        pictures.Clear();
        order.Clear();
    }
}
