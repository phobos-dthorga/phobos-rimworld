using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One kind of town as the rule weighs it: the tech levels it fits (the game's numbering), how common it is, the plans of other mods' it stands for,
/// and, since Framework 0.499.0 (LM7), its size from 0 (a village), which good land favours the larger of.
/// </summary>
public readonly record struct TownKindChoice(int MinTech, int MaxTech, double Commonality, IReadOnlyCollection<string> Plans, int Size = 0);

/// <summary>
/// What kind of town a place is and how many live there (Framework 0.446.0; docs/development/living-region.md, LR28): the kind that names its plan, where another mod gives
/// it one; else one drawn by the town's own number among those of its faction's level. The same number always gives the same answer, so none of it need be saved. Game-free.
/// </summary>
public static class TownKindRule
{
    /// <summary>How far a town's people may be from its kind's figure, either way, as a share of it [A].</summary>
    public const double Spread = 0.25;

    /// <summary>Steps between the fewest and the most people a kind may have.</summary>
    const int Steps = 1000;

    /// <summary>Numbers of their own for each thing drawn from one seed.</summary>
    const int PeopleSalt = 7;

    /// <summary>
    /// The place of the chosen kind in the list, or -1 when none fits. With a <paramref name="landScore"/> (<see cref="LandQualityRule"/>, LM7), a drawn
    /// kind leans to the larger on good land and the smaller on poor; a kind named by a plan is never changed by it.
    /// </summary>
    public static int Pick(int seed, int techLevel, string? plan, IReadOnlyList<TownKindChoice> kinds, double? landScore = null)
    {
        if (!string.IsNullOrEmpty(plan))
            for (int i = 0; i < kinds.Count; i++)
                foreach (string named in kinds[i].Plans)
                    if (named == plan) return i;
        var weights = new double[kinds.Count];
        int largest = 0;
        foreach (TownKindChoice kind in kinds) largest = Math.Max(largest, kind.Size);
        for (int i = 0; i < kinds.Count; i++)
        {
            weights[i] = techLevel >= kinds[i].MinTech && techLevel <= kinds[i].MaxTech ? kinds[i].Commonality : 0.0;
            if (landScore is double score) weights[i] *= LandQualityRule.SizeFactor(kinds[i].Size, largest, score);
        }
        List<int> chosen = SeededPickRule.Weighted(seed, weights, 1);
        return chosen.Count == 0 ? -1 : chosen[0];
    }

    /// <summary>
    /// How many live there: the kind's figure, up to a quarter more or less, to the nearest ten; with a <paramref name="landScore"/> (LM7), up to a fifth
    /// more on the best land and less on the worst.
    /// </summary>
    public static int People(int seed, int typical, double? landScore = null)
    {
        double share = SeededPickRule.One(seed, PeopleSalt, Steps + 1) / (double)Steps;
        double land = landScore is double score ? LandQualityRule.PeopleFactor(score) : 1.0;
        return Math.Max(10, (int)Math.Round(typical * land * (1.0 - Spread + 2.0 * Spread * share) / 10.0) * 10);
    }
}
