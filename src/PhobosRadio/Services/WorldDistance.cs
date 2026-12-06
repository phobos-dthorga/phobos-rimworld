using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Distances between places as players read them (Radio 0.136.2; the owner's report and card of 2 Dec 2026, "Real km, physics on its own
/// scale"): the real distance a vehicle would travel, at the owner's 30 km a world tile (D'thorga Framework's WorldScaleRule). The radio's
/// physics squeezes the world for VHF (the rules' metresPerWorldTile) so it reaches a playable distance; a line that compares with the
/// radio's horizon shows that figure too, named as the radio's scale. HF and radar already weigh links at 30 km a tile.
/// </summary>
public static class WorldDistance
{
    /// <summary>The real kilometres between two tiles.</summary>
    public static double Km(PlanetTile a, PlanetTile b) => WorldScaleRule.Kilometres(SpacePath.Apart(a, b));

    /// <summary>The real kilometres of a distance in tiles (a QSL card keeps its distance in tiles).</summary>
    public static double KmOfTiles(double tiles) => WorldScaleRule.Kilometres(tiles);

    /// <summary>
    /// A place as somebody would give it by radio (Radio 0.189.0): "60 km north of Hollow Creek", from the nearest settlement on its own layer, or "at Hollow Creek".
    /// With none within some days' travel, the sort of country. A place in orbit is given by the ground beneath it (Radio 0.260.0, OH10): "in orbit
    /// above Hollow Creek", or "in orbit, over 60 km north of Hollow Creek", or with none near, "in orbit".
    /// </summary>
    public static string Where(PlanetTile tile)
    {
        const float FarthestTiles = 40f;
        if (!tile.Valid) return WorldPlaces.Describe(tile);
        if (SpacePath.InSpace(tile)) return Above(tile, FarthestTiles);
        Settlement? nearest = null;
        float best = FarthestTiles;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            float tiles = WorldPlaces.TilesApart(tile, settlement.Tile);
            if (tiles >= best) continue;
            (best, nearest) = (tiles, settlement);
        }
        if (nearest == null || nearest.Tile == tile) return WorldPlaces.Describe(tile);
        return "PhobosRadioAway_Where".Translate(Text(KmOfTiles(best)).Named("KM"), RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(nearest.Tile, tile)).Named("BEARING"),
            nearest.LabelCap.Named("PLACE")).Resolve();
    }

    /// <summary>A place in orbit, by the settlement nearest the ground beneath it (OH10).</summary>
    static string Above(PlanetTile tile, float farthestTiles)
    {
        Settlement? nearest = null;
        float best = farthestTiles;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (!WorldPlaces.OnSurface(settlement.Tile)) continue;
            float tiles = SpacePath.Apart(tile, settlement.Tile);
            if (tiles >= best) continue;
            (best, nearest) = (tiles, settlement);
        }
        if (nearest == null) return "PhobosRadioAway_InOrbit".Translate().Resolve();
        if (best < 1f) return "PhobosRadioAway_Above".Translate(nearest.LabelCap.Named("PLACE")).Resolve();
        return "PhobosRadioAway_AboveNear".Translate(Text(KmOfTiles(best)).Named("KM"), RadarWarning.CompassOf(SpacePath.Heading(nearest.Tile, tile)).Named("BEARING"),
            nearest.LabelCap.Named("PLACE")).Resolve();
    }

    /// <summary>A distance in kilometres for text: a decimal under 10 km, whole and grouped above.</summary>
    public static string Text(double km) => km.ToString(km < 10 ? "0.#" : "N0");
}
