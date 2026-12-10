using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Vehicles;

/// <summary>What first keeps a road camera's picture from home, the nearest to working last.</summary>
public enum RoadPictureState
{
    /// <summary>Nothing hears it well enough for a picture.</summary>
    Weak,
    /// <summary>Something does, and nothing carries the picture on from there to a home with a working station.</summary>
    NoWayOn,
    /// <summary>There is a way home, and a relay on it has no data relay to put the picture on the air or the microwave links.</summary>
    NoDataRelay,
    /// <summary>There is a way home, and something on it has too few channels, or too few that calls leave.</summary>
    NoRoom,
    Shown,
}

/// <summary>
/// How a convoy's road camera gets home, or why it does not. <paramref name="Share"/> is how much of the full picture arrives, 0 to 1; <paramref name="Hops"/> its way, the
/// convoy first; <paramref name="At"/> the place the state speaks of; <paramref name="ShortDb"/> how much more signal a picture would need there;
/// <paramref name="Needs"/> and <paramref name="Free"/> the channels it would take there and those it has.
/// </summary>
public sealed record RoadPicture(RoadPictureState State, double Share, double Bps, IReadOnlyList<DataHop> Hops, RelayNode? At, double ShortDb, int Needs, int Free)
{
    public bool Shown => State == RoadPictureState.Shown;
    /// <summary>The home it arrives at, by the station's end it comes in at.</summary>
    public RelayNode? Home => Hops.Count == 0 ? null : Hops[Hops.Count - 1].B;
    /// <summary>The channels it takes at each relay of its way, and at the home's station; none where it crosses by microwave or a ground station's radio.</summary>
    public IReadOnlyDictionary<RelayNode, int> Takes { get; init; } = new Dictionary<RelayNode, int>();
    /// <summary>How many microwave links are on its way.</summary>
    public int Links => Hops.Sum(hop => hop.Beam ? Backbone.Fastest(hop.A, hop.B)?.Hops ?? 0 : 0);
}

/// <summary>
/// The road cameras (Radio 0.180.0; docs/development/radio-data-links.md, slice 6 part 2 and "More ways home"): the camera of a remote control kit, or of a slow-scan
/// console, sends its moving picture home from the world map. Every hop by radio is weighed in the picture mode a vehicle driven from a station uses, so each needs a clear
/// signal and two channels. It goes straight to a home station, or through relays (the owner's card of 4 Dec 2026, "Add both"): masts and posts with a data relay, by
/// radio or by microwave, and satellites with channels enough (<see cref="PictureWayRule"/>). Where pictures go coarse, half of one goes through a relay with channels for no
/// more.
/// <para>While somebody watches it holds the channels it takes (the owner's card, "The picture holds its channels"): a new call may find them gone, and an urgent one, or
/// orders to a vehicle, pushes it aside. An ambush and advice by radio only look, and hold nothing.</para>
/// <para>Cost: nothing until somebody asks (the window, an ambush, advice by radio); then one link sum for each pair of the convoy's radios with a home station's antennas
/// and the relays, and one for each pair of relays and homes that a way could still go by, kept <see cref="KeepTicks"/> ticks. Nothing runs on its own or is saved.</para>
/// </summary>
public static class RoadCameras
{
    public const int KeepTicks = 250;

    static readonly TickCache<VehicleCaravan, RoadPicture> kept = new(KeepTicks, 64);

    /// <summary>Whether this vehicle has a camera that could send a picture: it works, and so does a radio beside it.</summary>
    public static bool HasCamera(VehiclePawn vehicle) => RemoteControl.StationSource(vehicle) != null && VehicleVoice.Any(vehicle) || SlowScan.Works(vehicle);

    /// <summary>Whether it carries such a camera at all, working or not, so its button can stay and say what is wrong.</summary>
    static bool CarriesCamera(VehiclePawn vehicle) => RemoteControl.CarriedStationSource(vehicle) != null
        || vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems && systems.Fittings.Carries(SlowScan.Grant);

