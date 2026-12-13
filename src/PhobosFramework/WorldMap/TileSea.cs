using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The sea beside a place on the world map, worked out by <see cref="SeaRule"/> (D'thorga Framework 0.580.0; working boats, WB1 whole). The game keeps no wind or
/// waves for the open sea, so ours come from the world's seed, the place and the hour, the same for every asking and never saved. A tile on dry land reads the sea
/// of the water beside it, the open sea before a lake; a place with no water beside it has none. Nothing runs while nobody asks.
/// </summary>
public static class TileSea
{
    /// <summary>The days a place's season is held before it is read again: it moves little in one (authored).</summary>
    public const int SeasonDays = 1;

    static SeaWindPattern? pattern;
    static int patternSeed;

    static readonly Dictionary<PlanetTile, (SeaPlace? place, int day)> places = new();
    static readonly List<PlanetTile> beside = new();

    /// <summary>The world's wind, made once for its seed.</summary>
    static SeaWindPattern? Pattern()
    {
        if (Find.World?.info == null) return null;
        int seed = Find.World.info.Seed;
        if (pattern == null || patternSeed != seed)
        {
            pattern = new SeaWindPattern(seed);
            patternSeed = seed;
            places.Clear();
        }
        return pattern;
    }

    /// <summary>The hours since the world began, as the sea counts them.</summary>
    public static double HourNow => Find.TickManager.TicksAbs / (double)GenDate.TicksPerHour;

    /// <summary>The sea at a place now, or null where no water lies beside it.</summary>
    public static SeaHour? Now(PlanetTile tile) => At(tile, 0);

    /// <summary>The sea at a place this many hours from now, or null where no water lies beside it.</summary>
    public static SeaHour? At(PlanetTile tile, double hoursAhead)
    {
        if (Pattern() is not { } sea || Place(tile) is not { } place) return null;
        return SeaRule.At(sea, place, HourNow + hoursAhead);
    }

    /// <summary>The roughest hour from now to <paramref name="hours"/> ahead, looked at every <paramref name="step"/> hours, or null where no water lies beside it.</summary>
    public static SeaHour? WorstAhead(PlanetTile tile, int hours, int step)
    {
        if (Pattern() is not { } sea || Place(tile) is not { } place) return null;
        return SeaRule.Worst(sea, place, HourNow, hours, step);
    }

    /// <summary>The water a place reads its sea from: itself if it is water, else the open sea beside it, else a lake beside it; invalid for none.</summary>
    public static PlanetTile WaterFor(PlanetTile tile)
    {
        WorldGrid? grid = Find.WorldGrid;
        if (grid == null || !WorldPlaces.OnSurface(tile)) return PlanetTile.Invalid;
        if (grid[tile] is { WaterCovered: true }) return tile;
        grid.GetTileNeighbors(tile, beside);
        PlanetTile lake = PlanetTile.Invalid;
        foreach (PlanetTile next in beside)
        {
            if (grid[next] is not { WaterCovered: true } water) continue;
            if (!IsLake(water)) return next;
            if (!lake.Valid) lake = next;
        }
        return lake;
    }

    static bool IsLake(Tile water) => water.PrimaryBiome?.defName == "Lake";

    /// <summary>Whether a place is on the open sea or its coast, never a lake's (the coast station's MF, living region LR51: ITU-R P.1147's sea gain
    /// is for the sea alone).</summary>
    public static bool OnOpenSea(PlanetTile tile) => WaterFor(tile) is { Valid: true } water && !IsLake(Find.WorldGrid[water]);

    /// <summary>The place at sea for a tile, read once a day: its water's latitude, longitude and season, and where land lies round that water.</summary>
    static SeaPlace? Place(PlanetTile tile)
    {
        int day = GenDate.DaysPassed / SeasonDays;
        if (places.TryGetValue(tile, out (SeaPlace? place, int day) held) && held.day == day) return held.place;
        SeaPlace? made = Make(tile);
        places[tile] = (made, day);
        return made;
    }

    static SeaPlace? Make(PlanetTile tile)
    {
        PlanetTile water = WaterFor(tile);
        if (!water.Valid) return null;
        WorldGrid grid = Find.WorldGrid;
        UnityEngine.Vector2 longLat = grid.LongLatOf(water);
        var land = new List<double>();
        grid.GetTileNeighbors(water, beside);
        foreach (PlanetTile next in beside)
        {
            if (grid[next] is { WaterCovered: false }) land.Add(grid.GetHeadingFromTo(water, next));
        }
        // The game's season: its offset from the year's mean temperature, cold below; as a share of the place's swing, -1 in high summer to 1 in the deep of winter.
        float swing = Math.Abs(GenTemperature.SeasonalShiftAmplitudeAt(water));
        double winter = swing < 0.01f ? 0 : Math.Clamp(-GenTemperature.OffsetFromSeasonCycle(Find.TickManager.TicksAbs, water) / swing, -1, 1);
        return new SeaPlace(longLat.y, longLat.x, winter, land, IsLake(grid[water]));
    }
}
