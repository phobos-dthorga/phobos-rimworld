using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>What a caller is told once a picture is painted (<see cref="KitMapPicture.Painted"/>).</summary>
/// <param name="ByHand">Whether it was painted where the player moved it, not where it fits by itself.</param>
/// <param name="Tiles">How many tiles it shows from its middle to its edge.</param>
/// <param name="Slow">Whether it was slow, and said so.</param>
/// <param name="Seconds">How long it took.</param>
public readonly record struct KitMapPainted(bool ByHand, double Tiles, bool Slow, float Seconds);

/// <summary>
/// The planet's own tiles, laid flat, in muted colours, with night drawn over them: the ground under a <see cref="KitMap"/> (the mail's map since Radio
/// 0.184.0; in the UI kit since Framework 0.844.0, LC40 and LC42 in docs/development/launch-control.md). Painted once for a stretch of the planet and
/// kept; it is painted again only when somewhere has to be shown that is not on it, or when the caller's own colours have changed
/// (<see cref="Colours"/>). Laid round a middle by default, or as a strip of the whole planet (<see cref="FlatMapLayout"/>, Framework 0.847.0, for
/// launch control).
/// <para>The player moves it too. What is painted is then slid and stretched, with nothing where there is no paint yet, and once it has been still for
/// <see cref="StillSeconds"/> the new stretch is painted behind it and takes its place.</para>
/// <para>Cost: while it is being painted, at most <see cref="KitBudget.DefaultMs"/> a frame, some fifteen frames in all at the full width, and
/// <see cref="KitBudget.DefaultPausedMs"/> while the game is paused; nothing while it is not drawn. While it is moved, none of it: one texture, as at
/// rest. Night is a small second picture, worked out again every <see cref="NightTicks"/> ticks: a few hundred sums.</para>
/// </summary>
public sealed class KitMapPicture
{
    /// <summary>How wide it is painted unless a caller asks for less, in pixels.</summary>
    public const int FullWidth = 960;
    const int NightWidth = 96, NightTicks = 600;
    /// <summary>The closest the map comes by itself, and by hand: this many tiles from its middle to its edge (authored).</summary>
    const double LeastTiles = 16, LeastTilesByHand = 8;
    /// <summary>How long it is left alone, in seconds, before what it was moved to is painted (authored): a moving hand never waits for paint.</summary>
    const float StillSeconds = 0.2f;

    static readonly Color32 Nothing = new(9, 12, 16, 255);
    static readonly Color Sea = new(0.072f, 0.118f, 0.165f), Rock = new(0.30f, 0.29f, 0.28f);

    readonly int wide, high;
    readonly double aspect;
    readonly FlatMapLayout layout;
    readonly Texture2D ground, night;
    readonly Color32[] pixels, dark;
    readonly KitBudget budget = new();
    int row, nightTick = -99999;

    PlanetLayer? layer;
    /// <summary>What <see cref="ground"/> shows, and what is being painted to take its place, if anything is.</summary>
    FlatMapRule? frame, next;
    /// <summary>The part of it that is looked at: all of it, but for what has been moved and is not painted yet.</summary>
    FlatMapWindow window = FlatMapWindow.Whole;
    IReadOnlyList<PlanetTile> held = Array.Empty<PlanetTile>();
    float movedAt;

    Func<PlanetTile, Color?>? colours;
    int coloursVersion;
    /// <summary>Whether the caller's colours have changed since the last painting was begun.</summary>
    bool stale;

    KitNearestTile? walker;
    int coloured = -1;
    Color colour;

