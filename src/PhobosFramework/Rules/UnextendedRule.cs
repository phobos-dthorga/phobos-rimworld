using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which kinds have nothing built on them, game-free (Framework 0.455.1; first for <c>Patching.CompLookupLock</c>). A thing that has not got
/// such a kind itself cannot have one of its descendants either, so the search through everything it has can be skipped.
/// </summary>
public static class UnextendedRule
{
    /// <summary>
    /// The kinds that no other kind given is built on, however many steps away. <paramref name="baseOf"/> answers what a kind is built on
    /// directly, or null at the top; a kind in between that is not in <paramref name="kinds"/> is walked through.
    /// </summary>
    public static HashSet<T> Of<T>(IReadOnlyCollection<T> kinds, Func<T, T?> baseOf) where T : class
    {
        var left = new HashSet<T>(kinds);
        foreach (T kind in kinds)
        {
            for (T? above = baseOf(kind); above != null; above = baseOf(above)) left.Remove(above);
        }
        return left;
    }
}
