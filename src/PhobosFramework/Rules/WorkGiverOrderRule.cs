using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where a work giver of ours goes in a work type's order, game-free (Framework; the owner's card of 16 Dec 2026, study-giver-place: "At the bottom of each type").
/// The game sorts a type's givers by their <c>priorityInType</c>, highest first, and tries them in that order, so the bottom is one below the lowest given to the type.
/// </summary>
public static class WorkGiverOrderRule
{
    /// <summary>One below the lowest of <paramref name="priorities"/>, so a giver given it is tried after every other in the type; 0 when the type has none.</summary>
    public static int Bottom(IEnumerable<int> priorities)
    {
        bool any = false;
        int lowest = 0;
        foreach (int priority in priorities)
        {
            if (!any || priority < lowest) lowest = priority;
            any = true;
        }
        return any ? lowest - 1 : 0;
    }
}
