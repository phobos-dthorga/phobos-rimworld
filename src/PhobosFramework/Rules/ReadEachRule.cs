using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Reading many things of which any may be broken (Framework 0.945.2; the trade net's fault of 27 Dec 2026), game-free: each is read by itself, so one that
/// throws costs only itself. A thing in a shop can be any mod's, and asking its price or its name runs that mod's code.
/// </summary>
public static class ReadEachRule
{
    /// <summary>
    /// What was read of each, in the order given. One whose reading throws is told to <paramref name="unreadable"/> and left out, and the next is read. The
    /// list itself is not guarded: where taking the next from <paramref name="all"/> throws, so does this.
    /// </summary>
    public static List<(T Each, TRead Read)> Of<T, TRead>(IEnumerable<T> all, Func<T, TRead> read, Action<T, Exception> unreadable)
    {
        var done = new List<(T Each, TRead Read)>();
        foreach (T each in all)
        {
            try { done.Add((each, read(each))); }
            catch (Exception fault) { unreadable(each, fault); }
        }
        return done;
    }
}
