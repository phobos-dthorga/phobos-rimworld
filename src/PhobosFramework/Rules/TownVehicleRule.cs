using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How many vehicles a town keeps, against what VehicleRaid Framework would give any town (Framework 0.543.0; docs/development/vehicleraid-tie-in.md,
/// VR12 and VR13, on the owner's word of 8 Dec 2026: "Patch it, yes, and should the storyteller have a say, maybe?"). Its budget for a town's
/// vehicles is the same for every town of a faction; here it follows the town: its size against an ordinary market town, the share of its
/// fighters it still has after beaten raids (<see cref="TownLossRule.DefenderShare"/>), and the storyteller's say, which only ever softens.
/// Every figure is the agent's, for the owner to revise. Game-free.
/// </summary>
public static class TownVehicleRule
{
    /// <summary>The people of a town that keeps exactly the vehicles VehicleRaid would give it: about a market town.</summary>
    public const int OrdinaryPeople = 500;
    /// <summary>The least share of the budget a small town keeps for its size.</summary>
    public const double LeastSize = 0.5;
    /// <summary>The most a large town keeps for its size: a city keeps twice an ordinary town's, never more.</summary>
    public const double MostSize = 2.0;
    /// <summary>The least share the storyteller's say leaves, when it allows no trouble at all.</summary>
    public const double LeastMercy = 0.75;
    /// <summary>The least share of the budget any town keeps, all told: weakened, never stripped bare.</summary>
    public const double LeastShare = 0.25;
    /// <summary>How many of a town's fighters a lost raid vehicle counts as: its crew, about.</summary>
    public const int FightersPerVehicle = 3;

    /// <summary>A town's share for its size: the square root of its people against <see cref="OrdinaryPeople"/>, within its bounds.</summary>
    public static double Size(int people) =>
        people <= 0 ? 1.0 : Math.Clamp(Math.Sqrt(people / (double)OrdinaryPeople), LeastSize, MostSize);

    /// <summary>
    /// The storyteller's say: its share of trouble allowed now (0 for none, 1 for all of it, more on a hard difficulty) softens the town's
    /// vehicles towards <see cref="LeastMercy"/>, and never adds any. So no storyteller is named, and a kind one is kind here too.
    /// </summary>
    public static double Mercy(double troubleShare) =>
        double.IsNaN(troubleShare) ? 1.0 : LeastMercy + (1.0 - LeastMercy) * Math.Clamp(troubleShare, 0.0, 1.0);

    /// <summary>The share of VehicleRaid's budget a town keeps: size, fighters left and the storyteller's say, within its bounds.</summary>
    public static double Share(int people, double defenderShare, double troubleShare) =>
        Math.Clamp(Size(people) * Math.Clamp(double.IsNaN(defenderShare) ? 1.0 : defenderShare, 0.0, 1.0) * Mercy(troubleShare), LeastShare, MostSize);
}
