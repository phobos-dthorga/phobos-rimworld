using System.Collections.Generic;
using Phobos.Framework.Emitters;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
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

/// <summary>
/// What a vehicle's own radar sees now (slice 11 of the 6 Dec 2026 round; RMV6 and RMV7 in docs/development/radar-on-the-move.md): the third
/// kind of radar picture, beside a colony's and a far one, worked out from the vehicle's own antenna wherever it is (<see cref="CarriedRadars"/>).
/// </summary>
public sealed class CarriedRadarPicture
{
    /// <summary>Everything it knows of now: what its own sensors see, and since Radio 0.570.0 what others tell it by data link.</summary>
    public readonly List<RadarContact> Contacts = new();
    /// <summary>What its own sensors see, which is what it tells others (JS14).</summary>
    internal readonly List<RadarContact> Own = new();
    /// <summary>Where its antenna was at the last look.</summary>
    public DevicePlace Place = DevicePlace.Nowhere;
    /// <summary>Which way it looked, in degrees from north: the vehicle's heading.</summary>
    public float HeadingDegrees;
    /// <summary>Whether a radar of its own looks now, and how far its heat sensor sees an aircraft at full power from here, in metres; 0 with none working
    /// (Radio 0.568.0).</summary>
    public bool ByRadar;
    public double HeatMetres;
    /// <summary>The rain where it is, in mm an hour: its map's, or over the world map the tile's beneath (UA11); null where it has no place.</summary>
    public float? RainMmPerHour;
    /// <summary>The farthest it would see a fighter of 5 m² at its own height, in metres: the scope's scale.</summary>
    public double FighterMetres;
    /// <summary>How far it still sees through a hostile jammer on its map (UA27, Radio 0.372.0: the burn-through sum, as the colony's radars'),
    /// in metres; infinite where none jams it.</summary>
    public double ThroughMetres = double.PositiveInfinity;

    internal int lookedTick = -999999, ownTick = -999999;
    internal Vector3? lastAt;
    internal readonly Dictionary<object, int> firstSeen = new();
    /// <summary>What it saw and sees no more (UA2): each where it was last seen, <see cref="RadarContact.AgeTicks"/> since then, for as long as
    /// the colony's tracks remember a lost contact (<see cref="RadarTracks.TrailTicks"/>). Derived, never saved.</summary>
    public readonly List<RadarContact> Lost = new();
    internal readonly Dictionary<object, CarriedPlot> plots = new();
}

/// <summary>A contact's last two plots on a vehicle's own picture (UA2): on the globe, or in cells over the map it stands over.</summary>
internal sealed class CarriedPlot
{
    public Vector3 At, Before;
    public int Tick, BeforeTick = -1;
    public bool Cells;
    public RadarContact Last = null!;
}

/// <summary>
/// A vehicle's own radar picture, worked out by the same two-way sum as the colony's radars (RMV6, through D'thorga Framework's core
/// <c>RadarRule</c>): from its antenna at its mount, mast or cruising height; looking down from height, or at anything low, the ground's
/// clutter costs it as it costs a home radar with no moving-target filter (RD4's rule, [A]: these sets have none); rain where it is (on a
/// map) shortens it; the horizon and high ground between hide what they hide. A nose radar looks in a sector ahead; a weather radar shows
/// aircraft only close. Its own aircraft is never a contact.
/// <para>Radio 0.568.0 (JS7, JS8, JS10 and JS12 in docs/development/vehicle-f35b-signature-sensors.md): every radar it carries looks, each by its own sum and
/// sector, and at less power while it is turned down; and a heat sensor adds what is hot, in the same picture, each contact with what found it. A heat
/// sensor sends nothing, so it sees with the radars silent.</para>
/// <para>Radio 0.570.0 (JS14): and what the others in its data net see by their own sensors, told once each (<see cref="DataLinks"/>). A look at one is then a look at
/// each of its net, at the same throttle, however many ask.</para>
/// <para>Cost: nothing while nobody looks. Worked out only while its scope is open, at most every <c>radarLookTicks</c> (30), from the shared
/// list of what flies (<see cref="RadarTargets.InFlight"/>, gathered once a tick for every radar).</para>
/// <para>Since Radio 0.257.0 its contacts are drawn on the world map (<see cref="CarriedRadarMarks"/>) and its picture is sent home over its
/// radios (<see cref="CarriedSentPicture"/>). Not built yet: its rain over the world map; a weather radar's high ground ahead. Each is owed in the record.</para>
/// </summary>
public static class CarriedRadarPictures
{
    /// <summary>The size of the fighter a scope's scale is set by, in m², and its height, in metres (as the colony scope's).</summary>
    const double FighterSquareMetres = 5.0, FighterMetres = 3000.0;

    /// <summary>What a convoy or caravan on the move is to a ground surveillance radar (slice 21, RMV4) [authored]: its echo in m², a convoy of
    /// vehicles about a truck's, people and animals on foot about a few people's; and its height, in metres, for the horizon.</summary>
    const double ConvoySquareMetres = 10.0, OnFootSquareMetres = 2.0, GroundTargetMetres = 2.5;
    /// <summary>A boat to a marine radar (slice 22) [authored]: the coasters' own figures (<see cref="SeaTrafficTargets"/>), kept there once.</summary>
    const double VesselSquareMetres = SeaTrafficTargets.SquareMetres, VesselTargetMetres = SeaTrafficTargets.HeightMetres;

    static readonly Dictionary<VehiclePawn, CarriedRadarPicture> pictures = new();
    static readonly PerGame game = new(() => pictures.Clear());

    /// <summary>Whether it carries anything that gives a picture: a radar, a heat sensor, or a data link, by which others tell it what they see.</summary>
    public static bool Offered(VehiclePawn vehicle) =>
        CarriedRadars.Of(vehicle) != null || AircraftSensors.First(vehicle, SensorKind.HeatWarning) != null || DataLinks.Carries(vehicle);

    static readonly List<CarriedRadarExtension> radars = new();
    static readonly HashSet<object> held = new();

    /// <summary>Its picture now, or null with nothing carried that gives one.</summary>
    public static CarriedRadarPicture? Look(VehiclePawn vehicle)
    {
        game.Check();
        // UA33 (Radio 0.366.0): a pulse tripped the vehicle's sets, its radar among them: no picture until it is back.
        if (!Offered(vehicle) || RadioPulse.Tripped(vehicle)) return null;
        int now = Find.TickManager.TicksGame;
        RadioRulesDef rules = RadioRulesDef.Current;
        CarriedRadarPicture picture = OwnLook(vehicle, now, rules);
        if (now - picture.lookedTick < rules.radarLookTicks && now >= picture.lookedTick) return picture;
        picture.lookedTick = now;
        picture.Contacts.Clear();
        picture.Contacts.AddRange(picture.Own);
        Told(vehicle, picture, now, rules);
        Follow(picture, picture.Place, now);
        return picture;
    }

