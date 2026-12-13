using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// VOACAP's forecast for a colony's HF bands (Radio 0.62.0; docs/development/radio-hf.md, slice 1, the owner's cards 13 and 18: the
/// station's band panel and the world map's band rose, in dev mode only until skywave is built). Read-only look-ups in the shipped tables;
/// nothing here decides a contact.
/// <para>Cost: worked out for one map at most once a game hour, and only while dev mode is on and a station or the colony is selected: a
/// few dozen table look-ups.</para>
/// </summary>
public static class HfForecast
{
    /// <summary>The distances the panel lists and the rose reaches to, in km (agent's choice).</summary>
    public static readonly int[] DistancesKm = { 500, 1000, 2000, 3000, 5000, 8000, 12000 };
    /// <summary>A band counts as open to a distance on at least this share of days (agent's choice: more often than not).</summary>
    public const double OpenShare = 0.5;
    public const int Bearings = 16;

    /// <summary>One band to one distance this hour: the share of days the sky bends it back, the highest frequency it does, and what is left of the
    /// signal (Radio 0.147.0: until then a path counted however weak it was).</summary>
    public sealed record Reach(int Km, double OpenShare, double MufMHz, HfCarry Carry)
    {
        public bool HasPath => Carry != HfCarry.None;
        /// <summary>Open: something gets through, on more days than not.</summary>
        public bool Open => HasPath && OpenShare >= HfForecast.OpenShare;
    }
    public sealed record Outlook(BandDef Band, double NoiseDbm, double BandwidthHz, IReadOnlyList<Reach> ByDistance);
    /// <summary>For one band, how far it is open along each bearing (km; 0 when it is open to none of the distances), clockwise from north.</summary>
    public sealed record Rose(BandDef Band, IReadOnlyList<int> FarthestKm);

    static readonly Dictionary<Map, (int hour, List<Outlook> outlooks, List<Rose> roses)> kept = new();

    /// <summary>
    /// The HF bands the map's stations work, in their Def order: those VOACAP's table forecasts. 518 kHz is left out (LR51): VOACAP's sky wave
    /// is wrong below 2 MHz, so its night sky wave is worked out per link by ITU-R P.1147 (<see cref="Physics.MfSkyWave"/>) and has no forecast.
    /// </summary>
    public static List<BandDef> BandsOf(Map map) =>
        RadioNet.For(map).Stations.SelectMany(s => s.Bands).Where(b => b.path == BandPath.Hf && !HfService.IsMf(b)).Distinct().OrderBy(b => b.centreMHz).ToList();

    /// <summary>For one band, the share of days it is open to one distance at each hour of the colony's own day, from midnight: for anything that
    /// gets through, and for speech.</summary>
    public sealed record DayOutlook(BandDef Band, IReadOnlyList<double> ByHour, IReadOnlyList<double> Speech);

    static readonly Dictionary<(Map map, int km), (int hour, List<DayOutlook> days)> keptDays = new();

