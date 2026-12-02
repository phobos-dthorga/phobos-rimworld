using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Choosing some of a list by a seed and by weights (Framework 0.412.0): the same seed and the same weights always choose the same, on any machine, so a choice need
/// not be saved. Game-free, and it leaves the game's own dice alone.
/// </summary>
public static class SeededPickRule
{
    /// <summary>
    /// The places in the list of <paramref name="count"/> different things, in the order they were chosen. One with no weight is never chosen, so fewer come back
    /// when there are not enough.
    /// </summary>
    public static List<int> Weighted(int seed, IReadOnlyList<double> weights, int count)
    {
        var chosen = new List<int>();
        uint state = Mix((uint)seed + 0x9E3779B9u);
        while (chosen.Count < count)
        {
            double all = 0;
            for (int i = 0; i < weights.Count; i++)
                if (weights[i] > 0 && !chosen.Contains(i)) all += weights[i];
            if (all <= 0) break;
            state = Mix(state + 0x9E3779B9u);
            double left = state / 4294967296.0 * all;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0 || chosen.Contains(i)) continue;
                last = i;
                left -= weights[i];
                if (left < 0) break;
            }
            chosen.Add(last);
        }
        return chosen;
    }

    /// <summary>One of <paramref name="count"/> things alike, by two numbers: a place and a time, say.</summary>
    public static int One(int seed, int also, int count) => count <= 0 ? 0 : (int)(Mix(Mix((uint)seed) ^ ((uint)also * 0x9E3779B9u)) % (uint)count);

    /// <summary>A small hash of whole numbers (murmur3's finaliser), the same on every machine.</summary>
    static uint Mix(uint x)
    {
        x ^= x >> 16;
        x *= 0x85EBCA6Bu;
        x ^= x >> 13;
        x *= 0xC2B2AE35u;
        x ^= x >> 16;
        return x;
    }
}
