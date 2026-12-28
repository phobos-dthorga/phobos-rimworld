using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A tie as it stood at a past moment (MA62): whether it had begun, how much of its letters had passed by then (0 to 1), and whether it had gone quiet.</summary>
public readonly record struct TieReplay(bool Shown, float Share, bool Faded);

/// <summary>
/// Playing a tie's seasons back (Framework 0.511.0; docs/development/radio-mail-answers.md, MA62): how a tie stood at a moment, from when its letters passed. A tie begins with its
/// first letter, grows with the share of its letters that had passed, and is quiet once no letter has passed for <c>fadeTicks</c>. **An approximation, labelled as such**: a tie's
/// points are not kept over time, so its past closeness is the share of its letters, not its points then. Game-free, with tests.
/// </summary>
public static class TieReplayRule
{
    /// <summary>The tie at <paramref name="at"/>. <paramref name="times"/>: when each of its letters passed, oldest first.</summary>
    public static TieReplay At(IReadOnlyList<long> times, long at, long fadeTicks)
    {
        int upTo = Passed(times, at);
        if (upTo == 0) return default;
        bool faded = fadeTicks > 0 && at - times[upTo - 1] > fadeTicks;
        return new TieReplay(true, upTo / (float)times.Count, faded);
    }

    /// <summary>How many of <paramref name="times"/> (oldest first) are at or before <paramref name="at"/>.</summary>
    public static int Passed(IReadOnlyList<long> times, long at)
    {
        int low = 0, high = times.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (times[middle] <= at) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    /// <summary>The moments to stop at, a <paramref name="step"/> apart from <paramref name="first"/>, the last always <paramref name="now"/>. At least one.</summary>
    public static List<long> Steps(long first, long now, long step)
    {
        if (step <= 0) throw new ArgumentOutOfRangeException(nameof(step));
        var steps = new List<long>();
        for (long at = first; at < now; at += step) steps.Add(at);
        steps.Add(Math.Max(first, now));
        return steps;
    }
}
