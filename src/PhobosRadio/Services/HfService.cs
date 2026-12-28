using System;
using System.IO;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// HF in play (Radio 0.62.0; docs/development/radio-hf.md, slice 1): the shipped tables, the sun's cycle, the atmosphere's noise at a
/// receiver and the ground wave between two tiles. The rules are game-free in <see cref="GroundWave"/>, <see cref="HfTable"/> and
/// <see cref="SolarCycle"/>; this reads the game's time, tiles and biomes.
/// <para>Cost: the two tables are read from the mod's folder once, the first time an HF band is weighed (3.3 MB and 14 KB); after that
/// each link a few table look-ups. Nothing per tick, nothing saved: the sun's phase comes from the world's seed.</para>
/// <para>Radio 0.137.0 (docs/development/radio-hf-planet.md): what the sky does between two tiles on a band, and the atmosphere's noise on a
/// tile, are kept for <see cref="PathKeepTicks"/>, so every antenna, station and caller weighed on the same path shares one look (about a
/// microsecond each); an antenna adds only its own sums.</para>
/// </summary>
public static class HfService
{
    const string Folder = "Common/Data/HF";
    static bool tried;
    static GroundWave? ground;
    static HfTable? sky;

    /// <summary>The ground-wave table, or null when it could not be read (logged once).</summary>
    public static GroundWave? Ground
    {
        get
        {
            Load();
            return ground;
        }
    }

    /// <summary>VOACAP's skywave and noise tables, or null when they could not be read (logged once).</summary>
    public static HfTable? Sky
    {
        get
        {
            Load();
            return sky;
        }
    }

    static void Load()
    {
        if (tried) return;
        tried = true;
        string? root = RadioMod.ContentPack?.RootDir;
        if (root == null) return;
        try
        {
            ground = GroundWave.Read(File.ReadAllBytes(Path.Combine(root, Folder, "ground-wave.bin")));
            sky = HfTable.Read(File.ReadAllBytes(Path.Combine(root, Folder, "hf-propagation.bin")));
        }
        catch (Exception e)
        {
            RadioMod.Logger.Warn("HF tables could not be read, so HF bands reach nobody between tiles: " + e.Message);
            ground = null;
            sky = null;
        }
    }

    /// <summary>The band's frequency as the tables hold it, in kHz.</summary>
    public static int KHz(BandDef band) => (int)Math.Round(band.centreMHz * 1000f);

    /// <summary>How long a sky path and a tile's noise are kept, in ticks: a game hour (agent default; the tables' own hour step).</summary>
    public const int PathKeepTicks = GenDate.TicksPerHour;

    /// <summary>What the sky does between two tiles on a band: its loss between isotropic antennas, or NaN when the band is shut there today,
    /// and the path's midpoint, for a flare's blackout, which is asked live.</summary>
    readonly record struct SkyPath(double LossDb, Vector3 Midpoint);

    static readonly Phobos.Framework.Persistence.TickCache<(ushort Band, int A, int B), SkyPath> paths = new(PathKeepTicks, 24000);
    static readonly Phobos.Framework.Persistence.TickCache<(ushort Band, int Tile), double> noises = new(PathKeepTicks, 12000);

    static int aheadTicks;

    /// <summary>
    /// Asks what a link would be this many ticks from now, or was, by a figure below nought (Radio 0.137.0: the call menu's next opening), through the same sums as any link:
    /// the sky, the hour and the day's roll are that time's, and nothing is kept. Everything else (noise on the map, power) is as it is now.
    /// </summary>
    public static T Ahead<T>(int ticks, Func<T> ask)
    {
        int before = aheadTicks;
        aheadTicks = ticks;
        try
        {
            return ask();
        }
        finally
        {
            aheadTicks = before;
        }
    }

    static long TicksAbs => (long)Find.TickManager.TicksAbs + aheadTicks;

    /// <summary>The sunspot number now, from the sun's cycle and the world's seed.</summary>
    public static double SunspotsNow() =>
        SolarCycle.Sunspots(TicksAbs / (double)GenDate.TicksPerDay, RadioRulesDef.Current.hfSolarCycleYears, Find.World?.info?.Seed ?? 0);

    /// <summary>Earth's year fraction for the HF tables at this tick (the rules' start of the game's year on Earth's).</summary>
    public static double YearFraction(long ticksAbs, float longitude) =>
        (RadioRulesDef.Current.hfYearStartFraction + GenDate.DayOfYear(ticksAbs, longitude) / (double)GenDate.DaysPerYear) % 1.0;

