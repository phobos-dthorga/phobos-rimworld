using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How long a raid on foot is warned of (Framework 0.865.0; RH1 to RH18 in docs/development/raid-warnings.md, slice fa-s10): from where the raiders
/// first come within a source's reach on the way they really take, up to that source's own most. Game-free, with tests, and no dice.
/// <para><b>Places on the way are counted from the colony</b>: 1 is the tile beside it, and the last is the raiders' town. They are that many
/// tiles' walk away there, so a warning from place 6 is six tiles' walk long.</para>
/// </summary>
public static class RaidWarningRule
{
    /// <summary>A part of a tile this small is none: sums that come out even are not pushed one tile on.</summary>
    const double Even = 1e-6;

    /// <summary>The farthest place worth asking a source about: the first from which the walk takes at least its most. Never past the town; 0 for none.</summary>
    public static int Window(double tilesPerHour, double mostHours, int wayTiles)
    {
        if (wayTiles <= 0 || !(tilesPerHour > 0.0) || !(mostHours > 0.0)) return 0;
        return Math.Clamp((int)Math.Ceiling(Math.Min(tilesPerHour * mostHours, wayTiles) - Even), 1, wayTiles);
    }

    /// <summary>
    /// The farthest place a source reaches, asked from the far end in, so the first yes is the answer. 0 for none. <paramref name="beyond"/>: a place past the window
    /// asked first, where the source is likeliest to reach (the nearest to it): raiders heard there have been heard for its most and longer.
    /// </summary>
    public static int FirstWithin(int window, Func<int, bool> reaches, int beyond = 0)
    {
        if (window <= 0) return 0;
        if (beyond > window && reaches(beyond)) return beyond;
        for (int place = window; place >= 1; place--)
            if (reaches(place)) return place;
        return 0;
    }

    /// <summary>The hours of warning from so many tiles out: the walk, at least <paramref name="least"/> and at most <paramref name="most"/>. 0 where nothing was seen.</summary>
    public static double Hours(double tilesOut, double tilesPerHour, double most, double least = 0.0)
    {
        if (!(tilesOut > 0.0) || !(tilesPerHour > 0.0)) return 0.0;
        return Math.Min(Math.Max(tilesOut / tilesPerHour, least), Math.Max(most, least));
    }

    /// <summary>
    /// How far out along the way a radar at the colony sees, in tiles: until the way leaves its reach, or goes behind high ground (half way to
    /// the first hidden place). A part of a tile counts, since a radar on low ground sees less than one.
    /// </summary>
    /// <param name="reachTiles">Its reach on people on foot, in tiles.</param>
    /// <param name="apart">How far a place is from the radar, in tiles, as the crow flies.</param>
    /// <param name="hidden">Whether high ground hides a place from it.</param>
    public static double RadarTiles(double reachTiles, int wayTiles, Func<int, double> apart, Func<int, bool> hidden)
    {
        if (!(reachTiles > 0.0)) return 0.0;
        double before = 0.0;
        for (int place = 1; place <= wayTiles; place++)
        {
            double here = apart(place);
            if (here > reachTiles)
                return place - 1 + (here > before ? Math.Clamp((reachTiles - before) / (here - before), 0.0, 1.0) : 0.0);
            if (hidden(place)) return place - 0.5;
            before = here;
        }
        return Math.Max(wayTiles, 0);
    }
}
