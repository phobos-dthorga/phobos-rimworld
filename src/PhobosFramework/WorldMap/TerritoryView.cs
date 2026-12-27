using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// How territory looks (Framework 0.695.0; docs/development/territories.md, TE7): its button's icon, and the faint cross-hatching over a town held until
/// the peace (the owner's card T3), drawn in code at start-up as plain lines, so no picture file is shipped for it.
/// </summary>
[StaticConstructorOnStartup]
public static class TerritoryLook
{
    /// <summary>Where the button's own icon will ship; the game's world features icon stands in until it is drawn.</summary>
    public const string IconPath = "Phobos/Framework/UI/Territory";

    /// <summary>Lines of the hatching across one texture, each way, and how see-through they are (authored: faint).</summary>
    const int HatchSize = 64, HatchLines = 4;
    const float HatchAlpha = 0.45f;
    /// <summary>How much paler a held town's land is than its holder's own: a share of the way to white (authored).</summary>
    public const float HeldPaler = 0.45f;
    /// <summary>How much more opaque a border is than the fill, and how far into a tile it reaches (authored).</summary>
    public const float BorderStrength = 2.6f, BorderInset = 0.16f;

    static Texture2D? icon;

    public static Texture2D Icon => icon ??= ContentFinder<Texture2D>.Get(IconPath, false) ?? TexButton.ShowWorldFeatures;

    public static readonly Texture2D Hatch = MakeHatch();

    public static readonly Material Fill = new(WorldMaterials.VertexColorTransparent) { renderQueue = WorldMaterials.WorldObjectRenderQueue - 20 };

    public static readonly Material Hatching = MaterialPool.MatFrom(new MaterialRequest(Hatch, ShaderDatabase.WorldOverlayTransparent, new Color(1f, 1f, 1f, HatchAlpha))
    {
        renderQueue = WorldMaterials.WorldObjectRenderQueue - 19,
    });

