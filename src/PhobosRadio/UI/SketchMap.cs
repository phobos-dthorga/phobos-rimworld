using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A sketch map in a letter (Radio 0.191.0; docs/development/radio-mail.md, ML26): the country between home and somewhere a town knows of, in ink on their paper, with a dotted way and a
/// red cross. The shores, hills, woods and dunes are the planet's own, where they really are; <see cref="SketchMapArt"/> draws them.
/// <para>Cost: painted once when the letter is opened, at most <see cref="BudgetMs"/> a frame for some ten frames; then one texture, let go with the window.</para>
/// </summary>
sealed class SketchMap
{
    public const int Wide = 460, High = 280;
    const double BudgetMs = 2.0;
    /// <summary>The closest it comes, in tiles from its middle to its edge, and how far a town may be from the place to be on it at all [authored].</summary>
    const double LeastTiles = 11;
    const float TownTiles = 70f;

    static readonly Color Cross = new(0.72f, 0.12f, 0.10f);

    readonly FlatMapRule frame;
    readonly PlanetLayer layer;
    readonly KitNearestTile walker;
    readonly WorldObject? town;
    readonly PlanetTile home, site;
    readonly string homeName, siteName;
    readonly bool[] water = new bool[Wide * High];
    readonly List<SketchMark> marks = new();
    readonly HashSet<int> met = new();
    int row;
    Texture2D? picture;

    public int Quest { get; }

    public SketchMap(int quest, MapParent home, string homeName, WorldObject? town, WorldObject site)
    {
        Quest = quest;
        (this.home, this.homeName, this.site, siteName) = (home.Tile, homeName, site.Tile, site.LabelCap);
        layer = site.Tile.Layer;
        this.town = town is { Destroyed: false } && town.Tile.Layer == layer && WorldPlaces.TilesApart(town.Tile, site.Tile) <= TownTiles ? town : null;
        var places = new List<PlanetTile> { site.Tile };
        if (home.Tile.Layer == layer) places.Add(home.Tile);
        if (this.town != null) places.Add(this.town.Tile);
        frame = FlatMapRule.Holding(places.Select(KitNearestTile.AtOf).ToList(), Wide / (double)High, LeastTiles * layer.AverageTileSize / layer.Radius);
        walker = new KitNearestTile(layer);
    }

    public void Free()
    {
        if (picture != null) Object.Destroy(picture);
        picture = null;
    }

    // ---- Painting ----

