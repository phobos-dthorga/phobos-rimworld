using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld.Planet;

namespace Phobos.Radio.Services;

/// <summary>What the way round by the air costs a link past the horizon, and where the beams cross.</summary>
public sealed record ScatterPath(double LossDb, ScatterGeometry Geometry);

/// <summary>
/// Troposcatter between two tiles (Radio 0.187.0, RU13): the ground between them as every contact reads it, and <see cref="TroposcatterRule"/>.
/// <para>Cost: one walk between the tiles, only when a link on a scatter band is weighed, which is when something about it changes.</para>
/// </summary>
public static class ScatterPaths
{
    /// <summary>The link is planned for the hours it is this good or better, in percent of them [authored; planning is done above 50].</summary>
    const double PlannedPercent = 90.0;

    static readonly List<double> ground = new();

    public static ScatterPath? Between(PlanetTile a, PlanetTile b, BandDef band, double metres, double heightAMetres, double heightBMetres, double siteMetres,
        double gainADbi, double gainBDbi, RadioRulesDef rules)
    {
        ground.Clear();
        if (rules.terrainBlocksBetweenTiles) WorldTerrain.Profile(a, b, ground);
        double horizonA = TroposcatterRule.HorizonMrad(ground, metres, heightAMetres), horizonB = TroposcatterRule.HorizonMrad(ground, metres, heightBMetres, fromFarEnd: true);
        if (TroposcatterRule.Crossing(metres, heightAMetres, heightBMetres, horizonA, horizonB) is not { } crossing) return null;
        return new ScatterPath(TroposcatterRule.LossDb(band.centreMHz, metres, crossing, siteMetres, gainADbi, gainBDbi, PlannedPercent), crossing);
    }
}
