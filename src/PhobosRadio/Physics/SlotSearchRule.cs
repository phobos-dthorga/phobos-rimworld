using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Which geostationary slot to offer where the one tried never sees the place wanted (Radio 0.542.1). Such a satellite keeps its place in the sky, so
/// no launch time helps, only another slot. Game-free, with tests. Cost: one look for each step either way within the reach (24 at 5 degrees and 60).
/// </summary>
public static class SlotSearchRule
{
    /// <summary>
    /// The slot nearest <paramref name="from"/>, in whole steps from it either way and no farther than <paramref name="reach"/> from the launch
    /// point's longitude, that <paramref name="sees"/> the place; of two as near, the one closer to the launch point. Null when none does.
    /// </summary>
    public static float? Nearest(float from, float step, float reach, Func<float, bool> sees)
    {
        if (step <= 0f) return null;
        for (float away = step; away <= Math.Abs(from) + reach; away += step)
        {
            float inward = from > 0f ? from - away : from + away, outward = from > 0f ? from + away : from - away;
            if (Math.Abs(inward) <= reach && sees(inward)) return inward;
            if (Math.Abs(outward) <= reach && sees(outward)) return outward;
        }
        return null;
    }
}
