using System;
using System.Collections.Generic;
using Phobos.Framework.Emitters;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What an aircraft's radar may be turned on: a faction's site on the world map, or a vehicle on the aircraft's own map.</summary>
public readonly struct RadarJamTarget
{
    public readonly SkySite? Site;
    public readonly VehiclePawn? Vehicle;

    public RadarJamTarget(SkySite site) => (Site, Vehicle) = (site, null);
    public RadarJamTarget(VehiclePawn vehicle) => (Site, Vehicle) = (null, vehicle);

    public bool Valid => Site != null || Vehicle != null;
    public string Says => Site != null ? Site.Says : "PhobosRadarJam_VehiclesRadar".Translate(Vehicle!.LabelShort.Named("VEHICLE")).Resolve();
    public LookTargets Where => Site?.Object is { } place ? new LookTargets(place) : Vehicle != null ? new LookTargets(Vehicle) : LookTargets.Invalid;
}

/// <summary>One radar jammed by an aircraft's own, as saved: who jams, and the site (by its number) or the vehicle.</summary>
public sealed class RadarJam : IExposable
{
    public VehiclePawn? by;
    public bool ofSite;
    /// <summary><see cref="SkySite.Key"/>, for a site.</summary>
    public int site;
    public VehiclePawn? vehicle;

    public void ExposeData()
    {
        Scribe_References.Look(ref by, "by");
        Scribe_Values.Look(ref ofSite, "ofSite", false);
        Scribe_Values.Look(ref site, "site", 0);
        Scribe_References.Look(ref vehicle, "vehicle");
    }

    /// <summary>What it jams, while that stands and can be told: neither a site brought down nor a vehicle that left.</summary>
    internal RadarJamTarget Target
    {
        get
        {
            if (!ofSite) return vehicle is { Destroyed: false, Spawned: true } ? new RadarJamTarget(vehicle) : default;
            if (WorldComponent_PhobosSkies.Current is not { } skies) return default;
            IReadOnlyList<SkySite> sites = skies.Sites;
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Key == site) return new RadarJamTarget(sites[i]);
            return default;
        }
    }
}

/// <summary>
/// An aircraft's own radar turned on one other radar to jam it (Framework 0.943.0; JS17 in docs/development/vehicle-f35b-signature-sensors.md, on
/// <see cref="RadarJamRule"/>). Its radar must be made for it (<see cref="CarriedRadarExtension.jamWatts"/>), works only near its own frequency, only where it
/// looks, and only while it is told nothing about keeping quiet. While it jams it does not search, and it is as loud as a transmitter gets: an emitter of its own
/// (<see cref="EmitterUse.Jams"/>), which stations hear and an anti-radiation missile homes on.
/// <para>Over the world map a missile site's radar sees shorter for it, whoever flies there (<see cref="SkySight.RegisterNoise"/>), so a jet can open a way for
/// the others. Over a map a hostile vehicle's radar helps its aim only against what is close. It is the player's to use; other factions' crews do not [A].</para>
/// <para>Cost: nothing while nobody jams but a look at an empty list. While somebody does: once every <see cref="LookTicks"/> ticks a few comparisons for each, and
/// one sum when a radar that is jammed looks.</para>
/// </summary>
public static class AimedJamming
{
    internal const int LookTicks = 60;

    /// <summary>What a hostile vehicle's radar is taken for where nothing gives its figures [authored: the extension's own defaults, a small fighter's].</summary>
    static readonly CarriedRadarExtension plain = new();

    static List<RadarJam> Jams => GameComponent_PhobosRadarJams.Current?.jams ?? none;
    static readonly List<RadarJam> none = new();

    // ---- Who jams, and what ----

    static RadarJam? Of(VehiclePawn vehicle)
    {
        List<RadarJam> jams = Jams;
        for (int i = 0; i < jams.Count; i++)
            if (jams[i].by == vehicle) return jams[i];
        return null;
    }

    static readonly List<CarriedRadarExtension> radars = new();

