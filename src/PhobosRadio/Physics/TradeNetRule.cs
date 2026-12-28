using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// What a settlement names on the trade net (Radio 0.571.1; test row 916's fault of 27 Dec 2026): its costliest stacks, with one that cannot be
/// read passed over. A stack can be any mod's, and asking its price or its name runs that mod's code. Game-free.
/// </summary>
public static class TradeNetRule
{
    /// <summary>
    /// The names of the <paramref name="most"/> stacks worth most, the costliest first and equals in the order given. A stack whose worth or name
    /// throws is told to <paramref name="unreadable"/>, and the next takes its place. A name is asked for only where it is needed.
    /// </summary>
    public static List<string> Costliest<T>(IEnumerable<T> stacks, int most, Func<T, float> worth, Func<T, string> name, Action<T, Exception> unreadable)
    {
        var names = new List<string>();
        if (most <= 0) return names;
        foreach ((T stack, float _) in ReadEachRule.Of(stacks, worth, unreadable).OrderByDescending(static each => each.Read))
        {
            try { names.Add(name(stack)); }
            catch (Exception fault) { unreadable(stack, fault); }
            if (names.Count >= most) break;
        }
        return names;
    }
}
