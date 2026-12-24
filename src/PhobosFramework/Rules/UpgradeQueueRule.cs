using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a job in an upgrade queue waits for. Saved nowhere: worked out when looked at.</summary>
public enum UpgradeWait
{
    /// <summary>Nothing: it can be done now.</summary>
    None,
    /// <summary>Its materials are not to be had here.</summary>
    Materials,
    /// <summary>Nobody here has the skill.</summary>
    Builder,
    /// <summary>Its research is not done.</summary>
    Research,
    /// <summary>The upgrade it builds on is not fitted.</summary>
    NeedsFirst,
    /// <summary>One that fills its place is fitted.</summary>
    InPlaceOf,
    /// <summary>To be taken off, but another fitted upgrade builds on it.</summary>
    Needed,
    /// <summary>Another thing holds it back; its host says what.</summary>
    Other,
    /// <summary>There is nothing left to do: it is fitted, or off, already.</summary>
    Done,
}

/// <summary>Why an upgrade cannot join a queue at all.</summary>
public enum UpgradeQueueRefusal
{
    None,
    /// <summary>It is fitted, or not there to take off.</summary>
    Done,
    /// <summary>It is in the queue already.</summary>
    Queued,
    /// <summary>A rival is fitted, and is not in the queue to come off.</summary>
    RivalFitted,
    /// <summary>A rival is in the queue to be fitted.</summary>
    RivalQueued,
    /// <summary>Another fitted upgrade builds on it, and is not in the queue to come off.</summary>
    Needed,
}

/// <summary>
/// The order upgrades are done in, game-free (D'thorga Framework 0.884.0; docs/development/upgrade-queues.md, UQ2 to UQ7; the owner's card of
/// 24 Dec 2026: "Go past it"): the first job that can be done, when a job under way gives way to another, and what may join a queue. Buildings,
/// items and vehicles all keep to it.
/// </summary>
public static class UpgradeQueueRule
{
    /// <summary>How long a job under way may lack its materials or a builder before another takes its turn: most of a day (the owner's card
    /// uq-patience, 24 Dec 2026; one hour before Framework 0.890.0), taken as 18 hours of 2,500 ticks [authored].</summary>
    public const int PatienceTicks = 18 * 2500;

    /// <summary>Whether a job may be taken up while it waits for this: goods and people come and go, so it then stands ready for them.</summary>
    public static bool MayStand(UpgradeWait wait) => wait is UpgradeWait.Materials or UpgradeWait.Builder;

    /// <summary>
    /// The place in the list of the job to take up: the first that waits for nothing, else the first short only of materials or a builder;
    /// -1 when none can be.
    /// </summary>
    public static int Next(IReadOnlyList<UpgradeWait> waits)
    {
        int standing = -1;
        for (int i = 0; i < waits.Count; i++)
        {
            if (waits[i] == UpgradeWait.None) return i;
            if (standing < 0 && MayStand(waits[i])) standing = i;
        }
        return standing;
    }

    /// <summary>
    /// Whether the job under way gives way: it has been stuck for the whole of <see cref="PatienceTicks"/>, and another could be done now. A job
    /// that waits for nothing never does.
    /// </summary>
    public static bool GivesWay(UpgradeWait underWay, int stuckTicks, bool anotherReady) =>
        underWay != UpgradeWait.None && anotherReady && stuckTicks >= PatienceTicks;

    /// <summary>Whether fitting an upgrade may join the queue. One still to be researched, or that builds on another, may: it waits its turn.</summary>
    public static UpgradeQueueRefusal CanQueueFitting(bool fitted, bool queued, bool rivalFitted, bool rivalComingOff, bool rivalQueued)
    {
        if (fitted) return UpgradeQueueRefusal.Done;
        if (queued) return UpgradeQueueRefusal.Queued;
        if (rivalQueued) return UpgradeQueueRefusal.RivalQueued;
        if (rivalFitted && !rivalComingOff) return UpgradeQueueRefusal.RivalFitted;
        return UpgradeQueueRefusal.None;
    }

    /// <summary>Whether taking an upgrade off may join the queue.</summary>
    public static UpgradeQueueRefusal CanQueueRemoval(bool fitted, bool queued, bool needed, bool needingComingOff)
    {
        if (!fitted) return UpgradeQueueRefusal.Done;
        if (queued) return UpgradeQueueRefusal.Queued;
        if (needed && !needingComingOff) return UpgradeQueueRefusal.Needed;
        return UpgradeQueueRefusal.None;
    }

    /// <summary>Moves one job earlier (a step below nothing) or later, as far as the list goes. Returns whether anything moved.</summary>
    public static bool Move<T>(List<T> jobs, int from, int step)
    {
        if (from < 0 || from >= jobs.Count) return false;
        int to = Math.Clamp(from + step, 0, jobs.Count - 1);
        if (to == from) return false;
        T job = jobs[from];
        jobs.RemoveAt(from);
        jobs.Insert(to, job);
        return true;
    }

    /// <summary>What is short of a list of goods, given how many of each are to be had.</summary>
    public static List<(T what, int count)> Short<T>(IEnumerable<(T what, int count)> wanted, Func<T, int> toBeHad)
    {
        var missing = new List<(T, int)>();
        foreach ((T what, int count) in wanted)
        {
            int left = count - toBeHad(what);
            if (left > 0) missing.Add((what, left));
        }
        return missing;
    }
}
