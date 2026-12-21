using System.Collections.Generic;
using Phobos.Framework.Space;

namespace Phobos.Framework.Rules;

/// <summary>What a mission does at a look (LC12a in docs/development/launch-control.md).</summary>
public enum MissionStep
{
    /// <summary>Its time has not come.</summary>
    Wait,
    /// <summary>Its time came with its order off: it waits for the same time the next day.</summary>
    PassBy,
    /// <summary>A pad is ready: it launches.</summary>
    Launch,
    /// <summary>Its time came and no pad is ready: its hold begins.</summary>
    BeginHold,
    /// <summary>Still held, within its limit.</summary>
    Hold,
    /// <summary>Its limit is past: it waits for the same time the next day.</summary>
    GiveUp,
    /// <summary>Held a whole day, with a limit as long: the next day's hold follows straight on.</summary>
    HoldAnotherDay,
}

/// <summary>A launch point as the match sees it: its number, whether it holds the mission's package, and whether its checks pass (asked only of one that holds it).</summary>
public readonly record struct PadView(int Number, PackageFit Fit, bool Ready);

/// <summary>What a mission's asking for its load comes to (LC11a).</summary>
public enum LoadStep
{
    /// <summary>A pad holds its package.</summary>
    Held,
    /// <summary>An empty pad already takes its kind, so one is on its way.</summary>
    Coming,
    /// <summary>The pad it asked was filled with something else of that kind (other parts): it asks no other.</summary>
    AskedAlready,
    /// <summary>This pad is to be asked.</summary>
    Ask,
    /// <summary>No pad is free to ask.</summary>
    NoneFree,
}

/// <summary>
/// A launch point as the asking sees it. <paramref name="TakesKind"/>: its chosen load is the mission's item. <paramref name="Free"/>: empty, taking any
/// load, and able to take this one. <paramref name="Spoken"/>: an earlier mission counts on it. <paramref name="Asked"/>: this mission asked it before.
/// </summary>
public readonly record struct PadLoadView(int Number, PackageFit Fit, bool TakesKind, bool Free, bool Spoken, bool Asked);

/// <summary>
/// When a planned mission goes, holds or gives up, which pad serves it, and which pad is asked for its load (LC10 to LC12 in
/// docs/development/launch-control.md). Game-free, and nothing is rolled.
/// </summary>
public static class MissionRule
{
    /// <summary>The hold limits the player may choose from, in hours (the owner's card lc-s2-limit-where).</summary>
    public static readonly IReadOnlyList<int> HoldLimits = new[] { 0, 2, 6, 12, 24 };

    /// <summary>The limit a new mission has, in hours (the owner's card lc-hold-retry).</summary>
    public const int DefaultHoldHours = 6;

    /// <summary>
    /// What a mission does now, and its time and the start of its hold after it (-1: not held). All times are in one unit, a day being
    /// <paramref name="day"/> of them. The limit runs from the mission's time; with none it gives up at once.
    /// </summary>
    public static (MissionStep Step, long Time, long HeldSince) Look(long now, long time, bool order, bool ready, long heldSince, long limit, long day)
    {
        if (now < time) return (MissionStep.Wait, time, -1);
        if (!order) return (MissionStep.PassBy, Next(now, time, day), -1);
        if (ready) return (MissionStep.Launch, time, heldSince);
        if (now - time >= limit)
        {
            if (limit < day) return (MissionStep.GiveUp, Next(now, time, day), -1);
            return (MissionStep.HoldAnotherDay, time + (now - time) / day * day, heldSince < 0 ? now : heldSince);
        }
        return heldSince < 0 ? (MissionStep.BeginHold, time, now) : (MissionStep.Hold, time, heldSince);
    }

    /// <summary>The same time of day, the first after now.</summary>
    static long Next(long now, long time, long day) => time + ((now - time) / day + 1) * day;

    /// <summary>The pad that serves a mission: the lowest-numbered that holds its package and is ready; -1 when none is.</summary>
    public static int Choose(IReadOnlyList<PadView> pads) => Lowest(pads.Count, i => pads[i].Fit == PackageFit.Fits && pads[i].Ready, i => pads[i].Number);

    /// <summary>The lowest-numbered pad that holds the package, ready or not: the one whose reason is worth saying; -1 when none does.</summary>
    public static int Holding(IReadOnlyList<PadView> pads) => Lowest(pads.Count, i => pads[i].Fit == PackageFit.Fits, i => pads[i].Number);

    /// <summary>
    /// Whether a mission's load is there, coming, or to be asked for, and at which pad (-1: none). It never asks a second pad while the one it asked holds
    /// something else of its kind, or every pad would fill with loads it cannot use; and never the same pad again once the player changed what it takes.
    /// </summary>
    public static (LoadStep Step, int Pad) Load(IReadOnlyList<PadLoadView> pads)
    {
        int at = Lowest(pads.Count, i => !pads[i].Spoken && pads[i].Fit == PackageFit.Fits, i => pads[i].Number);
        if (at >= 0) return (LoadStep.Held, at);
        at = Lowest(pads.Count, i => !pads[i].Spoken && pads[i].Fit == PackageFit.Empty && pads[i].TakesKind, i => pads[i].Number);
        if (at >= 0) return (LoadStep.Coming, at);
        at = Lowest(pads.Count, i => !pads[i].Spoken && pads[i].Asked && pads[i].TakesKind, i => pads[i].Number);
        if (at >= 0) return (LoadStep.AskedAlready, at);
        at = Lowest(pads.Count, i => !pads[i].Spoken && !pads[i].Asked && pads[i].Free, i => pads[i].Number);
        return at >= 0 ? (LoadStep.Ask, at) : (LoadStep.NoneFree, -1);
    }

    static int Lowest(int count, System.Func<int, bool> takes, System.Func<int, int> number)
    {
        int best = -1;
        for (int i = 0; i < count; i++)
            if (takes(i) && (best < 0 || number(i) < number(best))) best = i;
        return best;
    }
}
