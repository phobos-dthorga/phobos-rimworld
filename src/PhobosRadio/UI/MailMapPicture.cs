using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The ground under the mail's map (Radio 0.184.0; docs/development/radio-mail.md, "How it looks"): the planet's own tiles, laid flat, in muted colours, with night drawn over
/// them. Painted once for a stretch of the planet and kept; it is painted again only when somewhere has to be shown that is not on it.
/// <para>Cost: while it is being painted, at most <see cref="BudgetMs"/> a frame, some fifteen frames in all, and only with the mail open. After that it is one texture. Night is a
/// small second picture, worked out again every <see cref="NightTicks"/> ticks: a few hundred sums.</para>
/// </summary>
public sealed class MailMapPicture
{
    const int Width = 960, NightWidth = 96, NightTicks = 600;
    /// <summary>The longest it paints in one frame, in milliseconds (authored): well inside a frame at 60 a second.</summary>
    const double BudgetMs = 2.0;
    /// <summary>The closest the map comes: this many tiles from its middle to its edge (authored).</summary>
    const double LeastTiles = 16;

    static readonly Color32 Nothing = new(9, 12, 16, 255);
    static readonly Color Sea = new(0.072f, 0.118f, 0.165f), Rock = new(0.30f, 0.29f, 0.28f);

    readonly int high;
    readonly double aspect;
    readonly Texture2D ground, night;
    readonly Color32[] pixels, dark;
    int row, nightTick = -99999, painted = -1;

    PlanetLayer? layer;
    FlatMapRule? frame;

    // The tile the last point was in, and those around it: the next point is nearly always in one of them.
    readonly List<PlanetTile> around = new();
    readonly Globe3[] aroundAt = new Globe3[8];
    int tile = -1, count;
    Globe3 tileAt;
    double spacing;
    Color colour;

