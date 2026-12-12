using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>How much a loadout claims a vehicle: a named vehicle beats a whole mod, which beats a match by what the vehicle does.</summary>
public enum LoadoutPriority
{
    Default,
    Effect,
    Mod,
    Vehicle,
}

/// <summary>Picks the loadout for a vehicle among those that match. Game-free.</summary>
public static class LoadoutChoice
{
    /// <summary>
    /// The index of the winning candidate: the highest priority, and among equals the last loaded. <paramref name="tied"/> says
    /// whether another candidate had the same priority, so the load line can warn.
    /// </summary>
    public static int Pick(IReadOnlyList<LoadoutPriority> priorities, out bool tied) => Pick(priorities, null, out tied);

    /// <summary>As above, with a rank that breaks ties within a priority (higher wins): a tracked loadout beats the plain land ones.</summary>
    public static int Pick(IReadOnlyList<LoadoutPriority> priorities, IReadOnlyList<int>? ranks, out bool tied)
    {
        tied = false;
        int best = -1;
        for (int i = 0; i < priorities.Count; i++)
        {
            int rank = ranks?[i] ?? 0;
            int bestRank = best < 0 ? 0 : ranks?[best] ?? 0;
            if (best < 0 || priorities[i] > priorities[best] || (priorities[i] == priorities[best] && rank > bestRank))
            {
                best = i;
                tied = false;
            }
            else if (priorities[i] == priorities[best] && rank == bestRank)
            {
                best = i;
                tied = true;
            }
        }
        return best;
    }
}
