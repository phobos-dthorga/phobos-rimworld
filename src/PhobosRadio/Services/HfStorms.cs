using System;
using System.Collections.Generic;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Thunderstorms heard on HF (Radio 0.564.0; docs/development/radio-machine-noise.md, "Thunderstorms on HF"; the owner's cards of 27 Dec 2026). Only storms the game has:
/// on every map it keeps, the weather there is now or was last, a flashstorm, and, where a weather station holds what comes next, the storm on its way. A
/// place elsewhere hears them by its distance; storms on tiles with no map are in VOACAP's usual sky already. The sum is <see cref="StormStaticRule"/>'s.
/// <para>Cost: four looks a game hour at each map's weather; with no storm near, one comparison each time a band's noise is asked. Nothing saved.</para>
/// </summary>
public static class HfStorms
{
    const int LookEvery = GenDate.TicksPerHour / 4;
    /// <summary>The lift of the lowest band, in dB, from which a colony is told of a storm. Authored.</summary>
    const double WorthSaying = 10.0;

    readonly record struct Storm(PlanetTile Tile, double Hours);

    static readonly List<Storm> storms = new();
    /// <summary>What each colony was last told of the storm it hears: on its way, or here. Not saved, so a load during one may say it once more.</summary>
    static readonly Dictionary<int, bool> told = new();
    static Game? game;
    static int lookedAt = -1;

    /// <summary>Whether there is any storm to hear; looks at the maps again when it is time.</summary>
    static bool Any()
    {
        if (!RadioMod.Settings.thunderstormsCrackleOnHf) return false;
        int now = Find.TickManager.TicksGame;
        if (game == Current.Game && lookedAt >= 0 && now - lookedAt is >= 0 and < LookEvery) return storms.Count > 0;
        if (game != Current.Game) told.Clear();
        (game, lookedAt) = (Current.Game, now);
        storms.Clear();
        foreach (Map map in Find.Maps)
        {
            if (map.IsPocketMap || !WorldPlaces.OnSurface(map.Tile)) continue;
            double hours = LaunchWeather.HoursFromLightning(map);
            if (hours * StormStaticRule.KmPerHour < StormStaticRule.HorizonKm) storms.Add(new Storm(map.Tile, hours));
        }
        return storms.Count > 0;
    }

    /// <summary>The storms' static at a tile on a band, in dBm in this bandwidth, at an antenna of no gain; −∞ with none near.</summary>
    public static double StaticDbm(BandDef band, PlanetTile tile, double bandwidthHz)
    {
        if (!Any() || !WorldPlaces.OnSurface(tile)) return double.NegativeInfinity;
        double milliwatts = 0, kmPerTile = RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0;
        for (int i = 0; i < storms.Count; i++)
        {
            double km = StormStaticRule.DistanceKm(storms[i].Tile == tile ? 0 : WorldPlaces.TilesApart(storms[i].Tile, tile) * kmPerTile, storms[i].Hours);
            milliwatts += Decibels.ToMilliwatts(StormStaticRule.Dbm(band.centreMHz, km, bandwidthHz));
        }
        double dbm = Decibels.MilliwattsToDbm(milliwatts);
        // Seen in play: a band's static where somebody listens, and how far over the usual sky.
        if (!double.IsNegativeInfinity(dbm) && Seen.Wants("radio.storm-static", null, band.defName) && HfService.SkyNoiseDbm(band, tile, bandwidthHz) is { } usual)
            Seen.Note("radio.storm-static", null, band.label, band.defName, new[] { new KeyValuePair<string, double>("liftDb", StormStaticRule.LiftDb(usual, dbm)) });
        return dbm;
    }

    /// <summary>How far the storms lift a band's noise over the usual sky's at a tile, in dB; 0 with none near.</summary>
    public static double LiftDb(BandDef band, PlanetTile tile)
    {
        if (!Any() || HfService.SkyNoiseDbm(band, tile, NoiseFloor.ReferenceBandwidthHz) is not { } usual) return 0;
        return StormStaticRule.LiftDb(usual, StaticDbm(band, tile, NoiseFloor.ReferenceBandwidthHz));
    }

    /// <summary>Once a game hour: tells each colony with an HF station that a storm is on its way, or here, once for each.</summary>
    public static void Hourly()
    {
        if (!Any())
        {
            told.Clear();
            return;
        }
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || HfForecast.BandsOf(map) is not { Count: > 0 } bands) continue;
            if (LiftDb(bands[0], map.Tile) < WorthSaying)
            {
                told.Remove(map.uniqueID);
                continue;
            }
            double hours = LaunchWeather.HoursFromLightning(map);
            bool coming = hours > 0 && Coming(map);
            // Said once as it comes, once when it is here, and not again as it goes.
            if (told.TryGetValue(map.uniqueID, out bool wasComing) && (!wasComing || coming)) continue;
            told[map.uniqueID] = coming;
            string place = map.Parent?.LabelCap ?? "";
            RadioLog.Add(RadioLogKind.World, coming
                ? "PhobosRadio_LogStormComing".Translate(place.Named("PLACE"), bands[0].label.Named("BAND"), (Math.Max(1, (int)Math.Round(hours)) * GenDate.TicksPerHour).ToStringTicksToPeriod().Named("TIME")).Resolve()
                : "PhobosRadio_LogStormHere".Translate(place.Named("PLACE"), bands[0].label.Named("BAND")).Resolve());
            string which = coming ? "coming" : "here";
            if (Seen.Wants("radio.storm-log", null, which)) Seen.Note("radio.storm-log", null, place, which);
        }
    }

    /// <summary>Whether the storm nearest a map in time is one that its weather station holds, and not one gone by.</summary>
    static bool Coming(Map map) => LaunchWeather.HoursFromLightning(map) * 60.0 < LaunchWeather.MinutesSinceLightning(map);

    /// <summary>The line for an HF antenna in a storm: how far its band is lifted, or null while that is little.</summary>
    public static string? Line(BandDef? band, PlanetTile tile)
    {
        if (band is not { path: BandPath.Hf } || LiftDb(band, tile) is var lift && lift < WorthALine) return null;
        return "PhobosRadio_StormLine".Translate(band.label.Named("BAND"), lift.ToString("0").Named("LIFT")).Resolve();
    }

    /// <summary>Under this many dB a storm's static is not worth a word.</summary>
    const double WorthALine = 3.0;
}
