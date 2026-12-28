using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One of the raiding faction's towns as the rule weighs it: how many live there, and how many world tiles it is from the colony.</summary>
public readonly record struct RaidHomeChoice(int People, double TilesApart);

/// <summary>
/// Which of a faction's towns a raid set out from (Framework 0.476.0; docs/development/location-matters-lessons.md, LM1, the idea from Location
/// Matters by Black Phoenix): bigger towns send more raids, and near ones more than far ones. The storyteller has already chosen when the raid
/// comes, who sends it and how large it is; this only gives it a home. Game-free.
/// </summary>
public static class RaidHomeRule
{
    /// <summary>How near a town counts at most, in tiles, so the colony's own tile or a neighbour does not take every raid [A].</summary>
    public const double LeastTiles = 1.0;

    /// <summary>How many a town of no known size counts for: a village [A].</summary>
    public const int UnknownPeople = 100;

    /// <summary>A town's weight: its people over its distance [A]. A town on another layer of the world (an infinite distance) never sends one.</summary>
    public static double Weight(RaidHomeChoice town)
    {
        if (town.People <= 0 || double.IsNaN(town.TilesApart) || double.IsInfinity(town.TilesApart)) return 0.0;
        return town.People / Math.Max(LeastTiles, town.TilesApart);
    }

    /// <summary>
    /// The share of its faction's raids on the colony a town sends, 0 to 1 (Framework 0.499.0, LM6): its weight over the sum of all its faction's
    /// towns' weights, as <see cref="Pick"/> draws them. 0 when the sum is nothing.
    /// </summary>
    public static double Share(double weight, double factionTotal) => factionTotal > 0.0 && weight > 0.0 ? Math.Min(1.0, weight / factionTotal) : 0.0;

    /// <summary>The place in the list of the town the raid came from, or -1 when none can have sent it. The same seed gives the same town.</summary>
    public static int Pick(int seed, IReadOnlyList<RaidHomeChoice> towns)
    {
        var weights = new double[towns.Count];
        for (int i = 0; i < towns.Count; i++) weights[i] = Weight(towns[i]);
        List<int> chosen = SeededPickRule.Weighted(seed, weights, 1);
        return chosen.Count == 0 ? -1 : chosen[0];
    }
}
