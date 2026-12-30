using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Stored charge never flattened by surprise, game-free (Framework 0.563.0; the owner's shared design rule of 9 Dec 2026,
/// phobos-modkit's rules/designs.md, "Stored charge is never flattened by surprise"). The one rule for any modelled store of charge
/// with ranked loads on it: as a reading (a battery's charge, or what a starter can draw from it) falls toward a floor worth keeping,
/// the loads go out in rank order, rank 1 first, so the last rank is out by the time the reading reaches the floor. Rank 0 is
/// essential and never goes out here. Loads come back only while the store is charging, and only once the reading is
/// <c>recoveryMargin</c> past where they went out, so a load does not flick on and off. Nothing here knows about vehicles or the game:
/// the caller chooses the reading, the floor and the band above it.
/// </summary>
/// <remarks>
/// For the next game: a caller needs only a reading from 0 up, a floor on the same scale, and its loads' ranks. Vehicles in RimWorld
/// read the starting power against the top of its "barely enough to start" stage, or the charge against an authored floor.
/// </remarks>
public static class ChargeReserveRule
{
    /// <summary>The band above the floor over which the ranks go out, on the reading's scale (authored: a third of a full battery's
    /// reading, so a parked vehicle loses its comforts well before its lights).</summary>
    public const double Headroom = 0.3;
    /// <summary>How far past the line a rank must charge back before it comes on again (authored).</summary>
    public const double RecoveryMargin = 0.05;

    /// <summary>The share of its batteries' charge by which our machines are all out [A]: a tenth, kept for lights and what never goes out.</summary>
    public const double MachineFloorShare = 0.1;

    /// <summary>
    /// How many ranks are out at this reading, with no memory: none at or above <paramref name="floor"/> + <paramref name="headroom"/>,
    /// every rank below the floor, and in the band between, one more rank for each equal step down (rank 1 at the top of the band).
    /// No floor (NaN) or no ranks: none.
    /// </summary>
    public static int DepthAt(double reading, double floor, int ranks, double headroom = Headroom)
    {
        if (double.IsNaN(floor) || double.IsNaN(reading) || ranks <= 0) return 0;
        double top = floor + Math.Max(0, headroom);
        if (reading >= top) return 0;
        if (reading < floor || headroom <= 0) return ranks;
        int depth = 1 + (int)Math.Floor((top - reading) / headroom * ranks);
        return Math.Max(1, Math.Min(ranks, depth));
    }

    /// <summary>
    /// How many ranks are out now. Not charging, a rank that went out stays out (the depth never shrinks), however the reading drifts
    /// (a warming day lifts a battery's reading without charging it). Charging, each rank comes back once the reading is
    /// <paramref name="recoveryMargin"/> past where it went out.
    /// </summary>
    /// <param name="previousDepth">The answer at the last look.</param>
    /// <param name="charging">The store is gaining charge now (an engine's alternator, a grid, a generator).</param>
    public static int Depth(double reading, double floor, int ranks, int previousDepth, bool charging, double headroom = Headroom,
        double recoveryMargin = RecoveryMargin)
    {
        int now = DepthAt(reading, floor, ranks, headroom);
        if (!charging) return Math.Max(now, Math.Max(0, Math.Min(ranks, previousDepth)));
        int recovered = DepthAt(reading - Math.Max(0, recoveryMargin), floor, ranks, headroom);
        int stillOut = Math.Min(Math.Max(0, previousDepth), recovered);
        return Math.Max(now, stillOut);
    }

    /// <summary>Whether a load of this rank is out at this depth (rank 0 is essential and never out).</summary>
    public static bool IsOut(int rank, int depth) => rank > 0 && rank <= depth;
}
