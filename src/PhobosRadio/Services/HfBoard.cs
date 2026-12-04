using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One HF band as the board lists it: its place among the colony's HF bands (its colour), the forecast to each distance this hour, how far
/// it is open now in its best direction (0 when shut every way), its day to the distance picked (null without one), this station's antennas for it, the radar heard on it here, and how far an old power line raises its noise.</summary>
public sealed record HfBoardBand(BandDef Band, int Index, HfForecast.Outlook Outlook, int FarthestKm, HfForecast.DayOutlook? Day, OpenHours Open,
    IReadOnlyList<string> Antennas, RadarHeard Radar, double HumDb);

/// <summary>A beacon the station's monitor hears this hour, with the weakest step heard on each of the chain's bands (0 where it is not heard).</summary>
public sealed record HfBoardBeacon(Settlement Settlement, string Call, double Km, IReadOnlyList<double> WeakestWatts);

/// <summary>The HF bands tab's page.</summary>
public sealed record HfBoardPage(bool Works, int DayKm, double Sunspots, bool Flare, bool DarkHere, IReadOnlyList<HfBoardBand> Bands,
    IReadOnlyList<double> Daylight, bool Monitor, int ChainCount, IReadOnlyList<BandDef> BeaconBands, IReadOnlyList<HfBoardBeacon> Beacons,
    IReadOnlyList<HfForecast.HeardNow> Towns)
{
    public int OpenBands => Bands.Count(band => band.FarthestKm > 0);
    /// <summary>The band that reaches farthest now; of those that reach as far, the one open on the most days there. Null when every band is shut.</summary>
    public HfBoardBand? Best => Bands.Where(band => band.FarthestKm > 0).OrderByDescending(band => band.FarthestKm)
        .ThenByDescending(band => band.Outlook.ByDistance.FirstOrDefault(reach => reach.Km == band.FarthestKm)?.OpenShare ?? 0).FirstOrDefault();
}

/// <summary>
/// What the HF bands tab shows, gathered here so the tab only reads (Radio 0.147.0; docs/development/radio-visuals.md, "The HF bands tab's new
/// look"). Every figure is <see cref="HfForecast"/>'s and <see cref="RadioBeacons"/>'.
/// <para>Cost: nothing while no HF bands tab is open. While one is, put together again after the net's own recompute (about once a second), as an
/// antenna may have been built or lost; the forecast, the day and the beacons it reads are each worked out once a game hour.</para>
/// </summary>
public static class HfBoard
{
    private static (Thing Station, int Version, int Hour, int DayKm, bool Flare) keptFor;
    private static HfBoardPage? kept;

    /// <summary>Forgets what was kept, at a new game or a load.</summary>
    public static void Clear()
    {
        kept = null;
        keptFor = default;
    }

    /// <summary>The page for a station, its day drawn for paths of <paramref name="dayKm"/>.</summary>
    public static HfBoardPage Of(CompRadio station, int dayKm)
    {
        var key = (station.parent, RadioNet.For(station.parent.Map).Version, Find.TickManager.TicksAbs / GenDate.TicksPerHour, dayKm, RadioFlare.On());
        if (kept != null && keptFor.Equals(key)) return kept;
        keptFor = key;
        return kept = Gather(station, dayKm);
    }

    private static HfBoardPage Gather(CompRadio station, int dayKm)
    {
        Map map = station.parent.Map;
        IReadOnlyList<HfForecast.Rose> roses = HfForecast.Roses(map);
        IReadOnlyList<HfForecast.DayOutlook> days = HfForecast.Day(map, dayKm);
        // The first end is the built-in whip, which answers on every band and serves none of HF's well.
        List<RadioEndpoint> antennas = RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell).Skip(1).ToList();
        List<BandDef> order = HfForecast.BandsOf(map);
        var bands = new List<HfBoardBand>();
        foreach (HfForecast.Outlook outlook in HfForecast.Outlooks(map))
        {
            BandDef band = outlook.Band;
            HfForecast.DayOutlook? day = days.FirstOrDefault(d => d.Band == band);
            bands.Add(new HfBoardBand(band, Math.Max(0, order.IndexOf(band)), outlook, roses.FirstOrDefault(r => r.Band == band)?.FarthestKm.Max() ?? 0, day,
                HfDayRule.Longest(day?.ByHour ?? Array.Empty<double>(), HfForecast.OpenShare), antennas.Where(end => end.Bands.Contains(band)).Select(end => end.AntennaLabel).Distinct().ToList(),
                RadarNoise.Heard(band, map.Tile), LineHum.DbOn(band, map.Tile)));
        }
        bool works = RadioFlare.Works(station.parent);
        bool monitor = RadioUpgrades.Figure(station.parent, RadioDigital.BeaconMonitor, 0f) >= 1f;
        IReadOnlyList<BandDef> beaconBands = RadioBeacons.Bands;
        return new HfBoardPage(works, dayKm, HfService.SunspotsNow(), RadioFlare.On(), map.Tile.Valid && RadioFlare.BlackedOut(Find.WorldGrid.GetTileCenter(map.Tile)),
            bands, HfForecast.Daylight(map), monitor, monitor ? RadioBeacons.Chain().Count : 0, beaconBands,
            monitor ? Beacons(RadioBeacons.Heard(station), beaconBands) : Array.Empty<HfBoardBeacon>(),
            monitor && works ? HfForecast.Heard(map).Where(heard => !beaconBands.Contains(heard.Band)).ToList() : Array.Empty<HfForecast.HeardNow>());
    }

    /// <summary>Each beacon once, nearest first, with what is heard of it on each band.</summary>
    private static List<HfBoardBeacon> Beacons(IReadOnlyList<BeaconHeard> heard, IReadOnlyList<BandDef> bands) =>
        heard.GroupBy(h => h.Settlement).Select(of => new HfBoardBeacon(of.Key, of.First().Call, of.First().Km,
            bands.Select(band => of.FirstOrDefault(h => h.Band == band)?.WeakestWatts ?? 0.0).ToList())).OrderBy(beacon => beacon.Km).ToList();
}
