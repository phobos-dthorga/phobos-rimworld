using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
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
/// What each satellite of the player's can carry over each place (Radio 0.144.0; docs/development/radio-data-links.md, DL10 to DL12 and DL17): its way
/// across that place's sky, the link between the two worked out once as if it stood overhead, and from both what a pass carries. The mail, the passes
/// window and the satellite's panel all read it here, so they cannot disagree.
/// <para>Cost: nothing on its own. Asked, one link budget for each antenna of a home, once a rare tick a kind of satellite, and one for each kind of
/// town set, once a game hour. A pass is summed (a few hundred logarithms) once, and again only when the link, the lap or the player's rule of speed
/// changes. Nothing is saved.</para>
/// </summary>
public static class SatelliteSky
{
    const int HomeKeepTicks = WorldObject_PhobosSatellite.LookTicks, TownKeepTicks = 2500, FiguresKeepTicks = 60000;

    static readonly TickCache<(Map Home, ThingDef Radio, double Height), List<HomeSky>> homeLinks = new(HomeKeepTicks, 64);
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, Map Home), HomeSky?> homeBest = new(HomeKeepTicks, 64);
    static readonly TickCache<(ThingDef Set, ThingDef Radio, double Height), SkyLink?> townLinks = new(TownKeepTicks, 64);
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile, int Channels, double Share), SkyFigures> figures = new(FiguresKeepTicks, 1024);

    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, Map Home), SkyWhy?> whys = new(HomeKeepTicks, 64);

    /// <summary>The tick now as the satellite's own clock counts it: since its launch.</summary>
    public static double Clock(WorldObject_PhobosSatellite satellite) => Find.TickManager.TicksAbs - satellite.LaunchedTick;

    /// <summary>The satellite's way across the sky of a tile, or null when it never stands high enough there (or the tile is not on the ground).</summary>
    public static SkyTrack? Track(WorldObject_PhobosSatellite satellite, PlanetTile tile)
    {
        if (!tile.Valid || !WorldPlaces.OnSurface(tile)) return null;
        var rules = RadioRulesDef.Current;
        double mask = rules.orbitMinElevationDegrees * Mathf.Deg2Rad;
        Vector3 c = Find.WorldGrid.GetTileCenter(tile).normalized;
        return satellite.Geostationary
            ? SkyTrack.Fixed(Vector3.Angle(c, satellite.Direction) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, satellite.HeightMetres, mask)
            : SkyTrack.Circling(new Vec3(c.x, c.y, c.z), satellite.U, satellite.V, Satellites.LapTicks, rules.orbitPlanetRadiusMetres, satellite.HeightMetres, mask);
    }

    /// <summary>What it can carry over a home, by the home's best powered antenna with that station's channels all free (Radio 0.150.0); null when it never
    /// passes, carries no data, or no station can talk to it.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, Map home) =>
        HomeLink(satellite, home) is { } sky ? Figures(satellite, home.Tile, sky.Link, DataChannels.Empty(sky.Station), sky.Station) : null;

    /// <summary>
    /// What it carries over a home now, in the room that station's calls leave (Radio 0.150.0), with the station and the room; nothing to carry it with
    /// when there is none. The calls are asked about only while it is up, or was since the last look.
    /// </summary>
    public static (SkyFigures? Sky, Thing? Station, DataRoom Room) Now(WorldObject_PhobosSatellite satellite, Map home, bool besidesData = false)
    {
        if (HomeLink(satellite, home) is not { } sky) return (null, null, DataRoom.None);
        double clock = Clock(satellite);
        if (Track(satellite, home.Tile) is not { } track) return (null, null, DataRoom.None);
        if (track.PassAt(clock - WorldObject_PhobosSatellite.LookTicks).Rises > clock) return (Over(satellite, home), sky.Station, DataRoom.None);
        DataRoom room = DataChannels.Now(sky.Station, besidesData);
        return (room.Any ? Figures(satellite, home.Tile, sky.Link, room, sky.Station) : null, sky.Station, room);
    }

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

    /// <summary>Every antenna of a home that could pass data to a satellite of this kind, each link worked out once as if it stood overhead.</summary>
    static List<HomeSky> HomeLinks(WorldObject_PhobosSatellite satellite, Map home) =>
        satellite.Payload.mailRadio is not { } radio ? new List<HomeSky>() : homeLinks.Get((home, radio, satellite.HeightMetres), static key =>
        {
            var links = new List<HomeSky>();
            if (SettlementRadios.EndFor(key.Radio) is not { } far) return links;
            foreach (RelayNode end in FactionDoctors.StationEnds(key.Home))
                if (DataChannels.Empty(end.End.Thing).Any && LinkBudgetService.EvaluateOverhead(end, far, key.Height, RadioRulesDef.Current) is { } link && Of(link, end) is { } sky)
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
        if (satellite.Payload.mailRadio == null || Track(satellite, home.Tile) is not { } track) return null;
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
        satellite.Payload.mailRadio is { } radio && SettlementRadios.EndFor(radio) is { } end ? end.Bands.Select(band => band.label).ToCommaListOr() : "?";

    static SkyLink? TownLink(WorldObject_PhobosSatellite satellite, Settlement town)
    {
        if (satellite.Payload.mailRadio is not { } radio || SettlementRadios.EndTowardSky(town) is not { } end) return null;
        var key = (end.End.Thing.def, radio, satellite.HeightMetres);
        if (townLinks.TryGet(key, out SkyLink? held)) return held;
        SkyLink? link = SettlementRadios.EndFor(radio) is { } far ? Of(end, far, satellite.HeightMetres) : null;
        townLinks.Set(key, link);
        return link;
    }

    static SkyLink? Of(RelayNode ground, RadioEndpoint satellite, double heightMetres)
    {
        return LinkBudgetService.EvaluateOverhead(ground, satellite, heightMetres, RadioRulesDef.Current) is { } link ? Of(link, ground) : null;
    }

    static SkyLink? Of(LinkEvaluation link, RelayNode ground)
    {
        var rules = RadioRulesDef.Current;
        List<SkyModem> modems = RadioData.SkyModems(link);
        return modems.Count == 0 ? null
            : new SkyLink(modems, link.Band.centreMHz, rules.satelliteSpeedMetresPerSecond, rules.dopplerLossCapDb, ground.End.TracksDoppler) { Pattern = SkyAntennas.Real ? ground.End.PatternOn(link.Band) : null };
    }
}
