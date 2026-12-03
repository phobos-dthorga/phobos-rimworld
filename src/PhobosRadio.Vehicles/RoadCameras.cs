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

namespace Phobos.Radio.Vehicles;

/// <summary>What first keeps a road camera's picture from home, the nearest to working last.</summary>
public enum RoadPictureState
{
    /// <summary>Nothing hears it well enough for a picture.</summary>
    Weak,
    /// <summary>A relay does, and no microwave link joins it to a home with a working station.</summary>
    NoWayOn,
    /// <summary>A relay does and has a way home, and no data relay to put the picture on it.</summary>
    NoDataRelay,
    /// <summary>Whatever hears it has too few channels, or too few that calls leave.</summary>
    NoRoom,
    Shown,
}

/// <summary>
/// How a convoy's road camera gets home, or why it does not. <paramref name="Share"/> is how much of the full picture arrives, 0 to 1;
/// <paramref name="At"/> what hears the convoy; <paramref name="ShortDb"/> how much more signal a picture would need there.
/// </summary>
public sealed record RoadPicture(RoadPictureState State, double Share, double Bps, RelayNode? From, RelayNode? At, RelayNode? Home, BackboneWay? Way, double ShortDb, int Needs)
{
    public bool Shown => State == RoadPictureState.Shown;
}

