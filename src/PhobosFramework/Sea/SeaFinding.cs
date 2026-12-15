using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Sea;

/// <summary>A vessel at sea on the world map, as a host gives it to <see cref="SeaFinding"/> each look: where it is, how deep, how loud, and whose.</summary>
public readonly record struct SeaVessel(PlanetTile Tile, double DepthMetres, double SourceLevelDb, Faction? Faction, Subject Subject, GlobalTargetInfo Target, string Label);

/// <summary>A listener at sea on the world map: where it is, how deep its ear is, its set's gain and threshold, its own noise, and whose. A listener that
/// rides a vessel names that vessel as <paramref name="Self"/>, so it never hears itself.</summary>
public readonly record struct SeaListener(PlanetTile Tile, double DepthMetres, double ArrayGainDb, double ThresholdDb, double OwnNoiseDb, Faction? Faction, Subject Self, GlobalTargetInfo Target, string Label);

/// <summary>What one listener heard of one vessel in one look: the terms of the sum, so a player can be shown why.</summary>
public readonly record struct SeaHearing(SeaListener Listener, SeaVessel Vessel, double RangeMetres, double Excess, double Noise, bool BelowLayer, float Heading);

/// <summary>
/// Finding any vessel by sums, a world service of the Framework (Framework 0.729.0; SF8, SF11, SF12, SF14 and SF17 of
/// docs/development/submarine-finding-and-depth.md). Once a game hour, each listener at sea is asked whether it hears each vessel of another
/// side within its greatest reach, by <see cref="FindingRule"/>: the vessel's noise, the water between, the sea's own noise where the listener
/// is (its waves, the ice, and every other vessel near it), the listener's gain and threshold. A hearing is a fact of the knowledge kit, "heard
/// at sea", for the listener's faction; each faction acts only on its own. Nothing here names a submarine: a surface ship is a vessel at 0 m,
/// and any mod adds vessels and listeners as a host. Nothing runs while no host gives a vessel; nothing is saved here.
/// </summary>
public static class SeaFinding
{
    /// <summary>World-map distances in metres, the radar's own figure (D'thorga Signals and Society's radarMetresPerWorldTile), so sonar and radar
    /// draw on one plot at one scale.</summary>
    public const double MetresPerTile = 30000;

    /// <summary>Two on the same tile are this far apart: half a tile (authored), since the world map holds no closer place.</summary>
    public const double SameTileMetres = MetresPerTile / 2;

    /// <summary>How far ships' noise carries into the sea's background, in tiles (authored): beyond it a ship is no part of the noise.</summary>
    public const float ShippingTiles = 6;

    /// <summary>A typical array, for a crew's estimate of who could hear them (SF14): its gain and threshold, in dB (authored).</summary>
    public const double TypicalGainDb = 15, TypicalThresholdDb = 10;

    static readonly List<Func<IEnumerable<SeaVessel>>> vesselHosts = new();
    static readonly List<Func<IEnumerable<SeaListener>>> listenerHosts = new();
    static readonly List<Action<SeaHearing, bool>> hearers = new();

    /// <summary>Adds a host of vessels: asked once a look for the vessels it holds at sea now. Call once, at start-up.</summary>
    public static void AddVessels(Func<IEnumerable<SeaVessel>> host) => vesselHosts.Add(host);

    /// <summary>Adds a host of listeners. Call once, at start-up.</summary>
    public static void AddListeners(Func<IEnumerable<SeaListener>> host) => listenerHosts.Add(host);

    /// <summary>Adds something told of every hearing after it is noted: the hearing, and whether it is news to the listener's side.</summary>
    public static void AddHearer(Action<SeaHearing, bool> hearer) => hearers.Add(hearer);

    public static FindingFigures Figures => FindingFigures.Default;

    /// <summary>The waves at a tile now, in metres; none where no water lies beside it.</summary>
    public static double WavesAt(PlanetTile tile) => TileSea.Now(tile)?.Waves ?? 0;

    /// <summary>Whether the tile is sea ice, where the sea's noise is the ice cracking and nothing in the air finds what is under it (SF15).</summary>
    public static bool IceAt(PlanetTile tile) => tile.Valid && Find.WorldGrid[tile].PrimaryBiome == BiomeDefOf.SeaIce;

    static double TempAt(PlanetTile tile) => Find.World.tileTemperatures.GetOutdoorTemp(tile);

    /// <summary>Whether the tile is in its cold season: colder now than its year's mean.</summary>
    static bool ColdSeason(PlanetTile tile) => TempAt(tile) < Find.WorldGrid[tile].temperature;

    /// <summary>The ice's thickness at a tile today, in metres (SF15): none off sea ice; on it, Stefan's law from each day's mean temperature by the
    /// season, back to the last thaw. Honest data: a colder tile, or later in its winter, has thicker ice. Kept for the day per tile.</summary>
    public static double IceThicknessAt(PlanetTile tile)
    {
        if (!IceAt(tile)) return 0;
        int day = GenDate.DaysPassed;
        if (iceCache.TryGetValue(tile.tileId, out var kept) && kept.day == day) return kept.metres;
        double metres = FindingRule.IceThickness(FindingRule.FreezingDegreeDays(DailyMeans(tile), Figures), Figures.iceMetresPerRootDegreeDay);
        iceCache[tile.tileId] = (day, metres);
        return metres;
    }

    /// <summary>Each day's mean temperature at a tile by the season, today first and going back.</summary>
    static IEnumerable<double> DailyMeans(PlanetTile tile)
    {
        int now = Find.TickManager.TicksAbs;
        for (int back = 0; back <= Figures.iceLongestDays; back++) yield return GenTemperature.GetTemperatureFromSeasonAtTile(now - back * GenDate.TicksPerDay, tile);
    }