    /// <summary>Its picture with its own sensors looked through lately, by whoever asks first: itself, or another of its data net.</summary>
    static CarriedRadarPicture OwnLook(VehiclePawn vehicle, int now, RadioRulesDef rules)
    {
        if (!pictures.TryGetValue(vehicle, out CarriedRadarPicture? picture))
        {
            if (pictures.Count > 32) pictures.RemoveAll(p => p.Key.Destroyed);
            pictures[vehicle] = picture = new CarriedRadarPicture();
        }
        if (now - picture.ownTick < rules.radarLookTicks && now >= picture.ownTick) return picture;
        picture.ownTick = now;
        Work(vehicle, CarriedRadars.Of(vehicle), picture, now, rules);
        return picture;
    }

    static readonly HashSet<object> known = new();

    /// <summary>
    /// What the others in its data net see and it does not (Radio 0.570.0; JS14): each thing once, from whoever tells it first, with its bearing and range from
    /// here and whose it is as the one that sees it has told it apart. Its own aircraft is never a contact.
    /// </summary>
    static void Told(VehiclePawn vehicle, CarriedRadarPicture picture, int now, RadioRulesDef rules)
    {
        IReadOnlyList<VehiclePawn> tellers = DataLinks.Tellers(vehicle);
        if (tellers.Count == 0 || !picture.Place.Valid) return;
        known.Clear();
        foreach (RadarContact own in picture.Own) known.Add(own.Key);
        DevicePlace place = picture.Place;
        object? flight = VehicleDevices.FlightOf(vehicle);
        Vector3 here = picture.lastAt ?? Find.WorldGrid.GetTileCenter(place.tile);
        int told = 0;
        for (int i = 0; i < tellers.Count; i++)
        {
            VehiclePawn teller = tellers[i];
            if (teller.Destroyed || RadioPulse.Tripped(teller)) continue;
            foreach (RadarContact contact in OwnLook(teller, now, rules).Own)
            {
                if (contact.Key == vehicle || contact.Key == flight || !contact.Tile.Valid || !WorldPlaces.SameLayer(place.tile, contact.Tile) || !known.Add(contact.Key)) continue;
                (float bearing, double metres) = From(vehicle, place, here, contact, rules);
                if (!picture.firstSeen.ContainsKey(contact.Key)) picture.firstSeen[contact.Key] = now;
                picture.Contacts.Add(new RadarContact
                {
                    Key = contact.Key, Found = ContactSense.Link, By = teller.LabelShort, Kind = contact.Kind, Identity = contact.Identity, Label = contact.Label,
                    Faction = contact.Faction, BearingDegrees = bearing, RangeMetres = metres, HeightMetres = contact.HeightMetres, Tile = contact.Tile, At = contact.At,
                    Ordinary = contact.Ordinary, Rough = contact.Rough,
                });
                told++;
            }
        }
        if (told > 0 && Seen.Wants("radio.data-link-contact", vehicle, picture.ByRadar ? "radar on" : "radar silent"))
            Seen.Note("radio.data-link-contact", vehicle, picture.Contacts[picture.Contacts.Count - 1].Title + " by " + picture.Contacts[picture.Contacts.Count - 1].By,
                picture.ByRadar ? "radar on" : "radar silent",
                new[] { new KeyValuePair<string, double>("told", told), new KeyValuePair<string, double>("own", picture.Own.Count), new KeyValuePair<string, double>("tellers", tellers.Count) });
    }

