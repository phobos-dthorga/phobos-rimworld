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

/// <summary>A vessel at sea on the world map, as a host gives it to <see cref="SeaFinding"/> each look: where it is, how deep, how loud, and whose.
/// <paramref name="Thing"/> is the vessel herself, where the host has her as a thing (Framework 0.970.0). <paramref name="KnownTo"/> is a side that knows her sound, and so hears her as
/// if she were louder (Framework 0.997.0, <see cref="FindingRule.AsHeard"/>).</summary>
public readonly record struct SeaVessel(PlanetTile Tile, double DepthMetres, double SourceLevelDb, Faction? Faction, Subject Subject, GlobalTargetInfo Target, string Label, Thing? Thing = null,
    Faction? KnownTo = null);

/// <summary>A listener at sea on the world map: where it is, how deep its ear is, its set's gain and threshold, its own noise, and whose. A listener that
/// rides a vessel names that vessel as <paramref name="Self"/>, so it never hears itself. A coastal town's watch names its town as <paramref name="Watch"/>: it hears only what
/// is in that town's own water, and only what is sent to sea to hide or to fight (Framework 0.974.0, <see cref="ShoreWatch"/>).</summary>
public readonly record struct SeaListener(PlanetTile Tile, double DepthMetres, double ArrayGainDb, double ThresholdDb, double OwnNoiseDb, Faction? Faction, Subject Self, GlobalTargetInfo Target, string Label,
    Settlement? Watch = null);

/// <summary>A bearing a side holds on a vessel (SF13): from where it was heard, which way, how wide its error, when, and who heard it. Kept for the
/// hours the way of learning lasts, never saved.</summary>
public readonly record struct SeaBearing(Faction Faction, PlanetTile From, float Heading, double ErrorDegrees, int Tick, Subject Vessel, PlanetTile VesselTile, string By);