    /// <summary>The vehicles of a convoy with a working one.</summary>
    static IEnumerable<VehiclePawn> In(Caravan caravan) =>
        caravan is VehicleCaravan convoy && convoy.Faction is { IsPlayer: true } ? convoy.VehiclesListForReading.Where(HasCamera) : Enumerable.Empty<VehiclePawn>();

    /// <summary>Every working road camera of the colony's on the world map, by convoy.</summary>
    public static List<(VehicleCaravan Convoy, VehiclePawn Vehicle)> All() =>
        Find.WorldObjects.Caravans.OfType<VehicleCaravan>().SelectMany(convoy => In(convoy).Select(vehicle => (convoy, vehicle))).ToList();

    /// <summary>Whether a picture from this convoy is seen at home now.</summary>
    public static bool SeenFromHome(Caravan caravan) => caravan is VehicleCaravan convoy && In(convoy).Any() && Of(convoy).Shown;

    /// <summary>How a convoy's picture gets home now, or why not. The same for every camera in it: they share its radios.</summary>
    public static RoadPicture Of(VehicleCaravan convoy) => kept.Get(convoy, Search);

    // ---- The way home ----

    /// <summary>Who holds a watched picture's places at relays: there is one window, so one picture at a time.</summary>
    static readonly object Watcher = new();
    /// <summary>The convoy and the vehicle somebody watches now, or nobody.</summary>
    static (VehicleCaravan Convoy, VehiclePawn Vehicle)? watched;

    /// <summary>One hop as it was weighed: the convoy's end that serves it best, what it has to spare as a whole picture, and the microwave way where links join the two.</summary>
    sealed record Weighed(RelayNode From, double MarginDb, double BeamBps);

    static RoadPicture Search(VehicleCaravan convoy)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        var none = new RoadPicture(RoadPictureState.Weak, 0, 0, Array.Empty<DataHop>(), null, double.PositiveInfinity, 0, 0);
        if (DefDatabase<ChannelKindDef>.GetNamedSilentFail(RadioNet.PictureKindName)?.Mode is not { } mode) return none;
        List<RelayNode> starts = VehicleVoice.ConvoyNodes(convoy, ConvoyRadio.Mast(convoy)), homes = RelayNodes.HomeEnds();
        if (starts.Count == 0 || homes.Count == 0) return none;
        bool coarse = RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon;
        double full = PictureRule.FullBps(mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb);
        int whole = Channels.PerUse(mode.bandwidthHz, rules.channelWidthHz), half = Channels.PerUse(mode.bandwidthHz / 2, rules.channelWidthHz);

        // The convoy, then the relays, then the homes' antennas. A vehicle's repeater kit passes speech alone.
        var nodes = new List<RelayNode> { starts[0] };
        nodes.AddRange(RelayNodes.All().Where(node => node.Owner is IDataRelaySite or ISpaceNode));
        int firstHome = nodes.Count;
        nodes.AddRange(homes);

        var weighed = new Dictionary<(int, int), Weighed>();
        Weighed Weigh(int a, int b)
        {
            if (a > b) (a, b) = (b, a);
            if (weighed.TryGetValue((a, b), out Weighed? held)) return held;
            RelayNode from = nodes[a];
            double margin = double.NegativeInfinity, beam = a == 0 ? 0 : Backbone.Fastest(nodes[a], nodes[b])?.Worth ?? 0;
            foreach (RelayNode end in a == 0 ? starts : new List<RelayNode> { nodes[a] })
                if (beam <= 0 && LinkBudgetService.EvaluateWorld(end, nodes[b], rules, mode) is { } link && link.MarginDb > margin) (margin, from) = (link.MarginDb, end);
            return weighed[(a, b)] = new Weighed(from, margin, beam);
        }
        // Microwave carries it wherever links join the two, as it does a call.
        PictureHop Hop(int a, int b, bool narrow)
        {
            Weighed one = Weigh(a, b);
            if (one.BeamBps > 0) return new PictureHop(PictureRule.Onward(1, one.BeamBps, full, rules.pictureLeastShare, coarse), 0, 0);
            double share = narrow ? PictureRule.ServedNarrow(one.MarginDb, mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb, rules.pictureLeastShare, coarse)
                : PictureRule.Served(one.MarginDb, mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb, rules.pictureLeastShare, coarse);
            int takes = narrow ? half : whole;
            // A ground station's own radio hears a satellite, and the relay's channels are not asked for. A home's station gives a whole use of the kind.
            return share <= 0 ? PictureHop.None
                : new PictureHop(share, GroundStations.UsedFor(nodes[a], nodes[b]) != null ? 0 : takes, b >= firstHome ? whole : GroundStations.UsedFor(nodes[b], nodes[a]) != null ? 0 : takes);
        }

