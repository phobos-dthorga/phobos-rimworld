using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The player's vehicles whose own radars transmit now (Radio 0.257.0): on maps, in flight and in convoys on the world map. Kept
/// <see cref="KeepTicks"/>, so the world map's marks, the pictures sent home and the hearing all read one list. Since Radio 0.568.0 those that look
/// without sending, by heat, are gathered in the same pass (<see cref="Looking"/>).
/// <para>Cost: a pass over the maps' pawns, the world's flights and the convoys' vehicles, at most once every <see cref="KeepTicks"/>, and only when asked.</para>
/// </summary>
public static class CarriedRadarFleet
{
    const int KeepTicks = 60;

    static readonly List<VehiclePawn> transmitting = new(), looking = new();
    static int gathered = -999999;
    static readonly PerGame game = new(() => gathered = -999999);

    public static List<VehiclePawn> Transmitting()
    {
        Gather();
        return transmitting;
    }

    /// <summary>Those that see anything now, by a radar that transmits or by heat, which sends nothing (Radio 0.568.0; JS10).</summary>
    public static List<VehiclePawn> Looking()
    {
        Gather();
        return looking;
    }

    static void Gather()
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (now - gathered < KeepTicks && now >= gathered) return;
        gathered = now;
        transmitting.Clear();
        looking.Clear();
        Each(static vehicle =>
        {
            bool sends = CarriedRadars.AnyTransmits(vehicle);
            if (sends) transmitting.Add(vehicle);
            if (sends || AircraftSensors.Working(vehicle, SensorKind.HeatWarning) != null) looking.Add(vehicle);
        });
    }

    /// <summary>
    /// Every vehicle of the player's that could carry a device now: standing on a map, in flight over the world map, or in a convoy (Radio 0.257.0
    /// for the radars; Radio 0.262.0 shares it with the direction-finding sets). A convoy's ground surveillance mast, raised at a halt,
    /// transmits too; the hearing missed it until 0.257.0.
    /// </summary>
    public static void Each(System.Action<VehiclePawn> act)
    {
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
                if (pawns[i] is VehiclePawn { Faction.IsPlayer: true } vehicle) act(vehicle);
        }
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is AerialVehicleInFlight { Flying: true, Vehicle: { Faction.IsPlayer: true } flying }) act(flying);
            else if (place is VehicleCaravan convoy && convoy.Faction == Faction.OfPlayer)
                foreach (VehiclePawn vehicle in convoy.VehiclesListForReading) act(vehicle);
        }
    }

    /// <summary>The world object a vehicle is part of now: its flight, its convoy, or the map it stands on; null with none.</summary>
    public static WorldObject? PlaceOf(VehiclePawn vehicle) =>
        VehicleDevices.FlightOf(vehicle) is { } flight ? flight : vehicle.GetVehicleCaravan() is { } convoy ? convoy : vehicle.MapHeld?.Parent;
}

/// <summary>
/// A vehicle's own radar picture as its radios bring it home (Radio 0.257.0; RMV7's second half in docs/development/radar-on-the-move.md): the
/// plots it holds, with whose they are where it has told them apart. It comes over any radio of the vehicle's that reaches the home's stations,
/// through relays (<see cref="RelayNodes.BestChain"/>, the search a far colony's radar data link uses) [A: no data link part to fit, since plots
/// are small]; while data links follow the signal, as often as its way's speed carries a whole picture. A vehicle standing on that home's map
/// sends it at once. Since Radio 0.570.0 (JS14) one whose data net reaches the home by a wide link sends it by that, at that link's speed, before any radio is
/// tried, and what its net sees comes with it.
/// </summary>
public sealed class CarriedSentPicture : SentPicture
{
    public readonly VehiclePawn Vehicle;
    public readonly Map Home;
    /// <summary>Its radios reach the home now, at the last look.</summary>
    public bool Reached;

    public CarriedSentPicture(VehiclePawn vehicle, Map home) => (Vehicle, Home) = (vehicle, home);

    public override bool Coming => Reached && !Vehicle.Destroyed && Sends(Vehicle);

    /// <summary>Whether it has a picture to send and may send it: nothing goes out while it keeps silent.</summary>
    internal static bool Sends(VehiclePawn vehicle) => !EmissionControl.Silent(vehicle) && CarriedRadarFleet.Looking().Contains(vehicle);

    public override string? Sender => Vehicle.LabelShort;

    public override bool Sees(RadarTarget target, RadioRulesDef rules)
    {
        foreach (RadarTarget held in Held)
            if (held.Key == target.Key) return true;
        return false;
    }

