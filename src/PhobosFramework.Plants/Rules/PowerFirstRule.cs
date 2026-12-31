using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which machines go out so that one that must not stop keeps its electricity (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM211: the
/// furnace "shed last" of everything on its power line). Pure arithmetic, in whatever unit the caller uses for all of them.
/// </summary>
public static class PowerFirstRule
{
    /// <param name="spare">What the line gives more than it takes now, below 0 where it is short.</param>
    /// <param name="wants">What the one that comes first draws.</param>
    /// <param name="draws">What each of the others that are on draws.</param>
    /// <returns>The places in <paramref name="draws"/> to switch off: none where there is room already, and null where all of them together would not make room, so nothing is
    /// put out in vain.</returns>
    public static List<int>? PutOut(double spare, double wants, IReadOnlyList<double> draws)
    {
        double needs = wants - spare;
        var goes = new List<int>();
        if (needs <= 0) return goes;
        if (draws.Sum() < needs) return null;
        // One that is enough by itself, and the smallest such; until there is one, the largest, so that as few go out as may be.
        var left = Enumerable.Range(0, draws.Count).OrderBy(each => draws[each]).ToList();
        while (needs > 0 && left.Count > 0)
        {
            double lacks = needs;
            int at = left.FindIndex(each => draws[each] >= lacks);
            if (at < 0) at = left.Count - 1;
            goes.Add(left[at]);
            needs -= draws[left[at]];
            left.RemoveAt(at);
        }
        return goes;
    }
}

/// <summary>An engine that drives a plant when its electricity fails: what it burns for the power the plant draws.</summary>
public static class StandbyRule
{
    /// <summary>Of its fuel's heat, how much reaches the shaft: a small diesel at part load. Authored. And the heat of chemfuel with its steam gone, MJ a kilogram.</summary>
    public const double Efficiency = 0.28, MegajoulesPerKilogram = 43;

    public static double KilogramsPerHour(double kilowatts) => Math.Max(0, kilowatts) * 3.6 / (MegajoulesPerKilogram * Efficiency);
}
