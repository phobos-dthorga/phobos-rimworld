using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What holds for anything laid across the world map from tile to tile (Framework 0.853.0; docs/development/world-lines.md, WL10): how it wears, how much more work rough ground makes, and what it joins.
/// The power lines had these to themselves from 0.455.0. Game-free.
/// </summary>
public static class WorldLineRule
{
    /// <summary>
    /// The chance a stretch falls in a day: a small one when it is new and seen to, more each year nobody looks at it, more where it rains much (storms), and twice as much under trees.
    /// </summary>
    public static double FallChance(double chancePerDay, double yearsUntended, double rainfallMm, bool trees) =>
        Math.Min(1, Math.Max(0, chancePerDay) * (1 + Math.Max(0, yearsUntended)) * (0.5 + Math.Min(4000, Math.Max(0, rainfallMm)) / 2000) * (trees ? 2 : 1));

    /// <summary>How much more work a stretch is on rising ground: 0 for flat, 1 for small hills, 2 for large ones, 3 for mountains.</summary>
    public static double WorkFactor(int steepness) => steepness <= 0 ? 1 : steepness == 1 ? 1.15 : steepness == 2 ? 1.4 : 1.8;

    /// <summary>
    /// Which places are joined by standing line: the number of each place's net, the same for all that are joined. For power lines that is whether wire joins them, and not whether power flows: a signal goes along a dead wire too.
    /// </summary>
    public static Dictionary<T, int> Nets<T>(IEnumerable<(T A, T B)> stretches) where T : notnull
    {
        var beside = new Dictionary<T, List<T>>();
        List<T> At(T place)
        {
            if (!beside.TryGetValue(place, out List<T>? list)) beside[place] = list = new List<T>();
            return list;
        }
        foreach ((T a, T b) in stretches)
        {
            At(a).Add(b);
            At(b).Add(a);
        }
        var nets = new Dictionary<T, int>();
        int net = 0;
        foreach (T start in beside.Keys)
        {
            if (nets.ContainsKey(start)) continue;
            var open = new Queue<T>();
            open.Enqueue(start);
            nets[start] = net;
            while (open.Count > 0)
                foreach (T next in beside[open.Dequeue()])
                {
                    if (nets.ContainsKey(next)) continue;
                    nets[next] = net;
                    open.Enqueue(next);
                }
            net++;
        }
        return nets;
    }
}