/// <summary>A place made from two bearings that cross well (SF13): the vessel's tile when the newer was taken, how far off it may be, and who took them.</summary>
public readonly record struct SeaFix(Faction Faction, Subject Vessel, PlanetTile Tile, double SpreadKm, double CrossDegrees, int Tick, string Label, string ByA, string ByB);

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

    /// <summary>A vessel on the surface that gives no figure of its own (a coaster, a boat that is not a submersible), at its best speed, in dB (authored).</summary>
    public const double SurfaceVesselDb = 150;

    /// <summary>How high a coaster's mast stands, and the eyes that look out for one at sea and from a coast, in metres (authored), for
    /// <see cref="FindingRule.HorizonMetres"/>: a person on deck, a lookout on a coast.</summary>
    public const double MastMetres = 15, DeckEyeMetres = 2, CoastEyeMetres = 10;

    /// <summary>A typical array, for a crew's estimate of who could hear them (SF14): its gain and threshold, in dB (authored).</summary>
    public const double TypicalGainDb = 15, TypicalThresholdDb = 10;

    static readonly List<Func<IEnumerable<SeaVessel>>> vesselHosts = new();
    static readonly List<Func<IEnumerable<SeaListener>>> listenerHosts = new();
    static readonly List<Func<IReadOnlyList<SeaVessel>, IEnumerable<SeaListener>>> watchHosts = new();
    static readonly List<Action<SeaHearing, bool>> hearers = new();

    /// <summary>Adds a host of vessels: asked once a look for the vessels it holds at sea now. Call once, at start-up.</summary>
    public static void AddVessels(Func<IEnumerable<SeaVessel>> host) => vesselHosts.Add(host);

    /// <summary>Adds a host of listeners. Call once, at start-up.</summary>
    public static void AddListeners(Func<IEnumerable<SeaListener>> host) => listenerHosts.Add(host);

    /// <summary>Adds a host of listeners that are only there for the vessels near them (a coast's watch), so it is given those at sea now. Call once, at start-up.</summary>
    internal static void AddWatches(Func<IReadOnlyList<SeaVessel>, IEnumerable<SeaListener>> host) => watchHosts.Add(host);

    /// <summary>Adds something told of every hearing after it is noted: the hearing, and whether it is news to the listener's side.</summary>
    public static void AddHearer(Action<SeaHearing, bool> hearer) => hearers.Add(hearer);

    public static FindingFigures Figures => FindingFigures.Default;

    static readonly List<SeaBearing> bearings = new();
    static readonly List<SeaFix> fixes = new();
    static readonly List<SeaBearing> taken = new();

    /// <summary>The bearings every side holds now, newest last (SF13), for a plot to draw. Read only.</summary>
    public static IReadOnlyList<SeaBearing> Bearings => bearings;

    /// <summary>The places sides have made from crossing bearings, held as long as the bearings (SF13). Read only.</summary>
    public static IReadOnlyList<SeaFix> Fixes => fixes;

    /// <summary>Whether eyes see a mast at sea between these tiles (sf-coasters: the same sums for every vessel, replacing "within a tile").</summary>
    public static bool Sees(PlanetTile eyes, PlanetTile mast, double eyeMetres)
    {
        double apart = MetresApart(eyes, mast);
        // Eyes on land look out from its coast, the tile's edge, half a tile nearer the sea than its middle (the fault-read of 16 Dec 2026, C3):
        // measured from the middle, a coast's lookout, whose horizon is about 25 km, never saw a ship on the next tile, 30 km off.
        if (eyes.Valid && !Find.WorldGrid[eyes].WaterCovered) apart -= SameTileMetres;
        return apart <= FindingRule.HorizonMetres(eyeMetres, MastMetres);
    }

    /// <summary>Whether a side heard this vessel at sea within the hours a hearing lasts.</summary>
    public static bool HeardBy(Faction faction, Subject vessel) =>
        GameComponent_PhobosKnowledge.Current?.Knows(Known.Of(faction), vessel, FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea) ?? false;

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

    /// <summary>Lets go of the last game's bearings, fixes and ice (the fault-read of 16 Dec 2026, C5): they are static and outlive a game, and a
    /// tile number or a day of another world means nothing in this one. Called as each game is made or loaded.</summary>
    internal static void ForNewGame()
    {
        bearings.Clear();
        fixes.Clear();
        taken.Clear();
        iceCache.Clear();
    }

    /// <summary>The layer at a tile now, in metres, or NaN where its floor is too shallow for one (SF4).</summary>
    public static double LayerAt(PlanetTile tile) => FindingRule.LayerDepth(WavesAt(tile), ColdSeason(tile), SeaFloor.AtTile(tile), Figures);

    /// <summary>The metres between two places on the world map.</summary>
    public static double MetresApart(PlanetTile a, PlanetTile b)
    {
        float tiles = WorldPlaces.TilesApart(a, b);
        return float.IsPositiveInfinity(tiles) ? double.PositiveInfinity : Math.Max(SameTileMetres, tiles * MetresPerTile);
    }

    /// <summary>The sea's noise at a tile now (SF11), with these vessels' noise carried to it: all but the listener's own and the vessel listened for (<paramref name="heardFor"/>),
    /// whose sound is what is sought and no part of what hides it.</summary>
    public static double NoiseAt(PlanetTile tile, IEnumerable<SeaVessel> ships, Subject? leaveOut = null, Subject? heardFor = null)
    {
        var heard = new List<double>();
        foreach (SeaVessel ship in ships)
        {
            if (leaveOut is { } own && ship.Subject == own || heardFor is { } sought && ship.Subject == sought) continue;
            if (WorldPlaces.TilesApart(tile, ship.Tile) > ShippingTiles) continue;
            heard.Add(ship.SourceLevelDb - FindingRule.SpreadingLoss(MetresApart(tile, ship.Tile), SeaFloor.AtTile(ship.Tile)));
        }
        double? ice = IceAt(tile) ? Math.Max(0, -TempAt(tile)) : null;
        return FindingRule.SeaNoise(WavesAt(tile), 0, ice, heard, Figures);
    }

    /// <summary>How far a typical array would hear a vessel this loud at this tile now, in metres: the figure a crew keeps of its own noise (SF14). <paramref name="vessel"/> is
    /// the vessel herself, so that her own noise does not hide her.</summary>
    public static double TypicallyHeardWithin(PlanetTile tile, double sourceLevelDb, Subject? vessel = null) =>
        FindingRule.HeardWithin(sourceLevelDb, NoiseAt(tile, Vessels(), vessel), TypicalGainDb, TypicalThresholdDb, SeaFloor.AtTile(tile));

    static List<SeaVessel> Vessels()
    {
        var all = new List<SeaVessel>();
        foreach (Func<IEnumerable<SeaVessel>> host in vesselHosts) all.AddRange(host());
        return all;
    }

    /// <summary>
    /// What one listener hears of one vessel now, or null for nothing; never its own side's or itself. The sea's noise is worked out only for one near enough to be heard at all.
    /// </summary>
    static SeaHearing? Hears(SeaListener listener, SeaVessel vessel, List<SeaVessel> vessels, FindingFigures f)
    {
        if (vessel.Subject == listener.Self || (listener.Faction != null && vessel.Faction == listener.Faction)) return null;
        if (listener.Watch != null && (vessel.Thing == null || ShoreWatch.TownOf(vessel.Tile) != listener.Watch)) return null;
        double floor = SeaFloor.AtTile(vessel.Tile);
        double range = MetresApart(listener.Tile, vessel.Tile);
        // A coast's array lies off the shore, half a tile nearer the sea than its town's middle, as its eyes do (Sees).
        if (listener.Watch != null) range = Math.Max(SameTileMetres, range - SameTileMetres);
        double level = FindingRule.AsHeard(vessel.SourceLevelDb, vessel.KnownTo != null && vessel.KnownTo == listener.Faction, f);
        if (range > FindingRule.HeardWithin(level, f.calmSeaDb, listener.ArrayGainDb, listener.ThresholdDb, floor)) return null;
        double noise = FindingRule.AddPowers(NoiseAt(listener.Tile, vessels, listener.Self, vessel.Subject), listener.OwnNoiseDb);
        double layer = LayerAt(vessel.Tile);
        double loss = FindingRule.TransmissionLoss(range, floor, listener.DepthMetres, vessel.DepthMetres, layer, f);
        double excess = FindingRule.SignalExcess(level, loss, noise, listener.ArrayGainDb, listener.ThresholdDb);
        if (!FindingRule.Heard(excess)) return null;
        if (vessel.KnownTo != null && Seen.Wants("framework.known-sound-heard", vessel.Thing, vessel.KnownTo == listener.Faction ? "makers" : "others"))
            Seen.Note("framework.known-sound-heard", vessel.Thing, vessel.Label + ": " + listener.Label, vessel.KnownTo == listener.Faction ? "makers" : "others", new[]
            {
                new KeyValuePair<string, double>("louderDb", level - vessel.SourceLevelDb), new KeyValuePair<string, double>("excess", excess),
                new KeyValuePair<string, double>("km", range / 1000),
            });
        float heading = listener.Tile == vessel.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(listener.Tile, vessel.Tile);
        return new SeaHearing(listener, vessel, range, excess, noise, FindingRule.AcrossLayer(listener.DepthMetres, vessel.DepthMetres, layer), heading);
    }

    /// <summary>
    /// Everyone who hears this one now, as loud as she is this moment (Framework 0.973.0): the sums of the hourly look, for one vessel, noting nothing. Empty for one that
    /// is not at sea.
    /// </summary>
    public static List<SeaHearing> WhoHears(Thing one)
    {
        var heard = new List<SeaHearing>();
        List<SeaVessel> vessels = Vessels();
        int at = vessels.FindIndex(vessel => vessel.Thing == one);
        if (at < 0) return heard;
        foreach (SeaListener listener in Listeners(vessels))
            if (Hears(listener, vessels[at], vessels, Figures) is { } hearing) heard.Add(hearing);
        return heard;
    }

    static List<SeaListener> Listeners(List<SeaVessel> vessels)
    {
        var all = new List<SeaListener>();
        foreach (Func<IEnumerable<SeaListener>> host in listenerHosts) all.AddRange(host());
        foreach (Func<IReadOnlyList<SeaVessel>, IEnumerable<SeaListener>> host in watchHosts) all.AddRange(host(vessels));
        return all;
    }

    /// <summary>
    /// One look over the whole sea. For each listener, each vessel of another side within its greatest reach (worked out from the calmest sea, so
    /// most pairs are never summed) is summed; a hearing is noted in the knowledge kit and told to the hearers. The cost is one sum for each such
    /// pair: a few logarithms each.
    /// </summary>
    public static void Look()
    {
        if (vesselHosts.Count == 0 || listenerHosts.Count + watchHosts.Count == 0) return;
        List<SeaVessel> vessels = Vessels();
        if (vessels.Count == 0) return;
        ShoreWatch.LookOut(vessels);
        List<SeaListener> listeners = Listeners(vessels);
        if (listeners.Count == 0) return;
        GameComponent_PhobosKnowledge? kit = GameComponent_PhobosKnowledge.Current;
        int now = Find.TickManager.TicksGame;
        FindingFigures f = Figures;
        foreach (SeaListener listener in listeners)
        {
            foreach (SeaVessel vessel in vessels)
            {
                if (Hears(listener, vessel, vessels, f) is not { } hearing) continue;
                bool news = listener.Faction != null && kit != null && kit.Note(Known.Of(listener.Faction), vessel.Subject, FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea, now,
                    detail: new[] { (int)Math.Round(hearing.Heading), (int)Math.Round(hearing.Excess) });
                if (listener.Faction != null && listener.Tile != vessel.Tile)
                    taken.Add(new SeaBearing(listener.Faction, listener.Tile, hearing.Heading, FindingRule.BearingError(0, f), now, vessel.Subject, vessel.Tile, listener.Label));
                foreach (Action<SeaHearing, bool> hearer in hearers) hearer(hearing, news);
            }
        }
        KeepBearings(now, vessels);
    }

    /// <summary>
    /// Keeps this look's bearings with the held ones, lets go of those older than a hearing lasts, and makes a place wherever a new bearing crosses
    /// a held one on the same vessel from another tile at <see cref="FindingFigures.fixMinCrossDegrees"/> or more (SF13, direction finding's rule:
    /// <see cref="BearingRule.Cross"/> on a flat sheet round the newer bearing's listener, at 30 km a tile). The bearings are true, so the crossing is the
    /// vessel's tile when the newer was taken [A: a simplification]; how far off a fix may be is <see cref="BearingRule.Spread"/>'s. A fix is a fact
    /// "fixed at sea" for that side, and the player's own fix is told once. A few sums for each new bearing against those held on its vessel.
    /// </summary>
    static void KeepBearings(int now, List<SeaVessel> vessels)
    {
        int lasts = FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea.LastingTicks;
        bearings.RemoveAll(b => now - b.Tick > lasts);
        fixes.RemoveAll(x => now - x.Tick > lasts);
        GameComponent_PhobosKnowledge? kit = GameComponent_PhobosKnowledge.Current;
        FindingFigures f = Figures;
        foreach (SeaBearing fresh in taken)
        {
            foreach (SeaBearing held in bearings)
            {
                if (held.Faction != fresh.Faction || held.Vessel != fresh.Vessel || held.From == fresh.From) continue;
                double apart = MetresApart(fresh.From, held.From);
                float toHeld = Find.WorldGrid.GetHeadingFromTo(fresh.From, held.From);
                double hx = apart * Math.Sin(toHeld * Math.PI / 180), hz = apart * Math.Cos(toHeld * Math.PI / 180);
                if (!BearingRule.Cross(0, 0, fresh.Heading, hx, hz, held.Heading, f.fixMinCrossDegrees, out double x, out double z)) continue;
                double angle = BearingRule.CrossingAngle(fresh.Heading, held.Heading);
                double rangeKm = Math.Max(Math.Sqrt(x * x + z * z), Math.Sqrt((x - hx) * (x - hx) + (z - hz) * (z - hz))) / 1000;
                string label = vessels.FirstOrDefault(v => v.Subject == fresh.Vessel).Label ?? "";
                var fix = new SeaFix(fresh.Faction, fresh.Vessel, fresh.VesselTile, BearingRule.Spread(rangeKm, fresh.ErrorDegrees, angle), angle, now, label, held.By, fresh.By);
                fixes.RemoveAll(old => old.Faction == fix.Faction && old.Vessel == fix.Vessel);
                fixes.Add(fix);
                bool news = kit != null && kit.Note(Known.Of(fix.Faction), fix.Vessel, FrameworkSeaDefOf.PhobosFramework_WayFixedAtSea, now,
                    detail: new[] { fix.Tile.tileId, (int)Math.Round(fix.SpreadKm) });
                if (news && fix.Faction == Faction.OfPlayer)
                    Messages.Message("PhobosSeaFinding_Fixed".Translate(fix.ByA.Named("FIRST"), fix.ByB.Named("SECOND"), Math.Max(1, Math.Round(fix.SpreadKm)).ToString("0").Named("KM")).Resolve(),
                        new GlobalTargetInfo(fix.Tile), MessageTypeDefOf.ThreatSmall, historical: false);
                break;
            }
        }
        bearings.AddRange(taken);
        taken.Clear();
    }
}

