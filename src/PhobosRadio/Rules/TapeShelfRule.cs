using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// How full a shelf looks, and how what is loose on it is packed when it is taken down, game-free (Framework 0.468.0; docs/development/radio-care-mail.md, CL13 and CL14).
/// </summary>
public static class TapeShelfRule
{
    /// <summary>The step of fullness a shelf shows: 0 only when it is empty, 1 from the first thing on it, and the last only once the last share of its places is begun.</summary>
    /// <param name="held">How many things stand on it.</param>
    /// <param name="places">How many it has room for.</param>
    /// <param name="steps">How many pictures there are beside the empty one.</param>
    public static int Step(int held, int places, int steps) => held <= 0 || places <= 0 || steps <= 0 ? 0 : Math.Min(steps, 1 + (int)((long)(Math.Min(held, places) - 1) * steps / places));

    /// <summary>
    /// How loose tapes are shared out among wallets: each person's together, in as few wallets as hold them, and those left over after that together in the last ones. Every tape is in
    /// exactly one, and none holds more than <paramref name="room"/>.
    /// </summary>
    /// <param name="listeners">Who each tape is for, in the order they stand.</param>
    /// <returns>For each wallet, the places of its tapes in that order.</returns>
    public static List<List<int>> Pack(IReadOnlyList<string> listeners, int room)
    {
        room = Math.Max(1, room);
        var each = new Dictionary<string, List<int>>();
        var order = new List<string>();
        for (int i = 0; i < listeners.Count; i++)
        {
            if (!each.TryGetValue(listeners[i], out List<int>? theirs))
            {
                each[listeners[i]] = theirs = new List<int>();
                order.Add(listeners[i]);
            }
            theirs.Add(i);
        }
        var wallets = new List<List<int>>();
        var rest = new List<int>();
        foreach (string who in order)
        {
            List<int> theirs = each[who];
            int at = 0;
            for (; theirs.Count - at >= room; at += room) wallets.Add(theirs.GetRange(at, room));
            rest.AddRange(theirs.GetRange(at, theirs.Count - at));
        }
        for (int at = 0; at < rest.Count; at += room) wallets.Add(rest.GetRange(at, Math.Min(room, rest.Count - at)));
        return wallets;
    }
}
