using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>What flies, as anything that would shoot at it sees it (Framework 0.458.0).</summary>
/// <param name="Of">Whose it is.</param>
/// <param name="Metres">How high above the ground it flies.</param>
/// <param name="SquareMetres">How large a radar sees it: about 10 for a helicopter or a small transport.</param>
/// <param name="ChanceFactor">What its own flares and jammers leave of a chance to hit it.</param>
/// <param name="AnswersEveryone">Its transponder answers every radar that asks, not friends only (slice 34 of the 6 Dec 2026 round, FDP14):
/// anybody's radar finds it as far as it reaches, and nobody but an enemy fires at it.</param>
public sealed record SkyTraveller(Faction Of, float Metres, float SquareMetres, float ChanceFactor = 1f, bool AnswersEveryone = false)
{
    /// <summary>How large a radar takes it to be: its own size, or at least the size a radar's reach is written for while its transponder answers everyone (<see cref="SkyRule.AnsweredSquareMetres"/>).</summary>
    public float SeenSquareMetres => (float)SkyRule.AnsweredSquareMetres(SquareMetres, AnswersEveryone);
}

/// <summary>
/// A way across the world map (Framework 0.458.0): straight, or round by one place. Plain sums over the globe; it saves nothing. With an end in orbit, or not known, it has no length and nothing
/// threatens it.
/// </summary>
public sealed class SkyWay
{
    readonly List<GlobePoint> points = new();
    readonly double tilesToRadian, radians;

    public SkyTraveller Traveller { get; }
    public PlanetTile From { get; }
    public PlanetTile To { get; }
    public GlobePoint? Via { get; }

    /// <summary>Whether it runs over the planet's ground, from a known place to a known place.</summary>
    public bool Known => points.Count > 1;

    /// <summary>Its length in tiles.</summary>
    public double Tiles => radians * tilesToRadian;

    /// <summary>The same way back.</summary>
    public SkyWay Back => new(Traveller, To, From, Via);

    public SkyWay(SkyTraveller traveller, PlanetTile from, PlanetTile to, GlobePoint? via = null)
    {
        Traveller = traveller;
        From = from;
        To = to;
        Via = via;
        if (!WorldPlaces.OnSurface(from) || !WorldPlaces.SameLayer(from, to)) return;
        tilesToRadian = Find.WorldGrid.ApproxDistanceInTiles(1f);
        points.Add(PlaceOf(from));
        if (via is { } round) points.Add(round);
        points.Add(PlaceOf(to));
        for (int i = 1; i < points.Count; i++) radians += SkyRule.Angle(points[i - 1], points[i]);
    }

    /// <summary>Where a tile is on the globe.</summary>
    public static GlobePoint PlaceOf(PlanetTile tile)
    {
        Vector3 at = Find.WorldGrid.GetTileCenter(tile);
        return new GlobePoint(at.x, at.y, at.z).Unit;
    }

    /// <summary>How near it passes to a tile, in tiles, and at what share of the whole way. Infinity where it has no length.</summary>
    public double TilesFrom(PlanetTile tile, out double share)
    {
        share = 0.0;
        if (!Known || !WorldPlaces.SameLayer(From, tile)) return double.PositiveInfinity;
        GlobePoint place = PlaceOf(tile);
        double nearest = double.PositiveInfinity, gone = 0.0, at = 0.0;
        for (int i = 1; i < points.Count; i++)
        {
            double length = SkyRule.Angle(points[i - 1], points[i]);
            double off = SkyRule.FromStretch(place, points[i - 1], points[i], out double part);
            if (off < nearest)
            {
                nearest = off;
                at = gone + part * length;
            }
            gone += length;
        }
        share = radians > 0.0 ? at / radians : 0.0;
        return nearest * tilesToRadian;
    }

    /// <summary>The exact place on the globe at this share of the way (Framework 0.461.0); the way must be <see cref="Known"/>.</summary>
    public GlobePoint PlaceAt(double share)
    {
        if (points.Count == 0) return default;
        double left = Math.Clamp(share, 0.0, 1.0) * radians;
        GlobePoint at = points[points.Count - 1];
        for (int i = 1; i < points.Count; i++)
        {
            double length = SkyRule.Angle(points[i - 1], points[i]);
            if (left <= length)
            {
                at = SkyRule.Along(points[i - 1], points[i], length > 0.0 ? left / length : 0.0);
                break;
            }
            left -= length;
        }
        return at;
    }

    /// <summary>The tile beneath its turning place, where it goes round by one (UA6, Framework 0.572.0), for a flight that needs tiles to fly
    /// through; invalid on a straight way.</summary>
    public PlanetTile ViaTile => Via is { } turn && Known && radians > 0.0 ? TileAt(SkyRule.Angle(points[0], turn) / radians) : PlanetTile.Invalid;

    /// <summary>The tile beneath it at this share of the way.</summary>
    public PlanetTile TileAt(double share)
    {
        if (!Known) return From;
        GlobePoint at = PlaceAt(share);
        return TileAir.Beneath(From, new Vector3((float)at.X, (float)at.Y, (float)at.Z));
    }
}
