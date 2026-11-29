using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Radio between the ground and orbit (Radio 0.100.0; docs/development/radio-orbit-and-satellites.md, step 1). A place on the planet's surface
/// and one on Odyssey's orbit are a straight line apart, the slant range of <see cref="OrbitRule"/>, open while the one in orbit stands the
/// rules' minimum elevation above the other's horizon. The path is free space: no ground, hills or horizon loss, and HF only above the
/// ionosphere's limit. An orbital place is taken to stay over the same ground at the rules' orbit height, as the game keeps it (a
/// simplification: a real low orbit circles the planet in about 90 minutes).
/// </summary>
public static class SpacePath
{
    /// <summary>Whether a tile is in space (Odyssey's orbit).</summary>
    public static bool InSpace(PlanetTile tile) => tile.Valid && tile.LayerDef is { isSpace: true };

    /// <summary>The angle at the planet's centre between two tiles on any layers, in radians.</summary>
    public static double AngleRadians(PlanetTile a, PlanetTile b) =>
        Vector3.Angle(Find.WorldGrid.GetTileCenter(a), Find.WorldGrid.GetTileCenter(b)) * Mathf.Deg2Rad;

    /// <summary>
    /// The straight-line metres between a place on the ground and one in orbit, or null: not one of each, or the one in orbit lower than
    /// the minimum elevation.
    /// </summary>
    public static double? SlantMetres(PlanetTile a, PlanetTile b, RadioRulesDef rules)
    {
        if (!a.Valid || !b.Valid || InSpace(a) == InSpace(b)) return null;
        double angle = AngleRadians(a, b);
        double mask = rules.orbitMinElevationDegrees * Mathf.Deg2Rad;
        if (!OrbitRule.Reaches(angle, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, mask)) return null;
        return OrbitRule.SlantMetres(angle, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres);
    }

    /// <summary>
    /// Metres between two places for a radio: along the ground on one layer, the slant between the ground and orbit, or infinity
    /// (another pairing of layers, or below the minimum elevation).
    /// </summary>
    public static double Metres(PlanetTile a, PlanetTile b, RadioRulesDef rules) =>
        WorldPlaces.SameLayer(a, b) ? Find.WorldGrid.ApproxDistanceInTiles(a, b) * rules.metresPerWorldTile
            : SlantMetres(a, b, rules) ?? double.PositiveInfinity;

    /// <summary>
    /// World tiles between two places as the ground lies, for a search by distance (who is near enough to call): on one layer the game's own
    /// measure; between the ground and orbit, the ground between one and the point beneath the other; infinity otherwise. Whether a link
    /// then stands is the link budget's to say.
    /// </summary>
    public static float GroundTilesApart(PlanetTile a, PlanetTile b, RadioRulesDef rules)
    {
        if (WorldPlaces.SameLayer(a, b)) return Find.WorldGrid.ApproxDistanceInTiles(a, b);
        if (!a.Valid || !b.Valid || InSpace(a) == InSpace(b)) return float.PositiveInfinity;
        // The angle at the centre counted in the surface's own tiles, as the game counts its distances.
        return Find.WorldGrid.Surface.ApproxDistanceInTiles((float)AngleRadians(a, b));
    }

    /// <summary>Whether a band gets through the ionosphere between the ground and orbit: everything above HF, and HF from the rules' limit up.</summary>
    public static bool Crosses(BandDef band, RadioRulesDef rules) => band.path != BandPath.Hf || band.centreMHz >= rules.orbitIonosphereMHz;
}