    void Paint()
    {
        if (picture != null) return;
        long until = Stopwatch.GetTimestamp() + (long)(BudgetMs / 1000.0 * Stopwatch.Frequency);
        while (row < High && Stopwatch.GetTimestamp() < until)
        {
            for (int x = 0; x < Wide; x++)
                if (frame.From((x + 0.5) / Wide, (row + 0.5) / High) is { } at && walker.Reach(at))
                {
                    Tile ground = layer[walker.Tile];
                    water[row * Wide + x] = ground.WaterCovered;
                    if (!ground.WaterCovered && met.Add(walker.Tile)) Meet(ground);
                }
            row++;
        }
        if (row < High) return;
        byte[] ink = SketchMapArt.Draw(Wide, High, water, SketchMapArt.Spaced(marks));
        var pixels = new Color32[Wide * High];
        // A texture's first row is its lowest.
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++) pixels[(High - 1 - y) * Wide + x] = new Color32(255, 255, 255, ink[y * Wide + x]);
        picture = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosSketchMap" };
        picture.SetPixels32(pixels);
        picture.Apply(false, true);
        if (Seen.Wants("radio.mail-sketch")) Seen.Note("radio.mail-sketch", null, siteName + ", " + marks.Count + " tiles of land", null, new[] { new KeyValuePair<string, double>("marks", marks.Count) });
    }

    void Meet(Tile ground)
    {
        SketchGlyph glyph = ground.hilliness switch
        {
            Hilliness.Impassable => SketchGlyph.Peak,
            Hilliness.Mountainous => SketchGlyph.Mountain,
            Hilliness.LargeHills => SketchGlyph.Hill,
            _ => CardArtRule.Ground(ground.PrimaryBiome?.defName ?? "") switch
            {
                CardGround.Trees => SketchGlyph.Trees,
                CardGround.Swamp => SketchGlyph.Swamp,
                CardGround.Dunes => SketchGlyph.Dunes,
                CardGround.Snow => SketchGlyph.Snow,
                _ => SketchGlyph.None,
            },
        };
        if (glyph == SketchGlyph.None) return;
        (double x, double y) = frame.At(walker.At);
        marks.Add(new SketchMark((int)(x * Wide), (int)(y * High), glyph, Gen.HashCombineInt(walker.Tile, 7121) & 0xffff));
    }

    // ---- Drawing ----

    public void Draw(Rect rect, Color ink)
    {
        Color faded = new(ink.r, ink.g, ink.b, 0.45f);
        if (Event.current.type == EventType.Repaint) Paint();
        GUI.color = faded;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        if (picture == null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, faded)) Widgets.Label(rect, "PhobosRadioAsk_Sketching".Translate());
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = new Color(ink.r, ink.g, ink.b, 0.85f);
        GUI.DrawTexture(rect, picture);
        GUI.color = Color.white;
        Vector2 to = At(site, rect);
        if (home.Layer == layer)
        {
            Vector2 from = At(home, rect);
            Dots(from, to, ink);
            Turned(from, 4.5f, ink);
            Name(from, homeName, ink, rect);
        }
        if (town != null)
        {
            Vector2 at = At(town.Tile, rect);
            GUI.color = ink;
            GUI.DrawTexture(new Rect(at.x - 4f, at.y - 4f, 8f, 8f), MailPaper.Disc);
            GUI.color = Color.white;
            Name(at, town.LabelCap, ink, rect);
        }
        Widgets.DrawLine(to + new Vector2(-7f, -6f), to + new Vector2(7f, 7f), Cross, 3f);
        Widgets.DrawLine(to + new Vector2(-6f, 7f), to + new Vector2(7f, -7f), Cross, 3f);
        Name(to + new Vector2(0f, 4f), siteName, Cross, rect);
        // North is up, and a sketch says so.
        var north = new Vector2(rect.xMax - 18f, rect.y + 34f);
        Widgets.DrawLine(north, north + new Vector2(0f, -18f), ink, 1.5f);
        Widgets.DrawLine(north + new Vector2(0f, -18f), north + new Vector2(-4f, -11f), ink, 1.5f);
        Widgets.DrawLine(north + new Vector2(0f, -18f), north + new Vector2(4f, -11f), ink, 1.5f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, ink)) Widgets.Label(new Rect(north.x - 14f, north.y, 28f, 18f), "PhobosRadioAsk_North".Translate());
    }

    Vector2 At(PlanetTile tile, Rect rect)
    {
        (double x, double y) = frame.At(KitNearestTile.AtOf(tile));
        return new Vector2(rect.x + (float)x * rect.width, rect.y + (float)y * rect.height);
    }

    static void Dots(Vector2 from, Vector2 to, Color ink)
    {
        float long_ = (to - from).magnitude;
        for (float along = 12f; along < long_ - 11f; along += 8f)
        {
            Vector2 at = Vector2.Lerp(from, to, along / long_);
            Widgets.DrawBoxSolid(new Rect(at.x - 1.5f, at.y - 1.5f, 3f, 3f), ink);
        }
    }

    static void Turned(Vector2 at, float half, Color ink)
    {
        Vector2 up = at + new Vector2(0f, -half), right = at + new Vector2(half, 0f), down = at + new Vector2(0f, half), left = at + new Vector2(-half, 0f);
        Widgets.DrawLine(up, right, ink, 2f);
        Widgets.DrawLine(right, down, ink, 2f);
        Widgets.DrawLine(down, left, ink, 2f);
        Widgets.DrawLine(left, up, ink, 2f);
    }

    /// <summary>A name under a place, kept inside the map.</summary>
    static void Name(Vector2 at, string name, Color ink, Rect rect)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, ink))
        {
            float wide = Mathf.Min(Text.CalcSize(name).x + 6f, rect.width * 0.6f);
            float x = Mathf.Clamp(at.x - wide / 2f, rect.x + 2f, rect.xMax - wide - 2f), y = at.y + 24f > rect.yMax ? at.y - 25f : at.y + 6f;
            Widgets.Label(new Rect(x, y, wide, 18f), name.Truncate(wide));
        }
    }
}
