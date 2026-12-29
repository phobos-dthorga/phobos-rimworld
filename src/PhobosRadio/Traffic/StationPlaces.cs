using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>A bearing on a call from another ear than the one that wrote it down (Radio 0.611.0): from where, which way, and how far it may be off either way.</summary>
public sealed class EarBearing : IExposable
{
    public PlanetTile ear = PlanetTile.Invalid;
    public float bearing, error;

    public void ExposeData()
    {
        Scribe_Values.Look(ref ear, "PhobosBearing_Ear", PlanetTile.Invalid);
        Scribe_Values.Look(ref bearing, "PhobosBearing_Degrees");
        Scribe_Values.Look(ref error, "PhobosBearing_Error");
    }
}

/// <summary>A station of other people's, placed by ear: who sends in the ledger's numbers, the tile it is thought to be at, how far off that may be, from how many places on the ground it was
/// heard, whether a satellite passed over it too, and when it was last heard.</summary>
public readonly record struct PlacedStation(TrafficEnd Sort, int Sender, PlanetTile Tile, double Km, int Ears, bool ByPass, int Tick);

/// <summary>
/// Where the stations the colony overhears stand (Radio 0.611.0; docs/development/signals-intelligence-places.md, SI9 and SI10): worked out from the bearings and the satellites' passes in the
/// intercept logs by the one rule (<see cref="PlacingRule"/>). A town or a camp stays where it is, so every bearing on it counts, for as long as its logs are kept; whoever is on the move is
/// placed from the calls of one hour.
/// <para>It tells nobody by itself: the intercept desk's window shows it, and the letter about a side's orders says where they come from. A party, a ship or raiders on the road placed while the
/// news is fresh are found, as they are by any other way of finding them.</para>
/// <para>Cost: nothing ticks. The logs, some 1,500 calls a home at most, are walked once when somebody asks and a call has come in since, and once more for each call of somebody on the move
/// that has a bearing. Nothing is saved: a load works it out again from the logs.</para>
/// </summary>
public static class StationPlaces
{
    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    static readonly Dictionary<TrafficNet, List<PlacedStation>> byNet = new();
    static readonly List<PlacedStation> none = new();
    static bool stale = true;
    static GameComponent_PhobosIntercepts? of;

    /// <summary>A call was filed, or a log is gone.</summary>
    internal static void Changed() => stale = true;

    static bool Moves(TrafficEnd sort) => sort is not (TrafficEnd.Town or TrafficEnd.Camp);

    /// <summary>The stations of a net whose place is known, the last heard first.</summary>
    public static IReadOnlyList<PlacedStation> Of(TrafficNet net)
    {
        if (GameComponent_PhobosIntercepts.Current is not { } store) return none;
        if (stale || of != store) Rebuild(store);
        return byNet.TryGetValue(net, out List<PlacedStation>? placed) ? placed : none;
    }

    static void Rebuild(GameComponent_PhobosIntercepts store)
    {
        (stale, of) = (false, store);
        byNet.Clear();
        foreach (IGrouping<TrafficNet, PhobosIntercept> net in store.logs.Where(static log => log.home != null).GroupBy(static log => log.Net))
        {
            var placed = new List<PlacedStation>();
            foreach (IGrouping<(TrafficEnd, int), HeardCall> sender in net.SelectMany(static log => log.calls).Where(static call => call.Places).GroupBy(static call => (call.senderSort, call.sender)))
                if (Place(sender.ToList()) is { } at) placed.Add(at);
            if (placed.Count == 0) continue;
            placed.SortByDescending(static one => one.Tick);
            byNet[net.Key] = placed;
        }
    }