    /// <summary>
    /// The atmosphere's noise in a receiver's bandwidth at this tile now, in dBm, or null without the tables or the band: the usual sky's and, since Radio
    /// 0.564.0, the static of the thunderstorms near it (<see cref="HfStorms"/>). Asked of another time (<see cref="Ahead"/>) it is the usual sky's alone.
    /// </summary>
    public static double? NoiseDbm(BandDef band, PlanetTile tile, double bandwidthHz)
    {
        if (SkyNoiseDbm(band, tile, bandwidthHz) is not { } usual) return null;
        if (aheadTicks != 0 || HfStorms.StaticDbm(band, tile, bandwidthHz) is var storm && double.IsNegativeInfinity(storm)) return usual;
        return usual + StormStaticRule.LiftDb(usual, storm);
    }

    /// <summary>The usual sky's noise at this tile now, as VOACAP has it for the place, the season and the hour, in dBm.</summary>
    public static double? SkyNoiseDbm(BandDef band, PlanetTile tile, double bandwidthHz)
    {
        if (Sky is not { } table || !tile.Valid || table.BandIndex(KHz(band)) is var index && index < 0) return null;
        // The orbit layer shares its tile numbers with the ground, so only the surface's are kept.
        bool keep = aheadTicks == 0 && WorldPlaces.OnSurface(tile);
        var key = (band.shortHash, tile.tileId);
        if (keep && noises.TryGet(key, out double held)) return SolarCycle.NoiseDbm(held, bandwidthHz);
        Vector2 longLat = Find.WorldGrid.LongLatOf(tile);
        long now = TicksAbs;
        HfConditions here = table.Look(index, YearFraction(now, longLat.x), SunspotsNow(), longLat.y, table.DistancesKm[0],
            GenDate.HourFloat(now, longLat.x));
        if (keep) noises.Set(key, here.NoiseDbwPerHz);
        return SolarCycle.NoiseDbm(here.NoiseDbwPerHz, bandwidthHz);
    }

    /// <summary>
    /// A receiver's floor with the atmosphere's noise added (power sum), or the floor as it was without it. That noise comes through the antenna
    /// and cable as a signal does (<paramref name="toInputDb"/>; Radio 0.158.0), so on HF, where it is most of the floor, a lossy cable or a
    /// short antenna costs little on receive.
    /// </summary>
    public static double FloorWithAtmosphereDbm(double floorDbm, BandDef band, PlanetTile tile, double bandwidthHz, double toInputDb = 0)
    {
        double floor = NoiseDbm(band, tile, bandwidthHz) is { } noise
            ? 10 * Math.Log10(Math.Pow(10, floorDbm / 10) + Math.Pow(10, (noise + toInputDb) / 10)) : floorDbm;
        // Radio 0.119.0: a running contest's crowd on its bands, while the setting allows (a simplification: the whole floor raised).
        // Radio 0.202.0 (docs/development/radio-over-the-horizon.md, OH10): and an over-the-horizon radar's noise, by the same simplification.
        // Radio 0.210.0 (docs/development/remote-power.md, RP8): and an old power line's hum.
        return floor + RadioContests.CrowdingDb(band) + RadarNoise.DbOn(band, tile, aheadTicks) + LineHum.DbOn(band, tile);
    }

    /// <summary>
    /// The skywave between two tiles now, in dB, or null when the band is shut on that path (Radio 0.64.0; slice 2): VOACAP's loss at the
    /// path's midpoint, its local hour, the season and the sun, for isotropic antennas, less what each antenna's height and lie add toward
    /// the path's takeoff angle. Whether it is open today is a roll held for the game day and the path against VOACAP's share of days
    /// open, so a path opens and shuts through the day as the share rises and falls.
    /// </summary>
    public static double? SkywaveDb(BandDef band, PlanetTile tileA, PlanetTile tileB, double km, double heightA, double heightB, bool flatA,
        bool flatB, double overheadDbA = 0, double overheadDbB = 0)
    {
        if (OpenLossDb(band, tileA, tileB, km) is not { } loss) return null;
        // LR51: MF turns back in the E layer, lower than HF's F layer, so it leaves at a steeper angle.
        double angle = IsMf(band) ? Skywave.TakeoffDegrees(km, MfSkyWave.LayerKm) : Skywave.TakeoffDegrees(km);
        return loss - Skywave.ElevationDb(flatA, heightA, band.centreMHz, angle) - Skywave.ElevationDb(flatB, heightB, band.centreMHz, angle)
            - WireAntennaRule.TowardDb(overheadDbA, angle) - WireAntennaRule.TowardDb(overheadDbB, angle);
    }

