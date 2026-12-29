using System;

namespace Phobos.Framework.Rules;

/// <summary>Whether a missile can be fired at a place in orbit now.</summary>
public enum OrbitAim
{
    /// <summary>It is in reach, and a radar of the colony's sees it.</summary>
    Now,
    /// <summary>In reach, but no radar of the colony's sees it: nothing would guide the missile.</summary>
    NotSeen,
    /// <summary>Further than the missile reaches.</summary>
    TooFar,
}

/// <summary>
/// The sums of a missile fired at a place in orbit (Radio 0.605.0; docs/development/things-in-orbit.md, TO9 and TO10). Game-free. No roll anywhere: a
/// hit is certain once a radar holds the target and it is in reach.
/// </summary>
public static class OrbitStrikeRule
{
    /// <summary>
    /// How many hits break a place up: one for each <paramref name="squareMetresAHit"/> of its radar size, or part of it [authored]. The radar size stands in
    /// for how much of it there is; no mod gives a place a mass.
    /// </summary>
    public static int HitsNeeded(double squareMetres, double squareMetresAHit) =>
        squareMetresAHit <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(squareMetres / squareMetresAHit - 1e-9));

    /// <summary>Whether it can be fired at, from how far off it is along a straight line and whether a radar sees it.</summary>
    public static OrbitAim Aim(double slantMetres, double reachMetres, bool seen) =>
        slantMetres > reachMetres ? OrbitAim.TooFar : seen ? OrbitAim.Now : OrbitAim.NotSeen;
}
