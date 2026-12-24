using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>What a planned route would take: told before anything is decided.</summary>
/// <param name="Tiles">How many stretches are not there yet.</param>
/// <param name="Cost">What those take.</param>
/// <param name="Hours">Their work by hand, in hours of one person of middling skill.</param>
/// <param name="Way">Every stretch of the route in order: those that are there, and those that would be.</param>
/// <param name="Fresh">The ends of those that are not there yet.</param>
public sealed record WorldLineFigures(int Tiles, List<ThingDefCountClass> Cost, float Hours, List<WorldStretch> Way, List<PlanetTile> Fresh);

/// <summary>Where a line can go (Framework 0.455.0 for power lines, 0.853.0 for any): as straight as it can, a little out of its way for easier ground, and only where its kind may.</summary>
public static class WorldLineRoutes
{
    /// <summary>How steep a tile is for the work: 0 for flat, 1 for small hills, 2 for large ones, 3 for mountains.</summary>
    public static int Steepness(PlanetTile tile) => Find.WorldGrid[tile]?.hilliness switch { Hilliness.SmallHills => 1, Hilliness.LargeHills => 2, Hilliness.Mountainous or Hilliness.Impassable => 3, _ => 0 };

    public static bool CanCross(PhobosWorldLineDef line, PlanetTile tile) => WorldPlaces.OnSurface(tile) && Find.WorldGrid[tile] is { } ground && line.ground.Allows(ground);

    /// <summary>Whether a tile lies under water: the sea, or a lake.</summary>
    public static bool Water(PlanetTile tile) => tile.Valid && Find.WorldGrid[tile] is { WaterCovered: true };

    /// <summary>Whether a line may begin or end at a tile (Framework 0.895.0): where it may pass, and for one that lies in water also on the land beside it.</summary>
    public static bool CanEnd(PhobosWorldLineDef line, PlanetTile tile)
    {
        if (CanCross(line, tile)) return true;
        if (line.ground.water != LineWater.Only || !WorldPlaces.OnSurface(tile) || Find.WorldGrid[tile] is not { } ground || ground.hilliness == Hilliness.Impassable) return false;
        var beside = new List<PlanetTile>();
        tile.Layer.GetTileNeighbors(tile, beside);
        return beside.Exists(next => CanCross(line, next));
    }

    /// <summary>The way for a kind of line from one tile to another, both among it, or null.</summary>
    public static List<PlanetTile>? Between(PhobosWorldLineDef line, PlanetTile from, PlanetTile to)
    {
        if (!WorldPlaces.SameLayer(from, to) || !CanEnd(line, to) || line.ground.water == LineWater.Only && !CanEnd(line, from)) return null;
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
            return tile == to || CanCross(line, tile) ? WorldLineRule.WorkFactor(Steepness(tile)) : double.PositiveInfinity;
        }
        // The straight distance is a little more than the steps it takes at times: nine tenths of it never is.
        List<int>? way = TileRouteRule.Find(from.tileId, to.tileId, Beside, Enter, id => 0.9 * WorldPlaces.TilesApart(new PlanetTile(id, layer), to));
        // From one beach straight to the next is no way through water.
        if (line.ground.water == LineWater.Only && way is { Count: 2 } && !Water(from) && !Water(to)) return null;
        return way?.Select(id => new PlanetTile(id, layer)).ToList();
    }

    /// <summary>What stands at a tile, in words: a home, a town or another place by its name, or where it is. <paramref name="also"/> says which other things there have a name worth giving.</summary>
    public static string PlaceName(PlanetTile tile, Func<WorldObject, bool>? also = null)
    {
        List<WorldObject> here = Find.WorldObjects.ObjectsAt(tile).ToList();
        return here.Find(static place => place is MapParent)?.LabelCap ?? (also == null ? null : here.Find(place => also(place))?.LabelCap) ?? WorldPlaces.Describe(tile).CapitalizeFirst();
    }
}