    /// <summary>One sender's place from its calls, or null while nobody can say.</summary>
    static PlacedStation? Place(List<HeardCall> calls)
    {
        HeardCall last = calls.MaxBy(static call => call.tick)!;
        var bearings = new List<BearingFrom>();
        var passes = new List<RoughPlace>();
        PlanetLayer? layer = null;
        foreach (HeardCall call in calls)
        {
            if (Moves(call.senderSort) && last.tick - call.tick > Figures.moverTicks) continue;
            if (call.HasBearing) Add(call.ear, call.bearing, call.error);
            if (call.others != null)
                foreach (EarBearing one in call.others) Add(one.ear, one.bearing, one.error);
            if (!call.near.Valid || call.within <= 0f) continue;
            layer ??= call.near.Layer;
            passes.Add(new RoughPlace(KitNearestTile.AtOf(call.near), RadiansOf(call.within)));
        }
        if (layer == null || PlacingRule.Place(bearings, passes, DirectionFinding.MinCrossDegrees, RadiansOf(Figures.placedWithinTiles)) is not { } placing) return null;
        var finder = new KitNearestTile(layer);
        if (!finder.Reach(placing.At)) return null;
        return new PlacedStation(last.senderSort, last.sender, new PlanetTile(finder.Tile, layer), WorldDistance.KmOfTiles(WorldPlaces.TilesOfAngle((float)placing.Within)),
            placing.Ears, passes.Count > 0, last.tick);

        void Add(PlanetTile ear, float bearing, float error)
        {
            if (!ear.Valid || !WorldPlaces.OnSurface(ear)) return;
            layer ??= ear.Layer;
            bearings.Add(new BearingFrom(ear.tileId, KitNearestTile.AtOf(ear), bearing, error));
        }
    }

    /// <summary>The angle some world tiles take at the planet's middle.</summary>
    static double RadiansOf(double tiles) => tiles / Math.Max(1.0, WorldPlaces.TilesOfAngle(1f));

    /// <summary>The tile so many tiles from another along a bearing.</summary>
    internal static PlanetTile Away(PlanetTile from, double degrees, double tiles)
    {
        var finder = new KitNearestTile(from.Layer);
        return finder.Reach(PlacingRule.Along(KitNearestTile.AtOf(from), degrees, RadiansOf(tiles))) ? new PlanetTile(finder.Tile, from.Layer) : from;
    }

    // ---- What it comes to ----

