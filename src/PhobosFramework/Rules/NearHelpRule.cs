using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Whether someone far from a piece of urgent work leaves it to someone nearer (Framework 0.402.0; the owner's report of 2 Dec 2026,
/// colonists crossing the map to a patient with doctors standing beside them). Distances are straight lines, squared, as the game's own
/// nearest searches compare them. Game-free.
/// </summary>
public static class NearHelpRule
{
    /// <summary>Whether a helper is far enough away to ask about anyone nearer at all.</summary>
    public static bool Far(int ownDistanceSquared, float farCells) => ownDistanceSquared > farCells * farCells;

    /// <summary>
    /// Whether a far helper leaves it to the nearest other: only to one clearly nearer, at most <paramref name="closerShare"/> of the
    /// helper's own distance, so two people about as far away never wait on each other.
    /// </summary>
    public static bool Leaves(int ownDistanceSquared, int nearestDistanceSquared, float farCells, float closerShare) =>
        Far(ownDistanceSquared, farCells) && nearestDistanceSquared <= ownDistanceSquared * closerShare * closerShare;

    /// <summary>
    /// How long it may be left to someone nearer, in ticks: the usual wait, or <paramref name="shareOfLife"/> of the time the patient has
    /// left where that is shorter. <paramref name="ticksToDeath"/> is int.MaxValue for someone not dying of it.
    /// </summary>
    public static int Wait(int usualTicks, int ticksToDeath, float shareOfLife) =>
        ticksToDeath == int.MaxValue ? usualTicks : Math.Min(usualTicks, (int)(Math.Max(0, ticksToDeath) * shareOfLife));
}

/// <summary>
/// What has been left to someone nearer, and since when (Framework 0.402.0): once it has waited long enough, anyone may go, so nothing is
/// left for ever to a person who never comes. It is forgotten after it has not been asked about for a while. Never saved. Game-free.
/// </summary>
public sealed class LeftToNearer<TKey> where TKey : notnull
{
    sealed class Entry
    {
        public int since;
        public int lastAsked;
        public bool called;
    }

    readonly Dictionary<TKey, Entry> entries = new();
    readonly List<TKey> stale = new();

    public int Count => entries.Count;

    /// <summary>Asks whether it may still be left to someone nearer, starting the wait at the first asking.</summary>
    public bool StillWaits(TKey key, int now, int waitTicks, int forgetTicks)
    {
        if (!entries.TryGetValue(key, out Entry? entry) || now - entry.lastAsked > forgetTicks)
        {
            entry = new Entry { since = now };
            entries[key] = entry;
        }
        entry.lastAsked = now;
        return now - entry.since < waitTicks;
    }

    /// <summary>True the first time only, for each wait: the nearer person is called once, never over and over.</summary>
    public bool CallOnce(TKey key)
    {
        if (!entries.TryGetValue(key, out Entry? entry) || entry.called) return false;
        entry.called = true;
        return true;
    }

    /// <summary>Drops what has not been asked about for <paramref name="forgetTicks"/>.</summary>
    public void Prune(int now, int forgetTicks)
    {
        if (entries.Count == 0) return;
        stale.Clear();
        foreach (KeyValuePair<TKey, Entry> pair in entries)
        {
            if (now - pair.Value.lastAsked > forgetTicks) stale.Add(pair.Key);
        }
        foreach (TKey key in stale) entries.Remove(key);
    }
}