    /// <summary>Which way and how far another's contact is from here: by the cells of the map both stand over, else over the globe.</summary>
    static (float Bearing, double Metres) From(VehiclePawn vehicle, DevicePlace place, Vector3 here, RadarContact contact, RadioRulesDef rules)
    {
        if (place.OnMap && contact.Key is Thing { Spawned: true } thing && thing.Map == place.map)
        {
            Vector3 offset = (thing.Position - vehicle.Position).ToVector3();
            return ((Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f, offset.magnitude * RadioMod.Settings.metresPerCell);
        }
        (float bearing, float tiles) = contact.At is { } at ? RadarPlaces.From(here, at)
            : (place.tile == contact.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(place.tile, contact.Tile), WorldPlaces.TilesApart(place.tile, contact.Tile));
        return (bearing, tiles * rules.radarMetresPerWorldTile);
    }

    /// <summary>How high a heat sensor sits on an aircraft standing on the ground, in metres [authored].</summary>
    const float SensorMountMetres = 2f;

    static void Work(VehiclePawn vehicle, CarriedRadarExtension? first, CarriedRadarPicture picture, int now, RadioRulesDef rules)
    {
        picture.Own.Clear();
        picture.ByRadar = false;
        picture.HeatMetres = 0.0;
        picture.FighterMetres = 0.0;
        DevicePlace place = first != null ? CarriedRadars.Place(vehicle, first) : VehicleDevices.PlaceOf(vehicle, SensorMountMetres);
        picture.Place = place;
        if (!place.Valid)
        {
            picture.RainMmPerHour = null;
            return;
        }
        // UA11 (Radio 0.372.0): over the world map, the rain the links' weather makes up for the tile beneath (BackboneWeather); snow counts dry.
        picture.RainMmPerHour = place.map != null ? BackboneWeather.RainRateOn(place.map) * rules.radarRainMmPerHourPerRainRate
            : BackboneWeather.Falling(place.tile, rules) is var falling && !falling.Freezing ? (float)falling.Mm : 0f;
        if (place.map == null && picture.RainMmPerHour > 0.05f && Seen.Wants("radio.carried-radar-world-rain", vehicle))
            Seen.Note("radio.carried-radar-world-rain", vehicle, values: new List<KeyValuePair<string, double>> { new("mm", picture.RainMmPerHour.Value) });
        AerialVehicleInFlight? flight = VehicleDevices.FlightOf(vehicle);
        Vector3 here = flight != null ? flight.DrawPos : Find.WorldGrid.GetTileCenter(place.tile);
        if (place.OnMap) picture.HeadingDegrees = vehicle.FullRotation.AsAngle;
        else if (picture.lastAt is { } before && (here - before).sqrMagnitude > 1e-8f) picture.HeadingDegrees = RadarPlaces.From(before, here).Bearing;
        picture.lastAt = here;
        picture.ThroughMetres = double.PositiveInfinity;
        held.Clear();
        CarriedRadars.All(vehicle, radars);
        for (int i = 0; i < radars.Count; i++)
            Radar(vehicle, radars[i], picture, i == 0 ? place : CarriedRadars.Place(vehicle, radars[i]), here, flight, now, rules);
        Heat(vehicle, picture, place, here, flight, now, rules);
        if (picture.firstSeen.Count > 256) picture.firstSeen.Clear();
    }

    /// <summary>Adds a contact, unless another of its sensors holds it already.</summary>
    static void Add(CarriedRadarPicture picture, RadarContact contact)
    {
        if (held.Add(contact.Key)) picture.Own.Add(contact);
    }

    /// <summary>What one of its radars sees now, by its own sum, at the power it sends.</summary>
    static void Radar(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, DevicePlace place, Vector3 here, AerialVehicleInFlight? flight,
        int now, RadioRulesDef rules)
    {
        float watts = CarriedRadars.Watts(vehicle, radar), sector = CarriedRadars.Sector(vehicle, radar);
        double floor = NoiseFloor.ThermalDbm(radar.bandwidthHz, radar.noiseFigureDb), peak = Decibels.FromWatts(watts);
        double rain = picture.RainMmPerHour ?? 0.0;
        // UA27: a hostile jammer on its map drowns all but what is near, as it does a radar station's (RadarJamming, RD5).
        double through = place.OnMap ? RadarJamming.ThroughMetres(vehicle, RadarJamming.Resistance(vehicle, watts, radar.gainDbi)) : double.PositiveInfinity;
        // Of several radars, what the scope says is the first one's.
        if (radar == radars[0]) picture.ThroughMetres = through;
        if (!double.IsPositiveInfinity(through) && Seen.Wants("radio.carried-radar-burn-through", vehicle))
            Seen.Note("radio.carried-radar-burn-through", vehicle, values: new List<KeyValuePair<string, double>> { new("metres", through) });
        picture.FighterMetres = System.Math.Max(picture.FighterMetres, Reach(radar, peak, floor, FighterSquareMetres, FighterMetres, place.heightMetres, rain, rules, through));
        if (!CarriedRadars.Transmitting(vehicle, radar)) return;
        picture.ByRadar = true;
        int before = picture.Own.Count;
        foreach (RadarTarget target in RadarTargets.InFlight())
        {
            if (!WorldPlaces.SameLayer(place.tile, target.Tile) || target.Key == (object?)flight || target.Key == vehicle) continue;
            // Radio 0.357.0 (LR38): traders on the road are for the radars that look at the ground (RMV4's mast), at the mast's own sum.
            if (target.Kind == RadarContactKind.Ground && !radar.seesGround) continue;
            // Radio 0.399.0 (LR41): coasters at sea are for the marine radar only.
            if (target.Kind == RadarContactKind.Vessel && !radar.seesVessels) continue;
            (float bearing, float tiles) = target.At is { } at ? RadarPlaces.From(here, at)
                : (place.tile == target.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(place.tile, target.Tile), WorldPlaces.TilesApart(place.tile, target.Tile));
            if (!SensorRule.Covers(picture.HeadingDegrees, sector, bearing)) continue;
            double metres = tiles * rules.radarMetresPerWorldTile;
            if (metres > Reach(radar, peak, floor, target.SquareMetres, target.HeightMetres, place.heightMetres, rain, rules, through)) continue;
            if (MapComponent_PhobosRadar.Shadowed(place.tile, target.Tile, place.heightMetres, target.HeightMetres, metres, rules)) continue;
            if (!picture.firstSeen.ContainsKey(target.Key)) picture.firstSeen[target.Key] = now;
            if (target.Key is WorldObject_PhobosShip coaster) SeaTraffic.SeenByRadar(coaster);
            RadarIdentity identity = target.Civil ? MapComponent_PhobosRadar.Standing(target.Faction)
                : MapComponent_PhobosRadar.Identify(target.Faction, target.Transponder, now - picture.firstSeen[target.Key], null, rules);
            Add(picture, new RadarContact
            {
                Key = target.Key,
                Kind = target.Kind,
                Identity = identity,
                Label = identity == RadarIdentity.Unknown && target.Unknown is { } unknown ? unknown : target.Label,
                Faction = target.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = target.Ordinary,
                At = target.At,
                HeightMetres = target.HeightMetres,
                Tile = target.Tile,
            });
        }
        if (radar.seesGround) Ground(vehicle, radar, picture, place, here, peak, floor, rain, now, rules, through);
        if (radar.seesVessels) Vessels(vehicle, radar, picture, place, here, peak, floor, rain, now, rules, through);
        if (place.OnMap) OverMap(vehicle, radar, picture, place, peak, floor, rain, now, rules, sector, through);

        if (picture.Own.Count > before && Seen.Wants("radio.carried-radar-contact", vehicle, radar.kind.ToString()))
            Seen.Note("radio.carried-radar-contact", vehicle, picture.Own.Count - before + " in sight, " + place.heightMetres.ToString("0") + " m up", radar.kind.ToString());
    }

    /// <summary>
    /// What its heat sensor sees now (Radio 0.568.0; JS10): aircraft by how hot their engines run (<see cref="AircraftSignature.Heat"/>; about 9 with an open
    /// afterburner against 1 at full power, so seen three times as far), missiles by their motors and pods by their fall, all round, by <see cref="SensorRule.HeatMetres"/>. Fog and rain on a map
    /// shorten it; high ground and the horizon hide. An aircraft of a town's sky whose engines nobody models counts as one at full power [A].
    /// <para>[A], a labelled simplification: it places what it sees, where one such sensor alone gives a direction and only a rough distance. It never tells
    /// whose it is by a transponder, which takes a radar's question; civil flights, which tell everyone, are known.</para>
    /// <para>Cost: as the radar's look, over the same lists, at the same throttle; nothing without a working sensor.</para>
    /// </summary>
    static void Heat(VehiclePawn vehicle, CarriedRadarPicture picture, DevicePlace place, Vector3 here, AerialVehicleInFlight? flight, int now, RadioRulesDef rules)
    {
        if (AircraftSensors.Working(vehicle, SensorKind.HeatWarning) is not { } sensor) return;
        double clear = sensor.kilometres * 1000.0, air = AircraftSensors.Air(place.map);
        picture.HeatMetres = SensorRule.HeatMetres(clear, 1.0, air);
        int found = 0;
        foreach (RadarTarget target in RadarTargets.InFlight())
        {
            if (!WorldPlaces.SameLayer(place.tile, target.Tile) || target.Key == (object?)flight || target.Key == vehicle || HeatOf(target.Key, target.Kind) is not { } heat) continue;
            (float bearing, float tiles) = target.At is { } at ? RadarPlaces.From(here, at)
                : (place.tile == target.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(place.tile, target.Tile), WorldPlaces.TilesApart(place.tile, target.Tile));
            double metres = tiles * rules.radarMetresPerWorldTile;
            if (!SensorRule.Covers(picture.HeadingDegrees, sensor.sectorDegrees, bearing)
                || metres > RadarRule.SeenRangeMetres(SensorRule.HeatMetres(clear, heat, air), place.heightMetres, target.HeightMetres)
                || MapComponent_PhobosRadar.Shadowed(place.tile, target.Tile, place.heightMetres, target.HeightMetres, metres, rules)) continue;
            if (!picture.firstSeen.ContainsKey(target.Key)) picture.firstSeen[target.Key] = now;
            RadarIdentity identity = target.Civil ? MapComponent_PhobosRadar.Standing(target.Faction)
                : MapComponent_PhobosRadar.Identify(target.Faction, false, now - picture.firstSeen[target.Key], null, rules);
            if (!held.Contains(target.Key)) found++;
            Add(picture, new RadarContact
            {
                Key = target.Key,
                Found = ContactSense.Heat,
                Kind = target.Kind,
                Identity = identity,
                Label = identity == RadarIdentity.Unknown && target.Unknown is { } unknown ? unknown : target.Label,
                Faction = target.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = target.Ordinary,
                At = target.At,
                HeightMetres = target.HeightMetres,
                Tile = target.Tile,
            });
        }
        if (place.OnMap) found += HeatOverMap(vehicle, sensor, picture, place, clear, air, now, rules);
        if (found > 0 && Seen.Wants("radio.heat-contact", vehicle, place.OnMap ? "map" : "world"))
            Seen.Note("radio.heat-contact", vehicle, picture.ByRadar ? "with its radar on" : "with its radar silent", place.OnMap ? "map" : "world",
                new[] { new KeyValuePair<string, double>("found", found), new KeyValuePair<string, double>("reachKm", picture.HeatMetres / 1000.0) });
    }

    static int HeatOverMap(VehiclePawn vehicle, AircraftSensorSpec sensor, CarriedRadarPicture picture, DevicePlace place, double clear, double air, int now, RadioRulesDef rules)
    {
        mapTargets.Clear();
        RadarTargets.OverMap(place.map!, mapTargets);
        int found = 0;
        foreach (MapRadarTarget target in mapTargets)
        {
            if (target.Thing == vehicle || !target.Thing.Spawned || held.Contains(target.Thing) || HeatOf(target.Thing, target.Kind) is not { } heat) continue;
            Vector3 offset = (target.Thing.Position - vehicle.Position).ToVector3();
            float bearing = (Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f;
            double metres = offset.magnitude * RadioMod.Settings.metresPerCell;
            if (!SensorRule.Covers(picture.HeadingDegrees, sensor.sectorDegrees, bearing) || metres > SensorRule.HeatMetres(clear, heat, air)) continue;
            if (!picture.firstSeen.ContainsKey(target.Thing)) picture.firstSeen[target.Thing] = now;
            found++;
            Add(picture, new RadarContact
            {
                Key = target.Thing,
                Found = ContactSense.Heat,
                Kind = target.Kind,
                Identity = MapComponent_PhobosRadar.Identify(target.Faction, false, now - picture.firstSeen[target.Thing], null, rules),
                Label = target.Thing.LabelShortCap,
                Faction = target.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = target.Faction == Faction.OfPlayer,
                HeightMetres = target.HeightMetres,
                Tile = place.tile,
            });
        }
        return found;
    }

    /// <summary>How hot something is to a heat sensor, against an aircraft at full power; null for what gives none (a shell, a raid on foot, a ship).</summary>
    static double? HeatOf(object key, RadarContactKind kind) => kind switch
    {
        RadarContactKind.Aircraft => key switch
        {
            VehiclePawn flying => AircraftSignature.Heat(flying),
            AerialVehicleInFlight { Vehicle: { } flown } => AircraftSignature.Heat(flown),
            _ => 1.0,
        },
        RadarContactKind.Missile => SensorRule.MissileHeat,
        RadarContactKind.Falling => 1.0,
        _ => null,
    };

    /// <summary>
    /// Convoys and caravans on the move within its reach over the world map (slice 21, RMV4: the ground surveillance mast). Each is a target on the
    /// ground at its tile's centre, a world tile apart counting <c>radarMetresPerWorldTile</c>, by the same sum as an aircraft. It tells a moving
    /// echo from the ground's, so one standing still is lost in the clutter and is not shown [A]. Higher ground under the radar than under the
    /// target adds to its height for the horizon, so a mast on a hill looks into the next valley; high ground between still hides.
    /// <para>Cost: only while its scope is open and it transmits; a pass over the world's caravans, a distance each, the sum for the near ones.</para>
    /// </summary>
    static void Ground(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, DevicePlace place, Vector3 here, double peak,
        double floor, double rain, int now, RadioRulesDef rules, double through)
    {
        Caravan? own = vehicle.GetVehicleCaravan();
        float radarGround = TileAir.ElevationMetres(place.tile);
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan == own || !caravan.Tile.Valid || !WorldPlaces.SameLayer(place.tile, caravan.Tile) || !VehicleMotion.Moving(caravan)) continue;
            float tiles = place.tile == caravan.Tile ? 0f : WorldPlaces.TilesApart(place.tile, caravan.Tile);
            double metres = tiles * rules.radarMetresPerWorldTile;
            double size = caravan is VehicleCaravan ? ConvoySquareMetres : OnFootSquareMetres;
            double above = place.heightMetres + System.Math.Max(0.0, radarGround - TileAir.ElevationMetres(caravan.Tile));
            if (metres > Reach(radar, peak, floor, size, GroundTargetMetres, above, rain, rules, through)) continue;
            if (metres > 0.0 && MapComponent_PhobosRadar.Shadowed(place.tile, caravan.Tile, place.heightMetres, GroundTargetMetres, metres, rules)) continue;
            Vector3 at = Find.WorldGrid.GetTileCenter(caravan.Tile);
            float bearing = place.tile == caravan.Tile ? 0f : RadarPlaces.From(here, at).Bearing;
            if (!picture.firstSeen.ContainsKey(caravan)) picture.firstSeen[caravan] = now;
            RadarIdentity identity = MapComponent_PhobosRadar.Identify(caravan.Faction, caravan.Faction == Faction.OfPlayer, now - picture.firstSeen[caravan], null, rules);
            Add(picture, new RadarContact
            {
                Key = caravan,
                Kind = RadarContactKind.Ground,
                Identity = identity,
                Label = identity == RadarIdentity.Unknown ? "PhobosCarriedRadar_UnknownGround".Translate().Resolve() : caravan.LabelCap,
                Faction = caravan.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = caravan.Faction == Faction.OfPlayer,
                At = at,
                HeightMetres = 0.0,
                Tile = caravan.Tile,
            });
            if (Seen.Wants("radio.carried-radar-ground", vehicle))
                Seen.Note("radio.carried-radar-ground", vehicle, caravan.LabelCap + ", " + (metres / 1000.0).ToString("0") + " km, mast " + place.heightMetres.ToString("0") + " m up");
        }
    }