    /// <summary>Ice by tile for today. A cache, not saved: worked out again on first use.</summary>
    static readonly Dictionary<int, (int day, double metres)> iceCache = new();

    /// <summary>The layer at a tile now, in metres, or NaN where its floor is too shallow for one (SF4).</summary>
    public static double LayerAt(PlanetTile tile) => FindingRule.LayerDepth(WavesAt(tile), ColdSeason(tile), SeaFloor.AtTile(tile), Figures);

    /// <summary>The metres between two places on the world map.</summary>
    public static double MetresApart(PlanetTile a, PlanetTile b)
    {
        float tiles = WorldPlaces.TilesApart(a, b);
        return float.IsPositiveInfinity(tiles) ? double.PositiveInfinity : Math.Max(SameTileMetres, tiles * MetresPerTile);
    }

    /// <summary>The sea's noise at a tile now (SF11), with these vessels' noise carried to it.</summary>
    public static double NoiseAt(PlanetTile tile, IEnumerable<SeaVessel> ships, Subject? leaveOut = null)
    {
        var heard = new List<double>();
        foreach (SeaVessel ship in ships)
        {
            if (leaveOut is { } own && ship.Subject == own) continue;
            if (WorldPlaces.TilesApart(tile, ship.Tile) > ShippingTiles) continue;
            heard.Add(ship.SourceLevelDb - FindingRule.SpreadingLoss(MetresApart(tile, ship.Tile), SeaFloor.AtTile(ship.Tile)));
        }
        double? ice = IceAt(tile) ? Math.Max(0, -TempAt(tile)) : null;
        return FindingRule.SeaNoise(WavesAt(tile), 0, ice, heard, Figures);
    }

    /// <summary>How far a typical array would hear a vessel this loud at this tile now, in metres: the figure a crew keeps of its own noise (SF14).</summary>
    public static double TypicallyHeardWithin(PlanetTile tile, double sourceLevelDb) =>
        FindingRule.HeardWithin(sourceLevelDb, NoiseAt(tile, Vessels()), TypicalGainDb, TypicalThresholdDb, SeaFloor.AtTile(tile));

    static List<SeaVessel> Vessels()
    {
        var all = new List<SeaVessel>();
        foreach (Func<IEnumerable<SeaVessel>> host in vesselHosts) all.AddRange(host());
        return all;
    }

    /// <summary>
    /// One look over the whole sea. For each listener, each vessel of another side within its greatest reach (worked out from the calmest sea, so
    /// most pairs are never summed) is summed; a hearing is noted in the knowledge kit and told to the hearers. The cost is one sum for each such
    /// pair: a few logarithms each.
    /// </summary>
    public static void Look()
    {
        if (vesselHosts.Count == 0 || listenerHosts.Count == 0) return;
        List<SeaVessel> vessels = Vessels();
        if (vessels.Count == 0) return;
        var listeners = new List<SeaListener>();
        foreach (Func<IEnumerable<SeaListener>> host in listenerHosts) listeners.AddRange(host());
        if (listeners.Count == 0) return;
        GameComponent_PhobosKnowledge? kit = GameComponent_PhobosKnowledge.Current;
        int now = Find.TickManager.TicksGame;
        FindingFigures f = Figures;
        foreach (SeaListener listener in listeners)
        {
            double noise = double.NaN;
            foreach (SeaVessel vessel in vessels)
            {
                if (vessel.Subject == listener.Self || (listener.Faction != null && vessel.Faction == listener.Faction)) continue;
                double floor = SeaFloor.AtTile(vessel.Tile);
                double range = MetresApart(listener.Tile, vessel.Tile);
                if (range > FindingRule.HeardWithin(vessel.SourceLevelDb, f.calmSeaDb, listener.ArrayGainDb, listener.ThresholdDb, floor)) continue;
                if (double.IsNaN(noise)) noise = FindingRule.AddPowers(NoiseAt(listener.Tile, vessels, listener.Self), listener.OwnNoiseDb);
                double layer = LayerAt(vessel.Tile);
                double loss = FindingRule.TransmissionLoss(range, floor, listener.DepthMetres, vessel.DepthMetres, layer, f);
                double excess = FindingRule.SignalExcess(vessel.SourceLevelDb, loss, noise, listener.ArrayGainDb, listener.ThresholdDb);
                if (!FindingRule.Heard(excess)) continue;
                float heading = listener.Tile == vessel.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(listener.Tile, vessel.Tile);
                var hearing = new SeaHearing(listener, vessel, range, excess, noise, FindingRule.AcrossLayer(listener.DepthMetres, vessel.DepthMetres, layer), heading);
                bool news = listener.Faction != null && kit != null
                    && kit.Note(Known.Of(listener.Faction), vessel.Subject, FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea, now, detail: new[] { (int)Math.Round(heading), (int)Math.Round(excess) });
                foreach (Action<SeaHearing, bool> hearer in hearers) hearer(hearing, news);
            }
        }
    }
}

/// <summary>The Framework's way of learning by sound at sea.</summary>
[DefOf]
public static class FrameworkSeaDefOf
{
    public static PhobosWayOfLearningDef PhobosFramework_WayHeardAtSea = null!;

    static FrameworkSeaDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(FrameworkSeaDefOf));
}

/// <summary>Runs <see cref="SeaFinding.Look"/> once a game hour. Saves nothing.</summary>
public sealed class GameComponent_PhobosSeaFinding : GameComponent
{
    public GameComponent_PhobosSeaFinding(Game game) { }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 0) SeaFinding.Look();
    }
}
