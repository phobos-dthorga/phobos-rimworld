using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// A look at a short list of people who have something waiting for them, game-free (Framework 0.466.0; docs/development/radio-care-mail.md, "What it costs"): who is in a state now, and
/// who the player has not been told of since they came into it. Only those on the list are ever asked about, so a colony with nothing waiting is never looked at.
/// </summary>
public sealed class WatchRule<T> where T : notnull
{
    readonly HashSet<T> told = new();

    public void Clear() => told.Clear();

    /// <summary>Goes over the list once. Whoever has newly come into the state is told of once; whoever has left it may be told of again.</summary>
    /// <returns>How many were asked about: never more than are on the list.</returns>
    public int Look(IEnumerable<T> waiting, Func<T, bool> inState, Action<T> tell)
    {
        int asked = 0;
        foreach (T one in waiting)
        {
            asked++;
            if (!inState(one)) told.Remove(one);
            else if (told.Add(one)) tell(one);
        }
        return asked;
    }
}
