using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>
/// What the game knows of a place's weather, handed to the game-free rule (Framework 0.451.0): its weathers, their ordinary odds at any hour, and the temperature at
/// any hour. The odds are made as <c>WeatherDecider.CurrentWeatherCommonality</c> makes them (read in RimWorld 1.7's code, 5 Dec 2026), but for an hour to come.
/// </summary>
public static class WeatherPlace
{
    static Dictionary<string, SkyKind>? kinds;

    static Dictionary<string, SkyKind> Kinds => kinds ??= DefDatabase<WeatherDef>.AllDefsListForReading.ToDictionary(weather => weather.defName, KindOf);

    public static SkyKind Kind(WeatherDef? weather) => weather != null && Kinds.TryGetValue(weather.defName, out SkyKind kind) ? kind : SkyKind.Fair;

    /// <summary>What a weather means outdoors, by what it does and not by its name, so that other mods' weathers are told too. The limits are authored.</summary>
    static SkyKind KindOf(WeatherDef weather)
    {
        bool lightning = weather.eventMakers?.Any(maker => maker.eventClass != null && typeof(WeatherEvent_LightningFlash).IsAssignableFrom(maker.eventClass)) == true;
        if (lightning) return SkyKind.Storm;
        if (weather.snowRate > 0.05f) return SkyKind.Snow;
        if (weather.rainRate > 0.05f) return SkyKind.Rain;
        if (weather.sandRate > 0.05f) return SkyKind.Dust;
        if (weather.accuracyMultiplier < 0.75f) return SkyKind.Fog;
        return weather == WeatherDefOf.Clear || weather.maxGlow >= 1f && weather.accuracyMultiplier >= 1f && weather.favorability == Favorability.Neutral ? SkyKind.Fair : SkyKind.Cloud;
    }

    /// <summary>Whether this place has weather that comes and goes by itself: not in orbit, underground or where the sky never changes.</summary>
    public static bool HasWeather(Map? map) =>
        map is { IsPocketMap: false, Tile.Valid: true } && map.Tile.LayerDef == PlanetLayerDefOf.Surface && !map.Biome.inVacuum && map.Biome.constantOutdoorTemperature == null
        && map.Biome.baseWeatherCommonalities.Count(record => record.commonality > 0f) > 1;

    /// <summary>
    /// A map's weathers as they stand now, for the rule: every weather, the odds it has here, and the temperature at any tick to come. That is the season, the hour and the
    /// game's own daily swing, which it works out from the place and the time, and whatever warms or cools the place now: a cold snap not yet begun cannot be seen.
    /// A fire's rain is left out of the odds, as nothing is held while one burns.
    /// </summary>
    public static SkyPlace Of(Map map)
    {
        var sorts = new Dictionary<string, SkySort>();
        int now = Find.TickManager.TicksGame, ahead = Find.TickManager.TicksAbs - now;
        int rainFrom = RainFrom(map.weatherDecider), stormsFrom = now - Find.TickManager.TicksSinceSettle + GentleDays * ForecastRule.TicksPerDay;
        bool dry = map.gameConditionManager.ActiveConditions.Any(condition => condition.def.preventRain);
        foreach (WeatherDef weather in DefDatabase<WeatherDef>.AllDefsListForReading)
            sorts[weather.defName] = new SkySort
            {
                id = weather.defName, kind = Kind(weather), shortest = weather.durationRange.min, longest = weather.durationRange.max, coldest = weather.temperatureRange.min,
                warmest = weather.temperatureRange.max, repeatable = weather.repeatable,
                odd = dry && Rains(weather) ? 0f : Odd(map, weather),
                notBefore = Mathf.Max(Rains(weather) ? rainFrom : 0, weather.favorability < Favorability.Neutral ? stormsFrom : 0),
            };
        TileTemperaturesComp temperatures = Find.World.tileTemperatures;
        PlanetTile tile = map.Tile;
        float offset = map.mapTemperature.OutdoorTemp - temperatures.OutdoorTemperatureAt(tile, ahead + now);
        // The game's own figure is up to a second old: less than a tenth of a degree is that, and no cold snap.
        if (Mathf.Abs(offset) < 0.1f) offset = 0f;
        // Looked up by the quarter hour, and straight between: the many plays of the days ahead ask for the same ones again and again.
        const int Quarter = ForecastRule.TicksPerHour / 4;
        var known = new Dictionary<int, double>();
        double At(int quarter)
        {
            if (!known.TryGetValue(quarter, out double temperature)) known[quarter] = temperature = temperatures.OutdoorTemperatureAt(tile, ahead + quarter * Quarter) + offset;
            return temperature;
        }
        return new SkyPlace(sorts, tick =>
        {
            int quarter = tick / Quarter;
            double from = At(quarter), past = tick % Quarter / (double)Quarter;
            return past == 0 ? from : from + (At(quarter + 1) - from) * past;
        });
    }

    /// <summary>The game's own: no storms in a colony's first days.</summary>
    const int GentleDays = 8;

    /// <summary>What the game keeps from falling in a drought, and for half a day after a flashstorm.</summary>
    static bool Rains(WeatherDef weather) => weather.rainRate > 0.1f;

    /// <summary>The tick until which the game lets no rain fall.</summary>
    public static readonly AccessTools.FieldRef<WeatherDecider, int> RainFrom = AccessTools.FieldRefAccess<WeatherDecider, int>("ticksWhenRainAllowedAgain");

    static float Odd(Map map, WeatherDef weather)
    {
        if (ModsConfig.AnomalyActive && weather.minMonolithLevel > Find.Anomaly.HighestLevelReached && (!weather.canOccurInAmbientHorror || !Find.Anomaly.AmbientHorrorMode)) return 0f;
        float odd = 0f;
        foreach (WeatherCommonalityRecord record in map.Biome.baseWeatherCommonalities)
        {
            if (record.weather != weather) continue;
            odd = record.commonality;
            if (weather.commonalityRainfallFactor != null) odd *= weather.commonalityRainfallFactor.Evaluate(map.TileInfo.rainfall);
            foreach (GameCondition condition in map.gameConditionManager.ActiveConditions) odd *= condition.WeatherCommonalityFactor(weather, map);
            break;
        }
        // A place's own features may change a weather's odds, or add one its biome has not.
        foreach (TileMutatorDef feature in map.TileInfo.Mutators) feature.Worker?.MutateWeatherCommonalityFor(weather, map.Tile, ref odd);
        return odd;
    }
}
