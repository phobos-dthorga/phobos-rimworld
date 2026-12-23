using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>What places the selected tile's ground would suit, in the log (D'thorga Industry 0.3.0). It changes nothing: no place is opened yet.</summary>
public static class PlaceDebugActions
{
    [DebugAction(DebugCategory.Name, "Industry: what places would suit the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void PlacesHere()
    {
        PlanetTile tile = Find.WorldSelector?.SelectedTile ?? PlanetTile.Invalid;
        if (!tile.Valid && Find.CurrentMap != null) tile = Find.CurrentMap.Tile;
        IReadOnlyDictionary<string, double>? yields = tile.Valid ? PlaceGround.Of(tile) : null;
        if (yields == null)
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile with ground on the world map first, or look at a map.");
            return;
        }
        var text = new StringBuilder();
        text.AppendLine($"{IndustryMod.LogPrefix} Tile {tile} gives: " + string.Join(", ", yields.OrderByDescending(static one => one.Value).Select(static one => $"{one.Key} {one.Value:0.00}")));
        // The tile itself, as if its town stood on it and everybody were equally short of everything.
        var land = new[] { new PlaceTile(0, 0, yields) };
        foreach (PhobosPlaceKindDef kind in PhobosPlaceKindDef.Opened)
        {
            PlaceSite site = IndustryPlaceRule.Site(kind.Figures, land, PhobosPlaceKindDef.F);
            int quadrums = IndustryPlaceRule.Deposit(kind.Figures, site.Ground);
            text.AppendLine($"  {kind.LabelCap}: " + (site.Why != PlaceSiting.Found ? "no, " + site.Why
                : $"yes, for {site.Family}, ground {site.Ground:0.00}, {(quadrums == 0 ? "never runs out" : $"{quadrums} quadrums of work")}"));
        }
        Log.Message(text.ToString().TrimEnd());
    }
}