    /// <summary>The time of day at the colony, 0 to 24.</summary>
    public static float LocalHour(Map map) => map.Tile.Valid ? GenDate.HourFloat(Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile).x) : 12f;

    /// <summary>
    /// Each band's day to one distance, as the board's forecast works this hour's (Radio 0.147.0): today's season and sun, the colony's own hours.
    /// Worked out once a game hour for each distance looked at: 24 table look-ups a band (about a microsecond each).
    /// </summary>
    public static IReadOnlyList<DayOutlook> Day(Map map, int km)
    {
        int hour = Find.TickManager.TicksAbs / GenDate.TicksPerHour;
        if (keptDays.TryGetValue((map, km), out var held) && held.hour == hour) return held.days;
        if (keptDays.Count > 24) keptDays.Clear();
        var days = new List<DayOutlook>();
        if (HfService.Sky is { } table && map.Tile.Valid)
        {
            Vector2 home = Find.WorldGrid.LongLatOf(map.Tile);
            double year = HfService.YearFraction(Find.TickManager.TicksAbs, home.x), sun = HfService.SunspotsNow();
            foreach (BandDef band in BandsOf(map))
            {
                int index = table.BandIndex(HfService.KHz(band));
                if (index < 0) continue;
                var open = new List<double>();
                var speech = new List<double>();
                for (int h = 0; h < GenDate.HoursPerDay; h++)
                {
                    HfConditions c = table.Look(index, year, sun, home.y, km, h + 0.5);
                    HfCarry carry = CarryOf(band, c, km);
                    open.Add(carry != HfCarry.None ? c.OpenShare : 0.0);
                    speech.Add(carry == HfCarry.Speech ? c.OpenShare : 0.0);
                }
                days.Add(new DayOutlook(band, open, speech));
            }
        }
        keptDays[(map, km)] = (hour, days);
        return days;
    }

    /// <summary>What gets through between two plain stations over a path (<see cref="HfCarryRule"/>): the one place the forecast, the world map's
    /// rose and rings, the band report and the contests ask whether a band is open.</summary>
    static HfCarry CarryOf(BandDef band, HfConditions c, double km, double extraDb = 0) => c.LossDb is { } loss
        ? Carry(HfCarryRule.WithDipoles(loss + extraDb, km, band.centreMHz), hz => SolarCycle.NoiseDbm(c.NoiseDbwPerHz, hz))
        : HfCarry.None;

    static HfCarry Carry(double lossDb, Func<double, double> noiseDbm)
    {
        ModeDef speech = SpeechMode, morse = RadioMorse.Mode ?? speech;
        RadioRulesDef rules = RadioRulesDef.Current;
        return HfCarryRule.Of(lossDb, noiseDbm(speech.bandwidthHz), speech.requiredSnrDb, noiseDbm(morse.bandwidthHz), morse.requiredSnrDb,
            SpeechLines.LeastDb(speech, rules), SpeechLines.LeastDb(morse, rules));
    }

    /// <summary>What a band carries between two tiles now, by today's own roll and between two plain stations, with a flare's blackout.</summary>
    internal static HfCarry CarryNow(BandDef band, PlanetTile a, PlanetTile b, double km) =>
        HfService.SkywaveDb(band, a, b, km, HfCarryRule.HeightMetres, HfCarryRule.HeightMetres, true, true) is { } loss
            ? Carry(loss, hz => HfService.NoiseDbm(band, a, hz) ?? double.PositiveInfinity) : HfCarry.None;

    /// <summary>
    /// What a band carries between two tiles at another time (Radio 0.191.0: a week of openings by mail), by that day's own roll and between two plain stations; and how far over the
    /// sky's noise it comes, in dB, to tell two bands apart. No flare is in it: that is asked only of the present.
    /// </summary>
    internal static (HfCarry Carry, double ClearDb) CarryAt(BandDef band, PlanetTile a, PlanetTile b, double km, long tick)
    {
        int ahead = (int)(tick - Find.TickManager.TicksAbs);
        // At nought it would be the present, flare and all.
        return HfService.Ahead(ahead == 0 ? 1 : ahead, () =>
        {
            if (HfService.SkywaveDb(band, a, b, km, HfCarryRule.HeightMetres, HfCarryRule.HeightMetres, true, true) is not { } loss) return (HfCarry.None, double.NegativeInfinity);
            double Noise(double hz) => HfService.NoiseDbm(band, a, hz) ?? double.PositiveInfinity;
            return (Carry(loss, Noise), -loss - Noise(SpeechMode.bandwidthHz));
        });
    }

    /// <summary>HF's speech, SSB.</summary>
    static ModeDef SpeechMode => DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_VoiceSSB") ?? DefDatabase<ModeDef>.AllDefsListForReading[0];

    /// <summary>How much daylight the colony has at each hour of its own day, 0 to 1, from midnight.</summary>
    public static IReadOnlyList<double> Daylight(Map map)
    {
        if (!map.Tile.Valid) return Array.Empty<double>();
        int midnight = Find.TickManager.TicksAbs - (int)(LocalHour(map) * GenDate.TicksPerHour);
        return Enumerable.Range(0, GenDate.HoursPerDay).Select(h =>
            (double)GenCelestial.CelestialSunGlow(map.Tile, midnight + (int)((h + 0.5f) * GenDate.TicksPerHour))).ToList();
    }

    public static IReadOnlyList<Outlook> Outlooks(Map map) => For(map).outlooks;
    public static IReadOnlyList<Rose> Roses(Map map) => For(map).roses;

    static (int hour, List<Outlook> outlooks, List<Rose> roses) For(Map map)
    {
        int hour = Find.TickManager.TicksAbs / GenDate.TicksPerHour;
        if (kept.TryGetValue(map, out var held) && held.hour == hour) return held;
        if (kept.Count > 8) kept.Clear();
        var outlooks = new List<Outlook>();
        var roses = new List<Rose>();
        if (HfService.Sky is { } table && map.Tile.Valid)
        {
            Vector2 home = Find.WorldGrid.LongLatOf(map.Tile);
            long now = Find.TickManager.TicksAbs;
            double year = HfService.YearFraction(now, home.x), sun = HfService.SunspotsNow();
            ModeDef ssb = SpeechMode;
            foreach (BandDef band in BandsOf(map))
            {
                int index = table.BandIndex(HfService.KHz(band));
                if (index < 0) continue;
                double localHour = GenDate.HourFloat(now, home.x);
                var reach = DistancesKm.Select(km =>
                {
                    HfConditions c = table.Look(index, year, sun, home.y, km, localHour);
                    return new Reach(km, c.OpenShare, c.MufMHz, CarryOf(band, c, km));
                }).ToList();
                outlooks.Add(new Outlook(band, HfService.NoiseDbm(band, map.Tile, ssb.bandwidthHz) ?? double.NaN, ssb.bandwidthHz, reach));
                var farthest = new List<int>(Bearings);
                for (int b = 0; b < Bearings; b++)
                {
                    int best = 0;
                    foreach (int km in DistancesKm)
                    {
                        // Radio 0.72.0: blacked out where a flare finds daylight at the midpoint.
                        Vector3 halfway = WorldPointAlong(map.Tile, b * 360f / Bearings, km / 2.0);
                        if (RadioFlare.BlackedOut(halfway)) continue;
                        Vector2 mid = PointAlong(map.Tile, b * 360f / Bearings, km / 2.0);
                        HfConditions c = table.Look(index, year, sun, mid.y, km, GenDate.HourFloat(now, mid.x));
                        // Radio 0.276.0 (PU18): and a nuclear burst's darkened sky, by its added loss.
                        if (c.OpenShare >= OpenShare && CarryOf(band, c, km, NuclearSky.AddedDb(band.centreMHz, halfway, now)) != HfCarry.None) best = km;
                    }
                    farthest.Add(best);
                }
                roses.Add(new Rose(band, farthest));
            }
        }
        var result = (hour, outlooks, roses);
        kept[map] = result;
        return result;
    }

    /// <summary>For one band, the settlements the sky reaches from here right now, nearest first (Radio 0.89.0: the beacon monitor).</summary>
    public sealed record HeardNow(BandDef Band, IReadOnlyList<string> Places);

    /// <summary>How many places the beacon monitor's list names a band at most (agent's choice).</summary>
    public const int HeardNowMost = 6;

    static readonly Dictionary<Map, (int hour, List<HeardNow> heard)> heardNow = new();

    /// <summary>Forgets what was kept, at a new game or a load (Radio 0.147.0: a load at the same hour had kept the last game's maps).</summary>
    public static void Clear()
    {
        kept.Clear();
        keptDays.Clear();
        heardNow.Clear();
    }

    /// <summary>
    /// What a beacon monitor hears this hour (Radio 0.89.0; docs/development/radio-hf-upgrades.md): for each HF band the map's stations work,
    /// the settlements of factions that keep a radio, over the whole planet since Radio 0.137.0, whose sky path is open today, by the same held daily
    /// roll the calls themselves use (<see cref="HfService.SkywaveDb"/>), for flat antennas at 10 m. So it shows today's real openings, where
    /// the forecast shows only their chance; and only those strong enough for Morse or speech (Radio 0.147.0). Worked out once a game hour, only while a station with a monitor shows it.
    /// </summary>
    public static IReadOnlyList<HeardNow> Heard(Map map)
    {
        int hour = Find.TickManager.TicksAbs / GenDate.TicksPerHour;
        if (heardNow.TryGetValue(map, out var held) && held.hour == hour) return held.heard;
        if (heardNow.Count > 8) heardNow.Clear();
        var rules = RadioRulesDef.Current;
        var places = new List<(Settlement settlement, double km)>();
        if (map.Tile.Valid)
        {
            foreach (Settlement settlement in Find.WorldObjects.Settlements)
            {
                if (settlement.Faction is not { } faction || !FactionDoctors.Talks(faction) || !WorldPlaces.SameLayer(map.Tile, settlement.Tile)) continue;
                int tiles = (int)Find.WorldGrid.ApproxDistanceInTiles(map.Tile, settlement.Tile);
                if (tiles < 1 || rules.hfSearchTiles > 0 && tiles > rules.hfSearchTiles) continue;
                places.Add((settlement, tiles * rules.hfMetresPerWorldTile / 1000.0));
            }
            places.Sort((a, b) => a.km.CompareTo(b.km));
        }
        var heard = new List<HeardNow>();
        foreach (BandDef band in BandsOf(map))
        {
            var open = new List<string>();
            foreach (var (settlement, km) in places)
            {
                if (CarryNow(band, map.Tile, settlement.Tile, km) == HfCarry.None) continue;
                open.Add(settlement.LabelCap);
                if (open.Count >= HeardNowMost) break;
            }
            heard.Add(new HeardNow(band, open));
        }
        heardNow[map] = (hour, heard);
        return heard;
    }

    /// <summary>The point this far from a tile along a bearing (degrees clockwise from north), at HF's scale, as longitude and latitude in
    /// degrees, the game's own way (PlanetLayer.LongLatOf).</summary>
    public static Vector2 PointAlong(PlanetTile from, float bearingDegrees, double km)
    {
        Vector3 p = WorldPointAlong(from, bearingDegrees, km);
        return new Vector2(Mathf.Atan2(p.x, -p.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(p.y / p.magnitude, -1f, 1f)) * Mathf.Rad2Deg);
    }

    /// <summary>The same as a point on the globe, at the tile's radius.</summary>
    public static Vector3 WorldPointAlong(PlanetTile from, float bearingDegrees, double km)
    {
        Vector3 centre = Find.WorldGrid.GetTileCenter(from);
        float radius = centre.magnitude;
        Vector3 h = centre / radius;
        Vector3 north = (Vector3.up - h * h.y).normalized;
        if (north.sqrMagnitude < 0.5f) north = Vector3.forward;
        Vector3 east = Vector3.Cross(h, north);
        float beta = bearingDegrees * Mathf.Deg2Rad;
        Vector3 dir = north * Mathf.Cos(beta) + east * Mathf.Sin(beta);
        double tiles = km * 1000.0 / RadioRulesDef.Current.hfMetresPerWorldTile;
        float theta = (float)(tiles * Find.WorldGrid.AverageTileSize / radius);
        return (h * Mathf.Cos(theta) + dir * Mathf.Sin(theta)) * radius;
    }
}
