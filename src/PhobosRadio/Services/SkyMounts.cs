using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a home's turning antennas follow across the sky, and where that stands (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG2). For
/// looks and for the player: no link reads it.</summary>
public static class SkyMounts
{
    static readonly TickCache<(Map Home, ThingDef Mount), SkyTarget?> targets = new(GenTicks.TickRareInterval, 32);

    /// <summary>
    /// What a home's mounts of one kind follow now, or wait for: a satellite that works a band of their antenna, or, for one built for bounces, what the best open
    /// bounce comes off (Radio 0.172.0); null with nothing of either.
    /// <para>A mount for bounces asks for the open ones, which are worked out once a game hour for a home (<see cref="RadioEme"/>).</para>
    /// </summary>
    public static SkyTarget? Target(CompSkyMount mount) => targets.Get((mount.parent.Map, mount.parent.def), static key =>
        (key.Mount.GetCompProperties<CompProperties_SkyMount>() is { followsBounces: true } ? Bounce(key.Home) : null)
        ?? Passing(key.Home, key.Mount.GetCompProperties<CompProperties_Antenna>()?.bands));

    /// <summary>A satellite that is up, then a ship overhead that the home knows of (Radio 0.182.0, SG14), then the satellite that rises next.</summary>
    static SkyTarget? Passing(Map map, List<BandDef>? bands) =>
        Satellite(map, bands) is var satellite && satellite is { Up: true } ? satellite : OrbitShips.Target(map, bands) ?? satellite;

    /// <summary>What the best open bounce from a home comes off, while it is still up.</summary>
    static SkyTarget? Bounce(Map home)
    {
        foreach (EmeLink link in RadioEme.Open(home))
        {
            if (link.Reflector.Owner.Destroyed) continue;
            var target = new SkyTarget(link.Reflector.Owner, link.Reflector.Label, link.Reflector.HeightMetres, Still: !link.Reflector.Moves, Up: true, RisesInTicks: 0,
                BounceTo: link.Far.Label);
            if (AimAt(home.Tile, target).Elevation >= RadioRulesDef.Current.orbitMinElevationDegrees) return target;
        }
        return null;
    }

    /// <summary>Whether a satellite works any of these bands, by its repeater or its mail.</summary>
    static bool Works(WorldObject_PhobosSatellite satellite, List<BandDef>? bands)
    {
        if (bands == null) return true;
        PhobosSatellitePayload payload = satellite.Payload;
        ThingDef? repeater = payload.relaysCalls ? payload.transponder ?? RadioSatelliteDefOf.PhobosRadio_SatelliteTransponder : null;
        return On(repeater) || On(payload.mailRadio);

        bool On(ThingDef? radio) => radio?.GetCompProperties<CompProperties_Radio>()?.bands.Exists(bands.Contains) == true;
    }

    static SkyTarget? Satellite(Map map, List<BandDef>? bands)
    {
        SkyTarget? best = null;
        double bestWorth = double.NegativeInfinity;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Silent || !Works(satellite, bands) || SatelliteSky.Track(satellite, map.Tile) is not { } track) continue;
            double clock = SatelliteSky.Clock(satellite), rises = track.PassAt(clock).Rises;
            bool up = rises <= clock;
            // One passing with this home's mail, then the highest one passing, then one that never sets, then the next to rise.
            double worth = !up ? -(rises - clock)
                : track.Always ? 1
                : (SatelliteMail.Items.Any(item => item.satellite == satellite && item.HomeMap == map) ? 100 : 10) + track.ElevationAt(clock);
            if (worth <= bestWorth) continue;
            bestWorth = worth;
            best = new SkyTarget(satellite, satellite.Label, satellite.HeightMetres, satellite.Geostationary, up, up ? 0 : (int)(rises - clock));
        }
        return best;
    }

    /// <summary>Where what is followed stands from a place now: its bearing, clockwise from north, and how high above the horizon, in degrees.</summary>
    public static (float Bearing, float Elevation) AimAt(PlanetTile tile, SkyTarget target) =>
        AimAt(tile, target.Object is ISpaceNode node ? node.Direction : Find.WorldGrid.GetTileCenter(target.Object.Tile).normalized, target.HeightMetres);

    /// <summary>The bearing at which a satellite that is not up yet will rise.</summary>
    public static float RisesAt(PlanetTile tile, SkyTarget target)
    {
        if (target.Object is not WorldObject_PhobosSatellite satellite) return AimAt(tile, target).Bearing;
        double phase = SatelliteOrbitRule.Phase(Find.TickManager.TicksAbs + target.RisesInTicks - satellite.LaunchedTick, Satellites.LapTicks);
        Vec3 there = SatelliteOrbitRule.Direction(satellite.U, satellite.V, phase);
        return AimAt(tile, new Vector3((float)there.X, (float)there.Y, (float)there.Z), satellite.HeightMetres).Bearing;
    }

    static (float Bearing, float Elevation) AimAt(PlanetTile tile, Vector3 direction, double heightMetres)
    {
        var rules = RadioRulesDef.Current;
        Vector3 here = Find.WorldGrid.GetTileCenter(tile).normalized;
        double high = OrbitRule.ElevationRadians(Vector3.Angle(here, direction) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, heightMetres);
        return (Find.WorldGrid.GetHeadingFromTo(here, direction), (float)(high * Mathf.Rad2Deg));
    }
}