    /// <summary>Two sets of diagonal lines, one each way, two pixels wide, on clear ground; it repeats seamlessly.</summary>
    static Texture2D MakeHatch()
    {
        var texture = new Texture2D(HatchSize, HatchSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "PhobosTerritoryHatch" };
        int every = HatchSize / HatchLines;
        var pixels = new Color32[HatchSize * HatchSize];
        for (int y = 0; y < HatchSize; y++)
            for (int x = 0; x < HatchSize; x++)
            {
                bool line = (x + y) % every < 2 || (x - y + HatchSize) % every < 2;
                pixels[y * HatchSize + x] = line ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static TerritoryLook()
    {
        // TE7: drawn on the surface; added in code, as the power lines are, so every planet layer Def another mod adds is covered too.
        foreach (PlanetLayerDef layer in DefDatabase<PlanetLayerDef>.AllDefsListForReading)
            if (!layer.isSpace && layer.worldDrawLayers != null && !layer.worldDrawLayers.Contains(typeof(WorldDrawLayer_PhobosTerritory))) layer.worldDrawLayers.Add(typeof(WorldDrawLayer_PhobosTerritory));
    }
}

/// <summary>
/// The picture of territory on the world map (Framework 0.695.0; TE7, TE8): each faction's land shaded in its colour, semi-transparent, with a brighter
/// line along its edges; a town held until the peace in its holder's colour, paler and faintly cross-hatched, inside its owner's border line. Nobody's
/// land is left clear. On from the start (the owner's card T4); its button hides it.
/// <para>Cost: the mesh is made again only when the land is worked out again (<see cref="Territory.Version"/>) or the shading setting changes, never on a
/// timer: about six points for each held tile, four more for each edge of a border. With the picture hidden, or the world map closed, nothing.</para>
/// </summary>
public class WorldDrawLayer_PhobosTerritory : WorldDrawLayer
{
    /// <summary>How far above the globe the shading sits (authored: under the radio cover picture's, over the ground).</summary>
    const float Lift = 0.022f, HatchLift = 0.024f, BorderLift = 0.026f;
    /// <summary>How many world units one repeat of the hatching covers: about two tiles on a world of the owner's size (authored).</summary>
    const float HatchRepeat = 1.1f;
    /// <summary>A border strip's two triangles over its corners a, b, b inward, a inward: as they go, or the other way round.</summary>
    static readonly int[] StripSame = { 0, 1, 2, 0, 2, 3 }, StripReversed = { 0, 2, 1, 0, 3, 2 };

    readonly List<Vector3> verts = new();
    readonly List<PlanetTile> beside = new();
    readonly Dictionary<int, Color32> fills = new(), paler = new(), borders = new();
    int drawn = -1;
    float drawnShading = -1f;

    public override bool VisibleWhenLayerNotSelected => false;
    public override bool VisibleInBackground => false;
    public override bool Visible => base.Visible && TerritoryPicture.Showing(planetLayer);
    public override bool ShouldRegenerate => Visible && (dirty || drawn != Territory.Version || drawnShading != FrameworkMod.Settings.territoryShading);

    public override IEnumerable Regenerate()
    {
        foreach (object item in base.Regenerate()) yield return item;
        drawn = Territory.Version;
        float shading = drawnShading = FrameworkMod.Settings.territoryShading;
        fills.Clear();
        paler.Clear();
        borders.Clear();
        if (!TerritoryPicture.Showing(planetLayer) || GameComponent_PhobosTerritory.Current is not { Map: { } map } store) yield break;
        byte fillAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(shading * 255f), 0, 255);
        byte borderAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(shading * TerritoryLook.BorderStrength * 255f), 0, 255);
        WorldGrid grid = Find.WorldGrid;
        int[] seedOf = map.SeedOf;
        for (int node = 0; node < seedOf.Length; node++)
        {
            int s = seedOf[node];
            if (s < 0) continue;
            TerritorySeed seed = map.Seeds[s];
            Color32 colour = seed.Occupied ? Colour(paler, seed.Holder, store, TerritoryLook.HeldPaler, fillAlpha) : Colour(fills, seed.Holder, store, 0f, fillAlpha);
            var tile = new PlanetTile(node, planetLayer);
            grid.GetTileVertices(tile, verts);
            Polygon(GetSubMesh(TerritoryLook.Fill), colour, Lift);
            if (seed.Occupied) Hatch(GetSubMesh(TerritoryLook.Hatching));
            Borders(tile, map, seed, Colour(borders, seed.Owner, store, 0.2f, borderAlpha));
        }
        FinalizeMesh(MeshParts.All);
    }

    static Color32 Colour(Dictionary<int, Color32> kept, int faction, GameComponent_PhobosTerritory store, float toWhite, byte alpha)
    {
        if (kept.TryGetValue(faction, out Color32 colour)) return colour;
        Color holder = store.FactionOf(faction)?.Color ?? Color.gray;
        Color32 made = Color.Lerp(holder, Color.white, toWhite);
        made.a = alpha;
        return kept[faction] = made;
    }

    void Polygon(LayerSubMesh mesh, Color32 colour, float lift)
    {
        int first = mesh.verts.Count;
        for (int v = 0, count = verts.Count; v < count; v++)
        {
            mesh.verts.Add(verts[v] + verts[v].normalized * lift);
            mesh.colors.Add(colour);
            if (v >= count - 2) continue;
            mesh.tris.Add(first + v + 2);
            mesh.tris.Add(first + v + 1);
            mesh.tris.Add(first);
        }
    }

