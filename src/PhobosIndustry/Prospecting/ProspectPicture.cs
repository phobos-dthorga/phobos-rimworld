using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>How a tile of the resource picture came by its mark.</summary>
public enum ProspectMark
{
    /// <summary>Known ground: a flat colour, by its grade.</summary>
    Known,
    /// <summary>Country that could hold it, by what anybody can see (PR5): thin lines.</summary>
    Could,
    /// <summary>What people at a bench make of it (PR13): dots, by its grade.</summary>
    Estimate,
}

/// <summary>One tile of the resource picture.</summary>
public readonly record struct ProspectCell(ProspectMark Mark, GroundKnown Known, ProspectReading Reading);

/// <summary>
/// What is known of one resource, tile by tile (D'thorga Industry 0.21.0; PR4 to PR6 in docs/development/world/prospecting.md): what the survey desk lists and the world map
/// shows. One resource at a time. Nothing here is saved but which was chosen, which the surveys keep.
/// <para>Cost: nothing with no resource chosen, and nothing off the world map but the choice. When one is chosen, each known tile and each tile of the country round the colony's places is read once, at most
/// <see cref="BudgetMs"/> milliseconds of each frame, and after that only a tile somebody learned something of. The picture is drawn again at most twice a second while it grows.</para>
/// </summary>
public static class ProspectPicture
{
    /// <summary>The time a frame may spend on reading tiles [A].</summary>
    const float BudgetMs = 1.5f;
    /// <summary>How far round the colony's places the likely country is shown, in tiles, and the most tiles of it [A].</summary>
    public const int CountryTiles = 60, MostCountry = 14000;
    /// <summary>The least time between two drawings while the picture grows, in seconds [A].</summary>
    const float DrawEvery = 0.5f;
    /// <summary>The time between two known tiles with Realistic Ore Generation, in seconds [A]: each one's first answer there walks the whole world (PR27).</summary>
    const float DearEvery = 0.15f;

    static readonly Dictionary<int, ProspectCell> cells = new();
    static readonly Queue<int> toRead = new();
    static ProspectResource? chosen;
    static World? world;
    static bool changed, countryDone;
    static float drawnAt, dearAt;

    /// <summary>Goes up when what is drawn changed.</summary>
    public static int Version { get; private set; }

    /// <summary>What is looked for now; null for nothing.</summary>
    public static ProspectResource? Chosen
    {
        get
        {
            Same();
            return chosen;
        }
    }

    public static IReadOnlyDictionary<int, ProspectCell> Cells => cells;

    /// <summary>Whether tiles are still being read.</summary>
    public static bool Working => toRead.Count > 0 || chosen != null && !countryDone;

    /// <summary>Follows the world and the saved choice: a load, or a new world, starts the picture again.</summary>
    static void Same()
    {
        ProspectResource? saved = ProspectResource.Of(GameComponent_PhobosGroundSurveys.Current?.Sought);
        if (world == Find.World && chosen == saved) return;
        (world, chosen) = (Find.World, saved);
        Begin();
    }

    public static void Choose(ProspectResource? what)
    {
        if (GameComponent_PhobosGroundSurveys.Current is not { } surveys) return;
        surveys.Sought = what?.Key ?? "";
        Same();
    }

    static void Begin()
    {
        cells.Clear();
        toRead.Clear();
        countryDone = false;
        (changed, drawnAt) = (true, 0f);
        if (chosen == null || GameComponent_PhobosGroundSurveys.Current is not { } surveys) return;
        foreach (int tile in surveys.KnownTiles) toRead.Enqueue(tile);
    }

    /// <summary>Something was learned of these tiles.</summary>
    internal static void Learned(IEnumerable<int> tiles)
    {
        if (chosen == null || world != Find.World) return;
        foreach (int tile in tiles) toRead.Enqueue(tile);
    }

    /// <summary>Works out the country round the colony's places again: it has moved, or built.</summary>
    public static void LookRoundAgain() => countryDone = false;

    /// <summary>Reads a few tiles more; from the world map's own update, so nothing is spent off it.</summary>
    internal static void Update()
    {
        if (Chosen is not { } what || GameComponent_PhobosGroundSurveys.Current is not { } surveys) return;
        if (!countryDone && toRead.Count == 0) Country();
        if (toRead.Count > 0)
        {
            using (PhobosTiming.Measure("resource picture")) Read(what, surveys);
        }
        if (!changed || Time.realtimeSinceStartup < drawnAt + DrawEvery) return;
        (changed, drawnAt) = (false, Time.realtimeSinceStartup);
        Version++;
    }

