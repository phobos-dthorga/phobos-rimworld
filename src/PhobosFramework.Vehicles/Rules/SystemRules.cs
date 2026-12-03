using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>An electrical supply against its demand, in amperes. Game-free.</summary>
public static class ElectricalBalance
{
    /// <summary>What is left over for charging the battery.</summary>
    public static double Surplus(double supplyAmps, double demandAmps) => Math.Max(0, supplyAmps - demandAmps);

    /// <summary>What the battery has to make up.</summary>
    public static double Deficit(double supplyAmps, double demandAmps) => Math.Max(0, demandAmps - supplyAmps);
}

/// <summary>Breakdown odds as the game rolls them: a mean time between failures. Game-free.</summary>
public static class FailureRule
{
    /// <summary>The chance of at least one failure in <paramref name="hours"/> for a mean time between failures in hours.</summary>
    public static double ChanceIn(double hours, double mtbHours)
    {
        if (hours <= 0) return 0;
        if (mtbHours <= 0) return 1;
        return 1 - Math.Exp(-hours / mtbHours);
    }
}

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

/// <summary>A system's parameters: its defaults, then each loadout's overrides in order. Game-free.</summary>
public static class ParameterRule
{
    public static Dictionary<string, double> Resolve(IEnumerable<KeyValuePair<string, double>> defaults,
        IEnumerable<KeyValuePair<string, double>> overrides, ICollection<string>? unknown = null)
    {
        var result = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, double> pair in defaults) result[pair.Key] = pair.Value;
        foreach (KeyValuePair<string, double> pair in overrides)
        {
            if (!result.ContainsKey(pair.Key)) unknown?.Add(pair.Key);
            result[pair.Key] = pair.Value;
        }
        return result;
    }
}

/// <summary>What a hit on a part does to a quantity or a condition. Game-free.</summary>
public static class PartHitMath
{
    /// <summary>The amount for this much health lost: so much per point, plus so much per share of the part's whole health.</summary>
    public static double Amount(double perPoint, double perShare, double healthLost, double maxHealth)
    {
        if (healthLost <= 0) return 0;
        return perPoint * healthLost + (maxHealth > 0 ? perShare * healthLost / maxHealth : 0);
    }
}