        VehiclePawn? camera = watched is { } now && now.Convoy == convoy ? now.Vehicle : null;
        object watcher = camera != null ? Watcher : convoy;
        var room = new Dictionary<int, int>();
        int Room(int node)
        {
            if (room.TryGetValue(node, out int held)) return held;
            RelayNode at = nodes[node];
            if (node < firstHome) return room[node] = RelayNodes.LeftFor(at, watcher, convoy);
            // Data crossing a station makes way, as it does for a call.
            RadioNet net = RadioNet.For((Map)at.Owner);
            StationChannels channels = net.ChannelsOf(at.End.Thing);
            return room[node] = camera != null && net.HoldsRoadPicture(at.End.Thing, camera) ? whole : channels.Channels - channels.Calls;
        }
        bool Sends(int node) => node >= firstHome || nodes[node].Owner is ISpaceNode or IDataRelaySite { CarriesData: true };

        PictureWayRule.Way Best(bool narrow, Func<int, int> free) => PictureWayRule.Best(nodes.Count, firstHome, (a, b) => Hop(a, b, narrow), free, rules.maxRelayHops);

        bool thin = false;
        PictureWayRule.Way way = Best(false, node => Sends(node) ? Room(node) : 0);
        if (coarse && way.Share < 0.5 && Best(true, node => Sends(node) ? Room(node) : 0) is { } thinner && thinner.Share > way.Share + PictureWayRule.Better) (way, thin) = (thinner, true);
        if (way.Found) return Made(RoadPictureState.Shown, way, thin, null);

        // Why not: the nearest to working first. Every hop these ask about has been weighed, or is the one that matters.
        foreach (bool narrow in coarse ? new[] { true, false } : new[] { false })
            if (Best(narrow, node => Sends(node) ? int.MaxValue : 0) is { Found: true } crowded) return Made(RoadPictureState.NoRoom, crowded, narrow, (node, needs) => needs > Room(node));
        if (Best(false, _ => int.MaxValue) is { Found: true } dumb) return Made(RoadPictureState.NoDataRelay, dumb, false, (node, needs) => needs > 0 && !Sends(node));
        int nearest = -1;
        for (int i = 1; i < nodes.Count; i++)
            if (nearest < 0 || Weigh(0, i).MarginDb > Weigh(0, nearest).MarginDb) nearest = i;
        double margin = Weigh(0, nearest).MarginDb;
        return double.IsNegativeInfinity(margin) ? none
            : none with { State = Hop(0, nearest, false).Share > 0 ? RoadPictureState.NoWayOn : RoadPictureState.Weak, At = nodes[nearest], ShortDb = Math.Max(0, -margin) };

