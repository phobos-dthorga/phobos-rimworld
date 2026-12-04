using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A small dice of our own (SplitMix64), so what a world's sky holds never changes with the .NET it runs on (Radio 0.185.0 for the galaxy; shared since 0.193.0). Game-free.
/// <para>Its answers must never change: every world already begun would find a different sky.</para>
/// </summary>
public struct SkyDice
{
    ulong state;

    /// <summary>The galaxy's own dice are <paramref name="part"/> 0; each other thing in the sky has a part of its own, so one more of one never moves another.</summary>
    public SkyDice(int seed, int part = 0) => state = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + 0x1420405751UL + (ulong)part * 0xD1B54A32D192ED03UL);

    public double Between(double least, double most)
    {
        unchecked
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ z >> 27) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return least + (most - least) * ((z >> 11) / (double)(1UL << 53));
        }
    }

    /// <summary>A whole number from 0 up to, and not, <paramref name="count"/>.</summary>
    public int Below(int count) => Math.Min(count - 1, (int)Between(0, count));

    /// <summary>One of a bell: mean 0, spread 1, never past 4.</summary>
    public double Bell()
    {
        double far = Math.Sqrt(-2 * Math.Log(Math.Max(1e-9, Between(0, 1)))) * Math.Cos(Between(0, 2 * Math.PI));
        return Math.Clamp(far, -4, 4);
    }

    /// <summary>A number for a name, the same on every machine (FNV-1a), so a thing a Def names keeps its dice however many others there are.</summary>
    public static int Of(string name)
    {
        uint hash = 2166136261;
        foreach (char letter in name) hash = unchecked((hash ^ letter) * 16777619);
        return unchecked((int)(hash & 0x7FFFFFFF));
    }
}
