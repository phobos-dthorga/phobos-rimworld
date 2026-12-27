using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Emitters;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Where a direction-finding set takes its bearings from: a map's cell, or a world tile with no map, and how high its aerial is.</summary>
public readonly struct FinderPlace
{
    public readonly Map? map;
    public readonly IntVec3 cell;
    public readonly PlanetTile tile;
    public readonly double heightMetres;
    /// <summary>How far its bearings may be off either way, degrees, and the weakest signal it reads (Radio 0.568.0: a set may be better than the common one).</summary>
    public readonly double errorDegrees, floorDbm;

    public FinderPlace(Map? map, IntVec3 cell, PlanetTile tile, double heightMetres, double errorDegrees = DirectionFinding.ErrorDegrees, double floorDbm = DirectionFinding.SetFloorDbm) =>
        (this.map, this.cell, this.tile, this.heightMetres, this.errorDegrees, this.floorDbm) = (map, cell, tile, heightMetres, errorDegrees, floorDbm);

    public bool OnMap => map != null;
}

/// <summary>
/// Direction finding (Radio 0.262.0; EW12 in docs/development/electronic-warfare.md, step 4 of the 6 Dec 2026 handoff): a vehicle carrying a
/// working direction-finding set, or (Radio 0.332.0) a radio mast with the direction-finding array, (<see cref="Grant"/>, switched on) takes a bearing on every emitter of other people it hears, and two
/// bearings on the same emitter that cross at <see cref="MinCrossDegrees"/> or more fix its place.
/// <list type="bullet">
/// <item><b>On a map</b>: every emitter on D'thorga Framework's list (<see cref="EmitterList.On"/>) that talks, sends radar or jams, is switched
/// on and is not the player's, heard by the radar's one-way sum (<see cref="RadarRule.HeardRangeMetres"/>). A fix lifts the fog round where the
/// bearings cross (not the true place: a set's error shows), once per emitter, with a message.</item>
/// <item><b>Over the world map</b>: another faction's radar site the player does not know of yet (D'thorga Framework's skies), heard as the
/// warning receiver hears one (<see cref="SkyRule.HeardTiles"/>, <see cref="SkySight.HeardAloft"/>). A fix puts it on the world map, through
/// the skies' own <see cref="WorldComponent_PhobosSkies.Learn"/>, which says so.</item>
/// </list>
/// <para>Bearings are kept in memory only, never saved [A]: a load starts the count again. Each is read off by up to
/// <see cref="ErrorDegrees"/> either way [A], or by the set's own figure (<see cref="FinderPlace.errorDegrees"/>). Over the world the crossing angle alone decides a fix, a labelled simplification: a site is
/// put on the map whole, so where the lines cross is not needed.</para>
/// <para>It only listens: it adds no emitter, and nothing hears it (EW15, being found, is not built).</para>
/// <para>Since Radio 0.332.0 this lives in the Radio core, so a mast's array works without Vehicle Framework: the masts carrying it are kept
/// in a list as the upgrade is fitted, taken off, built or lost, never searched for; the vehicle part adds its sets through
/// <see cref="AddFinders"/>. A mast's array needs no power of its own [A: a labelled simplification, as it is fed up the coax].</para>
/// <para>Cost: nothing while no set is switched on and no mast carries the array. Otherwise, every <see cref="LookTicks"/>, a pass over the player's vehicles (shared with the
/// carried radars), and for each working set one read of its map's emitter list (kept a second by the Framework) with a distance to each, and
/// one distance to each hostile site not yet known, the high ground only for one within hearing. Bearings older than their hold are let go
/// at each look. The lines are drawn only while the vehicle is selected.</para>
/// </summary>
public static class DirectionFinding
{
    /// <summary>The grant the direction-finding set gives (DirectionFinder.xml).</summary>
    public const string Grant = "DirectionFinder";

    /// <summary>How often the sets take bearings, in ticks; offset from the carried radars' hearing so the two never share a tick.</summary>
    const int LookTicks = 250;
    const int LookOffset = 125;

