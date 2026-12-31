using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>How a tile's ground came to be surveyed: by a caravan stopping there, from an aircraft passing over, by a satellite's picture, or (0.1061.0) from a town's survey sheet.</summary>
public enum GroundSurveyWay
{
    OnFoot,
    FromTheAir,
    FromOrbit,
    FromSheet,
}

/// <summary>Who keeps which ground the colony has surveyed: the mod that shows the figures registers one (D'thorga Industry).</summary>
public interface IGroundSurveyor
{
    /// <summary>Whether the colony has surveyed a tile.</summary>
    bool Surveyed(PlanetTile tile);

    /// <summary>Whether a look from above at a tile would teach the colony anything (Framework 0.1059.0): it has ground, and nothing of it is known yet.</summary>
    bool ToLearn(PlanetTile tile);

    /// <summary>Surveys a tile for good, and tells the player where that is news. <paramref name="by"/> is who or what looked, in the player's words.</summary>
    void Survey(PlanetTile tile, GroundSurveyWay way, string by);

    /// <summary>
    /// Something looked at these tiles from above (Framework 0.1057.0): what is there is known roughly, never as a survey on foot knows it. Answers how many were new.
    /// <paramref name="tell"/>: whether the keeper should tell the player what was found.
    /// </summary>
    int Looked(IEnumerable<PlanetTile> seen, GroundSurveyWay way, string by, bool tell);

    /// <summary>Why a flight with these people aboard would learn nothing of the ground, in the player's words (Framework 0.1059.0); null when somebody can read it.</summary>
    string? FlightRefusal(IReadOnlyList<Pawn> aboard);

    /// <summary>An aircraft of the player's has flown from one tile to another since the last look, with these people aboard; <paramref name="first"/>: its first look since it took off.</summary>
    void FlownOver(PlanetTile from, PlanetTile to, WorldObject aircraft, IReadOnlyList<Pawn> aboard, bool first);
}

/// <summary>
/// Surveys of a tile's ground (Framework 0.911.0; world industry IN28; piece 7 of docs/development/world-industry-slice-4.md): what flies over or pictures
/// a tile says so here, and whoever keeps the surveys decides whether it counts. <b>Does nothing without a keeper</b>. What the ground holds is
/// <see cref="GroundSheets"/>'s to say, surveyed or not: a survey is only what the player has been told.
/// <para>Cost: nothing on a tick. Asked at an aircraft's own look, and as a satellite's picture is read.</para>
/// </summary>
public static class GroundSurveys
{
    // The registered keeper, or null. Not saved: the mod that keeps surveys registers it at start-up.
    static IGroundSurveyor? keeper;

    /// <summary>Registers the keeper. The last registered wins, and says so in the log.</summary>
    public static void Register(IGroundSurveyor surveyor)
    {
        if (keeper != null && keeper != surveyor) FrameworkMod.Logger.Warn("ground surveys: a second keeper was registered, and replaces the first");
        keeper = surveyor;
    }

    /// <summary>How far either side of its track somebody in an aircraft sees the ground, in tiles (Framework 0.1059.0; it was D'thorga Industry's) [A].</summary>
    public const int LookHalfWidth = 2;

    public static bool Kept => keeper != null;

    /// <summary>Why a flight with these people aboard would learn nothing of the ground; null when somebody can read it, or where nothing keeps surveys.</summary>
    public static string? FlightRefusal(IReadOnlyList<Pawn> aboard) => keeper?.FlightRefusal(aboard);

    public static bool Surveyed(PlanetTile tile) => keeper?.Surveyed(tile) ?? false;

    /// <summary>Whether a look from above at a tile would teach the colony anything; never, where nothing keeps surveys.</summary>
    public static bool ToLearn(PlanetTile tile) => keeper?.ToLearn(tile) ?? false;

    public static void Survey(PlanetTile tile, GroundSurveyWay way, string by) => keeper?.Survey(tile, way, by);

    /// <summary>Something looked at these tiles from above (Framework 0.1057.0); answers how many were new, 0 with no keeper.</summary>
    public static int Looked(IEnumerable<PlanetTile> seen, GroundSurveyWay way, string by, bool tell) => keeper?.Looked(seen, way, by, tell) ?? 0;

    public static void FlownOver(PlanetTile from, PlanetTile to, WorldObject aircraft, IReadOnlyList<Pawn> aboard, bool first) =>
        keeper?.FlownOver(from, to, aircraft, aboard, first);

    /// <summary>The most tiles one stretch is walked over, so an aircraft that was moved far at once walks no further [A].</summary>
    const int MostWalked = 60;
    static readonly List<PlanetTile> neighbours = new();

    /// <summary>The tiles from one to another in a straight line, and those so many tiles either side of it (Framework 0.1057.0), each once.</summary>
    public static HashSet<PlanetTile> Strip(PlanetTile from, PlanetTile to, int halfWidth)
    {
        var strip = new HashSet<PlanetTile>(Between(from, to));
        var edge = new List<PlanetTile>(strip);
        for (int ring = 0; ring < halfWidth; ring++)
        {
            var next = new List<PlanetTile>();
            foreach (PlanetTile tile in edge)
            {
                neighbours.Clear();
                Find.WorldGrid.GetTileNeighbors(tile, neighbours);
                foreach (PlanetTile beside in neighbours)
                    if (strip.Add(beside)) next.Add(beside);
            }
            edge = next;
        }
        return strip;
    }

    /// <summary>The tiles from one to another in a straight line, both ends with them: each step goes to the neighbour nearest the end.</summary>
    public static IEnumerable<PlanetTile> Between(PlanetTile from, PlanetTile to)
    {
        if (!WorldPlaces.OnSurface(to)) yield break;
        if (WorldPlaces.SameLayer(from, to))
            for (int walked = 0; from != to && walked < MostWalked; walked++)
            {
                yield return from;
                neighbours.Clear();
                Find.WorldGrid.GetTileNeighbors(from, neighbours);
                PlanetTile nearest = PlanetTile.Invalid;
                float least = WorldPlaces.TilesApart(from, to);
                foreach (PlanetTile next in neighbours)
                    if (next == to || WorldPlaces.TilesApart(next, to) < least) (nearest, least) = (next, next == to ? -1f : WorldPlaces.TilesApart(next, to));
                if (!nearest.Valid) break;
                from = nearest;
            }
        yield return to;
    }
}

/// <summary>
/// More lines for a world tile's inspect text (Framework 0.911.0): register what your mod says of a tile, and it follows whose land it is. Asked every frame
/// a tile is selected, so keep the answer for the tile it was last asked for.
/// </summary>
public static class TileLines
{
    static readonly List<Func<PlanetTile, string?>> sayers = new();

    /// <summary>Registers what is said of a tile: its line or lines, or null for none. Never on the way to a map or a save: at start-up.</summary>
    public static void Register(Func<PlanetTile, string?> line) => sayers.Add(line);

    /// <summary>Every registered line of a tile, in the order they were registered; empty for none.</summary>
    internal static void Add(PlanetTile tile, ref string text)
    {
        foreach (Func<PlanetTile, string?> say in sayers)
            if (say(tile) is { Length: > 0 } line) text = text + "\n" + line;
    }
}
