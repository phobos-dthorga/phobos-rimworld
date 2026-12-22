using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>How one thing in orbit is drawn on the globe (Framework 0.851.0): its colour, and whether its track and its footprint are drawn.</summary>
public readonly record struct SpaceGlobeLook(WorldObject_PhobosSpaceThing Thing, Color Colour, bool Track = true, bool Footprint = true);

/// <summary>
/// The planner's globe on the world map (slice 15 of the 6 Dec 2026 round, SPL5; the satellite kit's since Framework 0.605.0, SK10 in
/// docs/development/satellite-kit.md), drawn with the UI kit's <see cref="KitGlobe"/>: each circling thing in orbit's track over the next two laps,
/// over the turning ground, and the footprint of everything in orbit now (where it stands at least its sky's least elevation up), in its kind's
/// planner colour; and a trial, pale, from its launch on. Every mod's things in orbit are drawn, so one planner shows them all. The mod whose
/// planner is open calls <see cref="Draw"/> from the world map's update, and marks its own places.
/// <para>Cost: nothing unless drawn. Drawn, each track's 240 points are worked out every 250 ticks and drawn as short lines each frame; a footprint is
/// 72 short lines. A track that is not asked for is never worked out.</para>
/// </summary>
public static class SpaceGlobe
{
    const int PointsPerLap = 120, Laps = 2, RefreshTicks = WorldObject_PhobosSpaceThing.LookTicks;
    const float TrackWidth = 0.5f, FootprintWidth = 0.35f;

    /// <summary>A trial's colour, on the strips and the globe: a pale white.</summary>
    public static readonly Color TrialColour = new(1f, 1f, 1f, 0.55f);

    static readonly Dictionary<WorldObject_PhobosSpaceThing, Vector3[]> tracks = new();
    static int readTick = -99999;
    static Vector3[] trialPoints = Array.Empty<Vector3>();
    static int trialVersion = -1;
    static SpaceTrial? trialRead;

    /// <summary>Everything in orbit the player knows of, of every mod and every faction, in the world's order (Framework 0.630.0: known only).</summary>
    public static IEnumerable<WorldObject_PhobosSpaceThing> InOrbit()
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing is WorldObject_PhobosSpaceThing { KnownToPlayer: true } up) yield return up;
    }

    /// <summary>A thing's colour on the planner: its kind's, dim once it is dead; white for one with no kind.</summary>
    public static Color ColourOf(WorldObject_PhobosSpaceThing thing) => thing.Dead ? KitColours.Dim : thing.Kind?.plannerColour ?? Color.white;

    /// <summary>How far over the ground, from the point beneath it, a height stands at least the sky's least elevation up, in metres.</summary>
    public static double FootprintMetres(double heightMetres, SpaceSky sky) =>
        SkyTrack.WidestAngle(sky.PlanetRadiusMetres, heightMetres, sky.MinElevationRadians) * sky.PlanetRadiusMetres;

    /// <summary>
    /// Draws every thing in orbit's track and footprint, and the trial's, by the sky <paramref name="sky"/> (a thing with a sky of its own is drawn by
    /// that). Call it from the world map's update only while the planner's globe is showing.
    /// </summary>
    public static void Draw(SpaceSky sky, SpaceTrial? trial)
    {
        everything.Clear();
        foreach (WorldObject_PhobosSpaceThing thing in InOrbit()) everything.Add(new SpaceGlobeLook(thing, ColourOf(thing)));
        Draw(sky, trial, everything);
    }

    static readonly List<SpaceGlobeLook> everything = new();

    /// <summary>
    /// Draws only the things given, each as its look says (Framework 0.851.0), and the trial. For a screen with a filter of its own; the caller keeps the
    /// list between frames.
    /// </summary>
    public static void Draw(SpaceSky sky, SpaceTrial? trial, IReadOnlyList<SpaceGlobeLook> looks)
    {
        float radius = Find.WorldGrid.Surface.Radius;
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= RefreshTicks || now < readTick)
        {
            readTick = now;
            tracks.Clear();
            trialVersion = -1;
        }
        for (int k = 0; k < looks.Count; k++)
        {
            (WorldObject_PhobosSpaceThing thing, Color colour, bool track, bool footprint) = looks[k];
            if (thing.Destroyed) continue;
            Material material = KitGlobe.LineMaterial(colour);
            if (track && thing.Moves)
            {
                Vector3[] points = TrackOf(thing, radius);
                for (int i = 1; i < points.Length; i++) KitGlobe.Segment(points[i - 1], points[i], material, TrackWidth);
            }
            if (!footprint) continue;
            SpaceSky own = thing.Sky ?? sky;
            float degrees = (float)(FootprintMetres(thing.HeightMetres, own) / own.PlanetRadiusMetres * Mathf.Rad2Deg);
            KitGlobe.Ring(thing.Direction * radius, degrees, radius, material, FootprintWidth);
        }
        if (trial == null) return;
        Material ghost = KitGlobe.LineMaterial(TrialColour);
        if (trial.Version != trialVersion || !ReferenceEquals(trial, trialRead)) ReadTrial(trial, radius);
        for (int i = 1; i < trialPoints.Length; i++) KitGlobe.Segment(trialPoints[i - 1], trialPoints[i], ghost, TrackWidth);
        KitGlobe.Ring(trial.DirectionAt(Math.Max(Find.TickManager.TicksAbs, trial.LaunchTick)) * radius,
            (float)(SkyTrack.WidestAngle(trial.Sky.PlanetRadiusMetres, trial.HeightMetres, trial.Sky.MinElevationRadians) * Mathf.Rad2Deg), radius, ghost, FootprintWidth);
    }

    /// <summary>How many circling things' tracks are drawn, as last worked out.</summary>
    public static int TracksDrawn => tracks.Count;

    /// <summary>The trial's track from its launch (or now, once due) over the next laps.</summary>
    static void ReadTrial(SpaceTrial trial, float radius)
    {
        trialVersion = trial.Version;
        trialRead = trial;
        if (trial.Geostationary)
        {
            trialPoints = Array.Empty<Vector3>();
            return;
        }
        long from = Math.Max(Find.TickManager.TicksAbs, trial.LaunchTick);
        int lap = trial.LapTicks;
        float lifted = radius + KitGlobe.Lift;
        trialPoints = new Vector3[PointsPerLap * Laps + 1];
        for (int i = 0; i < trialPoints.Length; i++) trialPoints[i] = trial.DirectionAt(from + (long)i * lap / PointsPerLap) * lifted;
    }

    /// <summary>A circling thing's track from now over the next laps, a little above the ground; kept until the next refresh.</summary>
    static Vector3[] TrackOf(WorldObject_PhobosSpaceThing thing, float radius)
    {
        if (tracks.TryGetValue(thing, out Vector3[]? kept)) return kept;
        long now = Find.TickManager.TicksAbs;
        int lap = thing.LapTicks;
        float lifted = radius + KitGlobe.Lift;
        var points = new Vector3[PointsPerLap * Laps + 1];
        for (int i = 0; i < points.Length; i++) points[i] = thing.DirectionAt(now + (long)i * lap / PointsPerLap) * lifted;
        return tracks[thing] = points;
    }
}