    /// <summary>The hatching laid on by box projection: across the two world axes the tile faces least, so it runs on unbroken between tiles.</summary>
    void Hatch(LayerSubMesh mesh)
    {
        int first = mesh.verts.Count;
        Vector3 centre = Vector3.zero;
        foreach (Vector3 v in verts) centre += v;
        Vector3 facing = new(Mathf.Abs(centre.x), Mathf.Abs(centre.y), Mathf.Abs(centre.z));
        for (int v = 0, count = verts.Count; v < count; v++)
        {
            Vector3 at = verts[v];
            mesh.verts.Add(at + at.normalized * HatchLift);
            Vector2 uv = facing.x >= facing.y && facing.x >= facing.z ? new Vector2(at.y, at.z) : facing.y >= facing.z ? new Vector2(at.x, at.z) : new Vector2(at.x, at.y);
            mesh.uvs.Add(uv / HatchRepeat);
            if (v >= count - 2) continue;
            mesh.tris.Add(first + v + 2);
            mesh.tris.Add(first + v + 1);
            mesh.tris.Add(first);
        }
    }

    /// <summary>A strip just inside each edge of a tile whose neighbour across it is held by another, or by another's town held for it, or by nobody.</summary>
    void Borders(PlanetTile tile, TerritoryMap map, TerritorySeed seed, Color32 colour)
    {
        planetLayer.GetTileNeighbors(tile, beside);
        bool any = false;
        foreach (PlanetTile next in beside)
            if (Differs(map, seed, next.tileId))
            {
                any = true;
                break;
            }
        if (!any) return;
        LayerSubMesh mesh = GetSubMesh(TerritoryLook.Fill);
        Vector3 centre = planetLayer.GetTileCenter(tile);
        // Which way round the fill's first triangle goes (as Polygon lays it, and as the game lays its own tiles): the strips go the same way, so
        // the far side of the globe turns them away and the game leaves them undrawn (0.698.1: wound both ways, they showed through the sea).
        float facing = Mathf.Sign(Vector3.Dot(Vector3.Cross(verts[1] - verts[2], verts[0] - verts[2]), centre));
        for (int v = 0, count = verts.Count; v < count; v++)
        {
            Vector3 a = verts[v], b = verts[(v + 1) % count], middle = (a + b) * 0.5f;
            // The neighbour across this edge is the one whose centre lies nearest the edge's middle.
            int across = -1;
            float nearest = float.MaxValue;
            foreach (PlanetTile next in beside)
            {
                float apart = (planetLayer.GetTileCenter(next) - middle).sqrMagnitude;
                if (apart >= nearest) continue;
                nearest = apart;
                across = next.tileId;
            }
            if (across < 0 || !Differs(map, seed, across)) continue;
            Vector3 aIn = Vector3.Lerp(a, centre, TerritoryLook.BorderInset), bIn = Vector3.Lerp(b, centre, TerritoryLook.BorderInset);
            int first = mesh.verts.Count;
            foreach (Vector3 corner in new[] { a, b, bIn, aIn })
            {
                mesh.verts.Add(corner + corner.normalized * BorderLift);
                mesh.colors.Add(colour);
            }
            // One way round only, matching the fill: a strip wound both ways always shows one face, and the sea does not hide the far side.
            bool same = Mathf.Sign(Vector3.Dot(Vector3.Cross(b - a, bIn - a), centre)) == facing;
            foreach (int corner in same ? StripSame : StripReversed) mesh.tris.Add(first + corner);
        }
    }

    static bool Differs(TerritoryMap map, TerritorySeed seed, int node)
    {
        if (node < 0 || node >= map.SeedOf.Length || map.SeedOf[node] < 0) return true;
        TerritorySeed other = map.Seeds[map.SeedOf[node]];
        return other.Holder != seed.Holder || other.Owner != seed.Owner;
    }
}

/// <summary>Whether the picture is shown, and its button's words (TE8). Presentation only: it asks <see cref="Territory"/>.</summary>
public static class TerritoryPicture
{
    /// <summary>Whether the picture draws on a layer: territory on, the player's choice to show it, and the surface.</summary>
    public static bool Showing(PlanetLayer? layer) => Territory.On && FrameworkMod.Settings.showTerritory && layer != null && layer == Find.WorldGrid?.Surface;

