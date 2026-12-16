using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Time to spend on work that can wait, shared by everyone who draws on it (fault-read 16 Dec 2026, F1), game-free: it fills by a rate each tick up to a
/// most, and what is spent comes out of it, below nothing if a piece of work that could not wait ran long, so the work after waits its turn. The radio
/// net's maps draw on one of these, so the net costs at most its rate a second however many maps have radios, and never more than the most in one tick.
/// </summary>
public sealed class SpendingPool
{
    int lastTick = int.MinValue;

    /// <summary>What is left to spend, in milliseconds; below 0 while it is paying back an overspend.</summary>
    public double LeftMs { get; private set; }

    /// <summary>
    /// Fills it for the ticks since it was last filled, <paramref name="perSecondMs"/> over 60 ticks, up to <paramref name="mostMs"/>; a first fill, or
    /// one after the clock went back (a load), starts it full. Returns what is left.
    /// </summary>
    public double Fill(int tick, double perSecondMs, double mostMs)
    {
        mostMs = Math.Max(0.0, mostMs);
        if (lastTick == int.MinValue || tick < lastTick) LeftMs = mostMs;
        else if (tick > lastTick) LeftMs = Math.Min(mostMs, LeftMs + (tick - lastTick) * Math.Max(0.0, perSecondMs) / 60.0);
        lastTick = tick;
        return LeftMs;
    }

    /// <summary>Takes what a piece of work cost out of it; it owes at most <paramref name="mostOwedMs"/>, so one long piece never stops the work for long.</summary>
    public void Spend(double ms, double mostOwedMs) => LeftMs = Math.Max(-Math.Max(0.0, mostOwedMs), LeftMs - Math.Max(0.0, ms));
}