    /// <summary>
    /// Other vessels within its reach over the world map (slice 22, RMV5: the marine radar): every convoy at sea that holds a boat, still or
    /// moving, at its tile's centre, by the same sum as an aircraft. It tells no moving echo from the sea's, so a boat low on the water pays the
    /// clutter, as a real marine radar's picture does in a swell [A]. These are
    /// the player's and other factions' boat convoys here; other factions' coasters (Radio 0.399.0, LR41) come in as targets of their own,
    /// with the aircraft, and are seen by a marine radar only. High ground between (a headland, an island) hides a boat, by the one test the
    /// coasters and the ground mast already take (<see cref="MapComponent_PhobosRadar.Shadowed"/>, over the world's own elevations) from the
    /// scanner's height to the boat's (the owner's "Yes, land hides a boat", card rv-marine-radar-land, 20 Dec 2026). [A] a boat stands at its
    /// tile's centre, so a coast is as sharp as the world's tiles, and a boat is a single point at the coasters' height.
    /// <para>Cost: only while its scope is open and it transmits; a pass over the world's caravans, a distance each, the sum for the near ones,
    /// and the terrain walk for those within reach (the same walk each coaster already takes).</para>
    /// </summary>
    static void Vessels(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, DevicePlace place, Vector3 here, double peak,
        double floor, double rain, int now, RadioRulesDef rules, double through)
    {
        Caravan? own = vehicle.GetVehicleCaravan();
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan == own || caravan is not VehicleCaravan convoy || !caravan.Tile.Valid || !WorldPlaces.SameLayer(place.tile, caravan.Tile)
                || !convoy.VehiclesListForReading.Exists(v => v.VehicleDef.type == VehicleType.Sea)) continue;
            float tiles = place.tile == caravan.Tile ? 0f : WorldPlaces.TilesApart(place.tile, caravan.Tile);
            double metres = tiles * rules.radarMetresPerWorldTile;
            if (metres > Reach(radar, peak, floor, VesselSquareMetres, VesselTargetMetres, place.heightMetres, rain, rules, through)) continue;
            // Radio 0.525.1 (card rv-marine-radar-land): land between hides a boat, as it hides a coaster and a convoy on the ground.
            if (metres > 0.0 && MapComponent_PhobosRadar.Shadowed(place.tile, caravan.Tile, place.heightMetres, VesselTargetMetres, metres, rules))
            {
                if (Seen.Wants("radio.carried-radar-vessel-shadowed", vehicle))
                    Seen.Note("radio.carried-radar-vessel-shadowed", vehicle, caravan.LabelCap + ", " + (metres / 1000.0).ToString("0") + " km, behind land");
                continue;
            }
            Vector3 at = Find.WorldGrid.GetTileCenter(caravan.Tile);
            float bearing = place.tile == caravan.Tile ? 0f : RadarPlaces.From(here, at).Bearing;
            if (!picture.firstSeen.ContainsKey(caravan)) picture.firstSeen[caravan] = now;
            RadarIdentity identity = MapComponent_PhobosRadar.Identify(caravan.Faction, caravan.Faction == Faction.OfPlayer, now - picture.firstSeen[caravan], null, rules);
            Add(picture, new RadarContact
            {
                Key = caravan,
                Kind = RadarContactKind.Vessel,
                Identity = identity,
                Label = identity == RadarIdentity.Unknown ? "PhobosCarriedRadar_UnknownVessel".Translate().Resolve() : caravan.LabelCap,
                Faction = caravan.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = caravan.Faction == Faction.OfPlayer,
                At = at,
                HeightMetres = 0.0,
                Tile = caravan.Tile,
            });
            if (Seen.Wants("radio.carried-radar-vessel", vehicle))
                Seen.Note("radio.carried-radar-vessel", vehicle, caravan.LabelCap + ", " + (metres / 1000.0).ToString("0") + " km, aerial " + place.heightMetres.ToString("0") + " m up");
        }
    }

    static readonly List<MapRadarTarget> mapTargets = new();

    /// <summary>
    /// What flies over the map it stands or flies over (UA3, Radio 0.334.0): the colony radar's own list of targets over a map
    /// (<see cref="RadarTargets.OverMap"/>), each weighed by this set's sum, sector and clutter from where it is, its range in the map's cells.
    /// A ground target nobody flies is left to the eye; the world map's own contacts are not repeated here.
    /// <para>Cost: only while it transmits over a map, at the radar's look throttle; one pass over the map's flying things.</para>
    /// </summary>
    static void OverMap(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, DevicePlace place, double peak, double floor,
        double rain, int now, RadioRulesDef rules, float sector, double through)
    {
        mapTargets.Clear();
        RadarTargets.OverMap(place.map!, mapTargets);
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (MapRadarTarget target in mapTargets)
        {
            if (target.Thing == vehicle || !target.Thing.Spawned) continue;
            Vector3 offset = (target.Thing.Position - vehicle.Position).ToVector3();
            float bearing = (Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f;
            if (!SensorRule.Covers(picture.HeadingDegrees, sector, bearing)) continue;
            double metres = offset.magnitude * metresPerCell;
            if (metres > Reach(radar, peak, floor, target.SquareMetres, target.HeightMetres, place.heightMetres, rain, rules, through)) continue;
            if (!picture.firstSeen.ContainsKey(target.Thing)) picture.firstSeen[target.Thing] = now;
            RadarIdentity identity = MapComponent_PhobosRadar.Identify(target.Faction, target.Transponder, now - picture.firstSeen[target.Thing], null, rules);
            Add(picture, new RadarContact
            {
                Key = target.Thing,
                Kind = target.Kind,
                Identity = identity,
                Label = target.Thing.LabelShortCap,
                Faction = target.Faction,
                BearingDegrees = bearing,
                RangeMetres = metres,
                Ordinary = target.Faction == Faction.OfPlayer,
                HeightMetres = target.HeightMetres,
                Tile = place.tile,
            });
            if (Seen.Wants("radio.carried-radar-over-map", vehicle))
                Seen.Note("radio.carried-radar-over-map", vehicle, target.Thing.LabelShortCap + ", " + metres.ToString("0") + " m", radar == CarriedRadars.BuiltIn(vehicle) ? "built in" : "fitted");
        }
    }

    /// <summary>
    /// Speed, heading and memory for its contacts (UA2 in docs/development/autonomous-aircraft.md): each live contact's plot is kept with the one
    /// before, and its motion read by the colony's own rule (<see cref="RadarMotion"/>); a contact no longer seen stays in <see cref="CarriedRadarPicture.Lost"/>
    /// where it was last seen, for as long as the colony's tracks keep one. It does not coast on along its heading: where it went is unknown [A].
    /// <para>Cost: at the radar's look throttle, while its scope is open or a reader asks; a dictionary lookup and one distance a contact.</para>
    /// </summary>
    static void Follow(CarriedRadarPicture picture, DevicePlace place, int now)
    {
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (RadarContact contact in picture.Contacts)
        {
            bool cells = place.OnMap && contact.Key is Thing { Spawned: true } thing && thing.Map == place.map;
            Vector3 at = cells ? ((Thing)contact.Key).DrawPos : contact.At ?? Find.WorldGrid.GetTileCenter(contact.Tile);
            if (!picture.plots.TryGetValue(contact.Key, out CarriedPlot? plot)) picture.plots[contact.Key] = plot = new CarriedPlot { At = at, Tick = now, Cells = cells };
            else if (plot.Tick != now)
            {
                if (plot.Cells != cells || now - plot.Tick > RadarTracks.TrailTicks) plot.BeforeTick = -1;
                else { plot.Before = plot.At; plot.BeforeTick = plot.Tick; }
                plot.At = at; plot.Tick = now; plot.Cells = cells;
            }
            plot.Last = contact;
            if (plot.BeforeTick >= 0)
                contact.Motion = cells ? RadarMotion.OverMap(plot.Before, plot.BeforeTick, plot.At, plot.Tick, metresPerCell)
                    : RadarMotion.OverWorld(plot.Before, plot.BeforeTick, plot.At, plot.Tick);
        }
        picture.Lost.Clear();
        List<object>? gone = null;
        foreach (KeyValuePair<object, CarriedPlot> pair in picture.plots)
        {
            int since = now - pair.Value.Tick;
            if (since <= 0) continue;
            if (since > RadarTracks.TrailTicks || pair.Key is Thing { Destroyed: true } || pair.Key is WorldObject { Destroyed: true }) { (gone ??= new()).Add(pair.Key); continue; }
            RadarContact last = pair.Value.Last;
            picture.Lost.Add(new RadarContact
            {
                Key = last.Key, Found = last.Found, By = last.By, Kind = last.Kind, Identity = last.Identity, Label = last.Label, Faction = last.Faction, BearingDegrees = last.BearingDegrees,
                RangeMetres = last.RangeMetres, HeightMetres = last.HeightMetres, Tile = last.Tile, At = last.At, Ordinary = last.Ordinary, AgeTicks = since,
            });
        }
        if (gone != null) foreach (object key in gone) picture.plots.Remove(key);
        if (picture.Contacts.Find(static c => c.Motion != null) is { Motion: { } moving } && Seen.Wants("radio.carried-radar-track"))
            Seen.Note("radio.carried-radar-track", null, moving.Kmh.ToString("0") + " km/h");
        if (picture.Lost.Count > 0 && Seen.Wants("radio.carried-radar-lost"))
            Seen.Note("radio.carried-radar-lost", null, picture.Lost.Count + " lost");
    }

    /// <summary>
    /// Whether a vehicle's ground surveillance radar sees people on foot at a tile now (Radio 0.546.0; docs/development/raid-warnings.md, RH13): the scope's own sum
    /// for them, with the rain where it stands and the high ground between.
    /// </summary>
    public static bool SeesOnFoot(VehiclePawn vehicle, PlanetTile tile)
    {
        if (CarriedRadars.SeeingGround(vehicle) is not { } radar || CarriedRadars.Place(vehicle, radar) is not { Valid: true } place || !WorldPlaces.SameLayer(place.tile, tile)) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        CarriedRadarPicture? picture = Look(vehicle);
        double floor = NoiseFloor.ThermalDbm(radar.bandwidthHz, radar.noiseFigureDb), peak = Decibels.FromWatts(CarriedRadars.Watts(vehicle, radar));
        double metres = place.tile == tile ? 0.0 : WorldPlaces.TilesApart(place.tile, tile) * rules.radarMetresPerWorldTile;
        if (metres > Reach(radar, peak, floor, OnFootSquareMetres, GroundTargetMetres, place.heightMetres, picture?.RainMmPerHour ?? 0.0, rules,
            picture?.ThroughMetres ?? double.PositiveInfinity)) return false;
        return metres <= 0.0 || !MapComponent_PhobosRadar.Shadowed(place.tile, tile, place.heightMetres, GroundTargetMetres, metres, rules);
    }

    /// <summary>How far it sees a target of this size at this height, in metres: the sum, clutter, rain, the horizon and its own limit.</summary>
    static double Reach(CarriedRadarExtension radar, double peakDbm, double floorDbm, double squareMetres, double targetMetres, double radarMetres,
        double rainMmPerHour, RadioRulesDef rules, double throughMetres)
    {
        // Looking down on it, or at anything low, its echo is among the ground's, unless the set tells a moving echo from it.
        bool clutter = !radar.tellsMoving && (targetMetres < radarMetres || targetMetres < rules.radarClutterMetres);
        double needed = RadarRule.FluctuatingTargetSnrDb + (clutter ? rules.radarClutterDb : 0.0);
        double clear = RadarRule.DetectionRangeMetres(peakDbm, radar.gainDbi, radar.megahertz, squareMetres, floorDbm, needed);
        double wet = RadarRule.RangeInRainMetres(clear, radar.megahertz, rainMmPerHour, rules.radarRainCellKm * 1000.0);
        double seen = RadarRule.SeenRangeMetres(wet, radarMetres, targetMetres);
        seen = System.Math.Min(seen, throughMetres);
        return radar.aircraftMetres > 0f ? System.Math.Min(seen, radar.aircraftMetres) : seen;
    }
}

