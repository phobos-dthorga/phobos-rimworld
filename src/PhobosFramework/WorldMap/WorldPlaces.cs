using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Places on the world map in the player's words, and how far they are in real terms (Framework 0.181.0; docs/development/vehicle-emergent-play.md):
/// for logbooks, causes and warnings that say where something happened and how far home is. Reads the game's own world objects and biomes,
/// so other mods' settlements and biomes count. A tile is about 30 km across (the owner's figure, <see cref="WorldScaleRule"/>).
/// </summary>
public static class WorldPlaces
{
    /// <summary>How near, in tiles, a settlement must be for a place to be named after it ("near Amber Anchorage"). Authored.</summary>
    public const float NearSettlementTiles = 2f;

    /// <summary>Where a thing is on the world: the tile of its map, or of the caravan, aircraft or anything else that holds it.</summary>
    public static PlanetTile TileOf(Thing? thing) => thing?.Tile ?? PlanetTile.Invalid;

    /// <summary>Whether two tiles lie on the same layer of the world (the planet's surface, orbit); false when either is unknown.</summary>
    public static bool SameLayer(PlanetTile a, PlanetTile b) => a.Valid && b.Valid && a.Layer == b.Layer;

    /// <summary>Whether a tile is on the planet's ground rather than in space (Odyssey's orbit); false when it is unknown.</summary>
    public static bool OnSurface(PlanetTile tile) => tile.Valid && tile.LayerDef != null && !tile.LayerDef.isSpace;

    /// <summary>Whether a tile on the ground lies by the sea or a lake, or has a river (Framework 0.936.0): where a boat could be launched.</summary>
    public static bool ByWater(PlanetTile tile) =>
        OnSurface(tile) && (TileSea.WaterFor(tile).Valid || Find.WorldGrid[tile] is SurfaceTile { Rivers: { Count: > 0 } });

    /// <summary>
    /// Whether a map is a place of the player's (Framework 0.564.0, the owner's report of 9 Dec 2026: every radio at a camp fell silent once
    /// camp was made): a home, or a map whose world object the player's faction holds, such as Odyssey's camp, which the game never counts as
    /// a home (<see cref="Map.IsPlayerHome"/> says no). For what works wherever the player has set up (radio contact, reach, relays); what
    /// truly means home (mail delivery, visitors, debts, letters) still asks <see cref="Map.IsPlayerHome"/>. Two field reads, nothing kept.
    /// </summary>
    public static bool PlayersPlace([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] Map? map) =>
        map != null && (map.IsPlayerHome || !map.IsPocketMap && map.Parent != null && map.ParentFaction is { IsPlayer: true });

    /// <summary>
    /// How many tiles apart two places are, or infinity when they lie on different layers or either is unknown (Framework 0.393.1). The
    /// game measures both tiles on the first one's layer, so a pair across layers is out of range there (an error each time, the Radio
    /// Framework's 2,033 in four minutes from an orbital home) or silently wrong. Infinity keeps a "within so many tiles" test and a
    /// nearest-first order right without a second check: nothing on another layer is ever near.
    /// </summary>
    public static float TilesApart(PlanetTile a, PlanetTile b) => SameLayer(a, b) ? Find.WorldGrid.ApproxDistanceInTiles(a, b) : float.PositiveInfinity;

    /// <summary>
    /// What to allow where "within so many tiles" is meant as a player counts them on the map (Framework 0.973.0): the game measures in average tiles, and two that touch may lie
    /// up to 1.08 of those apart, so a plain "within 1" misses more than half of a tile's neighbours. The next ring begins past 1.5.
    /// </summary>
    public const float TouchingSlack = 0.15f;

    /// <summary>
    /// How many tiles an angle at the planet's centre spans on its surface, in radians (Framework 0.802.2): for a distance between two points
    /// that are not tiles, such as an aircraft between waypoints, and for turning tiles to radians (the span of one radian). With
    /// <see cref="TilesApart"/> it is the only place our code asks the game for a distance in tiles (the code guard "world-distance"),
    /// so no measure can be taken across layers by mistake.
    /// </summary>
    public static float TilesOfAngle(float radians) => Find.WorldGrid.ApproxDistanceInTiles(radians);

