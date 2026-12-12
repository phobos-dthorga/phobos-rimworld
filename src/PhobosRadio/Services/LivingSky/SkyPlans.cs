using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What an aircraft is called, how high it flies and how large a radar sees it.</summary>
public readonly record struct SkyCraft(string Label, float Metres, float SquareMetres);

/// <summary>A flight somebody could make: whose, what, from where to where, and the way.</summary>
public sealed record SkyPlan(Faction Faction, SkyCraft Craft, Settlement From, Settlement To, SkyWay Way);

/// <summary>What aircraft a faction would fly (LR6): one that is in the game, where a mod brings aircraft and says so here; otherwise the flight's own names.</summary>
public static class SkyCrafts
{
    static readonly List<Func<PhobosSkyTrafficDef, Faction, SkyCraft?>> sources = new();

    public static void Register(Func<PhobosSkyTrafficDef, Faction, SkyCraft?> source) => sources.Add(source);

    public static SkyCraft Pick(PhobosSkyTrafficDef def, Faction faction)
    {
        if (def.Flown)
            foreach (Func<PhobosSkyTrafficDef, Faction, SkyCraft?> source in sources)
                if (source(def, faction) is { } craft) return craft;
        return new SkyCraft(def.craft.RandomElement(), def.metres, def.squareMetres);
    }
}

/// <summary>Who could fly where, over the part of the world a home can notice (LR6). Worked out only when something is about to set out.</summary>
static class SkyPlans
{
    /// <summary>How far from a home a town may be for its flights to matter, how near a way must pass, and the shortest worth flying, in tiles (authored).</summary>
    internal const float RegionTiles = 40f, NearTiles = 14f, LeastTiles = 3f;

    /// <summary>How often a place to go is looked for before nobody flies (authored).</summary>
    const int Tries = 16;

    internal static List<PlanetTile> Homes() => Find.Maps.Where(static map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile)).Select(static map => map.Tile).ToList();

    /// <summary>The other factions' towns in the region.</summary>
    internal static List<Settlement> Towns(List<PlanetTile> homes) => Find.WorldObjects.Settlements.Where(town => Side(town) is { IsPlayer: false, Hidden: false, defeated: false } faction && faction.def.humanlikeFaction
        && homes.Any(home => WorldPlaces.TilesApart(home, town.Tile) <= RegionTiles)).ToList();

    /// <summary>Whose a town is in the sky's wars (Radio 0.422.0, WW2): its holder's, the occupier where another faction holds it. One the colony holds is nobody's here.</summary>
    internal static Faction? Side(Settlement town) => TownHolders.Of(town);

    internal static double Nearest(SkyWay way, List<PlanetTile> homes) => homes.Count == 0 ? double.PositiveInfinity : homes.Min(home => way.TilesFrom(home, out _));

    internal static SkyPlan? Make(PhobosSkyTrafficDef def)
    {
        List<PlanetTile> homes = Homes();
        if (homes.Count == 0) return null;
        List<Settlement> towns = Towns(homes);
        List<Settlement> able = towns.Where(town => def.Fits(Side(town)!) && (def.reason != SkyReason.Lost || !Side(town)!.HostileTo(Faction.OfPlayer))).ToList();
        for (int i = 0; i < Tries && able.Count > 0; i++)
        {
            Settlement from = able.RandomElement();
            SkyCraft craft = SkyCrafts.Pick(def, Side(from)!);
            if (Goal(def, from, towns, homes) is not { } goal) continue;
            var way = new SkyWay(new SkyTraveller(Side(from)!, craft.Metres, craft.SquareMetres), from.Tile, goal.To.Tile, goal.Via);
            if (way.Known && way.Tiles <= def.longestTiles * 1.1 && Nearest(way, homes) <= NearTiles && !Dangerous(way)) return new SkyPlan(Side(from)!, craft, from, goal.To, way);
        }
        return null;
    }

    /// <summary>Nobody flies by choice where they would be shot at: only where the player has the dangers of the sky on.</summary>
    static bool Dangerous(SkyWay way) => WorldComponent_PhobosSkies.InUse && Skies.Chance(Skies.Along(way)) > Skies.WorthSaying;

    static (Settlement To, GlobePoint? Via)? Goal(PhobosSkyTrafficDef def, Settlement from, List<Settlement> towns, List<PlanetTile> homes)
    {
        switch (def.reason)
        {
            case SkyReason.Patrol:
                Settlement? enemy = towns.Where(town => FactionWars.AtWar(Side(from)!, Side(town)!)).OrderBy(town => WorldPlaces.TilesApart(from.Tile, town.Tile)).FirstOrDefault();
                if (enemy == null) return null;
                float apart = WorldPlaces.TilesApart(from.Tile, enemy.Tile);
                // To the border between the two, and no further.
                return apart < LeastTiles || float.IsInfinity(apart) ? null
                    : (from, SkyRule.Along(SkyWay.PlaceOf(from.Tile), SkyWay.PlaceOf(enemy.Tile), Math.Min(0.6, def.longestTiles / 2.0 / apart)));
            case SkyReason.Survey:
                return (from, Beside(from.Tile, Rand.Range(0.2f, 0.48f) * def.longestTiles));
            case SkyReason.Lost:
                return (from, Beside(homes.MinBy(tile => WorldPlaces.TilesApart(tile, from.Tile)), Rand.Range(1f, 5f)));
            default:
                return towns.Where(town => town != from && !Side(town)!.HostileTo(Side(from)!) && WorldPlaces.TilesApart(from.Tile, town.Tile) is var tiles && tiles >= LeastTiles && tiles <= def.longestTiles)
                    .TryRandomElement(out Settlement to) ? (to, null) : null;
        }
    }

    /// <summary>A place this far from another, on any side of it.</summary>
    static GlobePoint Beside(PlanetTile tile, float tiles)
    {
        Vector3 at = OverHorizon.PointAt(Find.WorldGrid.GetTileCenter(tile), Rand.Range(0f, 360f), tiles * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f);
        return new GlobePoint(at.x, at.y, at.z).Unit;
    }
}