    /// <summary>
    /// What its own picture holds, as targets the home reads as its own: one the vehicle has told apart comes known (its standing towards the
    /// colony decides friend or foe, as for a civil aircraft), and one still unknown is told apart at home in time.
    /// </summary>
    public override void Take(PlanetTile home, RadioRulesDef rules)
    {
        if (CarriedRadarPictures.Look(Vehicle) is not { } picture) return;
        foreach (RadarContact contact in picture.Contacts)
        {
            if (!contact.Tile.Valid || !WorldPlaces.SameLayer(home, contact.Tile)) continue;
            bool known = contact.Identity != RadarIdentity.Unknown;
            Held.Add(new RadarTarget(contact.Key, contact.Tile, contact.HeightMetres, 0.0, contact.Faction, contact.Label, contact.Kind, false)
            {
                Civil = known,
                Ordinary = contact.Ordinary,
                At = contact.At,
                Unknown = known ? null : contact.Label,
            });
        }
        if (Held.Count > 0 && Seen.Wants("radio.carried-radar-home", Vehicle))
            Seen.Note("radio.carried-radar-home", Vehicle, Held.Count + " to " + Home.Parent.LabelCap, null,
                new[] { new KeyValuePair<string, double>("bps", Bps), new KeyValuePair<string, double>("everyTicks", RefreshTicks) });
    }
}

/// <summary>
/// The vehicles' pictures sent to each home (Radio 0.257.0): one kept for each vehicle and home, so it remembers when it last came, and its
/// way home looked at again each time the home asks (every 250 ticks, only while somebody looks at that home's radar picture).
/// <para>Cost: nothing while no vehicle of ours sees anything of its own. Otherwise, every 250 ticks for each home looked at, one relay search for each vehicle
/// that transmits away from it (<see cref="RelayNodes.BestChain"/>, as a far colony's radar data link asks once a game hour).</para>
/// </summary>
public sealed class CarriedPictureSource : ISentPictureSource
{
    static readonly Dictionary<(VehiclePawn, Map), CarriedSentPicture> pictures = new();
    static readonly PerGame game = new(() => pictures.Clear());

    public void Collect(Map home, List<SentPicture> into)
    {
        game.Check();
        List<VehiclePawn> fleet = CarriedRadarFleet.Looking();
        if (fleet.Count == 0) return;
        if (pictures.Count > 64) pictures.RemoveAll(pair => pair.Key.Item1.Destroyed || !Find.Maps.Contains(pair.Key.Item2));
        List<RelayNode>? homeEnds = null, relays = null;
        foreach (VehiclePawn vehicle in fleet)
        {
            if (!CarriedSentPicture.Sends(vehicle)) continue;
            if (!pictures.TryGetValue((vehicle, home), out CarriedSentPicture? picture)) pictures[(vehicle, home)] = picture = new CarriedSentPicture(vehicle, home);
            Link(picture, home, ref homeEnds, ref relays);
            if (picture.Reached) into.Add(picture);
        }
    }

    static void Link(CarriedSentPicture picture, Map home, ref List<RelayNode>? homeEnds, ref List<RelayNode>? relays)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        (picture.Bps, picture.RefreshTicks, picture.Reached) = (0, 0, false);
        VehiclePawn vehicle = picture.Vehicle;
        if (vehicle.Spawned && vehicle.Map == home)
        {
            picture.Reached = true;
            return;
        }
        if (DataLinks.HomeBps(vehicle, home) is { } bps)
        {
            picture.Reached = true;
            if (RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon)
            {
                picture.Bps = bps;
                picture.RefreshTicks = PictureRule.RefreshTicks(rules.radarPictureKilobytes * 8000.0, bps, rules.radarPictureSlowestTicks);
            }
            if (Seen.Wants("radio.data-link-home", vehicle))
                Seen.Note("radio.data-link-home", vehicle, home.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("bps", bps), new KeyValuePair<string, double>("everyTicks", picture.RefreshTicks) });
            return;
        }
        // Radio 0.571.0 (JS18): told to be quiet, it sends nothing every way, so a plot goes home by its links' net or not at all.
        if (!EmissionControl.Open(vehicle)) return;
        List<RelayNode> starts = Ends(vehicle);
        homeEnds ??= RelayNodes.HomeEnds(home);
        if (starts.Count == 0 || homeEnds.Count == 0) return;
        relays ??= RelayNodes.All().ToList();
        if (RelayNodes.BestChain(starts, homeEnds, relays, leaseHolder: (vehicle, home, "PhobosCarriedRadarLink")) is not { } way) return;
        picture.Reached = true;
        if (RadioMod.Settings.dataSpeed != DataSpeedChoice.Shannon) return;
        picture.Bps = RelayNodes.CarriedBps(way.chain, way.nodes, rules.radarPictureMode, rules);
        picture.RefreshTicks = PictureRule.RefreshTicks(rules.radarPictureKilobytes * 8000.0, picture.Bps, rules.radarPictureSlowestTicks);
    }

    /// <summary>The radios the vehicle sends from: its flight's, its convoy's, or its own where it stands on a map.</summary>
    internal static List<RelayNode> Ends(VehiclePawn vehicle)
    {
        if (VehicleDevices.FlightOf(vehicle) is { } flight) return FlightRadio.Ends(flight);
        if (vehicle.GetVehicleCaravan() is { } convoy) return ConvoyReachSource.ConvoyEnds(convoy, ConvoyRadio.Mast(convoy));
        return vehicle.Spawned ? ParkedRadio.Ends(vehicle) : new List<RelayNode>();
    }
}

