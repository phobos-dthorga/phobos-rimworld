using System;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;

namespace Phobos.Framework.Skies;

/// <summary>
/// Whether a site's radar sees the player's own aircraft near it (Framework 0.460.0; the owner, 5 Dec 2026: "have the full sim code for an NPC RADAR come in effect as you approach them"). A mod with a radar
/// sum of its own puts it here, so that ridges and the like hide an aircraft from others' radars as from the player's own. Without one it is the simple sum that everybody else's flights have.
/// <para>Cost: asked only for a site that the simple sum has within reach of one of the player's aircraft.</para>
/// </summary>
public static class SkySight
{
    /// <param name="site">Where the radar stands.</param>
    /// <param name="radarTiles">How far it sees something of <see cref="SkyRule.WrittenFor"/> square metres, in tiles, before the horizon.</param>
    /// <param name="at">The tile the aircraft is over.</param>
    /// <param name="tiles">How far apart they are.</param>
    public delegate bool Sum(PlanetTile site, double radarTiles, PlanetTile at, double tiles, SkyTraveller traveller);

    static Sum? fuller;
    static Func<PlanetTile, double, bool>? hears;

    public static void Register(Sum sum) => fuller = sum;

    /// <summary>A way for the player's own receivers at home to hear a radar that transmits at a place and reaches so many tiles, which is one way to come to know of it.</summary>
    public static void RegisterHearing(Func<PlanetTile, double, bool> hearing) => hears = hearing;

    public static bool Sees(PlanetTile site, double radarTiles, PlanetTile at, double tiles, SkyTraveller traveller) =>
        tiles <= SkyRule.SeesTiles(radarTiles, traveller.Metres, traveller.SquareMetres) && (fuller?.Invoke(site, radarTiles, at, tiles, traveller) ?? true);

    /// <summary>Whether the player's own radars at home pick this one up.</summary>
    internal static bool Hears(SkySite site) => hears?.Invoke(site.Tile, Math.Max(site.Def.radarTiles, site.Def.warnsTiles)) == true;
}
