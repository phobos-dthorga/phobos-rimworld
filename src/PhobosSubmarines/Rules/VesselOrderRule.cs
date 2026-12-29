using System;
using System.Collections.Generic;

namespace Phobos.Submarines.Rules;

/// <summary>What a boat on order is doing now, the worst first.</summary>
public enum OrderStanding
{
    /// <summary>Her seller works on her.</summary>
    Working,
    /// <summary>A part of her price is due and was not there: work has stopped, and her seller waits.</summary>
    PaymentDue,
    /// <summary>Her seller and the buyer are enemies: work has stopped, and she is held.</summary>
    Held,
    /// <summary>Built and paid for: she lies at her seller's town for the buyer to take over.</summary>
    Ready,
}

/// <summary>
/// A vessel built to order in another faction's yard (D'thorga Submarines 0.43.0; docs/development/strategic-submarine-order.md, SO6 to SO13, slice sub-so-s2):
/// how long she takes, when each stage ends, the parts her price is paid in and what work each part lets go on, what goods may count toward it, when a wait
/// has run out, and what comes back when her yard is lost. Every time is in the same unit (the game's ticks), counted in work done, not days passed: a day
/// her seller did not work is not a day toward her. Game-free.
/// </summary>
public static class VesselOrderRule
{
    /// <summary>The days a new one takes: the yard's own, less the share a shipyard hall saves (SO7), in whole days and never less than one.</summary>
    public static int BuildDays(double days, double hallSaves)
    {
        double saves = double.IsNaN(hallSaves) ? 0 : Math.Min(0.9, Math.Max(0, hallSaves));
        return Math.Max(1, (int)Math.Round(Math.Max(0, days) * (1 - saves), MidpointRounding.AwayFromZero));
    }

    /// <summary>When each stage ends, in work done from her first hour (SO8): each stage its share of the whole by its work, and the last ends with her.</summary>
    public static long[] StageEnds(long buildTicks, IReadOnlyList<double> work)
    {
        var ends = new long[work.Count];
        double whole = 0;
        foreach (double each in work) whole += Math.Max(0, each);
        double done = 0;
        for (int i = 0; i < work.Count; i++)
        {
            done += Math.Max(0, work[i]);
            ends[i] = i == work.Count - 1 || whole <= 0 ? Math.Max(0, buildTicks) : (long)(Math.Max(0, buildTicks) * (done / whole));
        }
        return ends;
    }

    /// <summary>
    /// The parts her price is paid in (SO6): the first as she is ordered, then one at the end of each stage that has a share, in whole silver. The last part
    /// that is paid takes what rounding left, so the parts always add up to the price.
    /// </summary>
    /// <returns>One more figure than there are stages: the first is paid at signing, the rest at the end of each stage (0 where nothing is).</returns>
    public static int[] Parts(int price, double first, IReadOnlyList<double> atStageEnd)
    {
        var parts = new int[atStageEnd.Count + 1];
        int left = Math.Max(0, price), last = 0;
        parts[0] = Math.Min(left, (int)Math.Round(Math.Max(0, price) * Math.Max(0, first), MidpointRounding.AwayFromZero));
        left -= parts[0];
        for (int i = 0; i < atStageEnd.Count; i++)
        {
            if (atStageEnd[i] <= 0) continue;
            parts[i + 1] = Math.Min(left, (int)Math.Round(Math.Max(0, price) * atStageEnd[i], MidpointRounding.AwayFromZero));
            left -= parts[i + 1];
            last = i + 1;
        }
        parts[last] += left;
        return parts;
    }

    /// <summary>What must have been paid in all before work goes past the end of a stage (0 for the first).</summary>
    public static int DueBy(IReadOnlyList<int> parts, int stage)
    {
        int due = 0;
        for (int i = 0; i <= stage + 1 && i < parts.Count; i++) due += parts[i];
        return due;
    }

    /// <summary>The stage in work now (0 for the first), or the number of stages once she is built.</summary>
    public static int StageAt(IReadOnlyList<long> ends, long worked)
    {
        for (int i = 0; i < ends.Count; i++)
            if (worked < ends[i]) return i;
        return ends.Count;
    }