    /// <summary>The compass word for a heading ("north-east"), by its own key each, so the language check can read them. Moved here from the
    /// fallout's warnings in Framework 0.476.0, for the raid letter's line too.</summary>
    public static string Compass(float heading) => FalloutPatternRule.CompassPoint(heading) switch
    {
        0 => "PhobosFramework_CompassNorth".Translate(),
        1 => "PhobosFramework_CompassNorthEast".Translate(),
        2 => "PhobosFramework_CompassEast".Translate(),
        3 => "PhobosFramework_CompassSouthEast".Translate(),
        4 => "PhobosFramework_CompassSouth".Translate(),
        5 => "PhobosFramework_CompassSouthWest".Translate(),
        6 => "PhobosFramework_CompassWest".Translate(),
        _ => "PhobosFramework_CompassNorthWest".Translate(),
    };

    /// <summary>
    /// A place in words, never empty: a settlement's name at the tile, "near" one within <see cref="NearSettlementTiles"/>, else the
    /// tile's biome, else "somewhere" for a tile no longer known.
    /// </summary>
    public static string Describe(PlanetTile tile)
    {
        if (!tile.Valid || Find.World == null || Find.WorldGrid == null) return "PhobosPlace_Unknown".Translate();
        if (Find.WorldObjects.SettlementAt(tile) is { } at) return "PhobosPlace_At".Translate(at.LabelCap.Named("PLACE"));
        Settlement? nearest = null;
        float best = NearSettlementTiles;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            float tiles = TilesApart(tile, settlement.Tile);
            if (tiles > best) continue;
            best = tiles;
            nearest = settlement;
        }
        if (nearest != null) return "PhobosPlace_Near".Translate(nearest.LabelCap.Named("PLACE"));
        BiomeDef? biome = Find.WorldGrid[tile]?.PrimaryBiome;
        return biome != null ? "PhobosPlace_In".Translate(biome.label.Named("BIOME")) : "PhobosPlace_Unknown".Translate();
    }

    /// <summary>The nearest of the player's settlements on the same layer, and how many tiles away it is; null when the player has none.</summary>
    public static Settlement? NearestHome(PlanetTile tile, out float tiles)
    {
        tiles = 0f;
        if (!tile.Valid || Find.World == null) return null;
        Settlement? nearest = null;
        float best = float.MaxValue;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction != Faction.OfPlayer) continue;
            float distance = TilesApart(tile, settlement.Tile);
            if (distance >= best) continue;
            best = distance;
            nearest = settlement;
        }
        if (nearest != null) tiles = best;
        return nearest;
    }

    /// <summary>
    /// A free tile near the middle of the way between two places, by the game's own world path, or null where there is no way or it is too short
    /// (moved here from the Radio's world meetings for MD17 #3, Framework 0.555.0). Looks up to <paramref name="around"/> steps either side of the middle.
    /// Cost: one world path, when asked.
    /// </summary>
    public static PlanetTile? FreeMiddle(PlanetTile from, PlanetTile to, int around)
    {
        if (!SameLayer(from, to) || !Find.WorldReachability.CanReach(from, to)) return null;
        using WorldPath path = from.Layer.Pather.FindPath(from, to, null);
        if (!path.Found || path.NodeCount < 4) return null;
        List<PlanetTile> nodes = path.NodesReversed;
        int middle = nodes.Count / 2;
        for (int off = 0; off <= around; off++)
            foreach (int i in new[] { middle - off, middle + off })
                if (i > 0 && i < nodes.Count - 1 && !Find.WorldObjects.AnyWorldObjectAt(nodes[i])) return nodes[i];
        return null;
    }

    /// <summary>A distance in tiles, in the player's words: whole kilometres (WorldScaleRule).</summary>
    public static string DistanceText(float tiles) => "PhobosPlace_Kilometres".Translate(WorldScaleRule.Kilometres(tiles).ToString("0").Named("KM"));
}