    /// <summary>
    /// The sky's loss between two tiles now for isotropic antennas, in dB, or null when the band is shut on that path (Radio 0.137.0): kept a
    /// game hour for the pair, the same either way round; the flare's blackout is asked live.
    /// </summary>
    public static double? OpenLossDb(BandDef band, PlanetTile tileA, PlanetTile tileB, double km)
    {
        bool keep = aheadTicks == 0 && WorldPlaces.OnSurface(tileA) && WorldPlaces.OnSurface(tileB);
        var key = (band.shortHash, Math.Min(tileA.tileId, tileB.tileId), Math.Max(tileA.tileId, tileB.tileId));
        if (!keep || !paths.TryGet(key, out SkyPath path))
        {
            path = WorkOutPath(band, tileA, tileB, km);
            if (keep) paths.Set(key, path);
        }
        // Radio 0.72.0: a solar flare blacks out the sky where it is day at the path's midpoint (the radio's own flare).
        if (double.IsNaN(path.LossDb) || aheadTicks == 0 && RadioFlare.BlackedOut(path.Midpoint)) return null;
        // Radio 0.276.0 (PU8, PU16): a large nuclear burst's darkened sky adds its loss, worst on the low bands, and fades; seen ahead too, as its
        // fading is known.
        return path.LossDb + NuclearSky.AddedDb(band.centreMHz, path.Midpoint, TicksAbs);
    }

    /// <summary>Whether a band is below VOACAP's range and inside ITU-R P.1147's (living region LR51: 518 kHz): its sky wave is
    /// <see cref="MfSkyWave"/>'s, and the HF tables give only its noise.</summary>
    public static bool IsMf(BandDef band) => band.path == BandPath.Hf && band.centreMHz < MfSkyWave.TopMHz;

    /// <summary>
    /// MF's sky wave between two tiles now (LR51): P.1147's median, for the path's midpoint, its two ends' latitudes, its bearing from east-west,
    /// whether each end is on the open sea or its coast, the sun's cycle and the midpoint's hours since its sunset and sunrise. The sun's times
    /// come from Earth's calendar at the HF tables' year fraction, as VOACAP's months do. Never shut, and never rolled: the median every night.
    /// </summary>
    static SkyPath MfPath(BandDef band, PlanetTile tileA, PlanetTile tileB, double km, Vector3 mid, float lat, float lon)
    {
        long now = TicksAbs;
        float latA = Find.WorldGrid.LongLatOf(tileA).y, latB = Find.WorldGrid.LongLatOf(tileB).y;
        double fromEastWest = Math.Abs(Find.WorldGrid.GetHeadingFromTo(tileA, tileB) % 180 - 90);
        int day = 1 + (int)(YearFraction(now, lon) * 365);
        double hour = GenDate.HourFloat(now, lon);
        double? sinceSet = null, sinceRise = null;
        bool sunUp;
        if (MfSkyWave.SunTimes(day, lat, out bool polarDay) is { } sun)
        {
            sinceSet = MfSkyWave.HoursSince(hour, sun.Set);
            sinceRise = MfSkyWave.HoursSince(hour, sun.Rise);
            sunUp = sun.Rise < sun.Set ? hour >= sun.Rise && hour < sun.Set : hour >= sun.Rise || hour < sun.Set;
        }
        else sunUp = polarDay;
        double? loss = MfSkyWave.LossDb(KHz(band), km, lat, latA, latB, fromEastWest, TileSea.OnOpenSea(tileA), TileSea.OnOpenSea(tileB),
            SunspotsNow(), sinceSet, sinceRise, sunUp);
        return new SkyPath(loss ?? double.NaN, mid);
    }

    static SkyPath WorkOutPath(BandDef band, PlanetTile tileA, PlanetTile tileB, double km)
    {
        var shut = new SkyPath(double.NaN, default);
        if (IsMf(band))
        {
            Vector3 ma = Find.WorldGrid.GetTileCenter(tileA), mb = Find.WorldGrid.GetTileCenter(tileB);
            Vector3 m = (ma.normalized + mb.normalized).normalized;
            return MfPath(band, tileA, tileB, km, m, Mathf.Asin(Mathf.Clamp(m.y, -1f, 1f)) * Mathf.Rad2Deg, Mathf.Atan2(m.x, -m.z) * Mathf.Rad2Deg);
        }
        if (Sky is not { } table || table.BandIndex(KHz(band)) is var index && index < 0) return shut;
        Vector3 a = Find.WorldGrid.GetTileCenter(tileA), b = Find.WorldGrid.GetTileCenter(tileB);
        Vector3 mid = (a.normalized + b.normalized).normalized;
        float lon = Mathf.Atan2(mid.x, -mid.z) * Mathf.Rad2Deg, lat = Mathf.Asin(Mathf.Clamp(mid.y, -1f, 1f)) * Mathf.Rad2Deg;
        long now = TicksAbs;
        HfConditions c = table.Look(index, YearFraction(now, lon), SunspotsNow(), lat, km, GenDate.HourFloat(now, lon));
        if (c.LossDb is not { } loss) return shut;
        int day = (int)(now / GenDate.TicksPerDay);
        int pair = Gen.HashCombineInt(Math.Min(tileA.tileId, tileB.tileId), Math.Max(tileA.tileId, tileB.tileId));
        if (Rand.ValueSeeded(Gen.HashCombineInt(Gen.HashCombineInt(day, band.shortHash), pair)) >= c.OpenShare) return shut;
        return new SkyPath(loss, mid);
    }

