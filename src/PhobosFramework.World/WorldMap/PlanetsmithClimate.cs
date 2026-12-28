using System;
using System.Reflection;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Planetsmith's climate figures for one surface tile (Framework 0.770.0; docs/development/world-industry.md, "Planetsmith, in addition to any DLC"), read by name
/// with no reference to its assembly. Planetsmith is GPL 3 or later and ours is MIT: we read its public figures and copy nothing.
/// <para>**Ask the world, never the installed version**: <c>PlanetsmithClimateCache.IsValid</c> is false, with its figures null, on a world Planetsmith did
/// not make and on one made before its 1.3.0, as the owner's is. Its author says <c>GameComponent.FinalizeInit</c> is late enough to read it; the ground
/// sheet is asked only in play, later than that.</para>
/// <para>**Each figure falls back alone**: a figure missing, or a table of the wrong length, is null, and the sheet's own sum stands in for it.</para>
/// </summary>
public static class PlanetsmithClimate
{
    public const string CacheType = "Planetsmith.Generation.PlanetsmithClimateCache";
    public const string WindType = "Planetsmith.Generation.WindModel";

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Ground");
    const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static;
    static MethodInfo? prevailingWind;
    static bool windLooked;

    /// <summary>Whether the world in play was made by Planetsmith 1.3.0 or later, so its figures can be read.</summary>
    public static bool Valid => OptionalMods.StaticMember(CacheType, "IsValid").value is true;

    /// <summary>
    /// The three of its figures a quick reading of many tiles needs (Framework 0.875.0): dryness, water and the warmest. <paramref name="valid"/> is
    /// <see cref="Valid"/>, asked once for them all.
    /// </summary>
    internal static GroundClimate Quick(int tile, int count, bool valid)
    {
        if (!valid) return GroundClimate.None;
        try
        {
            return new GroundClimate { Aridity = Figure("AridityIndex", tile, count), Flow = Figure("FlowAccumulation", tile, count), SummerMaxC = Figure("SummerMaximumTemperature", tile, count) };
        }
        catch (Exception e)
        {
            Logger.WarnOnce("Planetsmith's climate figures could not be read, so the ground sheet uses the game's own: " + e.Message);
            return GroundClimate.None;
        }
    }

    /// <summary>Planetsmith's figures for a surface tile, each null where it has none; <see cref="GroundClimate.None"/> without it.</summary>
    public static GroundClimate At(PlanetTile tile)
    {
        if (!Valid || Find.WorldGrid?.Surface is not { } surface || tile.Layer != surface) return GroundClimate.None;
        try
        {
            int id = tile.tileId, count = surface.TilesCount;
            return new GroundClimate
            {
                Aridity = Figure("AridityIndex", id, count),
                Flow = Figure("FlowAccumulation", id, count),
                Continentality = Figure("Continentality", id, count),
                Monsoon = Figure("MonsoonStrength", id, count),
                WinterMinC = Figure("WinterMinimumTemperature", id, count),
                SummerMaxC = Figure("SummerMaximumTemperature", id, count),
                WindFromDeg = WindFrom(tile),
            };
        }
        catch (Exception e)
        {
            Logger.WarnOnce("Planetsmith's climate figures could not be read, so the ground sheet uses the game's own: " + e.Message);
            return GroundClimate.None;
        }
    }

    /// <summary>Its prevailing wind at a surface tile as a bearing it blows from; null without it (Framework 0.912.0).</summary>
    public static double? WindAt(PlanetTile tile)
    {
        if (!Valid || Find.WorldGrid?.Surface is not { } surface || tile.Layer != surface) return null;
        try
        {
            return WindFrom(tile);
        }
        catch (Exception e)
        {
            Logger.WarnOnce("Planetsmith's wind could not be read, so the wind goes by latitude: " + e.Message);
            return null;
        }
    }

    /// <summary>One of its tables' figure for a tile, or null when the table is missing, the wrong length, or not a number there.</summary>
    static double? Figure(string table, int id, int count)
    {
        if (OptionalMods.StaticMember(CacheType, table).value is not float[] values || values.Length != count || id < 0 || id >= values.Length) return null;
        float value = values[id];
        return float.IsNaN(value) || float.IsInfinity(value) ? null : value;
    }

    /// <summary>Its prevailing wind at a tile as a bearing it blows from, or null when it cannot be asked.</summary>
    static double? WindFrom(PlanetTile tile)
    {
        if (!windLooked)
        {
            windLooked = true;
            prevailingWind = OptionalMods.TypeNamed(WindType)?.GetMethod("PrevailingWind", Statics);
        }
        object? track = OptionalMods.StaticMember(CacheType, "StormTrack").value;
        if (prevailingWind == null || track == null) return null;
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        Vector2 longLat = Find.WorldGrid.LongLatOf(tile);
        if (prevailingWind.Invoke(null, new object[] { centre, longLat, track }) is not Vector3 moves) return null;
        return GroundSheetRule.WindFromBearing(moves.x, moves.y, moves.z, longLat.x, longLat.y);
    }
}
