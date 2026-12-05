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
/// <para>Since Radio 0.218.0 the player moves it too. What is painted is then slid and stretched, with nothing where there is no paint yet, and once it has been still for
/// <see cref="StillSeconds"/> the new stretch is painted behind it and takes its place.</para>
/// <para>Cost: while it is being painted, at most <see cref="BudgetMs"/> a frame, some fifteen frames in all, and only with the mail open; <see cref="PausedBudgetMs"/> a frame while the
/// game is paused, as nothing else needs the time. While it is moved, none of it: one texture, as at rest. Night is a small second picture, worked out again every
/// <see cref="NightTicks"/> ticks: a few hundred sums.</para>
/// </summary>
public sealed class MailMapPicture
{
    const int Width = 960, NightWidth = 96, NightTicks = 600;
    /// <summary>The longest it paints in one frame, in milliseconds (authored): well inside a frame at 60 a second.</summary>
    const double BudgetMs = 2.0;
    /// <summary>The same while the game is paused (authored): five times as fast, or more, as frames come quicker then.</summary>
    const double PausedBudgetMs = 10.0;
    /// <summary>The closest the map comes by itself, and by hand: this many tiles from its middle to its edge (authored).</summary>
    const double LeastTiles = 16, LeastTilesByHand = 8;
    /// <summary>How long it is left alone, in seconds, before what it was moved to is painted (authored): a moving hand never waits for paint.</summary>
    const float StillSeconds = 0.2f;
    /// <summary>It is slow once it has been painted for the first of these, in seconds, with the second still to go as it is getting on (authored).</summary>
    const float SlowAfter = 0.35f, SlowLeft = 0.5f;

    static readonly Color32 Nothing = new(9, 12, 16, 255);
    static readonly Color Sea = new(0.072f, 0.118f, 0.165f), Rock = new(0.30f, 0.29f, 0.28f);

    readonly int high;
    readonly double aspect;
    readonly Texture2D ground, night;
    readonly Color32[] pixels, dark;
    int row, nightTick = -99999;

    PlanetLayer? layer;
    /// <summary>What <see cref="ground"/> shows, and what is being painted to take its place, if anything is.</summary>
    FlatMapRule? frame, next;
    /// <summary>The part of it that is looked at: all of it, but for what has been moved and is not painted yet.</summary>
    FlatMapWindow window = FlatMapWindow.Whole;
    IReadOnlyList<PlanetTile> held = System.Array.Empty<PlanetTile>();
    float movedAt, startedAt;

