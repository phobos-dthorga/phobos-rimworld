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
    static readonly TickCache<Map, SkyTarget?> targets = new(GenTicks.TickRareInterval, 16);

    /// <summary>The satellite a home's mounts follow now, or wait for; null with none that ever passes.</summary>
    public static SkyTarget? Target(Map home) => targets.Get(home, static map =>
    {
        SkyTarget? best = null;
        double bestWorth = double.NegativeInfinity;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Silent || SatelliteSky.Track(satellite, map.Tile) is not { } track) continue;
            double clock = SatelliteSky.Clock(satellite), rises = track.PassAt(clock).Rises;
            bool up = rises <= clock;
            // One passing with this home's mail, then the highest one passing, then one that never sets, then the next to rise.
            double worth = !up ? -(rises - clock)
                : track.Always ? 1
                : (SatelliteMail.Items.Any(item => item.satellite == satellite && item.HomeMap == map) ? 100 : 10) + track.ElevationAt(clock);
            if (worth <= bestWorth) continue;
            bestWorth = worth;
            best = new SkyTarget(satellite, up, up ? 0 : (int)(rises - clock));
        }
        return best;
    });

    /// <summary>Where a satellite stands from a place: its bearing, clockwise from north, and how high above the horizon, in degrees.</summary>
    public static (float Bearing, float Elevation) AimAt(PlanetTile tile, WorldObject_PhobosSatellite satellite) => AimAt(tile, satellite.Direction, satellite.HeightMetres);

    /// <summary>The bearing at which one that is not up yet will rise.</summary>
    public static float RisesAt(PlanetTile tile, SkyTarget target)
    {
        double phase = SatelliteOrbitRule.Phase(Find.TickManager.TicksAbs + target.RisesInTicks - target.Satellite.LaunchedTick, Satellites.LapTicks);
        Vec3 there = SatelliteOrbitRule.Direction(target.Satellite.U, target.Satellite.V, phase);
        return AimAt(tile, new Vector3((float)there.X, (float)there.Y, (float)there.Z), target.Satellite.HeightMetres).Bearing;
    }

    static (float Bearing, float Elevation) AimAt(PlanetTile tile, Vector3 direction, double heightMetres)
    {
        var rules = RadioRulesDef.Current;
        Vector3 here = Find.WorldGrid.GetTileCenter(tile).normalized;
        double high = OrbitRule.ElevationRadians(Vector3.Angle(here, direction) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, heightMetres);
        return (Find.WorldGrid.GetHeadingFromTo(here, direction), (float)(high * Mathf.Rad2Deg));
    }
}
