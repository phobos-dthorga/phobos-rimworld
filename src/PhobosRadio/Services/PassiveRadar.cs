using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a station with a passive radar hears by now (Radio 0.192.0, RU23): the broadcasts in reach, its best antenna for them, and the least echo it makes
/// out over the noise there. Derived, never saved.
/// </summary>
public sealed class PassiveEye
{
    public readonly CompRadio Station;
    /// <summary>The tile it was worked out for, kept with it: its station may have left since.</summary>
    public readonly PlanetTile Home;
    readonly int map;
    public readonly List<PassiveBroadcast> Broadcasts = new();
    /// <summary>Where each of them stands.</summary>
    public readonly List<PlanetTile> Places = new();
    public double LeastEchoDbm = double.PositiveInfinity;
    /// <summary>What the noise and any jamming at its antenna cost it, in dB over its receiver alone.</summary>
    public double NoiseDb;
    /// <summary>The antenna's height over the plain, its tile's hills with it; 0 for no antenna that serves.</summary>
    public double HeightMetres;
    /// <summary>How far it follows a ten-pod drop on its worst bearing and its best, in metres; worked out when first asked.</summary>
    public (double Least, double Most)? Reach;

    public PassiveEye(CompRadio station, Map on)
    {
        Station = station;
        Home = on.Tile;
        map = on.uniqueID;
    }

    public bool Sees => HeightMetres > 0.0 && Broadcasts.Count > 0;

    /// <summary>Whether its station still stands on the map it was worked out for (Radio 0.590.2).</summary>
    public bool Stands => KeptStandRule.Holds(map, Station.parent.Map?.uniqueID ?? KeptStandRule.Nowhere);
}

/// <summary>
/// Passive radar (Radio 0.192.0; docs/development/radio-upgrades-review.md, RU23; the owner's card of 3 Dec 2026): a radio terminal that listens for the echoes
/// of other people's broadcasts off aircraft, and sends nothing. It is one more eye in the colony's radar picture, good to about 100 km, and only where a town
/// broadcasts near enough, or a station of ours is on the air with its evening programme. The sum is <see cref="PassiveRadarRule"/>'s.
/// <para>It hears through an ordinary antenna on the station's coax, so the colony's own noise and a radio jammer spoil it where a radar jammer does not.
/// An antenna that looks one way (a beam) or up is left out: the echo may come from anywhere [simplification].</para>
/// <para>Cost: nothing without the upgrade but one figure read a station every 250 ticks, when somebody asks. With it: the station's few antennas weighed once
/// every 250 ticks, the towns round listed once a game hour, and, for each thing in flight the picture looks at, a sum a broadcast and a terrain walk for one
/// that is followed.</para>
/// <para>A station can leave its map while its picture is kept: on 28 Dec 2026 a gravship took one along, and the world map asked for the picture of a station
/// that stood nowhere. Every kept eye is therefore handed out only while its station stands where it was worked out (<see cref="PassiveEye.Stands"/>).</para>
/// </summary>
public static class PassiveRadar
{
    const int KeepTicks = 250;
    static readonly TickCache<int, PassiveEye> eyes = new(KeepTicks, 64);
    static readonly TickCache<int, List<PassiveEye>> byMap = new(KeepTicks, 16);
    static readonly TickCache<int, List<Settlement>> townsByTile = new(GenDate.TicksPerHour, 16);

    public static bool Fitted(Thing station) => RadioUpgrades.Figure(station, RadioUpgrades.PassiveRadar, 0f) >= 1f;

    /// <summary>A map's stations that see by others' broadcasts now.</summary>
    public static List<PassiveEye> On(Map map)
    {
        if (byMap.TryGet(map.uniqueID, out List<PassiveEye>? held))
        {
            held!.RemoveAll(static eye => !eye.Stands);
            return held;
        }
        held = new List<PassiveEye>();
        foreach (CompRadio station in RadioNet.For(map).Stations)
            if (Fitted(station.parent) && Of(station) is { Sees: true } eye) held.Add(eye);
        byMap.Set(map.uniqueID, held);
        return held;
    }

    /// <summary>What one station hears by now, whether or not that is enough to see anything.</summary>
    public static PassiveEye Of(CompRadio station)
    {
        if (eyes.TryGet(station.parent.thingIDNumber, out PassiveEye? held) && held!.Stands) return held;
        eyes.Set(station.parent.thingIDNumber, held = Look(station));
        return held;
    }