    NearestTile? walker;
    int coloured = -1;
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
    }

    // ---- What it shows ----

    /// <summary>Whether the player has moved it. It then stays where it was put until <see cref="Fit"/>.</summary>
    public bool ByHand { get; private set; }

    /// <summary>How much of the new stretch is painted, from 0 to 1, where the painting is slow; null where it is done, or about to be.</summary>
    public float? Slow { get; private set; }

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
        List<Globe3> at = held.Where(place => place.Valid && place.Layer == surface).Select(NearestTile.AtOf).ToList();
        FlatMapRule? now = layer == surface ? next ?? frame : null;
        if (now != null && (at.Count == 0 || !closer && at.All(place => now.Shows(place, 0.03)))) return;
        var wanted = FlatMapRule.Holding(at, aspect, LeastTiles * surface.AverageTileSize / surface.Radius);
        if (now != null && now.Same(wanted) && (next != null || window == FlatMapWindow.Whole)) return;
        if (layer != surface)
        {
            (layer, frame) = (surface, null);
            walker = new NearestTile(surface);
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
        double least = LeastTilesByHand * layer.AverageTileSize / layer.Radius / frame.HalfWidth, most = FlatMapRule.Widest(aspect) / frame.HalfWidth;
        double size = System.Math.Clamp(window.Size / times, System.Math.Min(least, window.Size), System.Math.Max(most, window.Size));
        if (System.Math.Abs(size - window.Size) > 1e-9) Move(window.Sized(size, x, y));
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
        Slow = null;
    }

    /// <summary>Where a tile is in a rectangle the map is drawn in, or null when it is not on the map.</summary>
    public Vector2? At(PlanetTile place, Rect rect) => Towards(place, rect) is { } at && at.x >= rect.x && at.x <= rect.xMax && at.y >= rect.y && at.y <= rect.yMax ? at : null;

    /// <summary>The same for a place outside what is seen as well: where a line to it goes.</summary>
    public Vector2? Towards(PlanetTile place, Rect rect)
    {
        if (frame == null || !place.Valid || place.Layer != layer) return null;
        (double pictureX, double pictureY) = frame.At(NearestTile.AtOf(place));
        (double x, double y) = window.Seen(pictureX, pictureY);
        return new Vector2(rect.x + (float)x * rect.width, rect.y + (float)y * rect.height);
    }

    /// <summary>Draws it in a rectangle that cuts off what lies outside it (a group of its own): moved, the picture reaches beyond.</summary>
    public void Draw(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (next == null && window != FlatMapWindow.Whole && Time.realtimeSinceStartup - movedAt >= StillSeconds && frame?.Through(window) is { } moved) Begin(moved);
        Paint();
        Night();
        (double left, double top) = window.Seen(0, 0);
        var picture = new Rect(rect.x + (float)left * rect.width, rect.y + (float)top * rect.height, rect.width / (float)window.Size, rect.height / (float)window.Size);
        if (!picture.Overlaps(rect)) return;
        GUI.DrawTexture(picture, ground);
        GUI.DrawTexture(picture, night);
    }

    // ---- Painting ----

    void Begin(FlatMapRule what)
    {
        next = what;
        row = 0;
        coloured = -1;
        Slow = null;
        startedAt = Time.realtimeSinceStartup;
    }

    void Paint()
    {
        if (next == null || layer == null) return;
        long until = Stopwatch.GetTimestamp() + (long)((Find.TickManager.Paused ? PausedBudgetMs : BudgetMs) / 1000.0 * Stopwatch.Frequency);
        double across = 2 * next.HalfWidth / Width;
        while (row < high && Stopwatch.GetTimestamp() < until)
        {
            // From the top down; a texture's first row is its lowest.
            int start = (high - 1 - row) * Width;
            for (int x = 0; x < Width; x++) pixels[start + x] = next.From((x + 0.5) / Width, (row + 0.5) / high) is { } at ? Pixel(at, across) : Nothing;
            row++;
        }
        float taken = Time.realtimeSinceStartup - startedAt, done = row / (float)high;
        if (row < high)
        {
            // Once it has been said to be slow it is, until it is done: a box that came and went would be worse than none.
            if (Slow != null || taken > SlowAfter && taken * (1f - done) > SlowLeft * done) Slow = done;
            return;
        }
        ground.SetPixels32(pixels);
        ground.Apply(false);
        if (Slow != null && Seen.Wants("radio.mail-map-slow")) Seen.Note("radio.mail-map-slow", null, "painted in " + taken.ToString("0.0") + " s");
        (frame, next, window, nightTick, Slow) = (next, null, FlatMapWindow.Whole, -99999, null);
        if (ByHand)
        {
            if (Seen.Wants("radio.mail-map-moved")) Seen.Note("radio.mail-map-moved", null, Painted());
        }
        else if (Seen.Wants("radio.mail-map")) Seen.Note("radio.mail-map", null, Painted());
    }

    string Painted() => "painted, " + (frame!.HalfWidth * layer!.Radius / layer.AverageTileSize).ToString("0") + " tiles from its middle to its edge";

    Color32 Pixel(Globe3 at, double across)
    {
        if (walker == null || !walker.Reach(at)) return Nothing;
        if (coloured != walker.Tile)
        {
            coloured = walker.Tile;
            colour = ColourOf(layer![coloured], coloured);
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
        int wide = night.width, tall = night.height;
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
                dark[(tall - 1 - y) * wide + x] = new Color32(3, 6, 16, frame.From((x + 0.5) / wide, (y + 0.5) / tall) is { } at ? (byte)(FlatMapRule.Night(at, sun) * 150) : (byte)0);
        night.SetPixels32(dark);
        night.Apply(false);
    }
}
