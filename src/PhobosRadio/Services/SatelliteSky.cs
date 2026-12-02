using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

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

    static readonly TickCache<(Map Home, ThingDef Radio, double Height), SkyLink?> homeLinks = new(HomeKeepTicks, 64);
    static readonly TickCache<(ThingDef Set, ThingDef Radio, double Height), SkyLink?> townLinks = new(TownKeepTicks, 64);
    static readonly TickCache<(WorldObject_PhobosSatellite Satellite, PlanetTile Tile), SkyFigures> figures = new(FiguresKeepTicks, 1024);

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

    /// <summary>What it can carry over a home, by the home's best powered antenna; null when it never passes, carries no data, or no station can talk to it.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, Map home) => Figures(satellite, home.Tile, HomeLink(satellite, home));

    /// <summary>What it can carry over a town, by the town's own set pointed at the sky.</summary>
    public static SkyFigures? Over(WorldObject_PhobosSatellite satellite, Settlement town) => Figures(satellite, town.Tile, TownLink(satellite, town));

    static SkyFigures? Figures(WorldObject_PhobosSatellite satellite, PlanetTile tile, SkyLink? link)
    {
        if (link == null) return null;
        var choice = RadioMod.Settings.dataSpeed;
        if (figures.TryGet((satellite, tile), out SkyFigures held) && held.Choice == choice && held.Link.SameAs(link)
            && (held.Track.Always || held.Track.LapTicks == Satellites.LapTicks)) return held;
        if (Track(satellite, tile) is not { } track) return null;
        var made = new SkyFigures(track, link, choice);
        figures.Set((satellite, tile), made);
        return made;
    }

    static SkyLink? HomeLink(WorldObject_PhobosSatellite satellite, Map home) =>
        satellite.Payload.mailRadio is not { } radio ? null : homeLinks.Get((home, radio, satellite.HeightMetres), static key =>
        {
            SkyLink? best = null;
            double bestSpeed = 0;
            if (SettlementRadios.EndFor(key.Radio) is not { } far) return null;
            foreach (RelayNode end in FactionDoctors.StationEnds(key.Home))
                if (Of(end, far, key.Height) is { } link && Speed(link) is var speed && speed > bestSpeed) (best, bestSpeed) = (link, speed);
            return best;
        });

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
        var rules = RadioRulesDef.Current;
        if (LinkBudgetService.EvaluateOverhead(ground, satellite, heightMetres, rules) is not { } link) return null;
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
