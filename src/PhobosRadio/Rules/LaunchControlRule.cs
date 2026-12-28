using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums under launch control's board and timeline (Framework 0.847.0; LC20 and LC21 in docs/development/launch-control.md), game-free, with tests:
/// what a pad's lamp says while a mission is held on it, and how a day of passes, kept once, fills a longer stretch of the timeline.
/// </summary>
public static class LaunchControlRule
{
    /// <summary>
    /// What one check's lamp says (LC20): passed is good; failed is waiting (amber) while a mission is held on this pad and its limit still runs, as
    /// the hold may clear by itself; otherwise bad (red).
    /// </summary>
    public static LampState Lamp(bool passed, bool heldHere, bool limitRuns) =>
        passed ? LampState.Good : heldHere && limitRuns ? LampState.Waiting : LampState.Bad;

    /// <summary>Whether a held mission's limit still runs at <paramref name="now"/>: it was held at <paramref name="heldSince"/>, for at most
    /// <paramref name="limitTicks"/>. A mission not held (a negative start) or with no limit has none running.</summary>
    public static bool LimitRuns(long heldSince, long limitTicks, long now) => heldSince >= 0 && limitTicks > 0 && now < heldSince + limitTicks;

    /// <summary>
    /// The stretches a day of passes makes over a longer strip (LC21): each stretch of <paramref name="day"/>, kept from <paramref name="dayStart"/> for
    /// one day, comes again every <paramref name="dayTicks"/> after, as every lap the satellites keep divides a day. Into <paramref name="into"/>, cleared
    /// first, the copies that touch <paramref name="fromTick"/> to <paramref name="fromTick"/> + <paramref name="spanTicks"/>, cut to it.
    /// </summary>
    public static void Repeat(IReadOnlyList<(int From, int To)> day, int dayStart, int dayTicks, int fromTick, int spanTicks, List<(int From, int To)> into)
    {
        into.Clear();
        if (dayTicks <= 0 || spanTicks <= 0) return;
        long end = (long)fromTick + spanTicks;
        // The first copy that could touch the strip, and every one after until past its end.
        long first = (long)Math.Floor(((double)fromTick - dayStart - dayTicks) / dayTicks);
        for (long copy = Math.Max(first, -1); (long)dayStart + copy * dayTicks < end; copy++)
        {
            long shift = copy * dayTicks;
            foreach ((int From, int To) span in day)
            {
                long a = Math.Max((long)span.From + shift, fromTick), b = Math.Min((long)span.To + shift, end);
                if (b > a) into.Add(((int)a, (int)Math.Min(b, int.MaxValue)));
            }
        }
    }
}
