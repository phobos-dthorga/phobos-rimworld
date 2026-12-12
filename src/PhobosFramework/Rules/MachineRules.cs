using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Framework 0.625.0 (docs/development/machine-systems.md, slice 1): the game-free rules of the one systems model, which vehicles and buildings
// share. They lived in D'thorga Framework's vehicles (FailureRule, ParameterRule, PartHitMath, ElectricalBalance) and in the plants
// (PlantWearRule) before.

/// <summary>An electrical supply against its demand, in amperes. Game-free.</summary>
public static class ElectricalBalance
{
    /// <summary>What is left over for charging the battery.</summary>
    public static double Surplus(double supplyAmps, double demandAmps) => Math.Max(0, supplyAmps - demandAmps);

    /// <summary>What the battery has to make up.</summary>
    public static double Deficit(double supplyAmps, double demandAmps) => Math.Max(0, demandAmps - supplyAmps);
}

/// <summary>
/// How a machine's parts wear and break, a vehicle's or a building's (MS9: the vehicles' FailureRule and the plants' PlantWearRule joined,
/// Framework 0.625.0). Game-free.
/// </summary>
public static class WearRule
{
    /// <summary>The paces the player may choose under "How fast they wear", slowest first.</summary>
    public static readonly double[] Paces = { 0.5, 1, 2 };

    /// <summary>The chance of at least one failure in <paramref name="hours"/> for a mean time between failures in hours, as the game rolls
    /// breakdowns.</summary>
    public static double ChanceIn(double hours, double mtbHours)
    {
        if (hours <= 0) return 0;
        if (mtbHours <= 0) return 1;
        return 1 - Math.Exp(-hours / mtbHours);
    }

    /// <summary>The factor on wear the player's settings give: none with "Parts of working machines wear" off, else the pace, held to the
    /// fastest offered (a pace unset reads as normal).</summary>
    public static double Factor(bool on, double pace) => !on ? 0 : pace <= 0 || double.IsNaN(pace) ? 1 : Math.Min(pace, Paces[^1]);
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
