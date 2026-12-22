using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>One thing a boat's page says about her (LC27 in docs/development/launch-control.md, Framework 0.852.0): a short word, how it stands, and why
/// in a sentence. What stops a launch is one of her launch points' own checks as well; the rest only warns.</summary>
public readonly record struct BoatLamp(string Id, string Label, LampState State, string? Why = null);

/// <summary>How a boat's sealed order stands. What it says is hers, and is never told here (LC26).</summary>
public enum SealedOrder { None, Sealed, Open }

/// <summary>That a boat was loud (LC30): when, how far off a typical listener hears it, until when it is heard, and until when whoever heard it may still
/// know her place. In the game's ticks. Whether anybody did hear is never said, since her crew cannot know.</summary>
public readonly record struct BoatExposure(int LoudAt, int LoudUntil, int KnownUntil, double HeardWithinKm);

/// <summary>
/// A hull with launch points that gives launch control a page of her own (LC24 to LC30 in docs/development/launch-control.md, Framework 0.852.0): a
/// boat's tubes. She says how she is; the screen shows it, and changes nothing but her patrol box. Not promised yet: it follows her page.
/// </summary>
public interface IPhobosLaunchBoat : IPhobosLaunchHull
{
    /// <summary>The stretch of sea her plans wait for her in, or null: they go from wherever she is.</summary>
    PatrolBox? Patrol { get; }
    /// <summary>The tile in the middle of <see cref="Patrol"/>, found once as it is set; invalid with none.</summary>
    PlanetTile PatrolMiddle { get; }
    /// <summary>Sets her patrol box, or takes it away. <see cref="PatrolBoxes.Set"/> asks first whether it will do.</summary>
    void SetPatrol(PatrolBox? box);
    /// <summary>How many of its load one of her launch points holds.</summary>
    int CountIn(int slot);
    /// <summary>Her lamps, in the order they matter. Worked out as they are read.</summary>
    IReadOnlyList<BoatLamp> Lamps();
    /// <summary>Her sealed order, and the tick it was written; -1 where that was not kept.</summary>
    (SealedOrder State, int WrittenTick) Sealed { get; }
    /// <summary>What her last loud noise gave away, or null once nobody could still know from it.</summary>
    BoatExposure? Exposure { get; }
}

/// <summary>A stretch of the world's surface with these two tiles at opposite corners (LC28a).</summary>
public readonly record struct PatrolBox(PlanetTile First, PlanetTile Second)
{
    public LongLatBox Lines
    {
        get
        {
            Vector2 a = Find.WorldGrid.LongLatOf(First), b = Find.WorldGrid.LongLatOf(Second);
            return LongLatBox.Between(a.x, a.y, b.x, b.y);
        }
    }

    public bool Holds(PlanetTile tile) => WorldPlaces.SameLayer(First, tile) && Find.WorldGrid.LongLatOf(tile) is var at && Lines.Holds(at.x, at.y);
}

/// <summary>
/// Patrol boxes (LC25 and LC28 in docs/development/launch-control.md, Framework 0.852.0): where a plan from a hull is worked from, whether she is in her
/// box, and what a box looks like on either map. The sums are <see cref="LongLatBox"/>'s.
/// </summary>
public static class PatrolBoxes
{
    /// <summary>How many places across and up are looked at for sea in a box [authored].</summary>
    const int SeaLooks = 7;
    /// <summary>How long a piece of its outline is at most, in degrees [authored]: a line of latitude is no straight way on a globe.</summary>
    const double OutlineStep = 6;

    public static IPhobosLaunchBoat? BoatOf(Thing? hull) => LaunchPoints.HullOf(hull) as IPhobosLaunchBoat;

    /// <summary>Where a plan from this hull is worked from: the middle of her patrol box where one is drawn, else where she is now. Invalid while she is nowhere.</summary>
    public static PlanetTile PlaceOf(Thing? hull) =>
        LaunchPoints.HullOf(hull) is not { } found ? PlanetTile.Invalid : found is IPhobosLaunchBoat { Patrol: not null, PatrolMiddle.Valid: true } boat ? boat.PatrolMiddle : found.LaunchTile;

    /// <summary>Whether plans from this hull are worked from her patrol box.</summary>
    public static bool UsesBox(Thing? hull) => BoatOf(hull) is { Patrol: not null };

