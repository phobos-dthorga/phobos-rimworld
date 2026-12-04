using System;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The rain over a microwave link's ends (Radio 0.151.0; docs/development/radio-data-links.md, DL25). Where a map is loaded its own weather counts; elsewhere
/// the rain is made up from the place's yearly rainfall, the same for everyone who asks until the next quarter of a day [simplification: the game has no
/// weather where there is no map]. The wetter end decides, over as much of the hop as one shower covers. Snow and freezing air count as dry, as for radar.
/// <para>Cost: one weather read, or a few sums, for each end of a link looked at.</para>
/// </summary>
public static class BackboneWeather
{
    /// <summary>How long made-up rain holds, in ticks, and how wide it is, in degrees [authored].</summary>
    const int HoldsTicks = GenDate.TicksPerDay / 4;
    const float CellDegrees = 5f;
    const int Salt = 0x3A7C21;

    /// <summary>A map's rain rate as radio waves meet it: none in snow or below freezing.</summary>
    public static float RainRateOn(Map map) =>
        map.weatherManager.SnowRate > 0.01f || map.mapTemperature.OutdoorTemp <= 0f ? 0f : map.weatherManager.RainRate;

    /// <summary>The rain at a tile now, in mm an hour; none while the setting is off.</summary>
    public static double RainAt(PlanetTile tile, RadioRulesDef rules)
    {
        if (!RadioMod.Settings.rainFadesMicrowave) return 0.0;
        (double mm, bool freezing) = Falling(tile, rules);
        return freezing ? 0.0 : mm;
    }

    /// <summary>What falls at a tile now, in mm an hour as water, and whether as snow (Radio 0.180.0): the same weather, for a camera there to see.</summary>
    public static (double Mm, bool Freezing) Falling(PlanetTile tile, RadioRulesDef rules)
    {
        if (!tile.Valid || !WorldPlaces.OnSurface(tile)) return (0.0, false);
        foreach (Map map in Find.Maps)
            if (map.Tile == tile)
            {
                bool snows = map.weatherManager.SnowRate > 0.01f || map.mapTemperature.OutdoorTemp <= 0f;
                return (Math.Max(map.weatherManager.SnowRate, map.weatherManager.RainRate) * rules.backboneRainMmPerRainRate, snows);
            }
        bool freezing = GenTemperature.GetTemperatureFromSeasonAtTile(GenTicks.TicksAbs, tile) <= 0f;
        return (BackboneRule.RainElsewhere(Find.WorldGrid[tile]?.rainfall ?? 0f, Roll(tile, Salt)), freezing);
    }

    /// <summary>A roll from 0 to 1 for the made-up weather round a tile, the same for everyone until the next quarter of a day.</summary>
    internal static float Roll(PlanetTile tile, int salt)
    {
        var place = Find.WorldGrid.LongLatOf(tile);
        int seed = Gen.HashCombineInt(Find.World.ConstantRandSeed, salt);
        seed = Gen.HashCombineInt(seed, (int)Math.Floor(place.x / CellDegrees));
        seed = Gen.HashCombineInt(seed, (int)Math.Floor(place.y / CellDegrees));
        seed = Gen.HashCombineInt(seed, GenTicks.TicksAbs / HoldsTicks);
        return Rand.ValueSeeded(seed);
    }

    /// <summary>The rain that counts on a hop: the wetter end's, in mm an hour.</summary>
    public static double RainOn(PlanetTile a, PlanetTile b, RadioRulesDef rules) => Math.Max(RainAt(a, rules), RainAt(b, rules));

    /// <summary>What the rain now costs a hop on a band, in dB.</summary>
    public static double FadeDb(BandDef band, PlanetTile a, PlanetTile b, double metres, RadioRulesDef rules) => FadeDb(band, RainOn(a, b, rules), metres, rules);

    /// <summary>What so much rain costs a hop on a band, in dB.</summary>
    public static double FadeDb(BandDef band, double mmPerHour, double metres, RadioRulesDef rules) =>
        BackboneRule.RainFadeDb(band.centreMHz, mmPerHour, metres, rules.backboneRainCellKm * 1000.0);
}
