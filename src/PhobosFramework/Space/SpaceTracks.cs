using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// An orbit as the satellite kit reads it (D'thorga Framework 0.593.0; SK4 in docs/development/satellite-kit.md): a geostationary one by the fixed
/// direction it stands in, a circling one by its plane (<see cref="SatelliteOrbitRule.Plane"/>'s two axes), its height above the ground, and the
/// tick, counted from its launch, at which the planet began turning under it.
/// </summary>
public readonly record struct SpaceOrbit(bool Geostationary, Vector3 FixedDirection, Vec3 U, Vec3 V, double HeightMetres, double TurnFrom);

/// <summary>
/// The figures a mod's sky is worked out by (D'thorga Framework 0.593.0, SK4): the planet's radius, the least elevation a ground station sees a
/// satellite at, the height a home in orbit is kept at, and the height the line between two things in orbit must clear. The Radio fills them from
/// its rules Def.
/// </summary>
public readonly record struct SpaceSky(double PlanetRadiusMetres, double MinElevationRadians, double HomeHeightMetres, double GrazingMetres);

/// <summary>
/// Each orbit's way across each place's sky, kept (D'thorga Framework 0.593.0, SK4 in docs/development/satellite-kit.md; moved from the Radio's
/// SatelliteSky, where it was kept since Radio 0.235.0, SPL3). With the planet turning, a day's passes over a place are found once and read for every
/// later day. The key is what the orbit belongs to, the place, the lap and the sky's figures: a new satellite or place is a new key, and so is a new
/// lap; what is kept is the way alone, so one that dies or comes back needs none found again. Kept a day, so one gone from orbit or a place left
/// behind falls out.
/// <para>Cost: nothing on its own, and nothing in a tick or a frame. Asked, a dictionary lookup; a new key works out a day's passes once
/// (<see cref="SkyTrack"/>'s own cost). Nothing is saved.</para>
/// </summary>
public static class SpaceTracks
{
    const int MostKept = 1024;

    static readonly TickCache<(object Owner, PlanetTile Tile, int Lap, SpaceSky Sky), SkyTrack?> tracks = new(GenDate.TicksPerDay, MostKept);

    /// <summary>Whether a tile is in space (Odyssey's orbit).</summary>
    public static bool InSpace(PlanetTile tile) => tile.Valid && tile.LayerDef is { isSpace: true };

    /// <summary>
    /// The kept way across a tile's sky of what <paramref name="owner"/> has in orbit, or null when it never stands high enough there. A tile in orbit
    /// sees it by crosslink (<see cref="FromOrbit"/>). <paramref name="orbitOf"/> is asked only when the way is first worked out; pass a static
    /// function, so asking costs nothing.
    /// </summary>
    public static SkyTrack? Kept<TOwner>(TOwner owner, PlanetTile tile, int lapTicks, SpaceSky sky, System.Func<TOwner, SpaceOrbit> orbitOf)
        where TOwner : class
    {
        if (!tile.Valid || !WorldPlaces.OnSurface(tile) && !InSpace(tile)) return null;
        var key = ((object)owner, tile, lapTicks, sky);
        if (tracks.TryGet(key, out SkyTrack? kept)) return kept;
        SpaceOrbit orbit = orbitOf(owner);
        SkyTrack? track = InSpace(tile) ? FromOrbit(tile, orbit, lapTicks, sky) : Over(tile, orbit, lapTicks, sky);
        tracks.Set(key, track);
        return track;
    }

    /// <summary>
    /// The way across a ground tile's sky of an orbit (Radio 0.239.0, for the planner's trial satellite, SPL8, so a real and a planned satellite are
    /// one sum): a geostationary one at a fixed angle from the point beneath it, a circling one by its plane over the turning ground, turning from
    /// <see cref="SpaceOrbit.TurnFrom"/> ticks after its launch. Null when it never stands high enough there. Not kept.
    /// </summary>
    public static SkyTrack? Over(PlanetTile tile, SpaceOrbit orbit, int lapTicks, SpaceSky sky)
    {
        Vector3 c = Find.WorldGrid.GetTileCenter(tile).normalized;
        return orbit.Geostationary
            ? SkyTrack.Fixed(Vector3.Angle(c, orbit.FixedDirection) * Mathf.Deg2Rad, sky.PlanetRadiusMetres, orbit.HeightMetres, sky.MinElevationRadians)
            : SkyTrack.Circling(new Vec3(c.x, c.y, c.z), orbit.U, orbit.V, lapTicks, sky.PlanetRadiusMetres, orbit.HeightMetres, sky.MinElevationRadians,
                GenDate.TicksPerDay, orbit.TurnFrom);
    }

    /// <summary>
    /// The way of an orbit as a home in orbit over a tile sees it (Radio 0.258.0; docs/development/radio-from-orbit.md, OH3): the home kept over its
    /// tile at the sky's home height, turning with the planet as the tile does; the orbit in view while the line between them clears the grazing
    /// height. Null when it never is. A home that circles is still worked out from its parked tile [simplification]. Not kept.
    /// </summary>
    public static SkyTrack? FromOrbit(PlanetTile tile, SpaceOrbit orbit, int lapTicks, SpaceSky sky)
    {
        Vector3 c = Find.WorldGrid.GetTileCenter(tile).normalized;
        return orbit.Geostationary
            ? SkyTrack.FixedFromOrbit(Vector3.Angle(c, orbit.FixedDirection) * Mathf.Deg2Rad, sky.PlanetRadiusMetres, sky.HomeHeightMetres, orbit.HeightMetres,
                sky.GrazingMetres)
            : SkyTrack.CirclingFromOrbit(new Vec3(c.x, c.y, c.z), orbit.U, orbit.V, lapTicks, sky.PlanetRadiusMetres, sky.HomeHeightMetres, orbit.HeightMetres,
                sky.GrazingMetres, GenDate.TicksPerDay, orbit.TurnFrom);
    }
}
