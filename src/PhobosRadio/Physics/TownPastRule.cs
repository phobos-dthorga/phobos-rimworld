using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// The sums behind a town's past (Radio 0.201.0; docs/development/living-region.md, LR31): how old it is, how much is remembered of the colony's own years, and which years
/// were bad ones for a whole part of the planet, so that neighbours remember the same storm. Every draw starts from numbers that never change. Game-free; every figure [A].
/// </summary>
public static class TownPastRule
{
    /// <summary>The most that is remembered of the years since the colony began.</summary>
    public const int MostSince = 5;

    /// <summary>The chance that a year was a hard one for a part of the planet.</summary>
    public const double HardYear = 0.14;

    /// <summary>The chance that a hard year of its part of the planet is one a town still speaks of.</summary>
    public const double Remembered = 0.7;

    /// <summary>The parts of the planet along each of its three ways: five make pieces of about 11 degrees.</summary>
    const int Pieces = 5;

    /// <summary>The years a town had stood when the colony began: more for a larger one, and twice as many for one from before machines.</summary>
    public static int Age(double roll, int size, bool old) => (int)(12 + roll * (30 + 35 * Math.Max(0, size))) * (old ? 2 : 1);

    /// <summary>How many things are remembered of so many whole years: two to five of eighteen, and nothing of the first.</summary>
    public static int Count(int years, double roll) =>
        years <= 0 ? 0 : Math.Min(Math.Min(years, MostSince), (int)(years / 7.0 + roll * 2.9 * Math.Min(1.0, years / 5.0)));

    /// <summary>So many different years of a stretch, both its ends with it, in order; fewer when it has fewer.</summary>
    public static List<int> Years(int seed, int from, int to, int count, ICollection<int>? taken = null)
    {
        var weights = new List<double>();
        for (int year = from; year <= to; year++) weights.Add(taken?.Contains(year) == true ? 0.0 : 1.0);
        List<int> years = SeededPickRule.Weighted(seed, weights, count);
        for (int i = 0; i < years.Count; i++) years[i] += from;
        years.Sort();
        return years;
    }

    /// <summary>The part of the planet a place is in, by the way it lies from the planet's middle (each of the three from -1 to 1).</summary>
    public static int Area(double x, double y, double z)
    {
        static int Piece(double along) => Math.Clamp((int)Math.Floor((along + 1.0) * Pieces), 0, 2 * Pieces - 1);
        return Piece(x) + 2 * Pieces * (Piece(y) + 2 * Pieces * Piece(z));
    }

    /// <summary>Whether a year was a hard one for a part of the planet, by that part's own number.</summary>
    public static bool Hard(int areaSeed, int year) => SeededPickRule.One(areaSeed, year, 10000) < HardYear * 10000;
}