    /// <summary>How far a common set's bearing may be off, either way, in degrees [authored: a good field set reads within a few degrees].</summary>
    public const double ErrorDegrees = 3.0;
    /// <summary>The least angle two bearings must cross at to fix a place [authored: an operator distrusts a shallower cut].</summary>
    public const double MinCrossDegrees = 20.0;
    /// <summary>How long a bearing is kept on a map, in ticks: two game hours [authored].</summary>
    const int MapHoldTicks = 2 * GenDate.TicksPerHour;
    /// <summary>How long a bearing over the world map is kept, in ticks: a game day [authored], since aircraft and convoys cross tiles slowly.</summary>
    const int WorldHoldTicks = GenDate.TicksPerDay;
    /// <summary>The set's aerial gain and the weakest signal it reads, for the one-way sum [authored].</summary>
    const double SetGainDbi = 0.0;
    public const double SetFloorDbm = -110.0;
    /// <summary>What a signal of no stated frequency is taken at, in MHz: the 2 m band [authored].</summary>
    const double DefaultMegahertz = 146.0;
    /// <summary>How far round a fix the fog lifts, in cells [authored].</summary>
    const float UnfogRadius = 5.9f;
    /// <summary>How long a bearing line is drawn on the map, in cells.</summary>
    const float LineCells = 70f;

    /// <summary>One bearing: where it was taken (a map's cell, or a world tile), along which way, when, by which vehicle.</summary>
    readonly struct Line
    {
        public readonly Vector3 from;
        public readonly PlanetTile tile;
        public readonly double bearing;
        public readonly int tick;
        public readonly int by;
        public readonly double error;

        public Line(Vector3 from, PlanetTile tile, double bearing, int tick, int by, double error) =>
            (this.from, this.tile, this.bearing, this.tick, this.by, this.error) = (from, tile, bearing, tick, by, error);
    }

    static readonly Dictionary<string, List<Line>> lines = new();
    static readonly HashSet<string> fixedKeys = new();
    static readonly List<(Thing taker, FinderPlace place)> working = new();
    static readonly List<System.Action<List<(Thing taker, FinderPlace place)>>> finders = new();
    static readonly HashSet<Thing> masts = new();
    static readonly List<string> stale = new();
    static int lastTick = -1;
    static readonly Phobos.Framework.Persistence.PerGame game = new(() =>
    {
        lines.Clear();
        fixedKeys.Clear();
    });

    /// <summary>Adds a source of working sets, each with its place now (the vehicle part's sets); called once at start-up.</summary>
    public static void AddFinders(System.Action<List<(Thing taker, FinderPlace place)>> finder) => finders.Add(finder);

    /// <summary>Whether this building carries a working direction-finding array: spawned, the player's, with the upgrade that grants it.</summary>
    public static bool Works(Thing building) =>
        building.Spawned && building.Faction == Faction.OfPlayer && building.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades && upgrades.Grants(Grant);

    /// <summary>A mast on this map with a working array, or null (Radio 0.546.0, RH15).</summary>
    public static Thing? ArrayOn(Map map)
    {
        foreach (Thing mast in masts)
            if (Works(mast) && mast.Map == map) return mast;
        return null;
    }

    /// <summary>A mast was built, lost, or had an upgrade fitted or taken off: kept in the list while its array works.</summary>
    public static void MastChanged(Thing mast)
    {
        if (!Works(mast)) masts.Remove(mast);
        else if (masts.Add(mast) && Seen.Wants("radio.direction-mast", mast)) Seen.Note("radio.direction-mast", mast, "joined the sets", mast.def.defName);
    }

    /// <summary>Hung on each map's radio net tick, so it runs once a tick whatever the number of maps.</summary>
    public static void Tick(RadioNet _)
    {
        int now = Find.TickManager.TicksGame;
        if (now == lastTick) return;
        lastTick = now;
        if (now % LookTicks != LookOffset) return;
        game.Check();
        working.Clear();
        masts.RemoveWhere(static m => !Works(m));
        foreach (Thing mast in masts)
            working.Add((mast, new FinderPlace(mast.Map, mast.Position, mast.Map.Tile, RadioUpgrades.Figure(mast, RadioUpgrades.HeightMetres, mast.TryGetComp<CompAntenna>()?.Props.heightMetres ?? 3f))));
        foreach (System.Action<List<(Thing taker, FinderPlace place)>> finder in finders) finder(working);
        Prune(now);
        foreach ((Thing taker, FinderPlace place) in working)
        {
            if (place.OnMap) OnMap(taker, place, now);
            Overhead(taker, place, now);
        }
    }

