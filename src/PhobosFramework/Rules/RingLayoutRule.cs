using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where things stand round a ring (Framework 0.509.0; docs/development/radio-mail-answers.md, MA60 and MA66): in the order given, from the top and clockwise, with a gap between
/// one group and the next so that groups read apart. Game-free, with tests; the kit's ring draws by it.
/// </summary>
public static class RingLayoutRule
{
    /// <summary>
    /// The angle of each item, in radians from the top, clockwise. <paramref name="groups"/> holds each item's group, items of a group together; between groups is a gap of
    /// <paramref name="gap"/> places. One group, or none, has no gap.
    /// </summary>
    public static double[] Angles(IReadOnlyList<int> groups, double gap = 1.0)
    {
        int count = groups.Count;
        var angles = new double[count];
        if (count == 0) return angles;
        int changes = 0;
        for (int i = 1; i < count; i++)
            if (groups[i] != groups[i - 1]) changes++;
        // The last group meets the first round the ring: one more gap there, where there are two groups or more.
        int gaps = changes > 0 ? changes + (groups[count - 1] != groups[0] ? 1 : 0) : 0;
        double places = count + Math.Max(0.0, gap) * gaps, step = 2 * Math.PI / places, at = 0;
        for (int i = 0; i < count; i++)
        {
            if (i > 0 && groups[i] != groups[i - 1]) at += Math.Max(0.0, gap);
            angles[i] = at * step;
            at += 1;
        }
        return angles;
    }

    /// <summary>The middle of a group's angles, for its name; the angles run clockwise from <paramref name="first"/> to <paramref name="last"/>.</summary>
    public static double Middle(double first, double last) => (first + last) / 2;
}
