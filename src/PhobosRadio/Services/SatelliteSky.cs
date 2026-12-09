using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A home's best link with a satellite, and the station whose channels it uses.</summary>
public sealed record HomeSky(SkyLink Link, Thing Station)
{
    /// <summary>What the colony's noise and then any jamming add to the station's floor, in dB.</summary>
    public double NoiseDb { get; init; }
    public double JammingDb { get; init; }
}

/// <summary>Why a home and a satellite over it cannot pass data (Radio 0.153.1): by how many dB, what the home's noise adds, at which station, and whether that
/// station's antenna looks along the ground, which costs it here (Radio 0.155.0).</summary>
public sealed record SkyWhy(SkyFault Fault, double ShortDb, double NoiseDb, Thing? Station, bool AlongGround = false);

/// <summary>
/// One place that hears a satellite for a home (Radio 0.179.0, DL24): the home's own best station, or a far ground station (<paramref name="Site"/>) with the
/// microwave way its mail goes on by.
/// </summary>
public sealed record SkyGround(SkyFigures Sky, string Label, IGroundSite? Site = null, BackboneWay? Way = null);

/// <summary>What a satellite carries for a home now: the figures (null for none), the station whose channels it uses and the room they leave, or the far ground station it goes by.</summary>
public readonly record struct SkyNow(SkyFigures? Sky, Thing? Station, DataRoom Room, SkyGround? Far = null);

/// <summary>
/// What each satellite of the player's can carry over each place (Radio 0.144.0; docs/development/radio-data-links.md, DL10 to DL12 and DL17): its way
/// across that place's sky, the link between the two worked out once as if it stood overhead, and from both what a pass carries. The mail, the passes
/// window and the satellite's panel all read it here, so they cannot disagree.
/// <para>Cost: nothing on its own. Asked, one link budget for each antenna of a home, once a rare tick a kind of satellite, and one for each kind of
/// town set, once a game hour. A pass is summed (a few hundred logarithms) once, and again only when the link, the lap or the player's rule of speed
/// changes. Nothing is saved.</para>
/// <para>A home's far ground stations (Radio 0.179.0; <see cref="GroundStations"/>) add, for each, one link budget a game hour and kind of satellite, and a lookup
/// of its microwave way every 250 ticks.</para>
/// </summary>
public static class SatelliteSky
{
    const int HomeKeepTicks = WorldObject_PhobosSatellite.LookTicks, TownKeepTicks = 2500, FiguresKeepTicks = 60000;