/// <summary>
/// A carried radar transmitting is an emitter (slice 11 of the 6 Dec 2026 round; RMV9 and GAT5): over a map where its vehicle stands or
/// flies, and over the world map in flight. Read by whatever takes radars from D'thorga Framework's one list; the jammer readers pass it by.
/// </summary>
public static class CarriedRadarEmitters
{
    public static IEnumerable<Emitter> OnMap(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is not VehiclePawn vehicle || CarriedRadars.Of(vehicle) == null) continue;
            foreach (Emitter radar in Of(vehicle)) yield return radar;
        }
    }

    public static IEnumerable<Emitter> Overhead()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } || CarriedRadars.Of(vehicle) == null) continue;
            foreach (Emitter radar in Of(vehicle)) yield return radar;
        }
    }

    static readonly List<CarriedRadarExtension> carried = new();

    /// <summary>Each of its radars that transmits, at the power it sends now (Radio 0.568.0: every one it carries, and turned down where it is).</summary>
    static List<Emitter> Of(VehiclePawn vehicle)
    {
        var sending = new List<Emitter>();
        CarriedRadars.All(vehicle, carried);
        foreach (CarriedRadarExtension radar in carried)
            if (CarriedRadars.Transmitting(vehicle, radar, buildSystems: false))
                sending.Add(VehicleDevices.AsEmitter(vehicle, CarriedRadars.Place(vehicle, radar), EmitterUse.Radar, CarriedRadars.Watts(vehicle, radar),
                    new[] { new FloatRange(radar.megahertz, radar.megahertz) }, radar.gainDbi, true));
        return sending;
    }
}

