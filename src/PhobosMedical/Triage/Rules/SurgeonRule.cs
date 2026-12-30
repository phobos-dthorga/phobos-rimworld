using System.Collections.Generic;

namespace Phobos.Triage.Rules;

/// <summary>
/// How good a surgeon an operation asks for when nobody's life hangs on it (Medical 0.59.0). The game lets a bill ask for a Medicine
/// level and nothing finer, so the level is chosen to let the good ones in and keep the others out.
/// </summary>
public static class SurgeonRule
{
    /// <summary>
    /// The least level to ask for, or -1 when nobody reaches <paramref name="leastSuccess"/>. Above the best level of those who fall
    /// short wherever one of the good ones is above it (a skilled doctor with a ruined eye can fall short), else the best good one's own.
    /// With no floor at all, 0: the bill asks for nothing beyond the operation's own skill.
    /// </summary>
    public static int LeastLevel(IReadOnlyList<(int Level, float Success)> doctors, float leastSuccess)
    {
        if (leastSuccess <= 0f) return doctors.Count > 0 ? 0 : -1;
        int bestShort = -1, lowestAbove = -1, bestGood = -1;
        for (int i = 0; i < doctors.Count; i++)
        {
            (int level, float success) = doctors[i];
            if (success < leastSuccess && level > bestShort) bestShort = level;
            if (success >= leastSuccess && level > bestGood) bestGood = level;
        }
        for (int i = 0; i < doctors.Count; i++)
        {
            (int level, float success) = doctors[i];
            if (success >= leastSuccess && level > bestShort && (lowestAbove < 0 || level < lowestAbove)) lowestAbove = level;
        }
        return lowestAbove >= 0 ? lowestAbove : bestGood;
    }
}
