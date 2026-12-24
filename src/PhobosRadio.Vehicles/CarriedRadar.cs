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
    public readonly List<RadarContact> Contacts = new();
    /// <summary>Where its antenna was at the last look.</summary>
    public DevicePlace Place = DevicePlace.Nowhere;
    /// <summary>Which way it looked, in degrees from north: the vehicle's heading.</summary>
    public float HeadingDegrees;
    /// <summary>The rain where it is, in mm an hour: its map's, or over the world map the tile's beneath (UA11); null where it has no place.</summary>
    public float? RainMmPerHour;
    /// <summary>The farthest it would see a fighter of 5 m² at its own height, in metres: the scope's scale.</summary>
    public double FighterMetres;
    /// <summary>How far it still sees through a hostile jammer on its map (UA27, Radio 0.372.0: the burn-through sum, as the colony's radars'),
    /// in metres; infinite where none jams it.</summary>
    public double ThroughMetres = double.PositiveInfinity;

    internal int lookedTick = -999999;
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

    /// <summary>Its picture now, or null with no radar carried.</summary>
    public static CarriedRadarPicture? Look(VehiclePawn vehicle)
    {
        game.Check();
        // UA33 (Radio 0.366.0): a pulse tripped the vehicle's sets, its radar among them: no picture until it is back.
        if (CarriedRadars.Of(vehicle) is not { } radar || RadioPulse.Tripped(vehicle)) return null;
        if (!pictures.TryGetValue(vehicle, out CarriedRadarPicture? picture))
        {
            if (pictures.Count > 32) pictures.RemoveAll(p => p.Key.Destroyed);
            pictures[vehicle] = picture = new CarriedRadarPicture();
        }
        int now = Find.TickManager.TicksGame;
        RadioRulesDef rules = RadioRulesDef.Current;
        if (now - picture.lookedTick < rules.radarLookTicks && now >= picture.lookedTick) return picture;
        picture.lookedTick = now;
        Work(vehicle, radar, picture, now, rules);
        Follow(picture, picture.Place, now);
        return picture;
    }

    static void Work(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, int now, RadioRulesDef rules)
    {
        picture.Contacts.Clear();
        DevicePlace place = CarriedRadars.Place(vehicle, radar);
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
        double floor = NoiseFloor.ThermalDbm(radar.bandwidthHz, radar.noiseFigureDb), peak = Decibels.FromWatts(radar.peakWatts);
        double rain = picture.RainMmPerHour ?? 0.0;
        // UA27: a hostile jammer on its map drowns all but what is near, as it does a radar station's (RadarJamming, RD5).
        picture.ThroughMetres = place.OnMap ? RadarJamming.ThroughMetres(vehicle, RadarJamming.Resistance(vehicle, radar.peakWatts, radar.gainDbi))
            : double.PositiveInfinity;
        if (!double.IsPositiveInfinity(picture.ThroughMetres) && Seen.Wants("radio.carried-radar-burn-through", vehicle))
            Seen.Note("radio.carried-radar-burn-through", vehicle, values: new List<KeyValuePair<string, double>> { new("metres", picture.ThroughMetres) });
        picture.FighterMetres = Reach(radar, peak, floor, FighterSquareMetres, FighterMetres, place.heightMetres, rain, rules, picture.ThroughMetres);
        if (!CarriedRadars.Transmitting(vehicle)) return;
        foreach (RadarTarget target in RadarTargets.InFlight())
        {
            if (!WorldPlaces.SameLayer(place.tile, target.Tile) || target.Key == (object?)flight || target.Key == vehicle) continue;
            // Radio 0.357.0 (LR38): traders on the road are for the radars that look at the ground (RMV4's mast), at the mast's own sum.
            if (target.Kind == RadarContactKind.Ground && !radar.seesGround) continue;
            // Radio 0.399.0 (LR41): coasters at sea are for the marine radar only.
            if (target.Kind == RadarContactKind.Vessel && !radar.seesVessels) continue;
            (float bearing, float tiles) = target.At is { } at ? RadarPlaces.From(here, at)
                : (place.tile == target.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(place.tile, target.Tile), WorldPlaces.TilesApart(place.tile, target.Tile));
            if (radar.sectorDegrees < 360f && Mathf.Abs(Mathf.DeltaAngle(picture.HeadingDegrees, bearing)) > radar.sectorDegrees / 2f) continue;
            double metres = tiles * rules.radarMetresPerWorldTile;
            if (metres > Reach(radar, peak, floor, target.SquareMetres, target.HeightMetres, place.heightMetres, rain, rules, picture.ThroughMetres)) continue;
            if (MapComponent_PhobosRadar.Shadowed(place.tile, target.Tile, place.heightMetres, target.HeightMetres, metres, rules)) continue;
            if (!picture.firstSeen.ContainsKey(target.Key)) picture.firstSeen[target.Key] = now;
            if (target.Key is WorldObject_PhobosShip coaster) SeaTraffic.SeenByRadar(coaster);
            RadarIdentity identity = target.Civil ? MapComponent_PhobosRadar.Standing(target.Faction)
                : MapComponent_PhobosRadar.Identify(target.Faction, target.Transponder, now - picture.firstSeen[target.Key], null, rules);
            picture.Contacts.Add(new RadarContact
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
        if (radar.seesGround) Ground(vehicle, radar, picture, place, here, peak, floor, rain, now, rules);
        if (radar.seesVessels) Vessels(vehicle, radar, picture, place, here, peak, floor, rain, now, rules);
        if (place.OnMap) OverMap(vehicle, radar, picture, place, peak, floor, rain, now, rules);
        if (picture.firstSeen.Count > 256) picture.firstSeen.Clear();

        if (picture.Contacts.Count > 0 && Seen.Wants("radio.carried-radar-contact", vehicle, radar.kind.ToString()))
            Seen.Note("radio.carried-radar-contact", vehicle, picture.Contacts.Count + " in sight, " + place.heightMetres.ToString("0") + " m up", radar.kind.ToString());
    }

    /// <summary>
    /// Convoys and caravans on the move within its reach over the world map (slice 21, RMV4: the ground surveillance mast). Each is a target on the
    /// ground at its tile's centre, a world tile apart counting <c>radarMetresPerWorldTile</c>, by the same sum as an aircraft. It tells a moving
    /// echo from the ground's, so one standing still is lost in the clutter and is not shown [A]. Higher ground under the radar than under the
    /// target adds to its height for the horizon, so a mast on a hill looks into the next valley; high ground between still hides.
    /// <para>Cost: only while its scope is open and it transmits; a pass over the world's caravans, a distance each, the sum for the near ones.</para>
    /// </summary>
    static void Ground(VehiclePawn vehicle, CarriedRadarExtension radar, CarriedRadarPicture picture, DevicePlace place, Vector3 here, double peak,
        double floor, double rain, int now, RadioRulesDef rules)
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
            if (metres > Reach(radar, peak, floor, size, GroundTargetMetres, above, rain, rules, picture.ThroughMetres)) continue;
            if (metres > 0.0 && MapComponent_PhobosRadar.Shadowed(place.tile, caravan.Tile, place.heightMetres, GroundTargetMetres, metres, rules)) continue;
            Vector3 at = Find.WorldGrid.GetTileCenter(caravan.Tile);
            float bearing = place.tile == caravan.Tile ? 0f : RadarPlaces.From(here, at).Bearing;
            if (!picture.firstSeen.ContainsKey(caravan)) picture.firstSeen[caravan] = now;
            RadarIdentity identity = MapComponent_PhobosRadar.Identify(caravan.Faction, caravan.Faction == Faction.OfPlayer, now - picture.firstSeen[caravan], null, rules);
            picture.Contacts.Add(new RadarContact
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
        double floor, double rain, int now, RadioRulesDef rules)
    {
        Caravan? own = vehicle.GetVehicleCaravan();
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan == own || caravan is not VehicleCaravan convoy || !caravan.Tile.Valid || !WorldPlaces.SameLayer(place.tile, caravan.Tile)
                || !convoy.VehiclesListForReading.Exists(v => v.VehicleDef.type == VehicleType.Sea)) continue;
            float tiles = place.tile == caravan.Tile ? 0f : WorldPlaces.TilesApart(place.tile, caravan.Tile);
            double metres = tiles * rules.radarMetresPerWorldTile;
            if (metres > Reach(radar, peak, floor, VesselSquareMetres, VesselTargetMetres, place.heightMetres, rain, rules, picture.ThroughMetres)) continue;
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
            picture.Contacts.Add(new RadarContact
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
        double rain, int now, RadioRulesDef rules)
    {
        mapTargets.Clear();
        RadarTargets.OverMap(place.map!, mapTargets);
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (MapRadarTarget target in mapTargets)
        {
            if (target.Thing == vehicle || !target.Thing.Spawned) continue;
            Vector3 offset = (target.Thing.Position - vehicle.Position).ToVector3();
            float bearing = (Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f;
            if (radar.sectorDegrees < 360f && Mathf.Abs(Mathf.DeltaAngle(picture.HeadingDegrees, bearing)) > radar.sectorDegrees / 2f) continue;
            double metres = offset.magnitude * metresPerCell;
            if (metres > Reach(radar, peak, floor, target.SquareMetres, target.HeightMetres, place.heightMetres, rain, rules, picture.ThroughMetres)) continue;
            if (!picture.firstSeen.ContainsKey(target.Thing)) picture.firstSeen[target.Thing] = now;
            RadarIdentity identity = MapComponent_PhobosRadar.Identify(target.Faction, target.Transponder, now - picture.firstSeen[target.Thing], null, rules);
            picture.Contacts.Add(new RadarContact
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
                Key = last.Key, Kind = last.Kind, Identity = last.Identity, Label = last.Label, Faction = last.Faction, BearingDegrees = last.BearingDegrees,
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
        if (CarriedRadars.Of(vehicle) is not { seesGround: true } radar || CarriedRadars.Place(vehicle, radar) is not { Valid: true } place || !WorldPlaces.SameLayer(place.tile, tile)) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        CarriedRadarPicture? picture = Look(vehicle);
        double floor = NoiseFloor.ThermalDbm(radar.bandwidthHz, radar.noiseFigureDb), peak = Decibels.FromWatts(radar.peakWatts);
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
            if (pawns[i] is not VehiclePawn vehicle || CarriedRadars.Of(vehicle) is not { } radar || !CarriedRadars.Transmitting(vehicle, buildSystems: false)) continue;
            yield return Of(vehicle, radar);
        }
    }

    public static IEnumerable<Emitter> Overhead()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } || CarriedRadars.Of(vehicle) is not { } radar
                || !CarriedRadars.Transmitting(vehicle, buildSystems: false)) continue;
            yield return Of(vehicle, radar);
        }
    }

    static Emitter Of(VehiclePawn vehicle, CarriedRadarExtension radar) =>
        VehicleDevices.AsEmitter(vehicle, CarriedRadars.Place(vehicle, radar), EmitterUse.Radar, radar.peakWatts,
            new[] { new FloatRange(radar.megahertz, radar.megahertz) }, radar.gainDbi, true);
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
            if (place.Valid) Hear(skies, sites, vehicle, place, link: false, rules);
        }
        // UA26 (Radio 0.374.0): a crewless aircraft's control link is on the air too, its replies going home all the while it is in touch,
        // and heard by the same sum [the agent's lean, taken by the owner on 10 Dec 2026: no new figure]. Quiet, it only listens for orders.
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (thing is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer) continue;
            if (!FlightRadio.Crewless(vehicle) || EmissionControl.Quiet(vehicle) || RadioPulse.Tripped(vehicle)) continue;
            if (FlightRadio.Of(flight) is not { CarriesOrders: true }) continue;
            DevicePlace place = VehicleDevices.PlaceOf(vehicle, 0f);
            if (place.Valid) Hear(skies, sites, vehicle, place, link: true, rules);
        }
    }

    /// <summary>Whether an enemy site hears this vehicle transmit from where it is, by the radar sites' listening sum; a site that hears it warns
    /// its faction, sends an aircraft to look, and the player is told what was heard.</summary>
    static void Hear(WorldComponent_PhobosSkies skies, IReadOnlyList<SkySite> sites, VehiclePawn vehicle, DevicePlace place, bool link, RadioRulesDef rules)
    {
        {
            foreach (SkySite site in sites)
            {
                if (site.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) continue;
                double listensTiles = System.Math.Max(site.Def.radarTiles, site.Def.warnsTiles);
                float tiles = WorldPlaces.TilesApart(site.Tile, place.tile);
                if (listensTiles <= 0.0 || tiles > listensTiles) continue;
                double metres = tiles * rules.radarMetresPerWorldTile;
                if (metres > RadarRule.SeenRangeMetres(listensTiles * rules.radarMetresPerWorldTile, place.heightMetres, SkyRule.AntennaMetres)) continue;
                if (MapComponent_PhobosRadar.Shadowed(site.Tile, place.tile, SkyRule.AntennaMetres, place.heightMetres, metres, rules)) continue;
                if (!skies.NoteHeard(faction, vehicle, HeardHours * GenDate.TicksPerHour)) continue;
                if (link && Seen.Wants("radio.crewless-link-heard", vehicle))
                    Seen.Note("radio.crewless-link-heard", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles off, " + place.heightMetres.ToString("0") + " m up");
                else if (!link && Seen.Wants("radio.carried-radar-heard", vehicle))
                    Seen.Note("radio.carried-radar-heard", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles off, " + place.heightMetres.ToString("0") + " m up");
                string text = (link ? "PhobosCrewlessLink_Heard" : "PhobosCarriedRadar_Heard").Translate(site.Says.Named("SITE"), vehicle.LabelShort.Named("VEHICLE"),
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
        if (vehicle.Faction != Faction.OfPlayer || CarriedRadars.Of(vehicle) == null) yield break;
        var scope = new Command_Action
        {
            defaultLabel = "PhobosCarriedRadar_Scope".Translate(),
            defaultDesc = "PhobosCarriedRadar_ScopeDesc".Translate(vehicle.LabelShort.Named("VEHICLE")),
            icon = Phobos.Radio.UI.RadarSymbols.ScopeIcon,
            action = () => Dialog_CarriedRadarScope.Open(vehicle),
        };
        // UA33: greyed while a pulse has it off the air, saying when it is back.
        if (VehiclePulseLines.Of(vehicle) is { } offAir) scope.Disable(offAir);
        yield return scope;
        // UA9: the quiet switch, beside the scope.
        foreach (Gizmo quiet in EmissionControl.Buttons(vehicle)) yield return quiet;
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
    }

    /// <summary>Radio 0.262.0 (EW12): a direction-finding set's bearings, drawn while the vehicle is selected.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        Services.DirectionFinding.DrawFor(Vehicle);
    }

    /// <summary>In a convoy on the world map (Radio 0.246.0): the ground surveillance mast is raised at a halt there too.</summary>
    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in CarriedRadarButtons.For(Vehicle)) yield return gizmo;
    }
}
