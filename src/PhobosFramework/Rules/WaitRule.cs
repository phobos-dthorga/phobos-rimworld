using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How far through a wait somebody is, game-free (Framework 0.447.1). What is left can grow while they wait (a radio line gets worse), so the
/// share is kept where it was until the wait has caught up: a bar that runs backwards reads as work being undone.
/// </summary>
public static class WaitRule
{
    /// <summary>The share done, 0 to 1, after <paramref name="waited"/> with <paramref name="left"/> still to go, never less than
    /// <paramref name="before"/>. Nothing left is all of it.</summary>
    public static double Share(double before, double waited, double left)
    {
        if (left <= 0) return 1;
        double share = Math.Max(0, waited) / (Math.Max(0, waited) + left);
        return Math.Min(1, Math.Max(before, share));
    }
}
