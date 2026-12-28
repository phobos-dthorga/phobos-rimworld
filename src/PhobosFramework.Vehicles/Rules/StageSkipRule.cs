using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Whether a reading went past its warning in one step (Framework 0.705.0, game-free): it left a stage and entered another with a
/// warning stage between them, so no look ever found it in the warning. A fire that wrecks a battery, or a start that draws a weak one
/// down at once, does this; a slow run-down passes through the warning. The seen-in-play note says so, so the test list's order check
/// (a warning before the refusal) does not read a sudden drop as a missing warning (row 69: the Bang Bus's fire and the Osprey's
/// start, 8 and 12 Dec 2026).
/// </summary>
public static class StageSkipRule
{
    /// <summary>
    /// Whether a warning stage lies strictly between the stage left and the stage entered. <paramref name="warning"/> says, stage by
    /// stage in the quantity's order, whether each is a warning; an index outside the list (no stage) answers false, as nothing is known
    /// of where the reading stood.
    /// </summary>
    public static bool SkippedWarning(IReadOnlyList<bool> warning, int left, int entered)
    {
        if (left < 0 || entered < 0 || left >= warning.Count || entered >= warning.Count) return false;
        int low = left < entered ? left : entered;
        int high = left < entered ? entered : left;
        for (int i = low + 1; i < high; i++)
        {
            if (warning[i]) return true;
        }
        return false;
    }
}