    /// <summary>The town a station most likely stands in, as anybody with the map would guess: the nearest of the net's own sides within twice what the place may be off, or null. It may be wrong
    /// where two of a side's towns stand close together.</summary>
    public static Settlement? LikelyTown(TrafficNet net, PlacedStation station)
    {
        if (station.Sort != TrafficEnd.Town) return null;
        Settlement? nearest = null;
        double best = Math.Max(2.0 * station.Km, WorldDistance.KmOfTiles(1.5));
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Destroyed || town.Faction is not { } side || side.loadID != net.Faction && side.loadID != net.Other || !WorldPlaces.SameLayer(town.Tile, station.Tile)) continue;
            double km = WorldDistance.Km(town.Tile, station.Tile);
            if (km > best) continue;
            (best, nearest) = (km, town);
        }
        return nearest;
    }

    /// <summary>A station's place in a few words: "at Hollow Creek, give or take 60 km".</summary>
    public static string Short(PlacedStation station) =>
        "PhobosRadioPlaced_Where".Translate(WorldDistance.Where(station.Tile).Named("PLACE"), WorldDistance.Text(Math.Max(1.0, station.Km)).Named("KM")).Resolve();

    /// <summary>The same with what it is known by: "(bearings from 2 places)".</summary>
    public static string Words(PlacedStation station)
    {
        string by = station.Ears == 0 ? "PhobosRadioPlaced_ByPass".Translate().Resolve()
            : (station.ByPass ? "PhobosRadioPlaced_ByBoth" : "PhobosRadioPlaced_ByEars").Translate(station.Ears.Named("COUNT")).Resolve();
        return Short(station) + " (" + by + ")";
    }

    /// <summary>Where a net's calls come from, for a letter: the last heard of its stations that is placed; empty where none is.</summary>
    public static string Sentence(TrafficNet net) => Of(net) is { Count: > 0 } placed ? "PhobosRadioPlaced_From".Translate(Words(placed[0]).Named("WHERE")).Resolve() : "";

    /// <summary>A call came to a home: whoever is on the move and is placed by it is found, while it is news.</summary>
    internal static void Came(HeardCall call)
    {
        Changed();
        if (!call.Places || GameComponent_PhobosIntercepts.Current is not { } store) return;
        bool fresh = Moves(call.senderSort) && Find.TickManager.TicksGame - call.tick <= Figures.freshTicks;
        if (!fresh && !Seen.Wants("radio.station-placed", null, call.senderSort.ToString())) return;
        var calls = new List<HeardCall>();
        foreach (PhobosIntercept log in store.logs)
            if (log.home != null)
                foreach (HeardCall one in log.calls)
                    if (one.sender == call.sender && one.senderSort == call.senderSort && one.Places) calls.Add(one);
        if (calls.Count == 0 || Place(calls) is not { } at) return;
        bool news = false;
        if (fresh && at.Km <= WorldDistance.KmOfTiles(Figures.findsWithinTiles))
            switch (call.senderSort)
            {
                case TrafficEnd.Party or TrafficEnd.Ship when TrafficLedger.TripOf(call.sender) is { Found: false } trip:
                    GroundTraffic.PlacedByEar(trip, at);
                    news = true;
                    break;
                case TrafficEnd.Column when Intercepts.Named(Intercepts.NetOf(call)):
                    news = RaidColumns.NameKnown(call.sender);
                    break;
            }
        if (Seen.Wants("radio.station-placed", null, call.senderSort.ToString())) Note(call, at, news);
    }

    static void Note(HeardCall call, PlacedStation at, bool news)
    {
        string who = call.senderSort.ToString(), where = call.senderName + ": " + Words(at);
        Seen.Note("radio.station-placed", null, where, who, new[]
        {
            new KeyValuePair<string, double>("saidKm", at.Km), new KeyValuePair<string, double>("offKm", WorldDistance.Km(at.Tile, call.place)),
            new KeyValuePair<string, double>("ears", at.Ears), new KeyValuePair<string, double>("news", news ? 1 : 0),
        });
    }

    /// <summary>For the dev action: every station placed now, with how far off its place really is.</summary>
    internal static string Describe()
    {
        if (GameComponent_PhobosIntercepts.Current is not { } store) return "";
        var text = new System.Text.StringBuilder();
        List<HeardCall> calls = store.logs.SelectMany(static log => log.calls).ToList();
        foreach (HeardNet net in store.nets)
            foreach (PlacedStation station in Of(net.Net))
            {
                HeardCall? call = calls.FindLast(one => one.sender == station.Sender && one.senderSort == station.Sort);
                text.Append("  ").Append(Intercepts.NetName(net.Net)).Append(": ").Append(call?.senderName ?? "?").Append(", ").Append(Words(station))
                    .Append(call != null ? "; really " + WorldDistance.Text(WorldDistance.Km(station.Tile, call.place)) + " km from there" : "").AppendLine(".");
            }
        return text.Length == 0 ? "No station is placed yet: it takes bearings from two places, or a satellite with a listening payload." : text.ToString();
    }

    // ---- Help from client towns ----

    static readonly Dictionary<Settlement, (int Until, bool Carries)> wordHome = new();

    internal static void Clear()
    {
        stale = true;
        of = null;
        byNet.Clear();
        wordHome.Clear();
    }

    /// <summary>
    /// The colony's client towns that take a bearing on a call it heard itself (SI10: "a client town's mast counts"): on shortwave only, the nearest few to the home that make the call out and
    /// whose word gets home by radio. Each knows where it stands and has a loop aerial of its own [authored].
    /// </summary>
    internal static IEnumerable<EarBearing> FromClients(TrafficMessage message, Map home)
    {
        if (message.Band.path != BandPath.Hf || !ClientStates.Enabled || GameComponent_PhobosClients.Current is not { } clients || clients.Clients.Count == 0) yield break;
        int now = Find.TickManager.TicksGame, helped = 0;
        foreach (Settlement town in clients.Clients.SelectMany(static client => client.Towns)
                     .Where(town => WorldPlaces.SameLayer(town.Tile, message.From.Tile) && town.Tile != message.From.Tile && town.Faction.loadID != message.Sender.Faction)
                     .OrderBy(town => WorldPlaces.TilesApart(town.Tile, home.Tile)))
        {
            if (helped >= Figures.clientFinders) yield break;
            if (SettlementRadios.EndOf(town) is not { } net || !Ears.MakesOut(message, net)) continue;
            if (!wordHome.TryGetValue(town, out (int Until, bool Carries) known) || now >= known.Until)
            {
                if (wordHome.Count > 50) wordHome.Clear();
                wordHome[town] = known = (now + GenDate.TicksPerHour, TownEars.CarriesHome(FactionDoctors.CallEnds(home), new[] { net }, (town, "PhobosRadioTownFinder")));
            }
            if (!known.Carries) continue;
            helped++;
            yield return Ears.Bear(message, town.Tile, Figures.clientBearingDegrees);
        }
    }
}
