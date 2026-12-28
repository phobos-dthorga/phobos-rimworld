using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where a submunitions warhead's small blasts fall (Framework 0.751.0; docs/development/strategic-submarine-tubes.md, TB9c), by a fixed pattern
/// and never by dice (the shared rule "Honest data, not dice"): a sunflower spiral, each bomblet a golden angle round from the last and further
/// out by the square root of its share, so they cover the ring evenly with none on top of another. Game-free.
/// </summary>
public static class WarheadRule
{
    /// <summary>The golden angle, in radians: about 137.5 degrees.</summary>
    public static readonly double GoldenAngle = Math.PI * (3.0 - Math.Sqrt(5.0));

    /// <summary>Each of <paramref name="count"/> bomblets' offset from the aim point, in cells (x, z), within <paramref name="radius"/>.</summary>
    public static IEnumerable<(double X, double Z)> Spread(int count, double radius)
    {
        if (count <= 0 || radius <= 0) yield break;
        for (int i = 0; i < count; i++)
        {
            double r = radius * Math.Sqrt((i + 0.5) / count);
            double angle = i * GoldenAngle;
            yield return (r * Math.Cos(angle), r * Math.Sin(angle));
        }
    }
}