    /// <summary>The button's tip: what the picture shows, how much land is held and when it was last worked out.</summary>
    public static string Tip()
    {
        string what = "PhobosFramework_TerritoryToggle".Translate();
        if (Territory.WorkedOutAt < 0) return what + "\n\n" + "PhobosFramework_TerritoryToggleWaiting".Translate();
        (int tiles, int holders) = Territory.Held;
        string ago = (Find.TickManager.TicksGame - Territory.WorkedOutAt).ToStringTicksToPeriod();
        return what + "\n\n" + "PhobosFramework_TerritoryToggleHeld".Translate(tiles.Named("TILES"), holders.Named("HOLDERS"), ago.Named("PERIOD"));
    }

    /// <summary>The line a world tile's inspect text gains (TE9), or null at open sea with nobody's waters.</summary>
    public static string? Line(PlanetTile tile)
    {
        if (!Territory.On || !tile.Valid || tile.Layer != Find.WorldGrid.Surface) return null;
        bool water = Find.WorldGrid[tile].WaterCovered;
        if (Territory.HolderAt(tile) is not { } holder) return water ? null : "PhobosFramework_TerritoryNobodys".Translate();
        string town = Territory.TownAt(tile)?.LabelCap ?? "";
        if (Territory.Occupied(tile) && Territory.OwnerAt(tile) is { } owner)
            return (water ? "PhobosFramework_TerritoryWatersHeld" : "PhobosFramework_TerritoryLandHeld").Translate(owner.Name.Named("OWNER"), town.Named("TOWN"), holder.Name.Named("FACTION"));
        return (water ? "PhobosFramework_TerritoryWatersOf" : "PhobosFramework_TerritoryLandOf").Translate(holder.Name.Named("FACTION"), town.Named("TOWN"));
    }

    /// <summary>The button pressed: the choice is kept in the settings, so hiding it once stays hidden (TE8).</summary>
    public static void Toggled()
    {
        LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
        if (Seen.Wants("world.territory-shown", null, FrameworkMod.Settings.showTerritory ? "shown" : "hidden"))
            Seen.Note("world.territory-shown", null, "territory " + (FrameworkMod.Settings.showTerritory ? "shown" : "hidden"), FrameworkMod.Settings.showTerritory ? "shown" : "hidden");
    }
}

/// <summary>
/// Adds territory's button to the world map's own overlay buttons, bottom right (TE8), while territory is worked out at all, and then every button
/// another part or mod has added to <see cref="Kit.KitWorldButtons"/> (Framework 0.847.0: launch control's), so no second patch is written there. A
/// postfix: the game has no way to add a button there.
/// </summary>
[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls), new[] { typeof(WidgetRow), typeof(bool) })]
public static class Patch_PlaySettings_DoPlaySettingsGlobalControls_Territory
{
    public static void Postfix(WidgetRow row, bool worldView)
    {
        if (!worldView || row == null) return;
        if (Territory.On)
        {
            bool was = FrameworkMod.Settings.showTerritory;
            row.ToggleableIcon(ref FrameworkMod.Settings.showTerritory, TerritoryLook.Icon, TerritoryPicture.Tip(), SoundDefOf.Mouseover_ButtonToggle);
            if (was != FrameworkMod.Settings.showTerritory) TerritoryPicture.Toggled();
        }
        Kit.KitWorldButtons.Draw(row);
    }
}

/// <summary>
/// A world tile's inspect text gains one line: whose land it is, from which town, or nobody's (TE9); and then whatever other parts and mods say of the tile
/// (<see cref="TileLines"/>, Framework 0.911.0), so no second patch is written there. A postfix: the text is the game's own.
/// </summary>
[HarmonyPatch(typeof(WorldInspectPane), "TileInspectString", MethodType.Getter)]
public static class Patch_WorldInspectPane_TileInspectString_Territory
{
    public static void Postfix(ref string __result)
    {
        if (Find.WorldSelector?.SelectedTile is not { Valid: true } tile) return;
        if (TerritoryPicture.Line(tile) is { } line) __result = __result + "\n" + line;
        TileLines.Add(tile, ref __result);
    }
}
