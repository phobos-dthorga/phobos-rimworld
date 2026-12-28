using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One kind of material a crew runs short of: how many all its work wants, how many the next piece of it wants, how many there are to fetch, and what one weighs.</summary>
public readonly record struct FetchNeed(int Wanted, int Least, int There, double KilogramsEach);

/// <summary>
/// What one vehicle brings a crew that ran short of materials (Framework 0.896.0; docs/development/world-lines.md, WL20). Game-free. It takes the same share of every kind, so nothing arrives that
/// is of no use for want of the rest, and never less than the next piece of the work takes.
/// </summary>
public static class FetchRule
{
    /// <summary>How many of each to bring, or null where the next piece cannot be had whole: too few of something there, or no room for it.</summary>
    public static int[]? Load(IReadOnlyList<FetchNeed> needs, double roomKilograms)
    {
        if (needs.Count == 0 || needs.All(static need => need.Least <= 0) || needs.Any(static need => need.There < need.Least)) return null;
        double least = needs.Sum(static need => Math.Max(0, need.Least) * need.KilogramsEach);
        if (least > roomKilograms) return null;
        int[] most = needs.Select(static need => Math.Max(Math.Max(0, need.Least), Math.Min(need.Wanted, need.There))).ToArray();
        double more = needs.Select((need, i) => (most[i] - Math.Max(0, need.Least)) * need.KilogramsEach).Sum();
        double share = more <= 0 ? 1 : Math.Min(1, (roomKilograms - least) / more);
        return needs.Select((need, i) => Math.Max(0, need.Least) + (int)Math.Floor((most[i] - Math.Max(0, need.Least)) * share)).ToArray();
    }
}