    static void Read(ProspectResource what, GameComponent_PhobosGroundSurveys surveys)
    {
        PlanetLayer layer = Find.WorldGrid.Surface;
        float until = Time.realtimeSinceStartup + BudgetMs / 1000f;
        while (toRead.Count > 0 && Time.realtimeSinceStartup < until)
        {
            var tile = new PlanetTile(toRead.Peek(), layer);
            GroundKnown known = surveys.KnownOf(tile);
            if (known != GroundKnown.Not && RealisticOres.Active)
            {
                if (Time.realtimeSinceStartup < dearAt + DearEvery) return;
                dearAt = Time.realtimeSinceStartup;
            }
            int id = toRead.Dequeue();
            if (known != GroundKnown.Not && what.Known(tile) is var reading && (!what.OnlyDeep || reading.Deep > 0)) cells[id] = new ProspectCell(ProspectMark.Known, known, reading);
            else if (surveys.EstimateOf(what.Key, id) is { } guess) cells[id] = new ProspectCell(ProspectMark.Estimate, known, new ProspectReading(guess.Ratio, 0.0, 0.0));
            else if (what.Could(tile)) cells[id] = new ProspectCell(ProspectMark.Could, known, default);
            else if (!cells.Remove(id)) continue;
            changed = true;
        }
    }

    static void Country()
    {
        countryDone = true;
        PlanetLayer layer = Find.WorldGrid.Surface;
        var seen = new HashSet<int>();
        foreach (PlanetTile place in Places())
        {
            layer.Filler.FloodFill(place, static _ => true, (tile, away) =>
            {
                if (away > CountryTiles || seen.Count >= MostCountry) return true;
                if (seen.Add(tile.tileId) && !cells.ContainsKey(tile.tileId) && GameComponent_PhobosGroundSurveys.Surveyable(tile)) toRead.Enqueue(tile.tileId);
                return false;
            });
        }
        changed = true;
    }

    /// <summary>The colony's places on the surface: its homes and outposts with a map, then its caravans.</summary>
    public static IEnumerable<PlanetTile> Places()
    {
        PlanetLayer layer = Find.WorldGrid.Surface;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == layer) yield return map.Tile;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && caravan.Tile.Valid && caravan.Tile.Layer == layer) yield return caravan.Tile;
    }
}

/// <summary>The colours of the resource picture and of the desk's rows: of each grade, from pale to strong, of ground known to hold none, and of country that could hold it [A].</summary>
public static class ProspectColours
{
    public static readonly Color None = new(0.75f, 0.78f, 0.82f), Poor = new(1f, 0.93f, 0.62f), Fair = new(1f, 0.62f, 0.14f), Rich = new(0.93f, 0.12f, 0.42f), Could = new(1f, 1f, 1f);

    public static Color Of(GroundGrade grade) => grade switch { GroundGrade.Rich => Rich, GroundGrade.Fair => Fair, GroundGrade.Poor => Poor, _ => None };
}

/// <summary>How the resource picture looks: three patterns, so what is known, what could be and what is only thought are told apart without their colours.</summary>
[StaticConstructorOnStartup]
public static class ProspectLook
{
    /// <summary>How solid each is drawn [A].</summary>
    const float NoneSolid = 0.16f, PoorSolid = 0.42f, FairSolid = 0.55f, RichSolid = 0.7f;

    const int Size = 64;

    internal static Color32 Drawn(GroundGrade grade)
    {
        Color colour = ProspectColours.Of(grade);
        colour.a = grade switch { GroundGrade.Rich => RichSolid, GroundGrade.Fair => FairSolid, GroundGrade.Poor => PoorSolid, _ => NoneSolid };
        return colour;
    }

    internal static readonly Material Fill = new(WorldMaterials.VertexColorTransparent) { renderQueue = WorldMaterials.WorldObjectRenderQueue - 16 };

    static readonly Texture2D Lines = Make("PhobosProspectLines", static (x, y) => (x + y) % 16 < 2);
    static readonly Texture2D Dots = Make("PhobosProspectDots", static (x, y) =>
    {
        int dx = x % 16 - 8, dy = y % 16 - 8;
        return dx * dx + dy * dy <= 14;
    });

    internal static readonly Material CouldLines = Over(Lines, new Color(1f, 1f, 1f, 0.34f));
    static readonly Material PoorDots = Over(Dots, Strong(ProspectColours.Poor)), FairDots = Over(Dots, Strong(ProspectColours.Fair)), RichDots = Over(Dots, Strong(ProspectColours.Rich)), NoneDots = Over(Dots, new Color(ProspectColours.None.r, ProspectColours.None.g, ProspectColours.None.b, 0.3f));

    internal static Material DotsOf(GroundGrade grade) => grade switch { GroundGrade.Rich => RichDots, GroundGrade.Fair => FairDots, GroundGrade.Poor => PoorDots, _ => NoneDots };

    static Color Strong(Color colour) => new(colour.r, colour.g, colour.b, 0.85f);

    static Material Over(Texture2D texture, Color colour) =>
        MaterialPool.MatFrom(new MaterialRequest(texture, ShaderDatabase.WorldOverlayTransparent, colour) { renderQueue = WorldMaterials.WorldObjectRenderQueue - 15 });