    /// <summary>The next part to pay: what of it is still lacking, and the work done at which it falls due. Null when everything is paid.</summary>
    public static (int Lacking, long At, int Stage)? NextPayment(IReadOnlyList<long> ends, IReadOnlyList<int> parts, int paid)
    {
        if (paid < parts[0]) return (parts[0] - paid, 0, -1);
        for (int i = 0; i < ends.Count; i++)
        {
            int due = DueBy(parts, i);
            if (paid < due) return (due - paid, ends[i], i);
        }
        return null;
    }

    /// <summary>How far work may go with what is paid: the end of the first stage whose part is not paid yet, or her end.</summary>
    public static long Gate(IReadOnlyList<long> ends, IReadOnlyList<int> parts, int paid) =>
        NextPayment(ends, parts, paid) is { } next ? next.At : ends.Count == 0 ? 0 : ends[ends.Count - 1];

    /// <summary>The work done after some more time: none while she is held, and never past what is paid for.</summary>
    public static long Advance(long worked, long elapsed, long gate, bool held) =>
        held || elapsed <= 0 ? worked : Math.Max(worked, Math.Min(gate, worked + elapsed));

    /// <summary>How she stands (SO10, SO12): held first, then a part due and not paid, then built and paid for, else in work.</summary>
    public static OrderStanding Standing(IReadOnlyList<long> ends, IReadOnlyList<int> parts, long worked, int paid, bool enemies)
    {
        if (enemies) return OrderStanding.Held;
        if (NextPayment(ends, parts, paid) is { } next) return worked >= next.At ? OrderStanding.PaymentDue : OrderStanding.Working;
        return ends.Count == 0 || worked >= ends[ends.Count - 1] ? OrderStanding.Ready : OrderStanding.Working;
    }

    /// <summary>
    /// How much more of her price goods may still pay (SO6): up to the share agreed of the whole price, less what goods paid already, and never more than is
    /// still owed.
    /// </summary>
    public static int GoodsRoom(int price, double goodsShare, int goodsPaid, int paid) =>
        Math.Max(0, Math.Min((int)Math.Floor(Math.Max(0, price) * Math.Min(1, Math.Max(0, goodsShare))) - Math.Max(0, goodsPaid), Math.Max(0, price) - Math.Max(0, paid)));

    /// <summary>What goods count for, for a worth offered: no more than there is room for.</summary>
    public static int GoodsCredit(double worth, int room) => double.IsNaN(worth) ? 0 : (int)Math.Max(0, Math.Min(room, Math.Floor(worth)));

    /// <summary>Whether a wait that began at <paramref name="since"/> (negative: none) has lasted its days.</summary>
    public static bool Over(long since, long now, double days, int ticksPerDay) => since >= 0 && days > 0 && now - since >= (long)(days * ticksPerDay);

    /// <summary>The whole days of a wait still left, never less than none.</summary>
    public static int DaysLeft(long since, long now, double days, int ticksPerDay) =>
        since < 0 ? (int)Math.Ceiling(days) : (int)Math.Max(0, Math.Ceiling((since + days * ticksPerDay - now) / ticksPerDay));

    /// <summary>
    /// What comes back when her yard's town is lost and her seller has no other on a sea (SO13): what the stages not yet begun would have cost, by their share
    /// of the work, and never more than was paid.
    /// </summary>
    public static int Refund(int price, IReadOnlyList<double> work, int stageInWork, int paid)
    {
        double whole = 0, notBegun = 0;
        for (int i = 0; i < work.Count; i++)
        {
            whole += Math.Max(0, work[i]);
            if (i > stageInWork) notBegun += Math.Max(0, work[i]);
        }
        if (whole <= 0) return 0;
        return Math.Max(0, Math.Min(Math.Max(0, paid), (int)Math.Round(Math.Max(0, price) * (notBegun / whole), MidpointRounding.AwayFromZero)));
    }
}
