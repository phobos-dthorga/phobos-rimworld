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
public sealed record HomeSky(SkyLink Link, Thing Station);

/// <summary>Why a home and a satellite over it cannot pass data (Radio 0.153.1): by how many dB, what the home's noise adds, and at which station.</summary>
public sealed record SkyWhy(SkyFault Fault, double ShortDb, double NoiseDb, Thing? Station);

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

    static readonly TickCache<(Map Home, ThingDef Radio, double Height), HomeSky?> homeLinks = new(HomeKeepTicks, 64);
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

    static HomeSky? HomeLink(WorldObject_PhobosSatellite satellite, Map home) =>
        satellite.Payload.mailRadio is not { } radio ? null : homeLinks.Get((home, radio, satellite.HeightMetres), static key =>
        {
            HomeSky? best = null;
            double bestSpeed = 0;
            if (SettlementRadios.EndFor(key.Radio) is not { } far) return null;
            foreach (RelayNode end in FactionDoctors.StationEnds(key.Home))
                // Weighed in the channels its station has (Radio 0.150.0): a terminal's four may beat a desk's better antenna and one.
                if (Of(end, far, key.Height) is { } link && DataChannels.Empty(end.End.Thing) is { Any: true } room
                    && Speed(link.Within(room, DataChannels.WidthHz(end.End.Thing), RadioMod.Settings.dataSpeed)) is var speed && speed > bestSpeed)
                    (best, bestSpeed) = (new HomeSky(link, end.End.Thing), speed);
            return best;
        });

    /// <summary>
    /// What keeps a home and a satellite that passes over it from passing data, by the station that comes nearest to it, at the best moment of a pass; null
    /// when nothing does or it never passes. Asked only where a player reads the answer.
    /// </summary>
    public static SkyWhy? WhyNot(WorldObject_PhobosSatellite satellite, Map home) =>
        Over(satellite, home) is { DownBits: > 0, UpBits: > 0 } ? null : whys.Get((satellite, home), static key => WorkOutWhy(key.Satellite, key.Home));

    static SkyWhy? WorkOutWhy(WorldObject_PhobosSatellite satellite, Map home)
    {
        if (satellite.Payload.mailRadio is not { } radio || SettlementRadios.EndFor(radio) is not { } far || Track(satellite, home.Tile) is not { } track) return null;
        var choice = RadioMod.Settings.dataSpeed;
        SkyWhy? best = null;
        double nearest = double.PositiveInfinity;
        foreach (RelayNode end in FactionDoctors.StationEnds(home))
        {
            if (LinkBudgetService.EvaluateOverhead(end, far, satellite.HeightMetres, RadioRulesDef.Current) is not { } link || Of(link, end) is not { } whole) continue;
            Thing station = end.End.Thing;
            if (DataChannels.Empty(station) is not { Any: true } room) continue;
            (double down, double up) = whole.Within(room, DataChannels.WidthHz(station), choice).ShortAt(track, track.HighestTick, choice);
            if (System.Math.Max(down, up) >= nearest) continue;
            nearest = System.Math.Max(down, up);
            // The satellite is the second end, so what the home hears is the way back: its quiet floor, then the colony's noise, then any jamming.
            double quiet = NoiseFloor.ThermalDbm(link.Mode.bandwidthHz, link.A.NoiseFigureDb);
            double noisy = NoiseFloor.TotalDbm(link.Mode.bandwidthHz, link.A.NoiseFigureDb, link.LocalNoiseAtADbm);
            (SkyFault fault, double shortDb) = SkyFaultRule.Judge(down, up, noisy - quiet, link.Budget.Reverse.Inputs.NoiseFloorDbm - noisy);
            best = new SkyWhy(fault, shortDb, noisy - quiet, station);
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
            : new SkyLink(modems, link.Band.centreMHz, rules.satelliteSpeedMetresPerSecond, rules.dopplerLossCapDb, ground.End.TracksDoppler);
    }

    /// <summary>The two speeds together were it overhead, to pick a home's best antenna by.</summary>
    static double Speed(SkyLink link)
    {
        double down = 0, up = 0;
        foreach (SkyModem modem in link.Modems)
        {
            down = System.Math.Max(down, DataSpeed.AcknowledgedBps(modem.Figures, modem.DownSnrDb, modem.UpSnrDb, RadioMod.Settings.dataSpeed));
            up = System.Math.Max(up, DataSpeed.AcknowledgedBps(modem.Figures, modem.UpSnrDb, modem.DownSnrDb, RadioMod.Settings.dataSpeed));
        }
        return down + up;
    }
}