    /// <summary>Why a mission waits for its boat to reach her box, or null: it is not from a boat, she has no box, or she is in it.</summary>
    public static string? Refusal(PhobosMission mission) =>
        mission.hull != null && BoatOf(mission.hull) is { Patrol: { } box } boat && !box.Holds(boat.LaunchTile)
            ? "PhobosPatrol_NotThere".Translate(mission.Place.Named("BOAT")).Resolve() : null;

    /// <summary>Gives a boat a patrol box, or says why it will not do: it must hold some sea.</summary>
    public static string? Set(IPhobosLaunchBoat boat, PatrolBox box)
    {
        if (!WorldPlaces.OnSurface(box.First) || !WorldPlaces.SameLayer(box.First, box.Second)) return "PhobosPatrol_NotSurface".Translate().Resolve();
        if (!HoldsSea(box)) return "PhobosPatrol_NoSea".Translate().Resolve();
        boat.SetPatrol(box);
        return null;
    }

    static bool HoldsSea(PatrolBox box)
    {
        LongLatBox lines = box.Lines;
        var walker = new KitNearestTile(box.First.Layer);
        for (int i = 0; i < SeaLooks; i++)
            for (int j = 0; j < SeaLooks; j++)
                if (TileAt(walker, lines, i / (SeaLooks - 1.0), j / (SeaLooks - 1.0)) is { Valid: true } tile && Find.WorldGrid[tile].WaterCovered) return true;
        return false;
    }

    /// <summary>The tile in the middle of a box. A walk over the globe's tiles: found once and kept.</summary>
    public static PlanetTile MiddleOf(PatrolBox box) => TileAt(new KitNearestTile(box.First.Layer), box.Lines, 0.5, 0.5);

    static PlanetTile TileAt(KitNearestTile walker, LongLatBox lines, double across, double up)
    {
        (double longitude, double latitude) = lines.At(across, up);
        return walker.Reach(FlatMapRule.Place(longitude * Math.PI / 180, latitude * Math.PI / 180)) ? new PlanetTile(walker.Tile, Find.WorldGrid.Surface) : PlanetTile.Invalid;
    }

    /// <summary>How far a place is from the corner of a box furthest from it, in km: how far a missile may have to go from anywhere in it.</summary>
    public static double FurthestKm(PatrolBox box, PlanetTile to)
    {
        Vector3 there = Find.WorldGrid.GetTileCenter(to);
        return Corners(box).Max(corner => WorldScaleRule.Kilometres(WorldPlaces.TilesOfAngle(Vector3.Angle(corner, there) * Mathf.Deg2Rad)));
    }

    static IEnumerable<Vector3> Corners(PatrolBox box)
    {
        LongLatBox lines = box.Lines;
        yield return PointAt(lines, 0, 0);
        yield return PointAt(lines, 1, 0);
        yield return PointAt(lines, 1, 1);
        yield return PointAt(lines, 0, 1);
    }

    static Vector3 PointAt(LongLatBox lines, double across, double up)
    {
        (double longitude, double latitude) = lines.At(across, up);
        Globe3 at = FlatMapRule.Place(longitude * Math.PI / 180, latitude * Math.PI / 180);
        return new Vector3((float)at.X, (float)at.Y, (float)at.Z) * Find.WorldGrid.Surface.Radius;
    }

    /// <summary>A box's outline, as lines both maps draw.</summary>
    public static List<KitGlobeLine> Outline(PatrolBox box, Color colour)
    {
        LongLatBox lines = box.Lines;
        var drawn = new List<KitGlobeLine>();
        int across = Pieces(lines.Wide), up = Pieces(lines.High);
        for (int i = 0; i < across; i++)
        {
            Add((double)i / across, 0, (i + 1.0) / across, 0);
            Add((double)i / across, 1, (i + 1.0) / across, 1);
        }
        for (int i = 0; i < up; i++)
        {
            Add(0, (double)i / up, 0, (i + 1.0) / up);
            Add(1, (double)i / up, 1, (i + 1.0) / up);
        }
        return drawn;

        void Add(double fromAcross, double fromUp, double toAcross, double toUp) =>
            drawn.Add(KitGlobeLine.Arc(PointAt(lines, fromAcross, fromUp), PointAt(lines, toAcross, toUp), colour));
        static int Pieces(double degrees) => Math.Clamp((int)Math.Ceiling(degrees / OutlineStep), 1, 30);
    }
}