    static void OnMap(Thing vehicle, FinderPlace place, int now)
    {
        Map map = place.map!;
        if (!EmitterList.Any) return;
        IReadOnlyList<Emitter> emitters = EmitterList.On(map);
        Vector3 here = place.cell.ToVector3Shifted();
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (Emitter emitter in emitters)
        {
            if (!emitter.on || (emitter.use & (EmitterUse.Talks | EmitterUse.Radar | EmitterUse.Jams)) == 0) continue;
            if (emitter.source is not { Spawned: true } source || source == vehicle || emitter.faction is { IsPlayer: true }) continue;
            double metres = (emitter.centre - here).MagnitudeHorizontal() * metresPerCell;
            if (!Heard(emitter, metres, place.floorDbm)) continue;
            string key = "m" + map.uniqueID + ":" + source.thingIDNumber;
            double bearing = BearingRule.Read(BearingRule.Bearing(here.x, here.z, emitter.centre.x, emitter.centre.z), place.errorDegrees, Unit(vehicle, key, now));
            Line line = new(here, PlanetTile.Invalid, bearing, now, vehicle.thingIDNumber, place.errorDegrees);
            if (Add(key, line) && Seen.Wants("radio.direction-bearing", vehicle))
                Seen.Note("radio.direction-bearing", vehicle, source.LabelShort + " at " + bearing.ToString("0") + " degrees", "Map");
            if (fixedKeys.Contains(key) || !Crossing(key, line, out double x, out double z, out double angle)) continue;
            IntVec3 cell = new Vector3((float)x, 0f, (float)z).ToIntVec3();
            if (!cell.InBounds(map) || !map.fogGrid.IsFogged(emitter.centre.ToIntVec3())) continue;
            fixedKeys.Add(key);
            foreach (IntVec3 c in GenRadial.RadialCellsAround(cell, UnfogRadius, true))
                if (c.InBounds(map)) map.fogGrid.Unfog(c);
            if (Seen.Wants("radio.direction-fix", vehicle))
                Seen.Note("radio.direction-fix", vehicle, source.LabelShort + ", " + (cell - emitter.centre.ToIntVec3()).LengthHorizontal.ToString("0") + " cells off", "Map");
            Messages.Message("PhobosDirectionFinding_FixMap".Translate(vehicle.LabelShort.Named("VEHICLE"), source.LabelShort.Named("THING")).Resolve(),
                new LookTargets(cell, map), MessageTypeDefOf.NeutralEvent);
            // Radio 0.310.0 (MA30): the operator writes the fix down, with how far it may be off at this range.
            double rangeKm = System.Math.Sqrt((x - here.x) * (x - here.x) + (z - here.z) * (z - here.z)) * metresPerCell / 1000.0;
            FixNotes.Write(map, map.Tile, source.LabelShort, FixNotes.Band(emitter.mhz), "PhobosRadioFix_AtHome".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve(),
                BearingRule.Spread(rangeKm, place.errorDegrees, angle), angle, vehicle.LabelShort);
        }
    }

