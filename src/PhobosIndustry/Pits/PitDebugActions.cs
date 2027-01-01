using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>Dev actions for pits (D'thorga Industry 0.12.0): where the nearest seams lie, and a pit on the selected tile. The pit's own dev buttons do the rest.</summary>
public static class PitDebugActions
{
    internal static PlanetTile Selected()
    {
        PlanetTile tile = Find.WorldSelector?.SelectedTile ?? PlanetTile.Invalid;
        if (!tile.Valid && Find.WorldSelector?.SingleSelectedObject is { } picked) tile = picked.Tile;
        return tile.Valid || Find.CurrentMap == null ? tile : Find.CurrentMap.Tile;
    }

    [DebugAction(DebugCategory.Name, "Industry: seams near the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void Seams()
    {
        const int Within = 25, Most = 20;
        PlanetTile from = Selected();
        if (!from.Valid) return;
        var text = new StringBuilder();
        int looked = 0;
        var found = new System.Collections.Generic.List<(int Away, string Line)>();
        from.Layer.Filler.FloodFill(from, static _ => true, (tile, away) =>
        {
            if (away > Within) return true;
            looked++;
            foreach (WorldObjectDef kind in PitGround.Kinds)
                if (PitGround.Seam(kind, tile) is { Any: true } seam)
                    found.Add((away, $"  {away} tiles, {Find.WorldGrid.LongLatOf(tile)}, tile {tile}: {kind.label}, {PitWords.Tonnes(seam.Kilograms)}{(seam.Presses ? ", presses" : "")}"));
            return false;
        });
        text.AppendLine($"{IndustryMod.LogPrefix} {found.Count} of {looked} tiles within {Within} of {from} hold a seam. The nearest:");
        foreach ((int _, string line) in found.OrderBy(static one => one.Away).Take(Most)) text.AppendLine(line);
        Log.Message(text.ToString());
        if (found.Count > 0) Messages.Message($"{found.Count} seams within {Within} tiles: the nearest are in the log.", MessageTypeDefOf.SilentInput, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Industry: a pit on the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void PitHere()
    {
        PlanetTile tile = Selected();
        if (!tile.Valid || Find.WorldObjects.ObjectsAt(tile).Any(static there => there is not Caravan))
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile on the world map with nothing but caravans on it.");
            return;
        }
        foreach (WorldObjectDef kind in PitGround.Kinds)
        {
            WorldObject_PhobosPit pit = WorldObject_PhobosPit.Found(kind, tile);
            if (pit.Left <= 0.0) pit.DevSeam(kind.GetModExtension<PhobosPitExtension>().figures.yearsAtPerDay * 60.0 * 10.0);
            return;
        }
    }
}
