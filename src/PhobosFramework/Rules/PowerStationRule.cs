using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a place that only makes power gives, by the ground it stands on (Framework 0.457.0; docs/development/remote-power.md, RP11). Each figure is a share of the place's best. Game-free.
/// </summary>
public static class PowerStationRule
{
    const double HoursBetweenWinds = 6;

    /// <summary>A dam, by the rain that fills its river and by hard frost. The river's own size is another share.</summary>
    public static double Dam(double rainfallMm, double temperatureC) =>
        Math.Max(0.5, Math.Min(1.2, rainfallMm / 1500)) * (temperatureC <= -15 ? 0.4 : temperatureC >= 0 ? 1 : 1 + temperatureC / 15 * 0.6);

    /// <summary>
    /// The wind at a place in an hour. It changes over about six hours, and most hours are nearer to calm than to a gale: over a year a third of what it could be, as good wind farms are.
    /// </summary>
    public static double Wind(int place, double hour)
    {
        double at = hour / HoursBetweenWinds;
        long before = (long)Math.Floor(at);
        double part = at - before;
        double Gust(long step)
        {
            double chance = Chance(place, step);
            return chance * chance;
        }
        return Gust(before) * (1 - part) + Gust(before + 1) * part;
    }

    /// <summary>A solar field, by the sun's glow and by cloud, which is guessed from the year's rain.</summary>
    public static double Solar(double glow, double rainfallMm) => Math.Max(0, Math.Min(1, glow)) * (1 - 0.45 * Math.Min(1, Math.Max(0, rainfallMm) / 2500));

    /// <summary>Whether heat comes up at a place: about one in so many, by the place's own number, the same in every game on that planet.</summary>
    public static bool Hot(int place, int world, int oneIn) => oneIn > 0 && Chance(unchecked(place * 31 + world), 977) < 1.0 / oneIn;

    /// <summary>What is left of a place's output when nobody has seen to it for so long: all of it at first, then less and less, down to a share that goes on by itself.</summary>
    public static double Sound(double daysUntended, double graceDays, double daysToLeast, double least)
    {
        if (daysUntended <= graceDays || daysToLeast <= graceDays) return 1;
        double worn = Math.Min(1, (daysUntended - graceDays) / (daysToLeast - graceDays));
        return 1 - worn * (1 - Math.Max(0, Math.Min(1, least)));
    }

    /// <summary>A number from 0 to 1 that is always the same for the same two.</summary>
    static double Chance(int one, long other)
    {
        unchecked
        {
            ulong x = (ulong)(uint)one * 0x9E3779B97F4A7C15UL + (ulong)other * 0xD1B54A32D192ED03UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (x >> 11) / (double)(1UL << 53);
        }
    }
}

/// <summary>What else becomes of a line that lies across the country (Framework 0.457.0; RP7 and RP9). Game-free.</summary>
public static class PowerLineLifeRule
{
    /// <summary>The chance that a live wire on the ground sets the country alight: none below so many degrees, the most at so many, and less where it rains much.</summary>
    public static double FireChance(double hottestC, double rainfallMm, double noneBelowC, double mostAtC, double most)
    {
        if (hottestC <= noneBelowC || mostAtC <= noneBelowC) return 0;
        double hot = Math.Min(1, (hottestC - noneBelowC) / (mostAtC - noneBelowC));
        return Math.Max(0, Math.Min(1, most)) * hot * Math.Max(0.15, 1 - Math.Max(0, rainfallMm) / 2500);
    }

    /// <summary>
    /// Which places are joined by standing wire: the number of each place's net, the same for all that are joined. Power need not flow: a signal goes along a dead wire too.
    /// </summary>
    public static Dictionary<T, int> Nets<T>(IEnumerable<(T A, T B)> wires) where T : notnull
    {
        var beside = new Dictionary<T, List<T>>();
        List<T> At(T place)
        {
            if (!beside.TryGetValue(place, out List<T>? list)) beside[place] = list = new List<T>();
            return list;
        }
        foreach ((T a, T b) in wires)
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