/// <summary>
/// A truck with its ground surveillance mast up beside a road (Radio 0.546.0; docs/development/raid-warnings.md, RH13): it sees raiders on foot pass, and calls home
/// by its own radios. Not one standing at the home the raid goes for: that home's own radars are asked.
/// </summary>
public sealed class RadarTruckPickets : IRaidPicketSource
{
    public IEnumerable<RaidPicket> Pickets(Map home)
    {
        foreach (VehiclePawn vehicle in CarriedRadarFleet.Transmitting())
            if (CarriedRadars.Of(vehicle) is { seesGround: true } radar && !(vehicle.Spawned && vehicle.Map == home) && CarriedRadars.Place(vehicle, radar) is { Valid: true } place)
                yield return new RaidPicket(vehicle, vehicle.LabelCap, place.tile, tile => CarriedRadarPictures.SeesOnFoot(vehicle, tile), () => CarriedPictureSource.Ends(vehicle));
    }
}

/// <summary>
/// A vehicle's own radar contacts on the world map (Radio 0.257.0; RMV7 in docs/development/radar-on-the-move.md), as a home's are
/// (<see cref="RadarMarks"/>): labelled, clickable, real objects beside the game's own icon. Whatever a home's radars already mark is not marked
/// twice. Its label shows while the vehicle's flight or convoy is selected; selected, its pane says which vehicle sees it, and its buttons are
/// follow and the vehicle's scope. Presentation only.
/// <para>Cost: nothing unless the planet is shown and a radar of ours transmits; then a mark for each contact a frame, from each vehicle's picture,
/// worked out at most every 30 ticks.</para>
/// </summary>
public static class CarriedRadarMarks
{
    public static void Mark(HashSet<object> keys)
    {
        List<VehiclePawn> fleet = CarriedRadarFleet.Looking();
        if (fleet.Count == 0) return;
        int marked = 0;
        foreach (VehiclePawn vehicle in fleet)
        {
            if (CarriedRadarPictures.Look(vehicle) is not { Place.Valid: true } picture) continue;
            WorldObject? owner = CarriedRadarFleet.PlaceOf(vehicle);
            foreach (RadarContact contact in picture.Contacts)
            {
                // What another told it (Radio 0.570.0) is marked by the one that sees it.
                if (contact.Found == ContactSense.Link || !keys.Add(contact.Key)) continue;
                KitGlobe.Mark(RadarMarks.For(contact, picture.Place.tile, owner, new CarriedContactSelection(contact, vehicle, picture)));
                marked++;
            }
        }
        if (marked > 0 && Seen.Wants("radio.carried-radar-marks", fleet[0])) Seen.Note("radio.carried-radar-marks", fleet[0], marked + " marked from " + fleet.Count + " vehicles");
    }
}

/// <summary>What the selected mark shows for a contact a vehicle's own radar sees: what it is, friend or foe, height, which vehicle sees it, since when.</summary>
internal sealed class CarriedContactSelection : IKitGlobeSelection
{
    readonly RadarContact contact;
    readonly VehiclePawn vehicle;
    readonly CarriedRadarPicture picture;

    public CarriedContactSelection(RadarContact contact, VehiclePawn vehicle, CarriedRadarPicture picture) => (this.contact, this.vehicle, this.picture) = (contact, vehicle, picture);

    public string Inspect()
    {
        var lines = new List<string>
        {
            "PhobosRadarMark_What".Translate(("PhobosRadarMark_Kind" + contact.Kind).Translate().Named("KIND"),
                ("PhobosRadar_Identity" + contact.Identity).Translate().Named("IDENTITY")).Resolve(),
        };
        if (contact.Kind is not (RadarContactKind.Ground or RadarContactKind.Vessel)) lines.Add("PhobosRadarMark_Height".Translate(contact.HeightMetres.ToString("0").Named("HEIGHT")).Resolve());
        lines.Add((contact.Found == ContactSense.Heat ? "PhobosRadarMark_SeenByHeat" : "PhobosRadarMark_SeenByVehicle").Translate(vehicle.LabelShort.Named("VEHICLE"), AirDefence.Distance(contact.RangeMetres).Named("RANGE"),
            RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING")).Resolve());
        if (picture.firstSeen.TryGetValue(contact.Key, out int first))
            lines.Add("PhobosRadarMark_Since".Translate((Find.TickManager.TicksGame - first).ToStringTicksToPeriod().Named("AGO")).Resolve());
        if (Seen.Wants("radio.carried-radar-mark-selected", vehicle)) Seen.Note("radio.carried-radar-mark-selected", vehicle, contact.Title);
        return string.Join("\n", lines);
    }

    public IEnumerable<Gizmo> Gizmos()
    {
        yield return RadarMarkButtons.Follow();
        foreach (Gizmo gizmo in CarriedRadarButtons.For(vehicle)) yield return gizmo;
    }
}