    static PassiveEye Look(CompRadio station)
    {
        Map map = station.parent.Map;
        var eye = new PassiveEye(station, map);
        var rules = RadioRulesDef.Current;
        double alone = NoiseFloor.ThermalDbm(PassiveRadarRule.BandwidthHz, 0.0);
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (end.Beam != null || end.LooksUp) continue;
            foreach (BandDef band in end.Bands)
            {
                if (!Serves(band)) continue;
                EndSide side = end.Side(band);
                double figure = end.NoiseFigureOn(band);
                double floor = NoiseFloor.WithJammingDbm(
                    NoiseFloor.TotalDbm(PassiveRadarRule.BandwidthHz, figure, end.HeardNoiseDbm(RadioNet.For(map).LocalNoiseAt(end.Cell), band, side)),
                    LinkBudgetService.WorldEndJammingDbm(end, map.Tile, band, PassiveRadarRule.BandwidthHz, side));
                double least = PassiveRadarRule.LeastEchoDbm(floor, side.AntennaGainDbi, side.FeedLossDb + side.ReceiveOnlyLossDb);
                if (least >= eye.LeastEchoDbm) continue;
                eye.LeastEchoDbm = least;
                eye.NoiseDb = floor - alone - figure;
                eye.HeightMetres = Math.Max(1.0, end.AntennaHeightMetres + RelayNode.SiteOf(map.Tile));
            }
        }
        if (eye.HeightMetres <= 0.0) return eye;
        foreach (Settlement town in Towns(map.Tile, rules))
            if (!town.Destroyed) Add(eye, town.Tile, Decibels.FromWatts(rules.passiveRadarTownWatts), rules.passiveRadarTownMastMetres, rules);
        foreach (Map home in Find.Maps)
            if (home.IsPlayerHome && WorldPlaces.SameLayer(map.Tile, home.Tile) && RadioBroadcast.Live(home) != null
                && OurBroadcast(home, station) is { RadiatedDbm: > double.NegativeInfinity } ours)
                Add(eye, home.Tile, ours.RadiatedDbm, ours.HeightMetres, rules);
        return eye;
    }

    /// <summary>Broadcasts are near enough to the VHF band that its antennas hear them [simplification].</summary>
    static bool Serves(BandDef band) => band.path != BandPath.Hf && !band.Microwave && band.centreMHz is >= 30f and <= 300f;

    static void Add(PassiveEye eye, PlanetTile at, double radiatedDbm, double mastMetres, RadioRulesDef rules)
    {
        PlanetTile home = eye.Home;
        double apart = at == home ? 0.0 : WorldPlaces.TilesApart(home, at) * rules.radarMetresPerWorldTile;
        eye.Broadcasts.Add(new PassiveBroadcast(radiatedDbm, mastMetres + RelayNode.SiteOf(at), apart, at == home ? 0.0 : Find.WorldGrid.GetHeadingFromTo(home, at)));
        eye.Places.Add(at);
    }

    /// <summary>The towns near enough that broadcast, whoever they are: a passive radar asks nobody's leave.</summary>
    static List<Settlement> Towns(PlanetTile home, RadioRulesDef rules)
    {
        if (townsByTile.TryGet(home.GetHashCode(), out List<Settlement>? held)) return held!;
        held = Find.WorldObjects.Settlements
            .Where(town => town.Faction is { IsPlayer: false } && WorldPlaces.SameLayer(home, town.Tile)
                && WorldPlaces.TilesApart(home, town.Tile) <= rules.passiveRadarTownTiles && SettlementRadios.SendsNearby(town))
            .OrderBy(town => WorldPlaces.TilesApart(home, town.Tile)).Take(rules.passiveRadarTownsMost).ToList();
        townsByTile.Set(home.GetHashCode(), held);
        return held;
    }

    /// <summary>What one of our own stations radiates while its colony's evening programme is on: the strongest but the listener, which cannot hear an echo of
    /// its own words.</summary>
    static PassiveBroadcast OurBroadcast(Map home, CompRadio listener)
    {
        var best = new PassiveBroadcast(double.NegativeInfinity, 0.0, 0.0, 0.0);
        foreach (CompRadio station in RadioNet.For(home).Stations)
        {
            if (station == listener) continue;
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                foreach (BandDef band in end.Bands)
                {
                    if (!Serves(band)) continue;
                    EndSide side = end.Side(band);
                    double radiated = side.TransmitPowerDbm + side.AntennaGainDbi - side.FeedLossDb;
                    if (radiated > best.RadiatedDbm) best = new PassiveBroadcast(radiated, end.AntennaHeightMetres, 0.0, 0.0);
                }
        }
        return best;
    }

    /// <summary>Whether it follows something over a tile: the sum by any one broadcast, both horizons, and no high ground between it and either end.</summary>
    public static bool Sees(PassiveEye eye, PlanetTile tile, double heightMetres, double squareMetres, RadioRulesDef rules)
    {
        PlanetTile home = eye.Home;
        if (!WorldPlaces.SameLayer(home, tile)) return false;
        double here = WorldPlaces.TilesApart(home, tile) * rules.radarMetresPerWorldTile;
        if (here > rules.passiveRadarFarthestMetres) return false;
        bool? hidden = null;
        for (int i = 0; i < eye.Broadcasts.Count; i++)
        {
            PassiveBroadcast from = eye.Broadcasts[i];
            double there = WorldPlaces.TilesApart(eye.Places[i], tile) * rules.radarMetresPerWorldTile;
            if (!PassiveRadarRule.Follows(PassiveRadarRule.ReachProduct(from.RadiatedDbm, squareMetres, eye.LeastEchoDbm), there, here, from.HeightMetres,
                    eye.HeightMetres, heightMetres, rules.passiveRadarFarthestMetres)) continue;
            hidden ??= MapComponent_PhobosRadar.Shadowed(home, tile, eye.HeightMetres, heightMetres, here, rules);
            if (hidden.Value) return false;
            if (!MapComponent_PhobosRadar.Shadowed(eye.Places[i], tile, from.HeightMetres, heightMetres, there, rules)) return true;
        }
        return false;
    }

    /// <summary>Whether it follows something over its own map, where only the way from the broadcast is far.</summary>
    public static bool SeesOver(PassiveEye eye, double heightMetres, double squareMetres, RadioRulesDef rules) =>
        eye.Broadcasts.Any(from => PassiveRadarRule.Follows(PassiveRadarRule.ReachProduct(from.RadiatedDbm, squareMetres, eye.LeastEchoDbm), from.ApartMetres, 0.0,
            from.HeightMetres, eye.HeightMetres, Math.Max(heightMetres, rules.samFallingMetres), rules.passiveRadarFarthestMetres));

    /// <summary>How far out along a bearing it follows something all the way in, in metres, before any high ground.</summary>
    public static double AlongMetres(PassiveEye eye, double bearing, double heightMetres, double squareMetres, RadioRulesDef rules) =>
        PassiveRadarRule.AlongMetres(eye.Broadcasts, bearing, squareMetres, eye.LeastEchoDbm, eye.HeightMetres, heightMetres, rules.passiveRadarFarthestMetres);

    /// <summary>What the station's pane says of it, or null without the upgrade.</summary>
    public static string? InspectLine(CompRadio station)
    {
        if (!station.parent.Spawned || !Fitted(station.parent)) return null;
        if (!RadioNet.For(station.parent.Map).Stations.Contains(station)) return null;
        PassiveEye eye = Of(station);
        if (eye.HeightMetres <= 0.0) return "PhobosRadar_PassiveNoAntenna".Translate().Resolve();
        if (eye.Broadcasts.Count == 0) return "PhobosRadar_PassiveNoTown".Translate().Resolve();
        var rules = RadioRulesDef.Current;
        if (eye.Reach is not { } reach)
        {
            reach = (double.MaxValue, 0.0);
            for (int bearing = 0; bearing < 360; bearing += 45)
            {
                double along = AlongMetres(eye, bearing, rules.radarDropCarrierMetres, 10 * rules.radarDropPodSquareMetres, rules);
                reach = (Math.Min(reach.Least, along), Math.Max(reach.Most, along));
            }
            eye.Reach = reach;
        }
        string noise = Math.Max(0.0, eye.NoiseDb).ToString("0");
        return (reach.Most < 1000.0 ? "PhobosRadar_PassiveDeaf".Translate(eye.Broadcasts.Count.Named("COUNT"), noise.Named("NOISE"))
            : "PhobosRadar_PassiveInspect".Translate(eye.Broadcasts.Count.Named("COUNT"), (reach.Least / 1000.0).ToString("0").Named("LEAST"),
                (reach.Most / 1000.0).ToString("0").Named("MOST"), noise.Named("NOISE"))).Resolve();
    }

    /// <summary>The scope's button on a station with a passive radar, or null.</summary>
    public static Gizmo? ScopeButton(CompRadio station) => !Fitted(station.parent) ? null : new Command_Action
    {
        defaultLabel = "PhobosRadar_ScopeView".Translate(),
        defaultDesc = "PhobosRadar_ScopeViewDesc".Translate(),
        icon = RadarSymbols.ScopeIcon,
        action = () => Dialog_RadarScope.Open(station.parent.Map),
    };
}
