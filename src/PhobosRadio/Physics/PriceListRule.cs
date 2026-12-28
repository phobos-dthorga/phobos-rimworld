using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// The lines of a town's list of what it sells (Radio 0.191.0's own, taken out in 0.572.2 so one broken item costs only itself), game-free: the stacks of its
/// shop gathered by what they are, each with the least that is asked for it and how many there are.
/// </summary>
public static class PriceListRule
{
    /// <summary>
    /// At most <paramref name="most"/> lines, those worth the most first and equals in the shop's order. A stack that throws when asked what it is, its price
    /// or its number is told to <paramref name="unreadable"/> and left out; the other stacks of the same good still count.
    /// </summary>
    public static List<(TGood Good, float Price, int Count)> Sells<T, TGood>(IEnumerable<T> stacks, int most, Func<T, TGood> good, Func<T, float> asks, Func<T, int> count,
        Action<T, Exception> unreadable) where TGood : notnull =>
        ReadEachRule.Of(stacks, stack => (Good: good(stack), Asks: asks(stack), Count: count(stack)), unreadable)
            .GroupBy(static each => each.Read.Good)
            .Select(static of => (Good: of.Key, Price: of.Min(static each => each.Read.Asks), Count: of.Sum(static each => each.Read.Count)))
            .OrderByDescending(static line => line.Price * line.Count).Take(most).ToList();
}