/// <summary>The Framework's way of learning by sound at sea.</summary>
[DefOf]
public static class FrameworkSeaDefOf
{
    public static PhobosWayOfLearningDef PhobosFramework_WayHeardAtSea = null!;
    public static PhobosWayOfLearningDef PhobosFramework_WayFixedAtSea = null!;

    static FrameworkSeaDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(FrameworkSeaDefOf));
}

/// <summary>
/// The coasters as vessels of the finding service (Framework 0.731.0; SF11's shipping and SF17; the owner's answers to sf-coasters and sf-radio-rows):
/// every ship of the living sea that is out at sea, any faction's, at <see cref="SeaFinding.SurfaceVesselDb"/> [A: at her best speed while she is
/// out, a simplification], so her noise screens other vessels and listeners can hear her. Read at each look, never saved. A ship calling at a jetty
/// is a boat on a map, and no part of it.
/// </summary>
[StaticConstructorOnStartup]
public static class SeaFindingShips
{
    static SeaFindingShips() => SeaFinding.AddVessels(Vessels);

    static IEnumerable<SeaVessel> Vessels()
    {
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not WorldObject_PhobosShip ship || ship.Calling || !ship.Tile.Valid || !Find.WorldGrid[ship.Tile].WaterCovered) continue;
            yield return new SeaVessel(ship.Tile, 0, SeaFinding.SurfaceVesselDb, ship.Faction, Known.Of(ship), ship, ship.ShipName);
        }
    }
}

/// <summary>Runs <see cref="SeaFinding.Look"/> once a game hour, and starts each game with none of the last one's bearings. Saves nothing.</summary>
public sealed class GameComponent_PhobosSeaFinding : GameComponent
{
    public GameComponent_PhobosSeaFinding(Game game) => SeaFinding.ForNewGame();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 0) SeaFinding.Look();
    }
}