    /// <summary>The radar it can jam with, or null.</summary>
    public static CarriedRadarExtension? Radar(VehiclePawn vehicle)
    {
        CarriedRadars.All(vehicle, radars);
        return radars.Find(static radar => radar.jamWatts > 0f);
    }

    /// <summary>Whether this radar of its is taken up with jamming now, so it does not search.</summary>
    internal static bool Takes(VehiclePawn vehicle, CarriedRadarExtension radar) => radar.jamWatts > 0f && Jams.Count > 0 && Of(vehicle) != null;

    /// <summary>What it jams now; not valid for nothing.</summary>
    public static RadarJamTarget TargetOf(VehiclePawn vehicle) => Jams.Count == 0 ? default : Of(vehicle)?.Target ?? default;

    /// <summary>Whether it sends a jammer's noise now.</summary>
    public static bool Sends(VehiclePawn vehicle) => Jams.Count > 0 && Of(vehicle) is { } jam && Sends(jam);

    static bool Sends(RadarJam jam, bool buildSystems = true) =>
        jam.by is { Destroyed: false } vehicle && EmissionControl.Open(vehicle) && Radar(vehicle) is { } radar && CarriedRadars.SetWorks(vehicle, radar, buildSystems);

    /// <summary>Every one of the player's that jams now, with where it sends from, for what hears it.</summary>
    public static IEnumerable<(VehiclePawn Vehicle, DevicePlace Place)> Sending()
    {
        List<RadarJam> jams = Jams;
        for (int i = 0; i < jams.Count; i++)
            if (Sends(jams[i]) && CarriedRadars.Place(jams[i].by!, Radar(jams[i].by!)!) is { Valid: true } place) yield return (jams[i].by!, place);
    }

    // ---- Whether it can ----

    /// <summary>Whether it is offered at all: the player's, with a radar made for it.</summary>
    public static bool Offered(VehiclePawn vehicle) => vehicle.Faction is { IsPlayer: true } && Radar(vehicle) != null;

    /// <summary>The radars it might be turned on, near or far, that the player knows of: enemies' missile sites and radar stations, and hostile vehicles' on its map.</summary>
    public static List<RadarJamTarget> Known(VehiclePawn vehicle)
    {
        var known = new List<RadarJamTarget>();
        if (WorldComponent_PhobosSkies.InUse && WorldComponent_PhobosSkies.Current is { } skies)
            foreach (SkySite site in skies.Sites)
                if (site.Known && site.Def.radarTiles > 0f && site.Faction is { IsPlayer: false } faction && faction.HostileTo(Faction.OfPlayer)) known.Add(new RadarJamTarget(site));
        if (vehicle.Spawned)
            foreach (Pawn pawn in vehicle.Map.mapPawns.AllPawnsSpawned)
                if (pawn is VehiclePawn other && other.HostileTo(vehicle) && !other.Position.Fogged(other.Map) && RadarOf(other) != null) known.Add(new RadarJamTarget(other));
        return known;
    }

    /// <summary>The figures of a vehicle's radar: the one it carries, or plain ones for a radar of its avionics that nobody gave any; null for a vehicle with none.</summary>
    static CarriedRadarExtension? RadarOf(VehiclePawn other) =>
        CarriedRadars.Of(other) ?? (AirCombat.RadarSetWorks(other) ? plain : null);

    /// <summary>How one radar stands from the aircraft: what the rule asks, and how far off it is.</summary>
    static (RadarJamLook Look, float Tiles) Stands(VehiclePawn vehicle, CarriedRadarExtension radar, RadarJamTarget target)
    {
        DevicePlace place = CarriedRadars.Place(vehicle, radar);
        bool open = EmissionControl.Open(vehicle), works = place.Valid && CarriedRadars.SetWorks(vehicle, radar);
        if (target.Vehicle is { } other)
            return (new RadarJamLook(open, works, radar.megahertz, (RadarOf(other) ?? plain).megahertz, CellsMetres(vehicle, other), double.PositiveInfinity, false, true), 0f);
        SkySite site = target.Site!;
        float tiles = place.Valid ? WorldPlaces.TilesApart(place.tile, site.Tile) : float.PositiveInfinity;
        double metres = SlantMetres(tiles, place.heightMetres);
        bool clear = works && !float.IsInfinity(tiles) && SkySight.Clear(place.tile, place.heightMetres, site.Tile, SkyRule.AntennaMetres, tiles);
        return (new RadarJamLook(open, works, radar.megahertz, site.Def.radarMegahertz, metres, PathLossRule.RadioHorizonMetres(place.heightMetres, SkyRule.AntennaMetres), !clear,
            Ahead(vehicle, radar, place, site.Tile)), tiles);
    }

