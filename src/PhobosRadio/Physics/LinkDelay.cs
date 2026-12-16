using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How long a signal takes over a link and a relay chain (Radio 0.461.0; docs/development/signal-delay.md, LT1), game-free. Light crosses each hop
/// at <see cref="EmeRule.SpeedOfLight"/>; a relay that rebuilds the signal digitally takes a whole frame in before sending it on, so it adds a frame's
/// time, and a relay that repeats as it hears (a satellite's transponder, a speech repeater) adds light time only. The sender's and the receiver's
/// own frame time is left out: it is the same on every link, a map's included, and is no part of what the chain adds [A].
/// <para>Cost: one sum a hop, at most <see cref="MostHops"/> hops; asked only where the delay is shown (the link sheets), never in the background.</para>
/// </summary>
public static class LinkDelay
{
    /// <summary>The most hops a chain's delay is worked out for (fault-read 16 Dec 2026, F14: the comments said four while the code allowed eight;
    /// eight stands, the code's figure).</summary>
    public const int MostHops = 8;

    /// <summary>The time light takes over <paramref name="metres"/>, in seconds; none over no distance, and infinite where no line stands.</summary>
    public static double LightSeconds(double metres) => metres > 0 ? metres / EmeRule.SpeedOfLight : 0.0;

    /// <summary>The time a frame of <paramref name="frameBytes"/> takes to send at <paramref name="bps"/>, in seconds; infinite on a link that carries nothing.</summary>
    public static double FrameSeconds(double frameBytes, double bps) =>
        frameBytes <= 0 ? 0.0 : bps > 0 ? frameBytes * 8.0 / bps : double.PositiveInfinity;

    /// <summary>
    /// A chain's delay. <paramref name="hopMetres"/> is each hop's length in order; <paramref name="rebuilds"/> says, for each relay between two hops
    /// (one fewer than the hops), whether it rebuilds the signal; <paramref name="frameSeconds"/> is a frame's time on the link that carries it.
    /// Null for no hops, or where a hop has no line to measure.
    /// </summary>
    public static ChainDelay? Of(ReadOnlySpan<double> hopMetres, ReadOnlySpan<bool> rebuilds, double frameSeconds)
    {
        if (hopMetres.Length == 0) return null;
        double oneWay = 0, largest = -1;
        int largestHop = -1;
        for (int i = 0; i < hopMetres.Length; i++)
        {
            if (double.IsNaN(hopMetres[i]) || double.IsInfinity(hopMetres[i])) return null;
            // A relay's frame is counted with the hop that brings it in, so the hop to a digital relay owns the wait there.
            bool atRelay = i < hopMetres.Length - 1 && i < rebuilds.Length && rebuilds[i];
            double hop = LightSeconds(hopMetres[i]) + (atRelay ? frameSeconds : 0.0);
            oneWay += hop;
            if (hop > largest) (largest, largestHop) = (hop, i);
        }
        // The way back crosses the same hops and relays, so it takes as long; the round trip is the two together.
        return new ChainDelay(oneWay, oneWay, largestHop, largest * 2.0);
    }

    /// <summary>One link with no relay: light time alone, both ways.</summary>
    public static ChainDelay Direct(double metres)
    {
        double oneWay = LightSeconds(metres);
        return new ChainDelay(oneWay, oneWay, 0, oneWay * 2.0);
    }
}

/// <summary>A chain's delay: each way, the round trip, and the hop that adds most to it, with its share of the round trip.</summary>
public readonly record struct ChainDelay(double ThereSeconds, double BackSeconds, int LargestHop, double LargestHopRoundTripSeconds)
{
    public double RoundTripSeconds => ThereSeconds + BackSeconds;
}