    /// <param name="aspect">How much wider than high it is.</param>
    /// <param name="width">How wide it is painted, in pixels: a small map needs fewer, and is painted sooner.</param>
    /// <param name="layout">How it lays the planet flat: a strip always shows the whole planet, the first place it is shown in its middle.</param>
    public KitMapPicture(float aspect, int width = FullWidth, FlatMapLayout layout = FlatMapLayout.Round)
    {
        this.aspect = aspect;
        this.layout = layout;
        wide = Mathf.Max(32, width);
        high = Mathf.Max(32, Mathf.RoundToInt(wide / aspect));
        ground = new Texture2D(wide, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosKitMap" };
        night = new Texture2D(NightWidth, Mathf.Max(8, Mathf.RoundToInt(NightWidth / aspect)), TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosKitMapNight" };
        pixels = new Color32[wide * high];
        dark = new Color32[night.width * night.height];
        Blank();
    }

    /// <summary>Lets its pictures go: call it once the window is shut.</summary>
    public void Free()
    {
        budget.Stop();
        UnityEngine.Object.Destroy(ground);
        UnityEngine.Object.Destroy(night);
    }

    void Blank()
    {
        Array.Fill(pixels, Nothing);
        ground.SetPixels32(pixels);
        ground.Apply();
    }

    // ---- What it shows ----

    /// <summary>Whether the player has moved it. It then stays where it was put until <see cref="Fit"/>.</summary>
    public bool ByHand { get; private set; }

    /// <summary>How much of the new stretch is painted, from 0 to 1, where the painting is slow; null where it is done, or about to be.</summary>
    public float? Slow => next != null && budget.Slow ? budget.Done : null;

    /// <summary>Told each time a picture is painted and shown.</summary>
    public Action<KitMapPainted>? Painted { get; set; }

    /// <summary>
    /// The caller's own colours for the ground (territory, pollution, cover), or none for the biomes' (LC42). <paramref name="ofTile"/> is asked once for
    /// each run of points in a tile as the picture is painted; where it gives none, the biome's colour stands. Night is drawn over either. Call it as
    /// often as you like: the picture is painted again only when <paramref name="version"/> is another than last time, or colours are given where there
    /// were none, or the other way about.
    /// </summary>
    /// <param name="version">A number that changes when your colours do.</param>
    public void Colours(Func<PlanetTile, Color?>? ofTile, int version = 0)
    {
        if (ofTile != null != (colours != null) || ofTile != null && version != coloursVersion) stale = true;
        (colours, coloursVersion) = (ofTile, version);
    }

    /// <summary>What it has to show: every one of these tiles, with room about them. Where it shows them all already, or the player has moved it, nothing changes.</summary>
    public void Show(IReadOnlyList<PlanetTile> places)
    {
        held = places;
        if (!ByHand || frame == null || layer != Find.WorldGrid.Surface) Frame(closer: false);
    }

    /// <summary>Back to what it shows by itself.</summary>
    public void Fit()
    {
        ByHand = false;
        Frame(closer: true);
    }

    /// <param name="closer">Whether it is framed afresh even where it shows every place already.</param>
    void Frame(bool closer)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        List<Globe3> at = held.Where(place => place.Valid && place.Layer == surface).Select(KitNearestTile.AtOf).ToList();
        FlatMapRule? now = layer == surface ? next ?? frame : null;
        if (now != null && (at.Count == 0 || !closer && at.All(place => now.Shows(place, 0.03)))) return;
        var wanted = FlatMapRule.Holding(at, aspect, LeastTiles * surface.AverageTileSize / surface.Radius, layout);
        if (now != null && now.Same(wanted) && (next != null || window == FlatMapWindow.Whole)) return;
        if (layer != surface)
        {
            (layer, frame) = (surface, null);
            walker = new KitNearestTile(surface);
            Blank();
        }
        // Looked at there at once, through what is painted already.
        frame ??= wanted;
        window = frame.WindowOn(wanted);
        Begin(wanted);
    }

    /// <summary>Moved along by a share of its width and height, to the right and down.</summary>
    public void Drag(double right, double down) => Move(window.Dragged(right, down));

    /// <summary>The point at a place in it, in shares of its width and height, brought to its middle.</summary>
    public void Centre(double x, double y) => Move(window.Dragged(0.5 - x, 0.5 - y));

    /// <summary>So many times closer, or further off under 1, about a place in it that stays where it is.</summary>
    public void Closer(double times, double x, double y)
    {
        if (frame == null || layer == null) return;
        double least = LeastTilesByHand * layer.AverageTileSize / layer.Radius / frame.HalfWidth, most = frame.Widest() / frame.HalfWidth;
        double size = Math.Clamp(window.Size / times, Math.Min(least, window.Size), Math.Max(most, window.Size));
        if (Math.Abs(size - window.Size) > 1e-9) Move(window.Sized(size, x, y));
    }

    void Move(FlatMapWindow to)
    {
        // Never with its middle off the globe.
        if (frame?.From(to.X, to.Y) == null) return;
        window = to;
        ByHand = true;
        movedAt = Time.realtimeSinceStartup;
        // What was being painted is not what is looked at now.
        next = null;
        budget.Stop();
    }

    // ---- Where a place is ----

    /// <summary>Where a tile is in a rectangle the map is drawn in, or null when it is not on the map.</summary>
    public Vector2? At(PlanetTile place, Rect rect) => Towards(place, rect) is { } at && at.x >= rect.x && at.x <= rect.xMax && at.y >= rect.y && at.y <= rect.yMax ? at : null;

    /// <summary>The same for a place outside what is seen as well: where a line to it goes.</summary>
    public Vector2? Towards(PlanetTile place, Rect rect) => place.Valid && place.Layer == layer ? Towards(KitNearestTile.AtOf(place), rect) : null;

    /// <summary>The same for a direction from the planet's middle; null before there is a picture.</summary>
    public Vector2? Towards(Globe3 place, Rect rect)
    {
        if (frame == null) return null;
        (double pictureX, double pictureY) = frame.At(place);
        (double x, double y) = window.InWindow(pictureX, pictureY);
        return new Vector2(rect.x + (float)x * rect.width, rect.y + (float)y * rect.height);
    }

    /// <summary>The tile at a place in it, in shares of its width and height; invalid off the planet's edge and before there is a picture (Framework 0.852.0).</summary>
    public PlanetTile TileAt(double x, double y)
    {
        if (frame == null || layer == null) return PlanetTile.Invalid;
        (double pictureX, double pictureY) = window.Under(x, y);
        // A walker of its own: the painting's is in the middle of a row.
        var finder = new KitNearestTile(layer);
        return frame.From(pictureX, pictureY) is { } at && finder.Reach(at) ? new PlanetTile(finder.Tile, layer) : PlanetTile.Invalid;
    }

    /// <summary>How wide a tile looks at the middle of the map, in pixels of a rectangle it is drawn in; 0 before there is a picture.</summary>
    public float TileWidth(Rect rect) => frame == null || layer == null ? 0f : (float)(layer.AverageTileSize / layer.Radius / (2 * frame.HalfWidth * window.Size) * rect.width);

    /// <summary>Whether a piece of a line may be drawn: not where it runs over the torn edge of the far side.</summary>
    internal bool Whole(Globe3 from, Globe3 to) => frame != null && GlobePathRule.Whole(frame, from, to);

    // ---- Drawing and painting ----

    /// <summary>Draws it in a rectangle that cuts off what lies outside it (a group of its own): moved, the picture reaches beyond.</summary>
    public void Draw(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (next == null)
        {
            if (window != FlatMapWindow.Whole)
            {
                if (Time.realtimeSinceStartup - movedAt >= StillSeconds && frame?.Through(window) is { } moved) Begin(moved);
            }
            // The same stretch again in the caller's new colours; a painting under way is let finish first, so that colours that keep changing are still seen.
            else if (stale && frame != null) Begin(frame);
        }
        if (budget.Run()) Finish();
        Night();
        (double left, double top) = window.InWindow(0, 0);
        var picture = new Rect(rect.x + (float)left * rect.width, rect.y + (float)top * rect.height, rect.width / (float)window.Size, rect.height / (float)window.Size);
        if (!picture.Overlaps(rect)) return;
        GUI.DrawTexture(picture, ground);
        GUI.DrawTexture(picture, night);
    }

    void Begin(FlatMapRule what)
    {
        next = what;
        row = 0;
        coloured = -1;
        stale = false;
        budget.Begin(PaintRow, () => row / (float)high);
    }

    /// <summary>One row, from the top down; a texture's first row is its lowest.</summary>
    bool PaintRow()
    {
        double across = 2 * next!.HalfWidth / wide;
        int start = (high - 1 - row) * wide;
        for (int x = 0; x < wide; x++) pixels[start + x] = next.From((x + 0.5) / wide, (row + 0.5) / high) is { } at ? Pixel(at, across) : Nothing;
        return ++row < high;
    }

    void Finish()
    {
        ground.SetPixels32(pixels);
        ground.Apply(false);
        (frame, next, window, nightTick) = (next, null, FlatMapWindow.Whole, -99999);
        Painted?.Invoke(new KitMapPainted(ByHand, frame!.HalfWidth * layer!.Radius / layer.AverageTileSize, budget.Slow, budget.Seconds));
    }

    Color32 Pixel(Globe3 at, double across)
    {
        if (walker == null || !walker.Reach(at)) return Nothing;
        if (coloured != walker.Tile)
        {
            coloured = walker.Tile;
            colour = colours?.Invoke(new PlanetTile(coloured, layer!)) ?? ColourOf(layer![coloured], coloured);
        }
        // How far from the tile's edge, in pixels: a thin dark line along it, where a tile is large enough for one.
        double toEdge = (walker.Own - walker.Next) / walker.Spacing / across, size = walker.Spacing / across;
        float line = Mathf.Clamp01((float)(1.1 - toEdge)) * Mathf.Clamp01((float)((size - 4) / 8)) * 0.42f;
        return Color.Lerp(colour, new Color(0.03f, 0.04f, 0.05f), line);
    }

    static Color ColourOf(Tile ground, int id)
    {
        Color colour = ground.WaterCovered ? Sea : CardArtRule.Ground(ground.PrimaryBiome?.defName ?? "") switch
        {
            CardGround.Dunes => new Color(0.31f, 0.275f, 0.19f),
            CardGround.Snow => new Color(0.36f, 0.395f, 0.42f),
            CardGround.Swamp => new Color(0.165f, 0.22f, 0.185f),
            CardGround.Trees => new Color(0.135f, 0.215f, 0.155f),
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
        int across = night.width, tall = night.height;
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < across; x++)
                dark[(tall - 1 - y) * across + x] = new Color32(3, 6, 16, frame.From((x + 0.5) / across, (y + 0.5) / tall) is { } at ? (byte)(FlatMapRule.Night(at, sun) * 150) : (byte)0);
        night.SetPixels32(dark);
        night.Apply(false);
    }
}
