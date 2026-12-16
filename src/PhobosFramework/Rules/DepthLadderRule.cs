using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One rung of a depth ladder, game-free: its depth below the surface in metres and what can be done there.</summary>
public readonly struct LadderRung
{
    public LadderRung(double depthMetres, bool hidden, bool masts = false, bool launch = false)
    {
        DepthMetres = Math.Max(0, depthMetres);
        Hidden = hidden;
        Masts = masts;
        Launch = launch;
    }

    /// <summary>Metres below the surface. The surface itself is 0.</summary>
    public double DepthMetres { get; }
    /// <summary>Whether a hull here is out of sight and out of reach of what cannot reach under water.</summary>
    public bool Hidden { get; }
    /// <summary>Whether masts can be raised here: to send, take a fix, snorkel, and be seen by radar.</summary>
    public bool Masts { get; }
    /// <summary>Whether its tubes can launch here.</summary>
    public bool Launch { get; }
}

/// <summary>
/// Depth as a ladder, game-free (Framework 0.729.0; SF1 and SF3 of docs/development/submarine-finding-and-depth.md). A hull is always at one
/// rung, or moving between two; a rung is data. The yes-or-no dive of before is a ladder of two rungs, surfaced and under, so a hull that
/// names no ladder behaves as it always did. Which rungs a hull may use here depends on the sea's floor (less a keel clearance) and on its
/// own limit, its test depth times the health of its pressure hull. Nothing here names a submarine: any vessel with depth may use it.
/// Every figure the callers pass is authored for play unless their Def says otherwise.
/// </summary>
/// <remarks>
/// For the next game: a caller needs only rungs in metres, a floor in metres (or none known), a clearance, a test depth and a health share.
/// RimWorld reads the floor from a world tile's elevation, which the game's Terrain tab shows players.
/// </remarks>
public static class DepthLadderRule
{
    /// <summary>No floor known: open water as deep as any rung.</summary>
    public const double NoFloor = double.PositiveInfinity;

    /// <summary>The floor's depth from a tile's elevation in metres: sea is at 0 or below, so its depth is the elevation's size; land has none.</summary>
    public static double FloorFromElevation(double elevation) => elevation <= 0 ? -elevation : 0;

    /// <summary>The floor under a map on land, from the depths of the sea tiles beside it (the owner's answer to sub-inland-floor, 16 Dec 2026): a
    /// coast takes the deepest of them, as the sea off it reaches that deep somewhere; with none beside it, an inland lake's figure.</summary>
    public static double CoastFloor(IEnumerable<double> neighbouringSeaDepths, double inlandDepth)
    {
        double deepest = double.NegativeInfinity;
        foreach (double depth in neighbouringSeaDepths) deepest = Math.Max(deepest, depth);
        return double.IsNegativeInfinity(deepest) ? inlandDepth : deepest;
    }

    /// <summary>How deep this hull may go now: its test depth times the health of its pressure hull, from 0 to 1. No test depth (0 or less): no limit of its own.</summary>
    public static double HullLimit(double testDepthMetres, double pressureHullHealth) =>
        testDepthMetres <= 0 ? double.PositiveInfinity : testDepthMetres * Math.Clamp(pressureHullHealth, 0, 1);

    /// <summary>Whether a rung at this depth can be used here: the surface always can; any other needs the floor deeper than the rung by the
    /// keel clearance, and the rung within the hull's limit.</summary>
    public static bool Usable(double rungDepth, double floorDepth, double keelClearance, double hullLimit) =>
        rungDepth <= 0 || (rungDepth + Math.Max(0, keelClearance) <= floorDepth && rungDepth <= hullLimit);

    /// <summary>Why a rung cannot be used here, or <see cref="RungBar.None"/>. The floor is named before the hull, since it is what the player can read on the map.</summary>
    public static RungBar Bar(double rungDepth, double floorDepth, double keelClearance, double hullLimit)
    {
        if (rungDepth <= 0) return RungBar.None;
        if (rungDepth + Math.Max(0, keelClearance) > floorDepth) return RungBar.Floor;
        return rungDepth > hullLimit ? RungBar.Hull : RungBar.None;
    }

    /// <summary>The deepest rung usable here, by index; 0 (the surface) when none deeper is. Rungs are read shallowest first.</summary>
    public static int DeepestUsable(IReadOnlyList<LadderRung> rungs, double floorDepth, double keelClearance, double hullLimit)
    {
        int best = 0;
        for (int i = 1; i < rungs.Count; i++)
        {
            if (Usable(rungs[i].DepthMetres, floorDepth, keelClearance, hullLimit)) best = i;
        }
        return best;
    }

    /// <summary>The rung a hull is held to: the one it wants, or the deepest usable one shallower than that. Never below 0.</summary>
    public static int HeldTo(IReadOnlyList<LadderRung> rungs, int wanted, double floorDepth, double keelClearance, double hullLimit)
    {
        for (int i = Math.Min(wanted, rungs.Count - 1); i > 0; i--)
        {
            if (Usable(rungs[i].DepthMetres, floorDepth, keelClearance, hullLimit)) return i;
        }
        return 0;
    }

    /// <summary>How long a move between two depths takes, in seconds, at a dive rate in metres a second. No rate: at once.</summary>
    public static double MoveSeconds(double fromDepth, double toDepth, double metresPerSecond) =>
        metresPerSecond <= 0 ? 0 : Math.Abs(toDepth - fromDepth) / metresPerSecond;

    /// <summary>The dive rate that makes a whole move of this many metres take this many seconds: how an older hull's diving time becomes a rate.</summary>
    public static double RateFor(double metres, double seconds) => seconds <= 0 ? 0 : Math.Max(0, metres) / seconds;

    /// <summary>Whether a hull is out of sight: at a hidden rung, or moving between two that both are. A hull flooding its tanks from the
    /// surface has not got away yet, and one blowing them has already come back.</summary>
    public static bool Hidden(LadderRung from, LadderRung to, bool moving) => moving ? from.Hidden && to.Hidden : to.Hidden;

    /// <summary>Whether a hull is under the surface at all, for the reserve: at any rung below 0, or moving between two below 0.</summary>
    public static bool Under(LadderRung from, LadderRung to, bool moving) => moving ? from.DepthMetres > 0 && to.DepthMetres > 0 : to.DepthMetres > 0;

    /// <summary>Whether a hull can lie on the bottom here: a floor it can reach, within its limit. Open water deeper than its limit has no bottom for it.</summary>
    public static bool BottomInReach(double floorDepth, double hullLimit) => !double.IsInfinity(floorDepth) && floorDepth > 0 && floorDepth <= hullLimit;

    /// <summary>The rung one step up or down from this one, kept on the ladder.</summary>
    public static int Step(int rung, int by, int count) => Math.Clamp(rung + by, 0, Math.Max(0, count - 1));
}

/// <summary>Why a rung cannot be used. Shown to players by name, so never rename one.</summary>
public enum RungBar
{
    None,
    /// <summary>The sea is too shallow here.</summary>
    Floor,
    /// <summary>The hull's limit, as damaged as it is, is shallower than the rung.</summary>
    Hull,
}
