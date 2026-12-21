using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What launch control shows on both maps (LC18 in docs/development/launch-control.md, Radio 0.538.0): on the game's globe, every track and footprint and
/// the trial's ghost (<see cref="SpaceGlobe"/>), with the homes and planned places marked, while launch control is open on the world map; and on its flat
/// map, the same as lines and marks: each satellite of ours over its next two laps and its footprint, the trial's two laps and footprint, the homes, the
/// planned places and the place chosen in the first step. A click on a mark on either selects the same thing (<see cref="KitGlobe.Select"/>).
/// <para>Replaces the planner's globe (SatellitePlannerGlobe, Radio 0.238.0 to 0.537.0).</para>
/// <para>Cost: nothing while launch control is shut or on a colony's map. Open on the world map, the globe's own (each track's 240 points every 250
/// ticks; a footprint is 72 short lines a frame). The flat map's lines are built every <see cref="ReadEvery"/> ticks and on each change of the trial,
/// only while the third step is shown: two laps of 120 points for each satellite, as arcs the kit cuts where they cross the strip's edge.</para>
/// </summary>
public static class LaunchControlMarks
{
    public const int ReadEvery = WorldObject_PhobosSpaceThing.LookTicks;
    const int PointsPerLap = 120, Laps = 2;

    /// <summary>The keys of the marks, so both maps select the same thing.</summary>
    public const string HomeKey = "launch-control-home", PlannedKey = "launch-control-planned", StationKey = "launch-control-station", SatelliteKey = "launch-control-satellite";

    static readonly List<KitGlobeLine> lines = new();
    static readonly List<KitGlobeMark> marks = new();
    static int readTick = -99999, trialRead = -1;
    static PlanetTile placeRead = PlanetTile.Invalid;

    /// <summary>Draws launch control's marks on the globe, from the world map's update, while it is open there.</summary>
    public static void DrawGlobe()
    {
        if (Find.WindowStack.WindowOfType<Window_LaunchControl>() is not { OnWorld: true } open) return;
        // The satellite kit draws every thing in orbit and the trial satellite (SK10).
        SpaceGlobe.Draw(SatelliteSky.Sky, open.Trial);
        if (Seen.Wants("radio.launch-control", null, "globe")) Seen.Note("radio.launch-control", null, SpaceGlobe.TracksDrawn + " tracks on the globe", "globe");
        foreach (KitGlobeMark mark in Places(open.ChosenPlace)) KitGlobe.Mark(mark);
    }

    /// <summary>The homes, the planned places, the far ground stations and the chosen place, as marks.</summary>
    static IEnumerable<KitGlobeMark> Places(PlanetTile chosen)
    {
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Parent != null) yield return Place(map.Parent, HomeKey, KitLabelShow.Always, Color.white);
        if (WorldComponent_PhobosSatellitePlans.Current is { } plans)
            foreach (PlannedPlace planned in plans.Places)
                if (planned.tile.Valid)
                    yield return new KitGlobeMark((PlannedKey, planned.tile), Find.WorldGrid.GetTileCenter(planned.tile), planned.tile)
                    {
                        Label = planned.label,
                        LabelShow = KitLabelShow.Always,
                        Colour = planned.tile == chosen ? KitColours.Good : KitColours.Caution,
                        Size = planned.tile == chosen ? 16f : 12f,
                    };
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) yield return Place(place, StationKey, KitLabelShow.OnHover, place.Tile == chosen ? KitColours.Good : Color.white);
    }

    static KitGlobeMark Place(WorldObject place, string key, KitLabelShow show, Color colour) => new((key, place.ID), Find.WorldGrid.GetTileCenter(place.Tile), place.Tile)
    {
        Label = place.LabelCap,
        LabelShow = show,
        Colour = colour,
        Size = 12f,
        Real = new GlobalTargetInfo(place),
    };

    /// <summary>The flat map's lines and marks, built again where due.</summary>
    public static (IReadOnlyList<KitGlobeLine> Lines, IReadOnlyList<KitGlobeMark> Marks) ForFlatMap(TrialSatellite? trial, PlanetTile chosen)
    {
        int now = Find.TickManager.TicksGame, version = trial?.Version ?? -1;
        if (now - readTick < ReadEvery && now >= readTick && version == trialRead && chosen == placeRead) return (lines, marks);
        (readTick, trialRead, placeRead) = (now, version, chosen);
        lines.Clear();
        marks.Clear();
        long abs = Find.TickManager.TicksAbs;
        float radius = Find.WorldGrid.Surface.Radius;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            Color colour = SpaceGlobe.ColourOf(satellite);
            if (satellite.Moves) Track(satellite.LapTicks, ticks => satellite.DirectionAt(abs + ticks) * radius, colour);
            float degrees = (float)(SpaceGlobe.FootprintMetres(satellite.HeightMetres, SatelliteSky.Sky) / SatelliteSky.Sky.PlanetRadiusMetres * Mathf.Rad2Deg);
            lines.Add(KitGlobeLine.Ring(satellite.Direction * radius, degrees, colour));
            marks.Add(new KitGlobeMark((SatelliteKey, satellite.ID), satellite.Direction * radius, PlanetTile.Invalid)
            {
                Label = satellite.Label,
                LabelShow = KitLabelShow.OnHover,
                Colour = colour,
                Size = 10f,
                Real = new GlobalTargetInfo(satellite),
            });
        }
        if (trial != null && trial.FromTile.Valid)
        {
            long from = Math.Max(abs, trial.LaunchTick);
            if (!trial.Geostationary) Track(trial.LapTicks, ticks => trial.DirectionAt(from + ticks) * radius, SpaceGlobe.TrialColour);
            float degrees = (float)(Framework.Space.SkyTrack.WidestAngle(trial.Sky.PlanetRadiusMetres, trial.HeightMetres, trial.Sky.MinElevationRadians) * Mathf.Rad2Deg);
            lines.Add(KitGlobeLine.Ring(trial.DirectionAt(from) * radius, degrees, SpaceGlobe.TrialColour));
        }
        marks.AddRange(Places(chosen));
        return (lines, marks);
    }

    /// <summary>Two laps of a track as arcs between its points, so the kit can cut any that cross the strip's edge.</summary>
    static void Track(int lapTicks, Func<long, Vector3> at, Color colour)
    {
        Vector3 last = at(0);
        for (int i = 1; i <= PointsPerLap * Laps; i++)
        {
            Vector3 next = at((long)i * lapTicks / PointsPerLap);
            lines.Add(KitGlobeLine.Arc(last, next, colour));
            last = next;
        }
    }
}
