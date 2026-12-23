using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What launch control shows on both maps (LC18 in docs/development/launch-control.md, Radio 0.538.0): on the game's globe, the tracks and footprints and
/// the trial's ghost (<see cref="SpaceGlobe"/>), with the homes and planned places marked, while launch control is open on the world map; and on its flat
/// map, the same as lines and marks: each satellite <see cref="LaunchControlFilter"/> shows, the trial's two laps and footprint, the homes, the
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
    public const string HomeKey = "launch-control-home", PlannedKey = "launch-control-planned", StationKey = "launch-control-station", SatelliteKey = "launch-control-satellite",
        TargetKey = "launch-control-target", BoatKey = "launch-control-boat";

    static readonly List<KitGlobeLine> lines = new();
    static readonly List<KitGlobeMark> marks = new();
    static int filterRead = -1, trialRead = -1;

    /// <summary>Draws launch control's marks on the globe, from the world map's update, while it is open there.</summary>
    public static void DrawGlobe()
    {
        if (Find.WindowStack.WindowOfType<Window_LaunchControl>() is not { OnWorld: true } open) return;
        // The satellite kit draws what the filter shows of what is in orbit, and the trial satellite (SK10, LC49).
        if (LaunchControlFilter.Current is not { } filter) return;
        filter.Read(open.ChosenPlace);
        SpaceGlobe.Draw(SatelliteSky.Sky, open.Trial, filter.Globe);
        if (Seen.Wants("radio.launch-control", null, "globe")) Seen.Note("radio.launch-control", null, SpaceGlobe.TracksDrawn + " tracks on the globe", "globe");
        foreach (KitGlobeMark mark in Places(open.ChosenPlace)) KitGlobe.Mark(mark);
        // The strike being planned, or the planned one chosen (LC23c).
        Thing? boat = null;
        if (open.StrikeShown is { } strike)
        {
            DrawStrike(strike.FromTile, strike.ReachKm, strike.Target, strike.TargetName);
            boat = strike.Hull;
        }
        else if (open.Chosen is PhobosStrikeMission { item: { } item } planned && PhobosLaunchLoadExtension.Of(item) is { } figures)
        {
            DrawStrike(planned.hull != null ? PatrolBoxes.PlaceOf(planned.hull) : planned.home?.Tile ?? PlanetTile.Invalid, figures.reachKm, planned.target, planned.TargetName);
            boat = planned.hull;
        }
        // A mission of another kind draws its own (LC84).
        open.OtherShown?.DrawOnGlobe();
        // A boat's page: her box, and how far what she carries reaches (LC28).
        if (open.BoatShown is { Boat: { } shown } page)
        {
            PlanetTile from = PatrolBoxes.PlaceOf(shown);
            if (from.Valid)
                foreach ((ThingDef _, int _, double km) in page.Strikes)
                    if (Reach(from, km) is { } ring) KitGlobe.Draw(ring);
            boat = shown;
        }
        boat ??= open.Trial?.Hull;
        if (PatrolBoxes.BoatOf(boat)?.Patrol is { } box)
            foreach (KitGlobeLine line in LaunchBoatPage.Outline(box)) KitGlobe.Draw(line);
        if (open.BoxFirst is { Valid: true } corner)
            KitGlobe.Mark(new KitGlobeMark((BoatKey, "corner"), Find.WorldGrid.GetTileCenter(corner), corner) { Colour = KitColours.Caution, Size = 12f });
    }

    static readonly List<KitGlobeLine> boatLines = new();
    static readonly List<KitGlobeMark> boatMarks = new();

    /// <summary>The flat map's lines and marks on a boat's page (LC28, Radio 0.541.0): her box, how far each kind of missile aboard reaches, where she is, the
    /// homes, and the corner of a box being drawn. A few tens of lines, put together each time the map is drawn.</summary>
    public static (IReadOnlyList<KitGlobeLine> Lines, IReadOnlyList<KitGlobeMark> Marks) ForBoat(LaunchBoatPage page, Thing boat, IPhobosLaunchBoat her, PlanetTile corner)
    {
        boatLines.Clear();
        boatMarks.Clear();
        PlanetTile from = PatrolBoxes.PlaceOf(boat), at = her.LaunchTile;
        if (from.Valid)
            foreach ((ThingDef _, int _, double km) in page.Strikes)
                if (Reach(from, km) is { } ring) boatLines.Add(ring);
        if (her.Patrol is { } box) boatLines.AddRange(LaunchBoatPage.Outline(box));
        if (at.Valid) boatMarks.Add(BoatMark(boat, at));
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Parent != null && map.Tile != at) boatMarks.Add(Place(map.Parent, HomeKey, KitLabelShow.OnHover, Color.white));
        if (corner.Valid) boatMarks.Add(new KitGlobeMark((BoatKey, "corner"), Find.WorldGrid.GetTileCenter(corner), corner) { Colour = KitColours.Caution, Size = 12f });
        return (boatLines, boatMarks);
    }

    /// <summary>A boat where she is now; a click on her selects her on the world map, or the map she lies on.</summary>
    static KitGlobeMark BoatMark(Thing boat, PlanetTile at)
    {
        var mark = new KitGlobeMark((BoatKey, boat.thingIDNumber), Find.WorldGrid.GetTileCenter(at), at)
        {
            Label = boat.LabelShortCap, LabelShow = KitLabelShow.Always, Colour = KitColours.Good, Size = 12f, Order = -1f,
        };
        if ((boat.MapHeld?.Parent ?? (WorldObject?)(boat as Pawn)?.GetCaravan()) is { } place) mark.Real = new GlobalTargetInfo(place);
        return mark;
    }

    /// <summary>A strike on the globe: how far its missile reaches, its way, and its target.</summary>
    static void DrawStrike(PlanetTile from, double reachKm, PlanetTile target, string label)
    {
        if (!from.Valid) return;
        if (Reach(from, reachKm) is { } ring) KitGlobe.Draw(ring);
        if (!target.Valid) return;
        KitGlobe.Draw(KitGlobeLine.Arc(from, target, KitColours.Bad));
        KitGlobe.Mark(new KitGlobeMark((TargetKey, target), Find.WorldGrid.GetTileCenter(target), target)
        {
            Shape = KitMarkShape.Beside, Label = label, LabelShow = KitLabelShow.Always, Order = -1f,
        });
    }

    /// <summary>The ring a missile reaches round where it stands. One that reaches past a quarter of the way round the planet is drawn round the far side
    /// instead, since a ring is never wider than that; none where it reaches everywhere.</summary>
    static KitGlobeLine? Reach(PlanetTile from, double km)
    {
        double degrees = km / WorldScaleRule.KilometresPerTile / WorldPlaces.TilesOfAngle(1f) * Mathf.Rad2Deg;
        Vector3 centre = Find.WorldGrid.GetTileCenter(from);
        return degrees >= 180.0 ? null : degrees <= 90.0 ? KitGlobeLine.Ring(centre, (float)degrees, KitColours.Caution) : KitGlobeLine.Ring(-centre, (float)(180.0 - degrees), KitColours.Caution);
    }

    /// <summary>The outlines that tell enemies, allies and others apart on a strike's map, beside their colours (LC76).</summary>
    public static readonly KindMarkFace EnemyFace = new(KindShape.Triangle, false, ""), AllyFace = new(KindShape.Round, false, ""), OtherFace = new(KindShape.Square, false, "");

    static readonly List<KitGlobeLine> strikeLines = new();
    static readonly List<KitGlobeMark> strikeMarks = new();
    static int strikeTick = -99999, strikeRead = -1;
    static StrikeTrial? strikeOf;

    /// <summary>The flat map's lines and marks for a strike (LC23c), built again where due: its reach, its way, its home, and every place of another faction
    /// that may be struck from there, in the colour of how it stands with us.</summary>
    public static (IReadOnlyList<KitGlobeLine> Lines, IReadOnlyList<KitGlobeMark> Marks) ForStrike(StrikeTrial strike)
    {
        int now = Find.TickManager.TicksGame;
        if (now - strikeTick < ReadEvery && now >= strikeTick && strike == strikeOf && strike.Version == strikeRead) return (strikeLines, strikeMarks);
        (strikeTick, strikeOf, strikeRead) = (now, strike, strike.Version);
        strikeLines.Clear();
        strikeMarks.Clear();
        PlanetTile from = strike.FromTile;
        if (!from.Valid) return (strikeLines, strikeMarks);
        if (Reach(from, strike.ReachKm) is { } ring) strikeLines.Add(ring);
        if (strike.Target.Valid) strikeLines.Add(KitGlobeLine.Arc(from, strike.Target, KitColours.Bad));
        PhobosLaunchLoadExtension? figures = PhobosLaunchLoadExtension.Of(strike.Load);
        foreach (WorldObject one in Find.WorldObjects.AllWorldObjects)
        {
            if (one is not MapParent { Faction: { IsPlayer: false } faction } place || MissileOrders.Refusal(from, figures, place.Tile) != null) continue;
            bool target = place.Tile == strike.Target;
            strikeMarks.Add(new KitGlobeMark((TargetKey, place.ID), Find.WorldGrid.GetTileCenter(place.Tile), place.Tile)
            {
                Label = place.LabelCap, LabelShow = target ? KitLabelShow.Always : KitLabelShow.OnHover,
                Colour = target ? Color.white : faction.HostileTo(Faction.OfPlayer) ? KitColours.Bad : faction.PlayerRelationKind == FactionRelationKind.Ally ? KitColours.Good : KitColours.Quiet,
                Face = target ? null : faction.HostileTo(Faction.OfPlayer) ? EnemyFace : faction.PlayerRelationKind == FactionRelationKind.Ally ? AllyFace : OtherFace,
                Size = target ? 16f : 11f,
                Hover = () => place.LabelCap + "\n" + faction.Name + ", " + faction.PlayerRelationKind.GetLabelCap(),
            });
        }
        if (strike.Hull is { } boat)
        {
            if (PatrolBoxes.BoatOf(boat)?.Patrol is { } box) strikeLines.AddRange(LaunchBoatPage.Outline(box));
            if (LaunchPoints.HullOf(boat)?.LaunchTile is { Valid: true } at) strikeMarks.Add(BoatMark(boat, at));
        }
        else if (strike.Home?.Parent is { } home) strikeMarks.Add(Place(home, HomeKey, KitLabelShow.Always, Color.white));
        return (strikeLines, strikeMarks);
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

    /// <summary>The flat map's lines and marks, built again with each reading of the filter (every 250 ticks, and where it changed) and each change of the
    /// trial: a mark for every satellite the filter shows, others' too, and its track and footprint where those are on or it is the one selected.</summary>
    public static (IReadOnlyList<KitGlobeLine> Lines, IReadOnlyList<KitGlobeMark> Marks) ForFlatMap(TrialSatellite? trial, PlanetTile chosen, LaunchControlFilter filter)
    {
        filter.Read(chosen);
        int version = trial?.Version ?? -1;
        if (filter.Version == filterRead && version == trialRead) return (lines, marks);
        (filterRead, trialRead) = (filter.Version, version);
        lines.Clear();
        marks.Clear();
        long abs = Find.TickManager.TicksAbs;
        float radius = Find.WorldGrid.Surface.Radius;
        bool tracks = filter.Is(OrbitSwitch.FlatTracks), footprints = filter.Is(OrbitSwitch.FlatFootprints);
        foreach ((WorldObject_PhobosSpaceThing satellite, OrbitShow show) in filter.Shown)
        {
            Color colour = LaunchControlFilter.ColourOf(satellite, show);
            if (satellite.Moves && OrbitFilterRule.Line(show, tracks)) Track(satellite.LapTicks, ticks => satellite.DirectionAt(abs + ticks) * radius, colour);
            if (OrbitFilterRule.Line(show, footprints))
            {
                SpaceSky sky = satellite.Sky ?? SatelliteSky.Sky;
                lines.Add(KitGlobeLine.Ring(satellite.Direction * radius, (float)(SpaceGlobe.FootprintMetres(satellite.HeightMetres, sky) / sky.PlanetRadiusMetres * Mathf.Rad2Deg), colour));
            }
            marks.Add(new KitGlobeMark((SatelliteKey, satellite.ID), satellite.Direction * radius, PlanetTile.Invalid)
            {
                Label = satellite.Label,
                LabelShow = KitLabelShow.OnHover,
                Colour = colour,
                Face = satellite.Kind?.Mark,
                Size = satellite.Kind == null ? 10f : KitFaces.Size,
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
        if (trial?.Hull is { } boat)
        {
            if (PatrolBoxes.BoatOf(boat)?.Patrol is { } box) lines.AddRange(LaunchBoatPage.Outline(box));
            if (LaunchPoints.HullOf(boat)?.LaunchTile is { Valid: true } at) marks.Add(BoatMark(boat, at));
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