/// <summary>
/// Other factions hear the player's carried radars (slice 11 of the 6 Dec 2026 round; RMV9 in docs/development/radar-on-the-move.md; the
/// setting "Other factions hear our carried radars", on by default). A radar's pulse goes one way to a listener, so an enemy site hears it
/// as far as that site looks out, where the horizon from the radar's height allows and no high ground stands between (the mirror of
/// <see cref="EnemyRadars"/>' hearing of home radars). A site that hears it warns its faction's missile sites of that vehicle for
/// <see cref="HeardHours"/>, as if their own stations saw it (D'thorga Framework's enemy skies), and a message says so the first time.
/// <para>Since Radio 0.259.0 a site that hears it sends one of its faction's aircraft out to look where it was heard (<see cref="CarriedRadarSorties"/>).</para>
/// <para>Cost: nothing with the setting off, or with neither of D'thorga Framework's sky settings on. Otherwise, every 250 ticks, a pass over
/// the maps' vehicles and the flights for radars that transmit, and for each one a distance to each enemy site; the high ground only for
/// a site within reach.</para>
/// </summary>
public static class CarriedRadarHearing
{
    const int LookTicks = 250;

    /// <summary>How long a site that heard a radar keeps its faction warned of the vehicle, in game hours (authored).</summary>
    public const int HeardHours = 6;