    static readonly TickCache<(Map Home, ThingDef Radio, double Height, int Laptops), List<HomeSky>> homeLinks = new(HomeKeepTicks, 64);
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, Map Home), HomeSky?> homeBest = new(HomeKeepTicks, 64);
    static readonly TickCache<(Thing Set, ThingDef Radio, double Height), SkyLink?> townLinks = new(TownKeepTicks, 64);
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile, int Channels, double Share), SkyFigures> figures = new(FiguresKeepTicks, 1024);

    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, Map Home), SkyWhy?> whys = new(HomeKeepTicks, 64);

    /// <summary>The tick now as the satellite's own clock counts it: since its launch.</summary>
    public static double Clock(WorldObject_PhobosSatellite satellite) => Find.TickManager.TicksAbs - satellite.LaunchedTick;

    /// <summary>
    /// Each satellite's way across each place's sky, kept (Radio 0.235.0, SPL3): with the planet turning, a day's passes are found once and read for
    /// every later day. A new satellite or place is a new key, and so is a new lap; what is kept is the way alone, so a satellite that dies or
    /// comes back needs none found again. Kept a day, so one gone from orbit or a place left behind falls out.
    /// </summary>
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile, int Lap), SkyTrack?> tracks = new(GenDate.TicksPerDay, 1024);

    /// <summary>
    /// The satellite's way across the sky of a tile, or null when it never stands high enough there. A tile in orbit (a home up there) sees it by
    /// crosslink since Radio 0.258.0 (docs/development/radio-from-orbit.md, OH3): <see cref="TrackFromOrbit"/>.
    /// </summary>
    public static SkyTrack? Track(WorldObject_PhobosSatellite satellite, PlanetTile tile)
    {
        if (!tile.Valid || !WorldPlaces.OnSurface(tile) && !SpacePath.InSpace(tile)) return null;
        return tracks.Get((satellite, tile, Satellites.LapTicks), static key =>
        {
            WorldObject_PhobosSatellite satellite = key.Satellite;
            return SpacePath.InSpace(key.Tile)
                ? TrackFromOrbit(key.Tile, satellite.Geostationary, satellite.Direction, satellite.U, satellite.V, satellite.HeightMetres, satellite.TurnFrom, key.Lap)
                : TrackFor(key.Tile, satellite.Geostationary, satellite.Direction, satellite.U, satellite.V, satellite.HeightMetres, satellite.TurnFrom, key.Lap);
        });
    }

    /// <summary>
    /// The way of an orbit as a home in orbit over a tile sees it (Radio 0.258.0, OH3): the home kept over its tile at the rules' orbit height,
    /// turning with the planet as the tile does; a satellite in view while the line between them clears the rules' grazing height. Null when it
    /// never is. A home that circles (OH6, Radio 0.261.0) is still worked out here from its parked tile [simplification].
    /// </summary>
    public static SkyTrack? TrackFromOrbit(PlanetTile tile, bool geostationary, Vector3 fixedDirection, Vec3 u, Vec3 v, double heightMetres, double turnFrom, int lap)
    {
        var rules = RadioRulesDef.Current;
        Vector3 c = Find.WorldGrid.GetTileCenter(tile).normalized;
        return geostationary
            ? SkyTrack.FixedFromOrbit(Vector3.Angle(c, fixedDirection) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, heightMetres, rules.crosslinkGrazingMetres)
            : SkyTrack.CirclingFromOrbit(new Vec3(c.x, c.y, c.z), u, v, lap, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, heightMetres,
                rules.crosslinkGrazingMetres, GenDate.TicksPerDay, turnFrom);
    }

    /// <summary>
    /// Whether a satellite may serve a map: a home of the player's, on the ground or in orbit (Radio 0.258.0, OH3; before it, the ground only).
    /// Every list of the homes satellites pass over asks this.
    /// </summary>
    public static bool HomeUnder(Map map) => map.IsPlayerHome && map.Tile.Valid && (WorldPlaces.OnSurface(map.Tile) || SpacePath.InSpace(map.Tile));

    /// <summary>The distance a home's link with a satellite is worked out at: straight up from the ground, or across the gap from orbit (Radio 0.258.0).</summary>
    static double LinkMetres(Map home, double satelliteHeightMetres) => SpacePath.InSpace(home.Tile)
        ? SkyTrack.CrosslinkReferenceMetres(RadioRulesDef.Current.orbitHeightMetres, satelliteHeightMetres) : satelliteHeightMetres;

    /// <summary>
    /// The way across a tile's sky of an orbit (Radio 0.239.0, moved out of <see cref="Track"/> for the planner's trial satellite, SPL8, so a real
    /// and a planned satellite are one sum): a geostationary one at a fixed angle from the point beneath it, a circling one by its plane over the
    /// turning ground, turning from <paramref name="turnFrom"/> ticks after its launch. Null when it never stands high enough there.
    /// </summary>
    public static SkyTrack? TrackFor(PlanetTile tile, bool geostationary, Vector3 fixedDirection, Vec3 u, Vec3 v, double heightMetres, double turnFrom, int lap)
    {
        var rules = RadioRulesDef.Current;
        double mask = rules.orbitMinElevationDegrees * Mathf.Deg2Rad;
        Vector3 c = Find.WorldGrid.GetTileCenter(tile).normalized;
        return geostationary
            ? SkyTrack.Fixed(Vector3.Angle(c, fixedDirection) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, heightMetres, mask)
            : SkyTrack.Circling(new Vec3(c.x, c.y, c.z), u, v, lap, rules.orbitPlanetRadiusMetres, heightMetres, mask, GenDate.TicksPerDay, turnFrom);
    }

    /// <summary>What it can carry over a home, by the home's best powered antenna with that station's channels all free (Radio 0.150.0); null when it never
    /// passes, carries no data, or no station can talk to it.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, Map home) =>
        HomeLink(satellite, home) is { } sky ? Figures(satellite, home.Tile, sky.Link, DataChannels.Empty(sky.Station), sky.Station) : null;

    /// <summary>
    /// What it carries over a home now by its own station, in the room that station's calls leave (Radio 0.150.0), with the station and the room; nothing to carry it with
    /// when there is none. The calls are asked about only while it is up, or was since the last look.
    /// </summary>
    static SkyNow OwnNow(WorldObject_PhobosSatellite satellite, Map home, bool besidesData)
    {
        if (HomeLink(satellite, home) is not { } sky) return new SkyNow(null, null, DataRoom.None);
        double clock = Clock(satellite);
        if (Track(satellite, home.Tile) is not { } track) return new SkyNow(null, null, DataRoom.None);
        if (track.PassAt(clock - WorldObject_PhobosSatellite.LookTicks).Rises > clock) return new SkyNow(Over(satellite, home), sky.Station, DataRoom.None);
        DataRoom room = DataChannels.Now(sky.Station, besidesData);
        return new SkyNow(room.Any ? Figures(satellite, home.Tile, sky.Link, room, sky.Station) : null, sky.Station, room);
    }

    /// <summary>
    /// The same by whichever ground of the home's carried the most since the last look (Radio 0.179.0): its own station, or a far one the satellite is over, whose
    /// channels serve nothing else.
    /// </summary>
    public static SkyNow Now(WorldObject_PhobosSatellite satellite, Map home, bool besidesData = false)
    {
        SkyNow best = OwnNow(satellite, home, besidesData);
        double clock = Clock(satellite), from = clock - WorldObject_PhobosSatellite.LookTicks, most = -1;
        foreach (SkyGround ground in Grounds(satellite, home))
        {
            if (ground.Site == null || ground.Sky.Track.PassAt(from).Rises > clock) continue;
            if (most < 0) most = best is { Sky: { } own, Room.Any: true } ? Moved(own) : 0;
            double here = Moved(ground.Sky);
            if (here > most) (best, most) = (new SkyNow(ground.Sky, null, DataRoom.Unlimited, ground), here);
        }
        return best;

        double Moved(SkyFigures sky) =>
            sky.Carry(from, clock, double.PositiveInfinity, down: true).Bits + sky.Carry(from, clock, double.PositiveInfinity, down: false).Bits;
    }

    // ---- A home's grounds (Radio 0.179.0, DL24) ----

    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, Map Home, int Backbone), List<SkyGround>> grounds = new(HomeKeepTicks, 64);
    static readonly TickCache<(IGroundSite Site, ThingDef Radio, double Height), SkyLink?> siteLinks = new(TownKeepTicks, 64);

    /// <summary>Something about a far ground station changed: what the homes hear is worked out again.</summary>
    public static void ForgetGrounds()
    {
        grounds.Empty();
        siteLinks.Empty();
    }

    /// <summary>
    /// Every place that passes a home data to and from a satellite, both ways, with that station's channels all free: the home's own best station first, then each
    /// ground station its microwave links reach. None while the home has no station with power, which is what sends and keeps the mail.
    /// </summary>
    public static List<SkyGround> Grounds(WorldObject_PhobosSatellite satellite, Map home) => grounds.Get((satellite, home, Backbone.Version), static key =>
    {
        var found = new List<SkyGround>();
        if (Over(key.Satellite, key.Home) is { DownBits: > 0, UpBits: > 0 } own) found.Add(new SkyGround(own, key.Home.Parent.Label));
        if (Backbone.All.Count == 0 || !SatelliteMail.HasStation(key.Home)) return found;
        foreach (IGroundSite site in GroundStations.Sites())
            if (Backbone.Fastest((WorldObject)site, key.Home.Parent) is { Worth: > 0 } way && Over(key.Satellite, site, way) is { DownBits: > 0, UpBits: > 0 } sky)
                found.Add(new SkyGround(sky, ((WorldObject)site).LabelCap, site, way));
        return found;
    });

    /// <summary>What it can carry over a far ground station, at no more than the microwave way home passes on (with none, as fast as the two hear each other: Radio 0.188.0, for a mailbox there); null when it never passes or they cannot hear each other.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, IGroundSite site, BackboneWay? way = null)
    {
        if (satellite.MailRadio is not { } radio) return null;
        SkyLink? link = siteLinks.Get((site, radio, satellite.HeightMetres), static key =>
            GroundStations.EndOf(key.Site) is { } end && SettlementRadios.EndFor(key.Radio) is { } far ? Of(end, far, key.Height) : null);
        return link == null ? null : Figures(satellite, ((WorldObject)site).Tile, way == null ? link : link with { CapBps = way.Worth }, DataRoom.Unlimited, null);
    }

    /// <summary>The ground a home hears a satellite by next, one way, and how many ticks off that is: the fastest of those it is over now, else the next it rises over.</summary>
    public static (SkyGround Ground, int Ticks)? Next(WorldObject_PhobosSatellite satellite, Map home, bool down)
    {
        (SkyGround, int)? best = null;
        double clock = Clock(satellite), soonest = double.PositiveInfinity, fastest = -1;
        foreach (SkyGround ground in Grounds(satellite, home))
        {
            if (ground.Sky.PassBits(down) <= 0) continue;
            double off = System.Math.Max(0, ground.Sky.Track.PassAt(clock).Rises - clock), speed = 0;
            if (off > soonest) continue;
            if (off <= 0)
            {
                (double downs, double ups) = ground.Sky.SpeedAt(clock);
                speed = down ? downs : ups;
                if (soonest <= 0 && speed <= fastest) continue;
            }
            (best, soonest, fastest) = ((ground, (int)off), off, speed);
        }
        return best;
    }

    static readonly Dictionary<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile), int> carrying = new();

    /// <summary>Data crosses between a satellite and a place until then, for the world map's picture.</summary>
    public static void Carry(WorldObject_PhobosSatellite satellite, PlanetTile tile, int until) => carrying[(satellite, tile)] = until;

    /// <summary>The satellites and places data crosses between now.</summary>
    public static IEnumerable<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile)> Carrying()
    {
        if (carrying.Count == 0) yield break;
        int now = Find.TickManager.TicksGame;
        foreach (((WorldObject_PhobosSatellite satellite, PlanetTile tile), int until) in carrying)
            if (now <= until && until - now <= 10000 && !satellite.Destroyed) yield return (satellite, tile);
    }

    /// <summary>A new game, or another: nothing of the last one's is drawn.</summary>
    public static void Clear() => carrying.Clear();

    /// <summary>What it can carry over a town, by the town's own set pointed at the sky. A town's channels are its own business.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, Settlement town) =>
        Figures(satellite, town.Tile, TownLink(satellite, town), DataRoom.Unlimited, null);

    static SkyFigures? Figures(WorldObject_PhobosSatellite satellite, PlanetTile tile, SkyLink? whole, DataRoom room, Thing? station)
    {
        if (whole == null || !room.Any) return null;
        var choice = RadioMod.Settings.dataSpeed;
        SkyLink link = station == null ? whole : whole.Within(room, DataChannels.WidthHz(station), choice);
        var key = (satellite, tile, room.Channels, room.Share);
        if (figures.TryGet(key, out SkyFigures held) && held.Choice == choice && held.Link.SameAs(link)
            && (held.Track.Always || held.Track.LapTicks == Satellites.LapTicks)) return held;
        if (Track(satellite, tile) is not { } track) return null;
        var made = new SkyFigures(track, link, choice);
        figures.Set(key, made);
        return made;
    }

    /// <summary>
    /// A home's best station for a satellite: the one that runs fastest at a few moments of its pass, in the channels it has (Radio 0.150.0: a terminal's four
    /// may beat a desk's better antenna and one). By moments, not overhead, since Radio 0.155.0: a mast hears nothing overhead that it hears lower down.
    /// </summary>
    static HomeSky? HomeLink(WorldObject_PhobosSatellite satellite, Map home) => homeBest.Get((satellite, home), static key =>
    {
        if (Track(key.Satellite, key.Home.Tile) is not { } track) return null;
        HomeSky? best = null;
        double bestSpeed = 0;
        var choice = RadioMod.Settings.dataSpeed;
        foreach (HomeSky sky in HomeLinks(key.Satellite, key.Home))
        {
            SkyLink link = sky.Link.Within(DataChannels.Empty(sky.Station), DataChannels.WidthHz(sky.Station), choice);
            double speed = 0;
            foreach (double tick in track.Moments())
            {
                (double down, double up) = link.SpeedAt(track, tick, choice);
                speed += down + up;
            }
            if (speed > bestSpeed) (best, bestSpeed) = (sky, speed);
        }
        return best;
    });

    /// <summary>
    /// Every antenna of a home that could pass data to a satellite of this kind, each link worked out once as if it stood overhead; from a home
    /// in orbit, across the gap between the orbits, with no ionosphere or antenna pattern by height (Radio 0.258.0 [simplification]).
    /// </summary>
    static List<HomeSky> HomeLinks(WorldObject_PhobosSatellite satellite, Map home) =>
        satellite.MailRadio is not { } radio ? new List<HomeSky>() : homeLinks.Get((home, radio, LinkMetres(home, satellite.HeightMetres), LaptopDesks.Version), static key =>
        {
            var links = new List<HomeSky>();
            if (SettlementRadios.EndFor(key.Radio) is not { } far) return links;
            bool up = SpacePath.InSpace(key.Home.Tile);
            // Radio 0.364.0: or, where no station works, a laptop desk's radios.
            foreach (RelayNode end in FactionDoctors.MailEnds(key.Home, called: false))
                if (DataChannels.Empty(end.End.Thing).Any
                    && (up ? LinkBudgetService.EvaluateCrosslink(end, far, key.Height, RadioRulesDef.Current) : LinkBudgetService.EvaluateOverhead(end, far, key.Height, RadioRulesDef.Current)) is { } link
                    && Of(link, end, byHeight: !up) is { } sky)
                    links.Add(new HomeSky(sky, end.End.Thing) { NoiseDb = NoiseDb(link), JammingDb = JammingDb(link) });
            return links;
        });

    /// <summary>What the colony's noise adds to a station's floor, in dB: the satellite is the second end, so the first one's floor is the station's.</summary>
    static double NoiseDb(LinkEvaluation link) => NoisyDbm(link) - NoiseFloor.ThermalDbm(link.Mode.bandwidthHz, link.NoiseFigureADb);

    /// <summary>What jamming adds on top of that, in dB.</summary>
    static double JammingDb(LinkEvaluation link) => link.Budget.Reverse.Inputs.NoiseFloorDbm - NoisyDbm(link);

    static double NoisyDbm(LinkEvaluation link) => NoiseFloor.TotalDbm(link.Mode.bandwidthHz, link.NoiseFigureADb, link.LocalNoiseAtADbm);

    /// <summary>Whether a home's best station for a satellite hears it by an antenna that looks along the ground, where one that looks up would hear it better.</summary>
    public static bool AlongGround(WorldObject_PhobosSatellite satellite, Map home) => HomeLink(satellite, home) is { Link.Pattern.Shape: SkyShape.Upright };

    /// <summary>
    /// What keeps a home and a satellite that passes over it from passing data, by the station that comes nearest to it, at the best moment of a pass; null
    /// when nothing does or it never passes. Asked only where a player reads the answer.
    /// </summary>
    public static SkyWhy? WhyNot(WorldObject_PhobosSatellite satellite, Map home) =>
        Over(satellite, home) is { DownBits: > 0, UpBits: > 0 } ? null : whys.Get((satellite, home), static key => WorkOutWhy(key.Satellite, key.Home));

    static SkyWhy? WorkOutWhy(WorldObject_PhobosSatellite satellite, Map home)
    {
        if (satellite.MailRadio == null || Track(satellite, home.Tile) is not { } track) return null;
        var choice = RadioMod.Settings.dataSpeed;
        SkyWhy? best = null;
        double nearest = double.PositiveInfinity;
        foreach (HomeSky sky in HomeLinks(satellite, home))
        {
            SkyLink link = sky.Link.Within(DataChannels.Empty(sky.Station), DataChannels.WidthHz(sky.Station), choice);
            foreach (double tick in track.Moments())
            {
                (double down, double up) = link.ShortAt(track, tick, choice);
                if (System.Math.Max(down, up) >= nearest) continue;
                nearest = System.Math.Max(down, up);
                (SkyFault fault, double shortDb) = SkyFaultRule.Judge(down, up, sky.NoiseDb, sky.JammingDb);
                best = new SkyWhy(fault, shortDb, sky.NoiseDb, sky.Station, sky.Link.Pattern is { Shape: SkyShape.Upright });
            }
        }
        return best ?? new SkyWhy(SkyFault.NoAntenna, 0, 0, null);
    }

    /// <summary>The bands a satellite carries data on, for the player.</summary>
    public static string BandsText(WorldObject_PhobosSatellite satellite) =>
        satellite.MailRadio is { } radio && SettlementRadios.EndFor(radio) is { } end ? end.Bands.Select(band => band.label).ToCommaListOr() : "?";

    static SkyLink? TownLink(WorldObject_PhobosSatellite satellite, Settlement town)
    {
        if (satellite.MailRadio is not { } radio || SettlementRadios.EndTowardSky(town) is not { } end) return null;
        var key = (end.End.Thing, radio, satellite.HeightMetres);
        if (townLinks.TryGet(key, out SkyLink? held)) return held;
        SkyLink? link = SettlementRadios.EndFor(radio) is { } far ? Of(end, far, satellite.HeightMetres) : null;
        townLinks.Set(key, link);
        return link;
    }

    static SkyLink? Of(RelayNode ground, RadioEndpoint satellite, double heightMetres)
    {
        return LinkBudgetService.EvaluateOverhead(ground, satellite, heightMetres, RadioRulesDef.Current) is { } link ? Of(link, ground) : null;
    }

    static SkyLink? Of(LinkEvaluation link, RelayNode ground, bool byHeight = true)
    {
        var rules = RadioRulesDef.Current;
        List<SkyModem> modems = RadioData.SkyModems(link);
        return modems.Count == 0 ? null
            : new SkyLink(modems, link.Band.centreMHz, rules.satelliteSpeedMetresPerSecond, rules.dopplerLossCapDb, ground.End.TracksDoppler)
                { Pattern = byHeight && SkyAntennas.Real ? ground.End.PatternOn(link.Band) : null };
    }
}