        RoadPicture Made(RoadPictureState state, PictureWayRule.Way found, bool narrow, Func<int, int, bool>? culprit)
        {
            var hops = new List<DataHop>();
            var takes = new Dictionary<RelayNode, int>();
            RelayNode? at = null;
            int needs = 0, free = 0;
            for (int i = 1; i < found.Path.Count; i++)
            {
                int a = found.Path[i - 1], b = found.Path[i], here = PictureWayRule.ChannelsAt(found.Path, i, (x, y) => Hop(x, y, narrow));
                Weighed one = Weigh(a, b);
                double bps = one.BeamBps > 0 ? one.BeamBps : Hop(a, b, narrow).Share * full;
                hops.Add(new DataHop(a == 0 ? one.From : nodes[a], nodes[b], bps, bps, one.BeamBps > 0));
                if (here > 0) takes[nodes[b]] = here;
                if (at == null && culprit?.Invoke(b, here) == true) (at, needs, free) = (nodes[b], here, Room(b));
            }
            double share = state == RoadPictureState.Shown ? found.Share : 0;
            return new RoadPicture(state, share, share * full, hops, at, 0, needs, free) { Takes = takes };
        }
    }

    /// <summary>Somebody at home watches: until it is looked at again it holds its channels, and the way there is drawn carrying it on the world map.</summary>
    public static void Watch(VehicleCaravan convoy, VehiclePawn vehicle, RoadPicture? picture)
    {
        if (watched is { } before && before.Vehicle != vehicle) StopWatching();
        if (picture is not { Shown: true, Home: { Owner: Map home } end })
        {
            StopWatching();
            return;
        }
        // Held since the look before this one, so the calls have had to do without.
        if (watched != null && ChannelKindDef.RoadPicture != null && picture.Takes.Count > 0 && Seen.Wants("radio.road-camera-held", vehicle))
            Seen.Note("radio.road-camera-held", vehicle, string.Join(", ", picture.Takes.Select(one => one.Key.Label + " " + one.Value)), null,
                new[] { new KeyValuePair<string, double>("channels", picture.Takes.Values.Sum()) });
        watched = (convoy, vehicle);
        int until = Find.TickManager.TicksGame + KeepTicks + 10, held = 0;
        if (ChannelKindDef.RoadPicture is { } kind)
        {
            RelayNodes.HoldPicture(Watcher, convoy, kind, picture.Takes.Where(one => one.Key.Owner is not Map).ToDictionary(one => one.Key.Owner, one => one.Value), until);
            // It comes in at a station only where radio brings it there.
            if (picture.Takes.ContainsKey(end)) PictureHolds.Hold(vehicle, end.End.Thing, until);
            else PictureHolds.Release(vehicle);
            held = picture.Takes.Values.Sum();
        }
        DataWays.Carry(home, convoy, new DataRadioWay(picture.Hops), until);
        int links = picture.Links;
        string how = picture.Hops.Count == 1 ? "straight" : picture.Hops.Any(hop => hop.B.Owner is ISpaceNode) ? "satellite" : links > 0 ? "microwave" : "radio relays";
        if (Seen.Wants("radio.road-camera", vehicle, how))
            Seen.Note("radio.road-camera", vehicle, convoy.LabelCap + " by " + string.Join(", ", picture.Hops.Select(hop => hop.B.Label)), how, new[]
            {
                new KeyValuePair<string, double>("share", picture.Share), new KeyValuePair<string, double>("microwaveLinks", links), new KeyValuePair<string, double>("channels", held),
            });
    }

    /// <summary>The window was closed, or its picture lost: every channel it held is free again.</summary>
    public static void StopWatching()
    {
        if (watched is not { } before) return;
        watched = null;
        RelayNodes.LetGo(Watcher);
        PictureHolds.Release(before.Vehicle);
    }

    // ---- In words ----

    /// <summary>How the picture comes home, or what keeps it from doing so and what would help, in a sentence or two.</summary>
    public static string Line(RoadPicture picture)
    {
        string at = picture.At?.Label ?? "", home = (picture.Home?.Owner as Map)?.Parent.LabelCap ?? "";
        string line = (picture.State switch
        {
            RoadPictureState.Shown when picture.Hops.Count == 1 => "PhobosRadioRoad_Straight".Translate(home.Named("HOME"), RadioData.Speed(picture.Bps).Named("SPEED")),
            RoadPictureState.Shown => "PhobosRadioRoad_Through".Translate(home.Named("HOME"), picture.Hops.Skip(1).Select(hop => hop.A.Label).ToCommaList(useAnd: true).Named("PLACES"),
                RadioData.Speed(picture.Bps).Named("SPEED")),
            RoadPictureState.NoWayOn => "PhobosRadioRoad_NoWayOn".Translate(at.Named("PLACE")),
            RoadPictureState.NoDataRelay => "PhobosRadioRoad_NoDataRelay".Translate(at.Named("PLACE")),
            RoadPictureState.NoRoom => "PhobosRadioRoad_NoRoom".Translate(at.Named("PLACE"), picture.Needs.Named("CHANNELS"), picture.Free.Named("FREE")),
            _ => picture.At == null ? "PhobosRadioRoad_NothingHears".Translate()
                : "PhobosRadioRoad_Weak".Translate(at.Named("PLACE"), Mathf.CeilToInt((float)picture.ShortDb).Named("DB")),
        }).Resolve();
        return picture is { Shown: true, Links: > 0 and var links } ? line + " " + "PhobosRadioRoad_Links".Translate(links.Named("LINKS")).Resolve() : line;
    }

    /// <summary>The button on a convoy with a camera, or null with none.</summary>
    public static Gizmo? Button(Caravan caravan)
    {
        if (caravan is not VehicleCaravan convoy) return null;
        VehiclePawn? working = In(convoy).FirstOrDefault(), vehicle = working ?? convoy.VehiclesListForReading.FirstOrDefault(CarriesCamera);
        if (vehicle == null) return null;
        string line = working != null ? Line(Of(convoy)) : "PhobosRadioRoad_CameraDown".Translate().Resolve();
        return new Command_Action
        {
            defaultLabel = "PhobosRadioRoad_Button".Translate(),
            defaultDesc = "PhobosRadioRoad_ButtonDesc".Translate(line.Named("LINE")),
            icon = RoadCameraTextures.Camera,
            action = () => Window_PhobosRoadCamera.Open(convoy, vehicle),
        };
    }

    // ---- What is in front of the camera ----

    /// <summary>What a vehicle of this convoy has ahead of it now.</summary>
    public static RoadScene Scene(VehicleCaravan convoy, VehiclePawn vehicle)
    {
        PlanetTile tile = convoy.Tile;
        VehicleCaravan_PathFollower? pather = convoy.vehiclePather;
        bool under = pather is { Moving: true } && pather.NextTile.Valid && pather.NextTile != tile;
        bool read = BiomeGround.TryRead(tile, out TileGround ground);
        (double mm, bool freezing) = BackboneWeather.Falling(tile, RadioRulesDef.Current);
        Color paint = vehicle.DrawColor;
        int now = Find.TickManager.TicksAbs;
        Settlement? town = under ? Find.WorldObjects.SettlementAt(pather!.NextTile) : null;
        return new RoadScene(tile.tileId, read ? (int)ground.Hilliness : 1, read ? CardArtRule.Ground(ground.Biome.defName) : CardGround.Grass,
            SurfaceAt(tile, under ? pather!.NextTile : PlanetTile.Invalid), GenCelestial.CelestialSunGlow(tile, now), GenDate.HourFloat(now, Find.WorldGrid.LongLatOf(tile).x))
        {
            RainMm = mm,
            Freezing = freezing,
            Snowed = read && ground.WinterOffset > 0f,
            TownNear = town == null ? -1 : 1 - pather!.nextTileCostLeft / Mathf.Max(1f, pather.nextTileCostTotal),
            Paint = (paint.r, paint.g, paint.b),
        };
    }

    /// <summary>What it drives on: the road to the next tile while it travels, or any road where it stands.</summary>
    static RoadSurface SurfaceAt(PlanetTile tile, PlanetTile next)
    {
        if (Find.WorldGrid[tile] is not SurfaceTile here) return RoadSurface.None;
        if (here.WaterCovered) return RoadSurface.Water;
        if (here.Roads is not { Count: > 0 } roads) return RoadSurface.None;
        RoadDef? road = null;
        foreach (SurfaceTile.RoadLink link in roads)
            if (next.Valid ? link.neighbor == next : road == null || link.road.priority > road.priority) road = link.road;
        return road == null ? RoadSurface.None : RoadView.SurfaceOf(road.defName);
    }

    /// <summary>How fast the road goes by on the screen, in metres a second [authored, for looks]: from a crawl to three times walking pace and more.</summary>
    public static float ScreenSpeed(VehicleCaravan convoy) =>
        VehicleMotion.Moving(convoy) ? 5f + 11f * AmbushRule.SpeedTerm(convoy.TicksPerMove, CaravanTicksPerMoveUtility.DefaultTicksPerMove) : 0f;
}
