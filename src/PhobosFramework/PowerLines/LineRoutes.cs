using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>What a planned route would take: told before anything is decided.</summary>
public sealed record RouteFigures(int Tiles, List<ThingDefCountClass> Cost, float Hours, double Ohms, List<Settlement> Neutral, List<Settlement> Hostile);

/// <summary>Where a line can go (Framework 0.455.0; RP1): as straight as it can, a little out of its way for easier ground, along lines that are there already for nothing, and never over open water or
/// mountains nobody can cross.</summary>
public static class LineRoutes
{
    public static bool CanCross(PlanetTile tile) => WorldPlaces.OnSurface(tile) && Find.WorldGrid[tile] is { WaterCovered: false } ground && ground.hilliness != Hilliness.Impassable;

    /// <summary>The way from one tile to another, both among it, or null.</summary>
    public static List<PlanetTile>? Between(PlanetTile from, PlanetTile to)
    {
        if (!WorldPlaces.SameLayer(from, to) || !CanCross(to)) return null;
        WorldGrid grid = Find.WorldGrid;
        PlanetLayer layer = from.Layer;
        var beside = new List<PlanetTile>();
        IEnumerable<int> Beside(int id)
        {
            layer.GetTileNeighbors(new PlanetTile(id, layer), beside);
            return beside.Select(static tile => tile.tileId).ToArray();
        }
        double Enter(int id)
        {
            var tile = new PlanetTile(id, layer);
            return !CanCross(tile) ? double.PositiveInfinity : PowerLineRule.WorkFactor((int)grid[tile].hilliness - (int)Hilliness.Flat);
        }
        // The straight distance is a little more than the steps it takes at times: nine tenths of it never is.
        List<int>? way = TileRouteRule.Find(from.tileId, to.tileId, Beside, Enter, id => 0.9 * WorldPlaces.TilesApart(new PlanetTile(id, layer), to));
        return way?.Select(id => new PlanetTile(id, layer)).ToList();
    }

    /// <summary>What the stretches of a route that are not there yet would take, what the whole would lose, and whose land it passes.</summary>
    public static RouteFigures Figures(WorldComponent_PhobosPowerLines lines, IReadOnlyList<PlanetTile> route, PhobosPowerWireDef wire)
    {
        var cost = new Dictionary<ThingDef, int>();
        float hours = 0f;
        double ohms = 0;
        int tiles = 0;
        var fresh = new List<PlanetTile>();
        var passed = new HashSet<(PlanetTile, PlanetTile)>();
        for (int i = 1; i < route.Count; i++)
        {
            if (lines.Between(route[i - 1], route[i]) is { } there)
            {
                ohms += there.wire?.OhmsPerTile ?? 0;
                continue;
            }
            if (!passed.Add((route[i - 1], route[i])) || passed.Contains((route[i], route[i - 1]))) continue;
            var span = new PowerSpan { a = route[i - 1], b = route[i], wire = wire, part = lines.PartDue(wire, tiles) };
            tiles++;
            ohms += wire.OhmsPerTile;
            hours += PowerLineWorks.HoursFor(LineWorkKind.Lay, span);
            foreach (ThingDefCountClass one in span.Cost) cost[one.thingDef] = (cost.TryGetValue(one.thingDef, out int had) ? had : 0) + one.count;
            fresh.Add(span.a);
            fresh.Add(span.b);
        }
        List<Settlement> near = PowerTowns.Near(fresh);
        return new RouteFigures(tiles, cost.Select(static entry => new ThingDefCountClass(entry.Key, entry.Value)).ToList(), hours, ohms,
            near.Where(town => PowerTowns.MustAsk(lines, town)).ToList(), near.Where(static town => town.Faction.HostileTo(Faction.OfPlayer)).ToList());
    }
}