    static int lastTick = -1;

    /// <summary>Hung on each map's radio net tick, so it runs once a tick whatever the number of maps.</summary>
    public static void Tick(RadioNet _)
    {
        int now = Find.TickManager.TicksGame;
        if (now == lastTick) return;
        lastTick = now;
        if (now % LookTicks != 0 || !RadioMod.Settings.carriedRadarHeard || !WorldComponent_PhobosSkies.InUse) return;
        if (WorldComponent_PhobosSkies.Current is not { } skies) return;
        IReadOnlyList<SkySite> sites = skies.Sites;
        RadioRulesDef rules = RadioRulesDef.Current;
        // Radio 0.257.0: from the one list of radars that transmit, which holds the convoys' raised masts too.
        foreach (VehiclePawn vehicle in CarriedRadarFleet.Transmitting())
        {
            if (CarriedRadars.Of(vehicle) is not { } radar) continue;
            DevicePlace place = CarriedRadars.Place(vehicle, radar);
            // Radio 0.568.0 (JS8): turned down, it is heard less far, by the square root of the power it still sends.
            if (place.Valid) Hear(skies, sites, vehicle, place, Loud.Radar, rules, CarriedRadars.Loudest(vehicle));
        }
        // UA26 (Radio 0.374.0): a crewless aircraft's control link is on the air too, its replies going home all the while it is in touch,
        // and heard by the same sum [the agent's lean, taken by the owner on 10 Dec 2026: no new figure]. Quiet, it only listens for orders.
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (thing is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer) continue;
            if (!FlightRadio.Crewless(vehicle) || EmissionControl.Silent(vehicle) || RadioPulse.Tripped(vehicle)) continue;
            if (FlightRadio.Of(flight) is not { CarriesOrders: true }) continue;
            DevicePlace place = VehicleDevices.PlaceOf(vehicle, 0f);
            if (place.Valid) Hear(skies, sites, vehicle, place, Loud.Orders, rules);
        }
        // Radio 0.571.0 (JS17): a radar that jams is as loud as one at full power.
        foreach ((VehiclePawn vehicle, DevicePlace place) in AimedJamming.Sending())
            Hear(skies, sites, vehicle, place, Loud.Jamming, rules);
        // Radio 0.570.0 (JS14): the data links. A beam is heard only from beside it, the wide link as far as the horizon.
        foreach ((VehiclePawn vehicle, DevicePlace place, bool wide, double heardMetres) in DataLinks.Heard())
            Hear(skies, sites, vehicle, place, wide ? Loud.WideLink : Loud.NarrowLink, rules, withinMetres: heardMetres);
    }

    /// <summary>What of a vehicle's another side heard.</summary>
    enum Loud { Radar, Orders, WideLink, NarrowLink, Jamming }

    /// <summary>Whether an enemy site hears this vehicle transmit from where it is, by the radar sites' listening sum; a site that hears it warns
    /// its faction, sends an aircraft to look, and the player is told what was heard.</summary>
    /// <param name="share">The share of a site's listening distance it is heard at: 1 for a radar at full power.</param>
    /// <param name="withinMetres">How far off it is heard at all, by its own power, for a data link.</param>
    static void Hear(WorldComponent_PhobosSkies skies, IReadOnlyList<SkySite> sites, VehiclePawn vehicle, DevicePlace place, Loud what, RadioRulesDef rules, double share = 1.0,
        double withinMetres = double.PositiveInfinity)
    {
        {
            foreach (SkySite site in sites)
            {
                if (site.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) continue;
                double listensTiles = System.Math.Max(site.Def.radarTiles, site.Def.warnsTiles) * share;
                float tiles = WorldPlaces.TilesApart(site.Tile, place.tile);
                if (listensTiles <= 0.0 || tiles > listensTiles) continue;
                double metres = tiles * rules.radarMetresPerWorldTile;
                if (metres > withinMetres) continue;
                if (metres > RadarRule.SeenRangeMetres(listensTiles * rules.radarMetresPerWorldTile, place.heightMetres, SkyRule.AntennaMetres)) continue;
                if (MapComponent_PhobosRadar.Shadowed(site.Tile, place.tile, SkyRule.AntennaMetres, place.heightMetres, metres, rules)) continue;
                // Noted whether or not the faction was warned already, as it is by the louder of two things sent at once.
                if (what is Loud.WideLink or Loud.NarrowLink && Seen.Wants("radio.data-link-heard", vehicle, what.ToString()))
                    Seen.Note("radio.data-link-heard", vehicle, site.Says, what.ToString(), new[]
                    {
                        new KeyValuePair<string, double>("tiles", tiles), new KeyValuePair<string, double>("metresUp", place.heightMetres),
                    });
                if (what == Loud.Jamming && Seen.Wants("radio.radar-jam-heard", vehicle))
                    Seen.Note("radio.radar-jam-heard", vehicle, site.Says, values: new[]
                    {
                        new KeyValuePair<string, double>("tiles", tiles), new KeyValuePair<string, double>("metresUp", place.heightMetres),
                    });
                if (!skies.NoteHeard(faction, vehicle, HeardHours * GenDate.TicksPerHour)) continue;
                if (what == Loud.Orders && Seen.Wants("radio.crewless-link-heard", vehicle))
                    Seen.Note("radio.crewless-link-heard", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles off, " + place.heightMetres.ToString("0") + " m up");
                else if (what == Loud.Radar && Seen.Wants("radio.carried-radar-heard", vehicle))
                    Seen.Note("radio.carried-radar-heard", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles off, " + place.heightMetres.ToString("0") + " m up");
                string text = (what switch
                {
                    Loud.Orders => "PhobosCrewlessLink_Heard",
                    Loud.WideLink => "PhobosDataLink_HeardWide",
                    Loud.NarrowLink => "PhobosDataLink_HeardNarrow",
                    Loud.Jamming => "PhobosRadarJam_Heard",
                    _ => "PhobosCarriedRadar_Heard",
                }).Translate(site.Says.Named("SITE"), vehicle.LabelShort.Named("VEHICLE"),
                    HeardHours.Named("HOURS")).Resolve();
                // Radio 0.259.0 (RMV9): and its faction sends an aircraft to look.
                if (CarriedRadarSorties.Send(site, faction, vehicle, place)) text += " " + "PhobosCarriedRadar_SortieSent".Translate(faction.Name.Named("FACTION")).Resolve();
                Messages.Message(text,
                    place.OnMap ? new LookTargets(vehicle) : CarriedRadarFleet.PlaceOf(vehicle) is { } there ? new LookTargets(there) : LookTargets.Invalid,
                    MessageTypeDefOf.ThreatSmall);
            }
        }
    }
}

/// <summary>The radar scope's button on a vehicle that carries a radar (slice 11 of the 6 Dec 2026 round, RMV7): on the vehicle, and on its flight.</summary>
public static class CarriedRadarButtons
{
    public static IEnumerable<Gizmo> For(VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || !CarriedRadarPictures.Offered(vehicle)) yield break;
        var scope = new Command_Action
        {
            defaultLabel = "PhobosCarriedRadar_Scope".Translate(),
            defaultDesc = "PhobosCarriedRadar_ScopeDesc".Translate(vehicle.LabelShort.Named("VEHICLE")),
            icon = Phobos.Radio.UI.RadarSymbols.ScopeIcon,
            action = () => Dialog_CarriedRadarScope.Open(vehicle),
        };
        // UA33: greyed while a pulse has it off the air, saying when it is back.
        if (VehiclePulseLines.Of(vehicle) is { } offAir) scope.Disable(offAir);
        yield return scope.In(BarFamilyDefOf.PhobosBar_Radio, "radar.scope");
        // UA9: the quiet switch, beside the scope.
        foreach (Gizmo quiet in EmissionControl.Buttons(vehicle)) yield return quiet;
        // Radio 0.571.0 (JS17): and what its radar jams, on an aircraft whose radar can.
        foreach (Gizmo jam in RadarJamButtons.For(vehicle)) yield return jam;
    }
}

