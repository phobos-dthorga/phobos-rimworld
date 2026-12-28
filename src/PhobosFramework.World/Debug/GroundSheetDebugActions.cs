using LudeonTK;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// The ground sheet of one world tile, in the log (Framework 0.770.0; docs/development/world-industry.md, the "watch only" slice): the tile selected on the
/// world map, or else the tile of the map in view. It changes nothing; nothing acts on a sheet yet.
/// </summary>
public static class GroundSheetDebugActions
{
    [DebugAction(DebugCategory.Name, "World industry: the ground sheet of the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void GroundSheetHere()
    {
        PlanetTile tile = Find.WorldSelector?.SelectedTile ?? PlanetTile.Invalid;
        if (!tile.Valid && Find.CurrentMap != null) tile = Find.CurrentMap.Tile;
        if (!tile.Valid)
        {
            Log.Message(FrameworkMod.LogPrefix + " Select a tile on the world map first, or look at a map.");
            return;
        }
        GroundSheet? sheet = GroundSheets.Of(tile);
        Log.Message(FrameworkMod.LogPrefix + " " + (sheet == null ? $"Tile {tile} has no ground: it is in orbit, in space or has no biome." : GroundSheets.Describe(tile, sheet)));
    }
}
