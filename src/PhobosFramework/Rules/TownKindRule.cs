using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One kind of town as the rule weighs it: the tech levels it fits (the game's numbering), how common it is, and the plans of other mods' it stands for.</summary>
public readonly record struct TownKindChoice(int MinTech, int MaxTech, double Commonality, IReadOnlyCollection<string> Plans);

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

    /// <summary>The place of the chosen kind in the list, or -1 when none fits.</summary>
    public static int Pick(int seed, int techLevel, string? plan, IReadOnlyList<TownKindChoice> kinds)
    {
        if (!string.IsNullOrEmpty(plan))
            for (int i = 0; i < kinds.Count; i++)
                foreach (string named in kinds[i].Plans)
                    if (named == plan) return i;
        var weights = new double[kinds.Count];
        for (int i = 0; i < kinds.Count; i++)
            weights[i] = techLevel >= kinds[i].MinTech && techLevel <= kinds[i].MaxTech ? kinds[i].Commonality : 0.0;
        List<int> chosen = SeededPickRule.Weighted(seed, weights, 1);
        return chosen.Count == 0 ? -1 : chosen[0];
    }

    /// <summary>How many live there: the kind's figure, up to a quarter more or less, to the nearest ten.</summary>
    public static int People(int seed, int typical)
    {
        double share = SeededPickRule.One(seed, PeopleSalt, Steps + 1) / (double)Steps;
        return Math.Max(10, (int)Math.Round(typical * (1.0 - Spread + 2.0 * Spread * share) / 10.0) * 10);
    }
}
