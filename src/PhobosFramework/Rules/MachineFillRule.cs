using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which of a machine's pictures shows how full of parts it is (Framework 0.633.0; the owner's comment on the server rack's picture,
/// 12 Dec 2026: "alternatives of this where it's at various capacities of being filled"). A machine drawn in <c>steps</c> pictures shows
/// none of its units empty, all of them full, and in between as many as its parts fill of its slots, rounded up so that a single part
/// always shows (an upgrade and the picture agree, both ways: a part fitted is never invisible, and an empty machine shows nothing).
/// </summary>
public static class MachineFillRule
{
    /// <summary>The picture to show, from 0 (empty) to <paramref name="steps"/> (every slot filled).</summary>
    public static int Step(int fitted, int slots, int steps)
    {
        if (steps <= 0 || slots <= 0 || fitted <= 0) return 0;
        if (fitted >= slots) return steps;
        int step = (int)Math.Ceiling((double)steps * fitted / slots - 1e-9);
        return Math.Max(1, Math.Min(steps, step));
    }
}
