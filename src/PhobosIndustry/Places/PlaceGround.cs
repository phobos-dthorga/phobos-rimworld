using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// What a world tile's ground gives a place (D'thorga Industry 0.3.0): the Framework's ground sheet, and the forest and grassland of the tile's main biome,
/// which the sheet does not have. The sums are <see cref="IndustryPlaceRule.Yields"/>'s. Any mod's biome is read by its own plants, never by its name.
/// <para>**Cost**: a sheet is worked out when first asked for (<see cref="GroundSheets"/>), so ask for few; a biome is summed once a session.</para>
/// </summary>
public static class PlaceGround
{
    // How thick each biome's trees and grazing stand. Worked out again after a load, never saved: Defs do not change in play.
    static readonly Dictionary<BiomeDef, (double Trees, double Grazing)> biomes = new();

    /// <summary>A tile's yields by name, 0 to 1; null where it has no ground (in orbit, in space, or with no biome).</summary>
    public static IReadOnlyDictionary<string, double>? Of(PlanetTile tile)
    {
        if (GroundSheets.Of(tile) is not { } sheet || Find.WorldGrid[tile].PrimaryBiome is not { } biome) return null;
        (double trees, double grazing) = Plants(biome);
        return IndustryPlaceRule.Yields(sheet.Yields, trees, grazing, PhobosPlaceKindDef.F);
    }

    /// <summary>
    /// A surface tile's yields for a look over many: its sheet's where it is worked out, else near enough (<see cref="GroundSheets.Quick"/>), written over
    /// <paramref name="into"/>. Answers whether they are the near-enough ones.
    /// </summary>
    public static bool Quick(PlanetTile tile, Dictionary<string, double> into)
    {
        into.Clear();
        bool known = GroundSheets.Known(tile) != null;
        if (known && Of(tile) is { } exact)
            foreach (KeyValuePair<string, double> one in exact) into[one.Key] = one.Value;
        else
        {
            GroundSheets.Quick(tile, into);
            if (Find.WorldGrid[tile].PrimaryBiome is not { } biome) return true;
            (double trees, double grazing) = Plants(biome);
            IndustryPlaceRule.Grown(into, trees, grazing, PhobosPlaceKindDef.F);
        }
        return !known;
    }

    static (double Trees, double Grazing) Plants(BiomeDef biome)
    {
        if (biomes.TryGetValue(biome, out (double, double) known)) return known;
        double all = 0.0, grazed = 0.0;
        foreach (ThingDef plant in biome.AllWildPlants)
        {
            double share = biome.CommonalityOfPlant(plant);
            all += share;
            if (!plant.plant.IsTree && plant.ingestible is { } food && (food.foodType & FoodTypeFlags.Plant) != 0) grazed += share;
        }
        return biomes[biome] = (biome.TreeDensity, all > 0.0 ? grazed / all * biome.plantDensity : 0.0);
    }
}