/// <summary>
/// The road cameras (Radio 0.180.0; docs/development/radio-data-links.md, slice 6 part 2): the camera of a remote control kit, or of a slow-scan console,
/// sends its moving picture home from the world map. The first hop is weighed in the picture mode a vehicle driven from a station uses, so it needs a
/// clear signal and two channels: straight to a home station, or to a relay mast or post with a data relay, whose microwave links take it home. It asks
/// for no channel: it takes what calls leave, as data does, and the convoy's own call goes with it.
/// <para>Cost: nothing until somebody asks (the window, an ambush, advice by radio); then one link sum for each pair of the convoy's radios with a home
/// station's antennas and the relays, kept <see cref="KeepTicks"/> ticks. Nothing runs on its own or is saved.</para>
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

    static RoadPicture Search(VehicleCaravan convoy)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        var none = new RoadPicture(RoadPictureState.Weak, 0, 0, null, null, null, null, double.PositiveInfinity, 0);
        if (DefDatabase<ChannelKindDef>.GetNamedSilentFail(RadioNet.PictureKindName)?.Mode is not { } mode) return none;
        List<RelayNode> starts = VehicleVoice.ConvoyNodes(convoy, ConvoyRadio.Mast(convoy)), homes = RelayNodes.HomeEnds();
        if (starts.Count == 0 || homes.Count == 0) return none;
        bool coarse = RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon;
        double full = PictureRule.FullBps(mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb);
        RoadPicture best = none;

        void Try(RelayNode at, bool relay)
        {
            RelayNode? from = null;
            double margin = double.NegativeInfinity;
            foreach (RelayNode start in starts)
            {
                if (LinkBudgetService.EvaluateWorld(start, at, rules, mode) is not { } link || link.MarginDb <= margin) continue;
                margin = link.MarginDb;
                from = start;
            }
            if (from == null) return;
            double served = PictureRule.Served(margin, mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb, rules.pictureLeastShare, coarse);
            int needs = Channels.PerUse(mode.bandwidthHz, relay ? rules.channelWidthHz : DataChannels.WidthHz(at.End.Thing));
            RelayNode? home = relay ? null : at;
            BackboneWay? way = null;
            RoadPictureState state;
            if (served <= 0) state = RoadPictureState.Weak;
            else
            {
                if (relay)
                {
                    // One microwave hop after the other, at the slowest one's speed, to the home it reaches fastest.
                    foreach (RelayNode end in homes)
                        if (Backbone.Fastest(at, end) is { } one && one.Worth > (way?.Worth ?? 0)) (way, home) = (one, end);
                    served = PictureRule.Onward(served, way?.Worth ?? 0, full, rules.pictureLeastShare, coarse);
                }
                int free = relay ? at.ChannelsOrRules - RelayNodes.HeldByOthers(at.Owner, convoy) : RadioNet.For((Map)at.Owner).ChannelsOf(at.End.Thing).Free;
                state = way == null && relay || served <= 0 ? RoadPictureState.NoWayOn
                    : relay && at.Owner is not IDataRelaySite { CarriesData: true } ? RoadPictureState.NoDataRelay
                    : free < needs ? RoadPictureState.NoRoom : RoadPictureState.Shown;
            }
            double share = state == RoadPictureState.Shown ? served : 0, shortDb = System.Math.Max(0, -margin);
            // The clearest picture, and straight home before a relay; with none, whatever comes nearest to one.
            bool better = state != best.State ? state > best.State : state == RoadPictureState.Shown ? share > best.Share + 0.001 : shortDb < best.ShortDb;
            if (better) best = new RoadPicture(state, share, share * full, from, at, home, way, shortDb, needs);
        }

        foreach (RelayNode end in homes) Try(end, relay: false);
        foreach (RelayNode node in RelayNodes.All())
            if (node.Owner is IDataRelaySite) Try(node, relay: true);
        return best;
    }

    /// <summary>Somebody at home watches: the way there is drawn carrying it on the world map until it is looked at again.</summary>
    public static void Watch(VehicleCaravan convoy, VehiclePawn vehicle, RoadPicture picture)
    {
        if (!picture.Shown || picture.From is not { } from || picture.At is not { } at || picture.Home is not { Owner: Map home } end) return;
        var hops = new List<DataHop> { new(from, at, picture.Bps, picture.Bps, false) };
        if (picture.Way is { } way) hops.Add(new DataHop(at, end, way.Worth, way.Worth, true));
        DataWays.Carry(home, convoy, new DataRadioWay(hops), Find.TickManager.TicksGame + KeepTicks + 10);
        string how = picture.Way == null ? "straight" : "microwave";
        if (Seen.Wants("radio.road-camera", vehicle, how))
            Seen.Note("radio.road-camera", vehicle, convoy.LabelCap + " at " + at.Label, how, new[]
            {
                new KeyValuePair<string, double>("share", picture.Share), new KeyValuePair<string, double>("microwaveLinks", picture.Way?.Hops ?? 0),
            });
    }

    // ---- In words ----

    /// <summary>How the picture comes home, or what keeps it from doing so and what would help, in a sentence or two.</summary>
    public static string Line(RoadPicture picture)
    {
        string at = picture.At?.Label ?? "", home = (picture.Home?.Owner as Map)?.Parent.LabelCap ?? "";
        return (picture.State switch
        {
            RoadPictureState.Shown when picture.Way == null => "PhobosRadioRoad_Straight".Translate(at.Named("HOME"), RadioData.Speed(picture.Bps).Named("SPEED")),
            RoadPictureState.Shown => "PhobosRadioRoad_ByMicrowave".Translate(at.Named("PLACE"), home.Named("HOME"), picture.Way!.Hops.Named("LINKS"),
                RadioData.Speed(picture.Bps).Named("SPEED")),
            RoadPictureState.NoWayOn => "PhobosRadioRoad_NoWayOn".Translate(at.Named("PLACE")),
            RoadPictureState.NoDataRelay => "PhobosRadioRoad_NoDataRelay".Translate(at.Named("PLACE")),
            RoadPictureState.NoRoom => "PhobosRadioRoad_NoRoom".Translate(at.Named("PLACE"), picture.Needs.Named("CHANNELS")),
            _ => picture.At == null ? "PhobosRadioRoad_NothingHears".Translate()
                : "PhobosRadioRoad_Weak".Translate(at.Named("PLACE"), Mathf.CeilToInt((float)picture.ShortDb).Named("DB")),
        }).Resolve();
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
        return new RoadScene(tile.tileId, read ? (int)ground.Hilliness : 1, read ? QslArtRule.Ground(ground.Biome.defName) : QslGround.Grass,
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