/// <summary>The comp that gives a vehicle the scope's button (added at start-up to every aircraft and land vehicle with our systems; since Radio
/// 0.246.0 land vehicles too, for the ground surveillance mast, and on a convoy on the world map).</summary>
public class CompProperties_PhobosCarriedRadar : CompProperties
{
    public CompProperties_PhobosCarriedRadar() => compClass = typeof(CompPhobosCarriedRadar);
}

public class CompPhobosCarriedRadar : VehicleComp
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in CarriedRadarButtons.For(Vehicle)) yield return gizmo;
        // Radio 0.569.0 (JS9): the pictures its camera takes over the world map, radar or none.
        foreach (Gizmo gizmo in AircraftCamera.Buttons(Vehicle)) yield return gizmo;
        // Radio 0.601.0 (slice pv-s2): and marking a target for the artillery, where an artillery mod's tie-in offers its guns.
        foreach (Gizmo gizmo in AirSpotting.Buttons(Vehicle)) yield return gizmo;
    }

    /// <summary>Destroyed, however: her camera's switch and the pictures still aboard go with her (Radio 0.580.0).</summary>
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        Recon.AircraftPictures.Lost(Vehicle);
    }

    /// <summary>Who it shares what it sees with (Radio 0.570.0; JS14), and the pictures its camera has aboard (Radio 0.569.0; JS9).</summary>
    public override string CompInspectStringExtra() => DataLinks.InspectWithCamera(Vehicle) ?? base.CompInspectStringExtra();

    /// <summary>Radio 0.262.0 (EW12): a direction-finding set's bearings, drawn while the vehicle is selected; and a line to what it marks for the guns.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        Services.DirectionFinding.DrawFor(Vehicle);
        AirSpotting.DrawFor(Vehicle);
    }

    /// <summary>In a convoy on the world map (Radio 0.246.0): the ground surveillance mast is raised at a halt there too.</summary>
    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in CarriedRadarButtons.For(Vehicle)) yield return gizmo;
    }
}