    static readonly Phobos.Framework.Persistence.TickCache<(int Lat, int Lon), double> criticals = new(PathKeepTicks, 4000);

    /// <summary>
    /// The F2 layer's critical frequency over a point now, in MHz, or null without the tables (Radio 0.251.0; docs/development/radio-from-orbit.md,
    /// OH4): the tables' maximum usable frequency over their shortest path (50 km), which meets the layer within a few degrees of straight up, so
    /// stands for foF2 itself [approximation: about 0.4% high]. Kept a game hour for each whole degree of latitude and longitude.
    /// </summary>
    public static double? CriticalMHz(Vector3 direction)
    {
        if (Sky is not { } table || table.BandsKHz.Count == 0) return null;
        Vector3 at = direction.normalized;
        float lon = Mathf.Atan2(at.x, -at.z) * Mathf.Rad2Deg, lat = Mathf.Asin(Mathf.Clamp(at.y, -1f, 1f)) * Mathf.Rad2Deg;
        var key = (Mathf.RoundToInt(lat), Mathf.RoundToInt(lon));
        bool keep = aheadTicks == 0;
        if (keep && criticals.TryGet(key, out double held)) return held;
        long now = TicksAbs;
        double critical = table.Look(0, YearFraction(now, lon), SunspotsNow(), lat, table.DistancesKm[0], GenDate.HourFloat(now, lon)).MufMHz;
        if (keep) criticals.Set(key, critical);
        return critical;
    }

    /// <summary>A tile's ground for HF, by its biome; medium dry ground where the tile cannot be read.</summary>
    /// <para>Radio 0.579.1: the biome is read alone and its ground kept. Before, both ends of every HF band of every world link read the tile's whole
    /// ground, its winter and its typical terrain, for the biome's name, and searched that name again.</para>
    public static HfGround GroundAt(PlanetTile tile)
    {
        if (!tile.Valid || Find.WorldGrid is not { } grid || grid[tile]?.PrimaryBiome is not { } biome) return HfGround.Medium;
        if (!grounds.TryGetValue(biome, out HfGround ground)) grounds[biome] = ground = GroundWave.GroundOf(biome.defName);
        return ground;
    }

    // A biome's ground never changes while the game runs: Defs are fixed after start-up.
    static readonly System.Collections.Generic.Dictionary<BiomeDef, HfGround> grounds = new();

    /// <summary>The least a ground wave can lose over this distance, in dB, or null without the band: over the sea, both aerials upright at the
    /// table's tallest (Radio 0.137.0: what a search asks before it reads any ground).</summary>
    public static double? LeastGroundWaveDb(BandDef band, double km) =>
        Ground is { } table && table.BandIndex(KHz(band)) is var index && index >= 0
            ? table.LossDb(index, HfGround.Sea, false, double.MaxValue, double.MaxValue, km)
            : null;

    /// <summary>
    /// The ground wave between two tiles, in dB, or null without the table or the band: half the path over each end's ground (P.368's
    /// mixed-path method), each antenna's own height, horizontal only when both lie flat and the mean of the two polarisations in dB when
    /// one does (an agent's simplification).
    /// </summary>
    public static double? GroundWaveDb(BandDef band, PlanetTile tileA, PlanetTile tileB, double km, double heightA, double heightB, bool flatA,
        bool flatB)
    {
        if (Ground is not { } table || table.BandIndex(KHz(band)) is var index && index < 0) return null;
        HfGround first = GroundAt(tileA), second = GroundAt(tileB);
        double Loss(bool flat) => table.MixedLossDb(index, first, second, flat, heightA, heightB, km / 2, km);
        return flatA == flatB ? Loss(flatA) : (Loss(true) + Loss(false)) / 2;
    }
}
