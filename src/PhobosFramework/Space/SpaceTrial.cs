using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// Something tried in the planner before it is built (slice 16 of the 6 Dec 2026 round, SPL8 in docs/development/satellite-planner.md; the satellite
/// kit's since Framework 0.605.0, SK10): where it would launch from, a heading or a geostationary slot, and a launch time. Its orbit is worked out by
/// the same rules as a real one's, from the launch tile at the launch time, so its track and cover are what a launch then would give. Never saved:
/// it lives while the planner is open.
/// <para>A mod's own derives from it and gives what decides its orbit: <see cref="FromTile"/>, <see cref="Geostationary"/>, <see cref="HeightMetres"/>,
/// <see cref="LapTicks"/> and its <see cref="Sky"/>. It calls <see cref="Change"/> whenever any of those changes.</para>
/// </summary>
public abstract class SpaceTrial
{
    /// <summary>How far one press turns the heading, in degrees [authored].</summary>
    public const float HeadingStep = 15f;

    public float HeadingDegrees { get; private set; }
    /// <summary>For a geostationary one: how far east of the launch tile's longitude it stands, in degrees (SPL13).</summary>
    public float SlotDegrees { get; private set; }
    /// <summary>When it would launch, in absolute ticks.</summary>
    public long LaunchTick { get; private set; }
    /// <summary>Raised each time anything about it changes, so what was worked out from it is worked out again.</summary>
    public int Version { get; private set; }

    Vec3 u, v;
    readonly Dictionary<PlanetTile, SkyTrack?> tracks = new();

    protected SpaceTrial() => LaunchTick = Find.TickManager.TicksAbs;

    /// <summary>The tile it would launch from; invalid while there is none.</summary>
    public abstract PlanetTile FromTile { get; }
    public abstract bool Geostationary { get; }
    public abstract double HeightMetres { get; }
    /// <summary>One lap round the planet, in ticks.</summary>
    public abstract int LapTicks { get; }
    /// <summary>The figures its mod works a sky out by.</summary>
    public abstract SpaceSky Sky { get; }
    /// <summary>How far east or west a geostationary slot may be put, in degrees of longitude.</summary>
    public abstract float SlotReachDegrees { get; }

    public void Turn(float degrees) => Change(() => HeadingDegrees = ((HeadingDegrees + degrees) % 360f + 360f) % 360f);
    public void SetHeading(float degrees) => Change(() => HeadingDegrees = (degrees % 360f + 360f) % 360f);

    /// <summary>Moves a geostationary slot east or west, within its reach.</summary>
    public void Slide(float degrees)
    {
        float reach = SlotReachDegrees;
        Change(() => SlotDegrees = Mathf.Clamp(SlotDegrees + degrees, -reach, reach));
    }

    /// <summary>Launches at a moment, keeping the rest (the window search, SPL9).</summary>
    public void SetLaunch(long ticksAbs) => Change(() => LaunchTick = Math.Max(Find.TickManager.TicksAbs, ticksAbs));

    /// <summary>Its orbit's inclination, in degrees (SPL12): never below the launch tile's latitude.</summary>
    public float InclinationDegrees => Geostationary ? 0f : (float)(SatelliteOrbitRule.InclinationRadians(u, v) * Mathf.Rad2Deg);

    /// <summary>Moves the launch by whole hours, never before now.</summary>
    public void Shift(int hours) => Change(() => LaunchTick = Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>Hours from now to the launch, 0 once it is due.</summary>
    public float HoursAway => Mathf.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    /// <summary>Makes a change and works its orbit out again. A derived class calls it for its own changes too.</summary>
    protected void Change(Action change)
    {
        change();
        Plan();
    }

    /// <summary>Works its orbit out: called by the derived class's constructor once what decides it is set, and by every change.</summary>
    protected void Plan()
    {
        tracks.Clear();
        Version++;
        if (FromTile.Valid) (u, v) = PlaneAt(HeadingDegrees);
    }

    /// <summary>The plane of its orbit on a heading.</summary>
    (Vec3 U, Vec3 V) PlaneAt(float headingDegrees)
    {
        Vector3 over = Find.WorldGrid.GetTileCenter(FromTile).normalized;
        (Vec3 u, Vec3 v) = SatelliteOrbitRule.Plane(WorldObject_PhobosSpaceThing.ToVec(over), headingDegrees * Mathf.Deg2Rad);
        // Geostationary: over the equator at the launch tile's longitude, as a real launch puts it.
        if (Geostationary) u = WorldObject_PhobosSpaceThing.ToVec(WorldObject_PhobosSpaceThing.GeoSlot(over, SlotDegrees));
        return (u, v);
    }

    /// <summary>Its clock at an absolute tick: ticks since its launch, below 0 before it.</summary>
    public double Clock(long ticksAbs) => ticksAbs - LaunchTick;

    /// <summary>Where it would stand at an absolute tick (at its launch point before the launch).</summary>
    public Vector3 DirectionAt(long ticksAbs)
    {
        if (Geostationary) return WorldObject_PhobosSpaceThing.ToUnity(u);
        long since = Math.Max(0L, ticksAbs - LaunchTick);
        double phase = SatelliteOrbitRule.Phase(since, LapTicks);
        return WorldObject_PhobosSpaceThing.ToUnity(SatelliteOrbitRule.Direction(u, v, phase, SatelliteOrbitRule.TurnRadians(since, GenDate.TicksPerDay)));
    }

    /// <summary>Its way across a tile's sky, worked out once for each version: over a home in orbit by crosslink (Radio 0.258.0, OH3), as a real one's.</summary>
    public SkyTrack? Track(PlanetTile tile)
    {
        if (!InReach(tile)) return null;
        return tracks.TryGetValue(tile, out SkyTrack? track) ? track : tracks[tile] = Track(tile, u, v);
    }

    /// <summary>The same if it flew on another heading, with the trial left as it is (Framework 0.844.0, LC43): worked out at each call, never kept.</summary>
    public SkyTrack? TrackAt(float headingDegrees, PlanetTile tile)
    {
        if (!InReach(tile)) return null;
        (Vec3 atU, Vec3 atV) = PlaneAt(headingDegrees);
        return Track(tile, atU, atV);
    }

    bool InReach(PlanetTile tile) => tile.Valid && FromTile.Valid && (SpaceTracks.InSpace(tile) || WorldPlaces.OnSurface(tile));

    SkyTrack? Track(PlanetTile tile, Vec3 u, Vec3 v)
    {
        var orbit = new SpaceOrbit(Geostationary, WorldObject_PhobosSpaceThing.ToUnity(u), u, v, HeightMetres, 0.0);
        return SpaceTracks.InSpace(tile) ? SpaceTracks.FromOrbit(tile, orbit, LapTicks, Sky) : SpaceTracks.Over(tile, orbit, LapTicks, Sky);
    }
}
