using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a held raid on the road (Framework 0.861.0; FA30, FA31, FA39 in docs/development/faction-attacks.md, slice fa-s5): how far out its
/// column is when it is first heard of, and what is left of the raid once it has been met. Game-free, with tests, and no dice.
/// </summary>
public static class RaidColumnRule
{
    /// <summary>
    /// How many tiles of its way a column still has before it when the raid is held: as many as it walks in the days left, a part of a tile counting
    /// as one, at least one, and never more than the whole way. 0 with no way.
    /// <para>The way ends on the tile beside the colony, and the last step, into it, is part of the walk (Framework 0.865.0, RH9): a column first
    /// heard six tiles away stands six tiles away. So one step fewer is on the map than it walks.</para>
    /// </summary>
    /// <param name="wayTiles">The steps of its way up to the tile beside the colony.</param>
    public static int Steps(double tilesPerDay, double daysLeft, int wayTiles)
    {
        if (wayTiles <= 0) return 0;
        double walked = tilesPerDay > 0.0 && daysLeft > 0.0 ? tilesPerDay * daysLeft : 0.0;
        return Math.Clamp((int)Math.Ceiling(Math.Min(walked, wayTiles + 1.0) - 1e-3) - 1, 1, wayTiles);
    }

    /// <summary>The raid's points after a fight on the road: the share of its strength still standing. All of them when nobody ever stood there.</summary>
    public static double PointsLeft(double points, double cameWith, double standing) =>
        cameWith <= 0.0 ? points : points * Math.Clamp(standing / cameWith, 0.0, 1.0);

    /// <summary>Whether what is left of a raid turns back: nothing, or less than its faction can send at all.</summary>
    public static bool TurnsBack(double pointsLeft, double least) => pointsLeft <= 0.0 || pointsLeft < least;
}
