using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>One straight pass over an area, in tiles from its middle: X along the pass, Y across it, from the near side (below 0) to the far.</summary>
public readonly record struct SurveyLane(double FromX, double ToX, double Y);

/// <summary>
/// How an aircraft flies back and forth over a round area so that everything in it comes within sight (Framework 0.1059.0; PR10 in docs/development/world/prospecting.md). Game-free, with
/// tests. The near passes come first, so an aircraft with fuel for only some of them surveys the near part whole.
/// </summary>
public static class SurveyLaneRule
{
    const int Steps = 4;

    /// <summary>The passes over an area reaching <paramref name="radius"/> tiles out, for a crew that sees <paramref name="look"/> tiles to either side.</summary>
    public static List<SurveyLane> Lanes(int radius, int look)
    {
        double across = 2 * radius + 1;
        int count = (int)Math.Ceiling(across / (2 * look + 1));
        var lanes = new List<SurveyLane>(count);
        for (int i = 0; i < count; i++)
        {
            double y = -across / 2.0 + (i + 0.5) * across / count;
            // It flies on until the last of its own part of the area has come in sight: the less far, the nearer that lies to its track.
            double half = 0.5;
            for (int step = -Steps; step <= Steps; step++)
            {
                double beside = step * across / count / 2.0 / Steps, at = y + beside;
                double end = Math.Sqrt(Math.Max(0.0, (double)radius * radius - at * at)), sees = Math.Sqrt(Math.Max(0.0, (double)look * look - beside * beside));
                half = Math.Max(half, end - sees);
            }
            lanes.Add(i % 2 == 0 ? new SurveyLane(-half, half, y) : new SurveyLane(half, -half, y));
        }
        return lanes;
    }

    /// <summary>
    /// How many of the passes can be flown, by what each adds to the way: <paramref name="ends"/> gives the tiles flown from setting out to the end of each pass, and
    /// <paramref name="homes"/> the tiles from there home. The most whose whole way there is fuel for.
    /// </summary>
    public static int Fits(IReadOnlyList<double> ends, IReadOnlyList<double> homes, Func<double, bool> enough)
    {
        for (int count = ends.Count; count > 0; count--)
            if (enough(ends[count - 1] + homes[count - 1])) return count;
        return 0;
    }
}