    static double SlantMetres(float tiles, double heightMetres)
    {
        double ground = tiles * WorldScaleRule.KilometresPerTile * 1000.0;
        return Math.Sqrt(ground * ground + heightMetres * heightMetres);
    }

    static double CellsMetres(Thing one, Thing other) => (one.DrawPos - other.DrawPos).MagnitudeHorizontal() * FlightRules.MetresPerCell;

    /// <summary>Whether its radar looks that way: within its width of where it flies. One that circles, over a place or over a map, comes round to everything [A].</summary>
    static bool Ahead(VehiclePawn vehicle, CarriedRadarExtension radar, DevicePlace place, PlanetTile there)
    {
        if (place.OnMap || radar.sectorDegrees >= 360f || place.tile == there || VehicleDevices.FlightOf(vehicle) is not { } flight || HoldStation.Holding(flight)) return true;
        if (flight.flightPath is not { Empty: false } path || path.First.Tile is not { Valid: true } next || next == place.tile || !WorldPlaces.SameLayer(next, place.tile)) return true;
        return SensorRule.Covers(Find.WorldGrid.GetHeadingFromTo(place.tile, next), radar.sectorDegrees, Find.WorldGrid.GetHeadingFromTo(place.tile, there));
    }

    /// <summary>Why it cannot jam this one now, in words, or null when it can.</summary>
    public static string? WhyNot(VehiclePawn vehicle, RadarJamTarget target)
    {
        if (Radar(vehicle) is not { } radar) return Words(vehicle, null, RadarJamWhy.RadarOut, default);
        (RadarJamLook look, _) = Stands(vehicle, radar, target);
        RadarJamWhy why = RadarJamRule.Judge(look);
        return why == RadarJamWhy.None ? null : Words(vehicle, radar, why, look);
    }

    static string Words(VehiclePawn vehicle, CarriedRadarExtension? radar, RadarJamWhy why, RadarJamLook look) =>
        ("PhobosRadarJam_Why" + why).Translate(vehicle.LabelShort.Named("VEHICLE"), look.TheirMegahertz.ToString("N0").Named("MHZ"),
            (look.OwnMegahertz * (1.0 - RadarJamRule.BandShare)).ToString("N0").Named("LOWEST"), (look.OwnMegahertz * (1.0 + RadarJamRule.BandShare)).ToString("N0").Named("HIGHEST"),
            (look.Metres / 1000.0).ToString("N0").Named("KM"), (look.HorizonMetres / 1000.0).ToString("N0").Named("HORIZON"), (radar?.sectorDegrees ?? 0f).ToString("0").Named("DEGREES")).Resolve();

    /// <summary>
    /// What jamming this one would do, in words: for a site, how far off it sees an aircraft like a transport now and then, a little to one side of the jammer; for
    /// a vehicle, how near it must be to aim at anything by radar.
    /// </summary>
    public static string Does(VehiclePawn vehicle, RadarJamTarget target)
    {
        CarriedRadarExtension radar = Radar(vehicle)!;
        if (target.Vehicle is { } other) return "PhobosRadarJam_DoesVehicle".Translate(ThroughCells(vehicle, radar, other).ToString("0").Named("CELLS")).Resolve();
        SkySite site = target.Site!;
        (RadarJamLook look, _) = Stands(vehicle, radar, target);
        double sees = site.Def.radarTiles * WorldScaleRule.KilometresPerTile;
        double then = sees * RadarJamRule.SeesShare(RadarJamRule.RaiseDb(radar.jamWatts, radar.gainDbi, site.Def.radarMegahertz, look.Metres, inLine: false));
        return "PhobosRadarJam_DoesSite".Translate(sees.ToString("N0").Named("NOW"), then.ToString("N0").Named("THEN"), (look.Metres / 1000.0).ToString("N0").Named("KM")).Resolve();
    }