    static Texture2D Make(string name, System.Func<int, int, bool> marked)
    {
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = name };
        var pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) pixels[y * Size + x] = marked(x, y) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static ProspectLook()
    {
        // Added in code, as territory's is, so every planet layer Def another mod adds is covered too.
        foreach (PlanetLayerDef layer in DefDatabase<PlanetLayerDef>.AllDefsListForReading)
            if (!layer.isSpace && layer.worldDrawLayers != null && !layer.worldDrawLayers.Contains(typeof(WorldDrawLayer_PhobosProspect))) layer.worldDrawLayers.Add(typeof(WorldDrawLayer_PhobosProspect));
    }
}

/// <summary>
/// The resource picture on the globe (D'thorga Industry 0.21.0; PR4). Presentation only: <see cref="ProspectPicture"/> works it out.
/// <para>Cost: with nothing chosen, not visible, so the game neither builds nor draws it. Else a few points a tile, built again only when the picture changed.</para>
/// </summary>
public class WorldDrawLayer_PhobosProspect : WorldDrawLayer
{
    /// <summary>How far above the globe it sits: over territory, under the radio's cover picture [A].</summary>
    const float Lift = 0.028f, PatternLift = 0.029f;
    /// <summary>How many world units one repeat of a pattern covers [A].</summary>
    const float Repeat = 1.3f;

    readonly List<Vector3> verts = new();
    int drawn = -1;

    static bool Showing(PlanetLayer? layer) => GameComponent_PhobosGroundSurveys.Current is { ShowSought: true, Sought.Length: > 0 } && layer != null && layer == Find.WorldGrid?.Surface;

    public override bool VisibleWhenLayerNotSelected => false;
    public override bool VisibleInBackground => false;
    public override bool Visible => base.Visible && Showing(planetLayer);
    public override bool ShouldRegenerate => Visible && (dirty || drawn != ProspectPicture.Version);

    public override IEnumerable Regenerate()
    {
        foreach (object item in base.Regenerate()) yield return item;
        drawn = ProspectPicture.Version;
        if (!Showing(planetLayer)) yield break;
        WorldGrid grid = Find.WorldGrid;
        foreach (KeyValuePair<int, ProspectCell> one in ProspectPicture.Cells)
        {
            grid.GetTileVertices(new PlanetTile(one.Key, planetLayer), verts);
            switch (one.Value.Mark)
            {
                case ProspectMark.Known: Polygon(GetSubMesh(ProspectLook.Fill), ProspectLook.Drawn(one.Value.Reading.Grade)); break;
                case ProspectMark.Could: Pattern(GetSubMesh(ProspectLook.CouldLines)); break;
                case ProspectMark.Estimate: Pattern(GetSubMesh(ProspectLook.DotsOf(one.Value.Reading.Grade))); break;
            }
        }
        FinalizeMesh(MeshParts.All);
        if (Seen.Wants("industry.prospect-picture"))
            Seen.Note("industry.prospect-picture", null, ProspectPicture.Chosen?.Label ?? "", null, new[]
            {
                new KeyValuePair<string, double>("known", ProspectPicture.Cells.Values.Count(static cell => cell.Mark == ProspectMark.Known)),
                new KeyValuePair<string, double>("could", ProspectPicture.Cells.Values.Count(static cell => cell.Mark == ProspectMark.Could)),
            });
    }

    void Polygon(LayerSubMesh mesh, Color32 colour)
    {
        int first = mesh.verts.Count;
        for (int v = 0, count = verts.Count; v < count; v++)
        {
            mesh.verts.Add(verts[v] + verts[v].normalized * Lift);
            mesh.colors.Add(colour);
            Triangle(mesh, first, v, count);
        }
    }

    /// <summary>A pattern laid on across the two axes of the world the tile faces least, so it runs on unbroken between tiles, as territory's hatching does.</summary>
    void Pattern(LayerSubMesh mesh)
    {
        int first = mesh.verts.Count;
        Vector3 facing = Vector3.zero;
        foreach (Vector3 v in verts) facing += v;
        facing = new Vector3(Mathf.Abs(facing.x), Mathf.Abs(facing.y), Mathf.Abs(facing.z));
        for (int v = 0, count = verts.Count; v < count; v++)
        {
            Vector3 at = verts[v];
            mesh.verts.Add(at + at.normalized * PatternLift);
            Vector2 uv = facing.x >= facing.y && facing.x >= facing.z ? new Vector2(at.y, at.z) : facing.y >= facing.z ? new Vector2(at.x, at.z) : new Vector2(at.x, at.y);
            mesh.uvs.Add(uv / Repeat);
            Triangle(mesh, first, v, count);
        }
    }

    static void Triangle(LayerSubMesh mesh, int first, int v, int count)
    {
        if (v >= count - 2) return;
        mesh.tris.Add(first + v + 2);
        mesh.tris.Add(first + v + 1);
        mesh.tris.Add(first);
    }
}