    public MailMapPicture(float aspect)
    {
        this.aspect = aspect;
        high = Mathf.Max(32, Mathf.RoundToInt(Width / aspect));
        ground = new Texture2D(Width, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosMailMap" };
        night = new Texture2D(NightWidth, Mathf.Max(8, Mathf.RoundToInt(NightWidth / aspect)), TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosMailNight" };
        pixels = new Color32[Width * high];
        dark = new Color32[night.width * night.height];
        Blank();
    }

    /// <summary>Lets its pictures go, once the window is shut.</summary>
    public void Free()
    {
        Object.Destroy(ground);
        Object.Destroy(night);
    }

    void Blank()
    {
        System.Array.Fill(pixels, Nothing);
        ground.SetPixels32(pixels);
        ground.Apply();
        row = 0;
    }

    /// <summary>Settles what it shows: every one of these tiles, with room about them. Where it shows them all already, nothing changes.</summary>
    public void Show(IReadOnlyList<PlanetTile> places)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        List<Globe3> at = places.Where(place => place.Valid && place.Layer == surface).Select(AtOf).ToList();
        if (at.Count == 0 && frame != null) return;
        if (frame != null && layer == surface && at.All(place => frame.Shows(place, 0.03))) return;
        layer = surface;
        frame = FlatMapRule.Holding(at, aspect, LeastTiles * surface.AverageTileSize / surface.Radius);
        tile = -1;
        row = 0;
        nightTick = -99999;
    }

    static Globe3 AtOf(PlanetTile tile)
    {
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        return new Globe3(centre.x, centre.y, centre.z).Unit;
    }

    /// <summary>Where a tile is in a rectangle the map is drawn in, or null when it is not on the map.</summary>
    public Vector2? At(PlanetTile place, Rect rect)
    {
        if (frame == null || !place.Valid || place.Layer != layer) return null;
        (double x, double y) = frame.At(AtOf(place));
        return x < 0 || x > 1 || y < 0 || y > 1 ? null : new Vector2(rect.x + (float)x * rect.width, rect.y + (float)y * rect.height);
    }

    public void Draw(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        Paint();
        Night();
        GUI.DrawTexture(rect, ground);
        GUI.DrawTexture(rect, night);
    }

    // ---- Painting ----

    void Paint()
    {
        if (frame == null || layer == null || row >= high) return;
        long until = Stopwatch.GetTimestamp() + (long)(BudgetMs / 1000.0 * Stopwatch.Frequency);
        double across = 2 * frame.HalfWidth / Width;
        while (row < high && Stopwatch.GetTimestamp() < until)
        {
            // From the top down; a texture's first row is its lowest.
            int start = (high - 1 - row) * Width;
            for (int x = 0; x < Width; x++) pixels[start + x] = frame.From((x + 0.5) / Width, (row + 0.5) / high) is { } at ? Pixel(at, across) : Nothing;
            row++;
        }
        ground.SetPixels32(pixels);
        ground.Apply(false);
        if (row < high || painted == Find.TickManager.TicksGame) return;
        painted = Find.TickManager.TicksGame;
        if (Seen.Wants("radio.mail-map")) Seen.Note("radio.mail-map", null, "painted, " + (frame.HalfWidth * layer.Radius / layer.AverageTileSize).ToString("0") + " tiles from its middle to its edge");
    }

    Color32 Pixel(Globe3 at, double across)
    {
        if (tile < 0) Enter(StartTile());
        double own = at.Dot(tileAt), next;
        // To the nearest tile, by way of nearer ones; the planet has no corner to be caught in.
        for (int steps = 0; ; steps++)
        {
            int nearest = -1;
            next = -2;
            for (int i = 0; i < count; i++)
            {
                double dot = at.Dot(aroundAt[i]);
                if (dot <= next) continue;
                next = dot;
                nearest = i;
            }
            if (nearest < 0 || next <= own || steps > 4000) break;
            Enter(around[nearest].tileId);
            own = at.Dot(tileAt);
        }
        // A world made in part ends somewhere: past its last tiles there is nothing.
        double off = System.Math.Acos(System.Math.Min(1, own));
        if (off > spacing * 0.75) return Nothing;
        // How far from the tile's edge, in pixels: a thin dark line along it, where a tile is large enough for one.
        double toEdge = (own - next) / spacing / across, size = spacing / across;
        float line = Mathf.Clamp01((float)(1.1 - toEdge)) * Mathf.Clamp01((float)((size - 4) / 8)) * 0.42f;
        return Color.Lerp(colour, new Color(0.03f, 0.04f, 0.05f), line);
    }

    int StartTile() => Find.Maps.FirstOrDefault(map => map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == layer)?.Tile.tileId ?? 0;

    void Enter(int into)
    {
        tile = into;
        tileAt = AtOf(new PlanetTile(into, layer));
        layer!.GetTileNeighbors(into, around);
        count = Mathf.Min(around.Count, aroundAt.Length);
        spacing = 0;
        for (int i = 0; i < count; i++)
        {
            aroundAt[i] = AtOf(around[i]);
            spacing += System.Math.Acos(System.Math.Min(1, tileAt.Dot(aroundAt[i]))) / count;
        }
        if (spacing <= 0) spacing = layer.AverageTileSize / layer.Radius;
        colour = ColourOf(layer[into], into);
    }

    static Color ColourOf(Tile ground, int id)
    {
        Color colour = ground.WaterCovered ? Sea : QslArtRule.Ground(ground.PrimaryBiome?.defName ?? "") switch
        {
            QslGround.Dunes => new Color(0.31f, 0.275f, 0.19f),
            QslGround.Snow => new Color(0.36f, 0.395f, 0.42f),
            QslGround.Swamp => new Color(0.165f, 0.22f, 0.185f),
            QslGround.Trees => new Color(0.135f, 0.215f, 0.155f),
            _ => new Color(0.215f, 0.255f, 0.165f),
        };
        if (!ground.WaterCovered)
            colour = Color.Lerp(colour, Rock, ground.hilliness switch { Hilliness.SmallHills => 0.12f, Hilliness.LargeHills => 0.32f, Hilliness.Mountainous => 0.58f, Hilliness.Impassable => 0.85f, _ => 0f });
        // No two tiles quite alike, so that a plain does not look like paint.
        float shade = 0.94f + 0.12f * ((Gen.HashCombineInt(id, 5077) & 1023) / 1023f);
        return new Color(colour.r * shade, colour.g * shade, colour.b * shade, 1f);
    }

    void Night()
    {
        int now = Find.TickManager.TicksGame;
        if (frame == null || now - nightTick < NightTicks && now >= nightTick) return;
        nightTick = now;
        Vector3 toSun = GenCelestial.CurSunPositionInWorldSpace();
        var sun = new Globe3(toSun.x, toSun.y, toSun.z);
        int wide = night.width, tall = night.height;
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
                dark[(tall - 1 - y) * wide + x] = new Color32(3, 6, 16, frame.From((x + 0.5) / wide, (y + 0.5) / tall) is { } at ? (byte)(FlatMapRule.Night(at, sun) * 150) : (byte)0);
        night.SetPixels32(dark);
        night.Apply(false);
    }
}