    /// <summary>How far off another side's stations can hear it jam, in kilometres: a warning receiver's sum at the jammer's power, cut at the horizon.</summary>
    static double HeardKilometres(VehiclePawn vehicle, CarriedRadarExtension radar)
    {
        PhobosAirCombatRulesDef rules = Phobos.Framework.Defs.PhobosRulesDef.Current<PhobosAirCombatRulesDef>();
        double heard = RadarRule.HeardRangeMetres(RadarRule.Dbm(radar.jamWatts), radar.gainDbi, radar.megahertz, rules.warningReceiverGainDbi, rules.warningReceiverFloorDbm);
        return Math.Min(heard, PathLossRule.RadioHorizonMetres(AircraftSignature.Height(vehicle), SkyRule.AntennaMetres)) / 1000.0;
    }

    // ---- The orders ----

    /// <summary>Turns its radar on this one, in place of any other it jams. The menu's one call; refused with a message where it cannot.</summary>
    public static void Start(VehiclePawn vehicle, RadarJamTarget target)
    {
        if (GameComponent_PhobosRadarJams.Current is not { } store || !target.Valid) return;
        if (WhyNot(vehicle, target) is { } refused)
        {
            Messages.Message(refused.CapitalizeFirst(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        store.jams.RemoveAll(jam => jam.by == vehicle);
        store.jams.Add(new RadarJam { by = vehicle, ofSite = target.Site != null, site = target.Site?.Key ?? 0, vehicle = target.Vehicle });
        CarriedRadarExtension radar = Radar(vehicle)!;
        Messages.Message("PhobosRadarJam_Started".Translate(vehicle.LabelShort.Named("VEHICLE"), target.Says.Named("WHAT"), HeardKilometres(vehicle, radar).ToString("N0").Named("HEARD")).Resolve(),
            target.Where, MessageTypeDefOf.NeutralEvent, historical: false);
        string kind = target.Site != null ? "site" : "vehicle";
        if (!Seen.Wants("aircraft.radar-jam", vehicle, kind)) return;
        (RadarJamLook look, _) = Stands(vehicle, radar, target);
        // Plain figures where her set stopped working between the menu and the press, as everywhere else here (Framework 0.958.3: this threw).
        CarriedRadarExtension theirs = target.Vehicle is { } other ? RadarOf(other) ?? plain : plain;
        double raise = target.Site != null ? RadarJamRule.RaiseDb(radar.jamWatts, radar.gainDbi, look.TheirMegahertz, look.Metres, inLine: false)
            : RadarJamRule.RaiseDb(radar.jamWatts, radar.gainDbi, look.TheirMegahertz, look.Metres, inLine: true, theirs.gainDbi, theirs.noiseFigureDb);
        Seen.Note("aircraft.radar-jam", vehicle, target.Says, kind, new List<KeyValuePair<string, double>>
        {
            new("km", look.Metres / 1000.0), new("raiseDb", raise), new("share", RadarJamRule.SeesShare(raise)), new("searches", CarriedRadars.Transmitting(vehicle, radar) ? 1 : 0),
        });
    }

    /// <summary>Lets its radar search again. The button's one call.</summary>
    public static void Stop(VehiclePawn vehicle) => GameComponent_PhobosRadarJams.Current?.jams.RemoveAll(jam => jam.by == vehicle);

    /// <summary>Every <see cref="LookTicks"/> ticks while anybody jams: what no longer can ends, and the player is told why.</summary>
    internal static void Look(GameComponent_PhobosRadarJams store)
    {
        for (int i = store.jams.Count - 1; i >= 0; i--)
        {
            RadarJam jam = store.jams[i];
            if (jam.by is not { Destroyed: false } vehicle)
            {
                store.jams.RemoveAt(i);
                continue;
            }
            RadarJamTarget target = jam.Target;
            string? why = !target.Valid ? "PhobosRadarJam_WhyGone".Translate().Resolve() : WhyNot(vehicle, target);
            if (why == null) continue;
            store.jams.RemoveAt(i);
            if (Seen.Wants("aircraft.radar-jam-ended", vehicle)) Seen.Note("aircraft.radar-jam-ended", vehicle, why);
            Messages.Message((target.Valid ? "PhobosRadarJam_Ended" : "PhobosRadarJam_EndedGone").Translate(vehicle.LabelShort.Named("VEHICLE"), (target.Valid ? target.Says : "").Named("WHAT"),
                why.Named("WHY")).Resolve(), CarriedPlace(vehicle), MessageTypeDefOf.CautionInput, historical: false);
        }
    }

    static LookTargets CarriedPlace(VehiclePawn vehicle) =>
        vehicle.Spawned ? new LookTargets(vehicle) : VehicleDevices.FlightOf(vehicle) is { } flight ? new LookTargets(flight) : LookTargets.Invalid;

    // ---- What it does to the one jammed ----

    /// <summary>How far the jamming stands over the noise of the radar at this site while it looks at something over <paramref name="at"/>, in dB: the strongest of those that jam it.</summary>
    static double RaiseAt(PlanetTile site, PlanetTile at)
    {
        List<RadarJam> jams = Jams;
        double most = 0.0;
        for (int i = 0; i < jams.Count; i++)
        {
            RadarJam jam = jams[i];
            if (!jam.ofSite || jam.Target.Site is not { } jammed || jammed.Tile != site || !Sends(jam)) continue;
            CarriedRadarExtension radar = Radar(jam.by!)!;
            DevicePlace place = CarriedRadars.Place(jam.by!, radar);
            if (!place.Valid) continue;
            bool inLine = place.tile == at || place.tile != site && at != site
                && RadarJamRule.InLine(Find.WorldGrid.GetHeadingFromTo(site, place.tile), Find.WorldGrid.GetHeadingFromTo(site, at));
            most = Math.Max(most, RadarJamRule.RaiseDb(radar.jamWatts, radar.gainDbi, jammed.Def.radarMegahertz, SlantMetres(WorldPlaces.TilesApart(site, place.tile), place.heightMetres), inLine));
        }
        return most;
    }

    /// <summary>A site that would have seen this aircraft and did not, because one of ours jams it: noted, for the test list.</summary>
    internal static void Hid(VehiclePawn vehicle, SkySite site, PlanetTile at, double tiles, SkyTraveller traveller)
    {
        if (Jams.Count == 0 || !Seen.Wants("aircraft.radar-jam-hid", vehicle) || RaiseAt(site.Tile, at) is not (> 0.0 and var raise)) return;
        double clear = SkyRule.SeesTiles(site.Def.radarTiles, traveller.Metres, traveller.SeenSquareMetres);
        if (tiles > clear) return;
        Seen.Note("aircraft.radar-jam-hid", vehicle, site.Says, values: new List<KeyValuePair<string, double>>
        {
            new("tiles", tiles), new("seesTiles", clear), new("jammedTiles", SkyRule.SeesTiles(site.Def.radarTiles * RadarJamRule.SeesShare(raise), traveller.Metres, traveller.SeenSquareMetres)),
            new("raiseDb", raise),
        });
    }

    /// <summary>How near something must be, in cells, for this vehicle's jammed radar to still help its aim; null where nothing of the player's jams it.</summary>
    internal static float? ThroughCells(VehiclePawn vehicle)
    {
        List<RadarJam> jams = Jams;
        for (int i = 0; i < jams.Count; i++)
        {
            RadarJam jam = jams[i];
            if (jam.ofSite || jam.vehicle != vehicle || jam.by is not { Spawned: true } by || by.Map != vehicle.Map || !Sends(jam)) continue;
            return ThroughCells(by, Radar(by)!, vehicle);
        }
        return null;
    }

    /// <summary>The sum for it: its own distance to a fighter, shortened by the noise in the way of its beam [A: whatever it aims at is taken as in line with the jammer].</summary>
    static float ThroughCells(VehiclePawn by, CarriedRadarExtension radar, VehiclePawn jammed)
    {
        CarriedRadarExtension theirs = RadarOf(jammed) ?? plain;
        double floor = -174.0 + 10.0 * Math.Log10(theirs.bandwidthHz) + theirs.noiseFigureDb;
        double clear = RadarRule.DetectionRangeMetres(RadarRule.Dbm(theirs.peakWatts), theirs.gainDbi, theirs.megahertz, SignatureRule.FighterSquareMetres, floor, RadarRule.FluctuatingTargetSnrDb);
        double raise = RadarJamRule.RaiseDb(radar.jamWatts, radar.gainDbi, theirs.megahertz, CellsMetres(by, jammed), inLine: true, theirs.gainDbi, theirs.noiseFigureDb);
        return (float)(clear * RadarJamRule.SeesShare(raise) / FlightRules.MetresPerCell);
    }

    // ---- On the lists ----

    internal static void Register()
    {
        SkySight.RegisterNoise(RaiseAt);
        EmitterList.Register(OnMap);
        EmitterList.RegisterWorld(Overhead);
    }

    static IEnumerable<Emitter> OnMap(Map map) => Emitters(map);

    static IEnumerable<Emitter> Overhead() => Emitters(null);

    static readonly Dictionary<float, FloatRange[]> spreads = new();

    /// <summary>The frequencies the noise fills about a radar's own, one list for each: the radio remembers what a jammer covers by its list, so the same is given each time.</summary>
    static FloatRange[] Spread(float megahertz)
    {
        if (spreads.TryGetValue(megahertz, out FloatRange[]? known)) return known;
        float half = (float)(RadarJamRule.HopHertz / 2e6);
        return spreads[megahertz] = new[] { new FloatRange(megahertz - half, megahertz + half) };
    }

    /// <summary>What jams now, on this map or (null) in flight over the world: noise about the other's frequency, in its radar's beam.</summary>
    static IEnumerable<Emitter> Emitters(Map? map)
    {
        List<RadarJam> jams = Jams;
        for (int i = 0; i < jams.Count; i++)
        {
            if (!Sends(jams[i], buildSystems: false) || jams[i].Target is not { Valid: true } target) continue;
            VehiclePawn vehicle = jams[i].by!;
            CarriedRadarExtension radar = Radar(vehicle)!;
            DevicePlace place = CarriedRadars.Place(vehicle, radar);
            if (!place.Valid || place.map != map || map == null && !place.airborne) continue;
            float about = target.Site?.Def.radarMegahertz ?? (RadarOf(target.Vehicle!) ?? plain).megahertz;
            yield return VehicleDevices.AsEmitter(vehicle, place, EmitterUse.Jams, radar.jamWatts, Spread(about), radar.gainDbi, true);
        }
    }

    // ---- In words ----

    /// <summary>What its radar jams, so it does not search; null while it does not.</summary>
    public static string? WhatFor(VehiclePawn vehicle) =>
        TargetOf(vehicle) is { Valid: true } target ? "PhobosRadarJam_Line".Translate(vehicle.LabelShort.Named("VEHICLE"), target.Says.Named("WHAT")).Resolve() : null;
}

/// <summary>Which of the player's aircraft jam which radars now. Saved with the game.</summary>
public sealed class GameComponent_PhobosRadarJams : GameComponent
{
    internal List<RadarJam> jams = new();

    /// <summary>The current game's, set as the game makes it, so asking costs no search.</summary>
    public static GameComponent_PhobosRadarJams? Current { get; private set; }

    public GameComponent_PhobosRadarJams(Game game) => Current = this;

    public override void GameComponentTick()
    {
        if (jams.Count > 0 && Find.TickManager.TicksGame % AimedJamming.LookTicks == 0) AimedJamming.Look(this);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref jams, "PhobosRadarJams_Jams", LookMode.Deep);
        jams ??= new List<RadarJam>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) jams.RemoveAll(static jam => jam?.by == null || !jam.ofSite && jam.vehicle == null);
    }
}