    static void Overhead(Thing vehicle, FinderPlace place, int now)
    {
        if (!WorldComponent_PhobosSkies.InUse || WorldComponent_PhobosSkies.Current is not { } skies) return;
        IReadOnlyList<SkySite> sites = skies.Sites;
        for (int i = 0; i < sites.Count; i++)
        {
            SkySite site = sites[i];
            double listens = site.Def.radarTiles;
            if (site.Known || listens <= 0.0 || site.Faction is not { } faction || faction.IsPlayer || !faction.HostileTo(Faction.OfPlayer)) continue;
            float tiles = WorldPlaces.TilesApart(site.Tile, place.tile);
            if (float.IsInfinity(tiles) || tiles <= 0f || tiles > SkyRule.HeardTiles(listens, place.heightMetres)) continue;
            if (!SkySight.HeardAloft(site.Tile, listens, place.tile, tiles, place.heightMetres)) continue;
            string key = "s" + site.Key;
            double bearing = BearingRule.Read(Find.WorldGrid.GetHeadingFromTo(place.tile, site.Tile), place.errorDegrees, Unit(vehicle, key, now));
            Line line = new(Vector3.zero, place.tile, bearing, now, vehicle.thingIDNumber, place.errorDegrees);
            if (Add(key, line) && Seen.Wants("radio.direction-bearing", vehicle))
                Seen.Note("radio.direction-bearing", vehicle, site.Says + " at " + bearing.ToString("0") + " degrees", "World");
            if (!CrossingOverhead(key, line, out double angle)) continue;
            if (Seen.Wants("radio.direction-fix", vehicle)) Seen.Note("radio.direction-fix", vehicle, site.Says, "World");
            skies.Learn(site, "fixed", say: true);
            // Radio 0.568.0 (JS11): written into what the colony knows, and how sure it is: wholly where the bearings crossed square.
            if (site.Object is { } found)
            {
                float sure = BearingRule.Sure(angle);
                GameComponent_PhobosKnowledge.Current?.Note(Known.Of(Faction.OfPlayer), Known.Of(found), RadioKnowledgeDefOf.PhobosRadio_WayListenedOut, now, KnowledgeRule.Never, sure: sure);
                if (Seen.Wants("radio.listened-out", vehicle)) Seen.Note("radio.listened-out", vehicle, site.Says, values: new List<KeyValuePair<string, double>> { new("sure", sure) });
            }
            FixNotes.Write(null, site.Tile, site.Says, "PhobosRadioFix_RadarBand".Translate().Resolve(), WorldDistance.Where(site.Tile),
                BearingRule.Spread(WorldDistance.Km(place.tile, site.Tile), place.errorDegrees, angle), angle, vehicle.LabelShort);
        }
    }

    /// <summary>Whether an emitter on a map is loud enough to take a bearing on at this distance. A jammer of radar alone (no watts given) is always.</summary>
    static bool Heard(Emitter emitter, double metres, double floorDbm)
    {
        if (emitter.watts <= 0f) return emitter.jamRadius > 0f;
        double megahertz = emitter.mhz is { Count: > 0 } bands ? bands[0].Average : DefaultMegahertz;
        return metres <= RadarRule.HeardRangeMetres(RadarRule.Dbm(emitter.watts), emitter.gainDbi, megahertz, SetGainDbi, floorDbm);
    }

    /// <summary>The set's error for this look, from -1 to 1: the same within one look, new at the next.</summary>
    static double Unit(Thing vehicle, string key, int now) =>
        Rand.RangeSeeded(-1f, 1f, Gen.HashCombineInt(Gen.HashCombineInt(vehicle.thingIDNumber, key.GetHashCode()), now / LookTicks));

    /// <summary>Keeps a bearing; true when it is the first this vehicle has on the emitter, for the note.</summary>
    static bool Add(string key, Line line)
    {
        if (!lines.TryGetValue(key, out List<Line>? list)) lines[key] = list = new List<Line>();
        bool first = !list.Exists(l => l.by == line.by);
        list.Add(line);
        return first;
    }

    /// <summary>Whether a kept bearing on a map crosses this one well, and where.</summary>
    static bool Crossing(string key, Line line, out double x, out double z, out double angle)
    {
        x = z = angle = 0.0;
        foreach (Line other in lines[key])
            if (other.tick != line.tick || other.by != line.by)
                if (BearingRule.Cross(other.from.x, other.from.z, other.bearing, line.from.x, line.from.z, line.bearing, MinCrossDegrees, out x, out z))
                {
                    angle = BearingRule.CrossingAngle(other.bearing, line.bearing);
                    return true;
                }
        return false;
    }

    /// <summary>Whether a kept bearing over the world map crosses this one well, from another tile.</summary>
    static bool CrossingOverhead(string key, Line line, out double angle)
    {
        angle = 0.0;
        foreach (Line other in lines[key])
            if (other.tile != line.tile && (angle = BearingRule.CrossingAngle(other.bearing, line.bearing)) >= MinCrossDegrees) return true;
        return false;
    }

