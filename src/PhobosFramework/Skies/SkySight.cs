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

    /// <summary>The high ground between two places at two heights (from, its height, to, its height, the tiles between): true where it hides one from the other.</summary>
    public delegate bool Shadow(PlanetTile from, double fromMetres, PlanetTile to, double toMetres, double tiles);

    static Shadow? shadowed;

    /// <summary>A way to know whether high ground stands between a radar and a warning receiver aloft (slice 23 of the 6 Dec 2026 round, FDP3): the radar's own terrain sum.</summary>
    public static void RegisterShadow(Shadow shadow) => shadowed = shadow;

    /// <summary>
    /// Whether a warning receiver aloft over <paramref name="at"/>, <paramref name="metres"/> over the ground, hears the radar of a site that
    /// looks out <paramref name="listensTiles"/> (slice 23 of the 6 Dec 2026 round; FDP3 and RD16): within <see cref="SkyRule.HeardTiles"/>,
    /// with no high ground between where a radar sum is registered.
    /// </summary>
    public static bool HeardAloft(PlanetTile site, double listensTiles, PlanetTile at, double tiles, double metres) =>
        tiles <= SkyRule.HeardTiles(listensTiles, metres) && Clear(site, SkyRule.AntennaMetres, at, metres, tiles);

    /// <summary>Whether no high ground stands between two places at these heights; true without a registered sum.</summary>
    public static bool Clear(PlanetTile from, double fromMetres, PlanetTile to, double toMetres, double tiles) =>
        shadowed?.Invoke(from, fromMetres, to, toMetres, tiles) != true;

    public static void Register(Sum sum) => fuller = sum;

    /// <summary>
    /// How far somebody's jamming stands over the own noise of a site's radar, in dB, while it looks at something over <paramref name="at"/>; 0 for none
    /// (Framework 0.943.0; docs/development/vehicle-f35b-signature-sensors.md, JS17).
    /// </summary>
    public delegate double Noise(PlanetTile site, PlanetTile at);

    static Noise? noise;

    /// <summary>A mod whose aircraft jam a site's radar says here how much, and every look of that site's is shortened by it.</summary>
    public static void RegisterNoise(Noise jamming) => noise = jamming;

    /// <summary>How far a site's radar sees through what jams it now, in tiles. An answering transponder is heard on a band of its own, so jamming the radar's does not hide who answers.</summary>
    static double Through(PlanetTile site, double radarTiles, PlanetTile at, SkyTraveller traveller) =>
        noise == null || traveller.AnswersEveryone ? radarTiles : radarTiles * RadarJamRule.SeesShare(noise(site, at));

    /// <summary>A way for the player's own receivers at home to hear a radar that transmits at a place and reaches so many tiles, which is one way to come to know of it.</summary>
    public static void RegisterHearing(Func<PlanetTile, double, bool> hearing) => hears = hearing;

    public static bool Sees(PlanetTile site, double radarTiles, PlanetTile at, double tiles, SkyTraveller traveller)
    {
        radarTiles = Through(site, radarTiles, at, traveller);
        return tiles <= SkyRule.SeesTiles(radarTiles, traveller.Metres, traveller.SeenSquareMetres) && (fuller?.Invoke(site, radarTiles, at, tiles, traveller) ?? true);
    }

    /// <summary>Whether the player's own radars at home pick this one up.</summary>
    internal static bool Hears(SkySite site) => hears?.Invoke(site.Tile, Math.Max(site.Def.radarTiles, site.Def.warnsTiles)) == true;
}