/// <summary>The flights as the colony's radars meet them (LR7): the radar's own sums decide what is seen.</summary>
public sealed class SkyTrafficTargets : IRadarTargetSource
{
    /// <summary>The way each of the helpers on their way takes, worked out when it is first seen. Derived.</summary>
    readonly Dictionary<DispatchOrder, SkyWay?> helpers = new();

    public void Collect(List<RadarTarget> into)
    {
        int now = Find.TickManager.TicksGame;
        Helpers(into, now);
        if (GameComponent_PhobosSky.Current is not { Flights.Count: > 0 } sky) return;
        float radius = -1f;
        foreach (SkyFlight flight in sky.Flights)
        {
            if (!flight.Aloft) continue;
            if (radius < 0f) radius = Find.WorldGrid.GetTileCenter(flight.from).magnitude;
            GlobePoint at = flight.Way.PlaceAt(flight.ShareAt(now));
            Vector3 place = RadarPlaces.Vector(at, radius);
            PlanetTile tile = RadarTargets.TileUnder(flight, place, flight.from);
            if (!tile.Valid) continue;
            into.Add(new RadarTarget(flight, tile, flight.MetresAt(now), flight.squareMetres, flight.faction, flight.Label(flight.heard || sky.RouteOf(flight.route) is { Known: true }),
                flight.def.Flown ? RadarContactKind.Aircraft : RadarContactKind.Missile, flight.def.transponder)
            {
                Civil = flight.def.transponder, Ordinary = true, Unknown = flight.def.unknown, At = place,
            });
        }
    }

    /// <summary>What other factions were asked for and is on its way (docs/development/faction-dispatches.md): they say who they are, since they come to help.</summary>
    void Helpers(List<RadarTarget> into, int now)
    {
        if (GameComponent_PhobosDispatches.Current is not { Orders.Count: > 0 } dispatches)
        {
            if (helpers.Count > 0) helpers.Clear();
            return;
        }
        foreach (DispatchOrder order in dispatches.Orders)
        {
            if (order.fate != DispatchFate.OnItsWay || now >= order.due) continue;
            if (!helpers.TryGetValue(order, out SkyWay? way)) helpers[order] = way = DispatchWays.Out(order);
            if (way == null) continue;
            double share = SkyTrafficRule.Share(now, order.asked, order.due);
            Vector3 place = RadarPlaces.Vector(way.PlaceAt(share), Find.WorldGrid.GetTileCenter(way.From).magnitude);
            PlanetTile tile = RadarTargets.TileUnder(order, place, way.From);
            if (!tile.Valid) continue;
            into.Add(new RadarTarget(order, tile, Math.Max(10.0, SkyTrafficRule.Metres(way.Traveller.Metres, share, SkyPath.Level)), way.Traveller.SquareMetres, order.sender,
                "PhobosSkyTraffic_Helper".Translate(order.sender.Name.Named("FACTION"), order.Says.Named("WHAT")).Resolve(), RadarContactKind.Aircraft, true) { Civil = true, Ordinary = true, At = place });
        }
    }
}