    /// <summary>Lets go of bearings older than their hold, and of emitters with none left.</summary>
    static void Prune(int now)
    {
        stale.Clear();
        foreach (KeyValuePair<string, List<Line>> pair in lines)
        {
            int hold = pair.Key[0] == 'm' ? MapHoldTicks : WorldHoldTicks;
            pair.Value.RemoveAll(l => now - l.tick > hold || now < l.tick);
            if (pair.Value.Count == 0) stale.Add(pair.Key);
        }
        foreach (string key in stale) lines.Remove(key);
    }

    /// <summary>
    /// The bearings this vehicle took on its map, drawn as lines while it is selected (RV14's first form in docs/development/radio-visuals.md: the
    /// lines, without the shrinking diamond). Presentation only.
    /// </summary>
    public static void DrawFor(Thing vehicle)
    {
        if (!vehicle.Spawned || lines.Count == 0) return;
        string prefix = "m" + vehicle.Map.uniqueID + ":";
        foreach (KeyValuePair<string, List<Line>> pair in lines)
        {
            if (!pair.Key.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
            bool mine = false;
            foreach (Line line in pair.Value)
            {
                if (line.by != vehicle.thingIDNumber) continue;
                mine = true;
                double r = line.bearing * Mathf.Deg2Rad;
                Vector3 to = line.from + new Vector3((float)System.Math.Sin(r), 0f, (float)System.Math.Cos(r)) * LineCells;
                GenDraw.DrawLineBetween(line.from, to, SimpleColor.Orange);
            }
            if (mine) DrawDiamond(pair.Value);
        }
    }

    static readonly Dictionary<int, Line> latest = new();

    /// <summary>
    /// RV14's diamond (Radio 0.336.0; docs/development/radio-visuals.md): where the newest bearing of each set or mast on one emitter cross, a diamond
    /// round their mean crossing, as wide as <see cref="BearingRule.Spread"/> says the best pair may be off, and narrower the more pairs cross, by one
    /// over the square root of their count [A: a simplification, as if each crossing's error were independent]. Drawn only while a taker is selected,
    /// from the lines already kept: a few sums, no search. Presentation only.
    /// </summary>
    static void DrawDiamond(List<Line> keyLines)
    {
        latest.Clear();
        foreach (Line line in keyLines)
            if (!latest.TryGetValue(line.by, out Line was) || was.tick < line.tick) latest[line.by] = line;
        if (latest.Count < 2) return;
        double sumX = 0.0, sumZ = 0.0, best = double.MaxValue;
        int pairs = 0;
        var newest = new List<Line>(latest.Values);
        for (int i = 0; i < newest.Count; i++)
            for (int j = i + 1; j < newest.Count; j++)
            {
                Line a = newest[i], b = newest[j];
                if (!BearingRule.Cross(a.from.x, a.from.z, a.bearing, b.from.x, b.from.z, b.bearing, MinCrossDegrees, out double x, out double z)) continue;
                double range = System.Math.Max(System.Math.Sqrt((x - a.from.x) * (x - a.from.x) + (z - a.from.z) * (z - a.from.z)),
                    System.Math.Sqrt((x - b.from.x) * (x - b.from.x) + (z - b.from.z) * (z - b.from.z)));
                best = System.Math.Min(best, BearingRule.Spread(range, System.Math.Max(a.error, b.error), BearingRule.CrossingAngle(a.bearing, b.bearing)));
                sumX += x;
                sumZ += z;
                pairs++;
            }
        if (pairs == 0) return;
        float half = Mathf.Max(1f, (float)(best / System.Math.Sqrt(pairs)));
        var centre = new Vector3((float)(sumX / pairs), AltitudeLayer.MetaOverlays.AltitudeFor(), (float)(sumZ / pairs));
        Vector3 n = centre + new Vector3(0f, 0f, half), e = centre + new Vector3(half, 0f, 0f), s = centre - new Vector3(0f, 0f, half), w = centre - new Vector3(half, 0f, 0f);
        GenDraw.DrawLineBetween(n, e, SimpleColor.Yellow);
        GenDraw.DrawLineBetween(e, s, SimpleColor.Yellow);
        GenDraw.DrawLineBetween(s, w, SimpleColor.Yellow);
        GenDraw.DrawLineBetween(w, n, SimpleColor.Yellow);
    }
}
