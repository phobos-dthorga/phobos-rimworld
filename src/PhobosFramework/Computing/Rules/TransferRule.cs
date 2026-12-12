using System;

namespace Phobos.Framework.Computing;

/// <summary>Where a transfer is: the bits already across, and the tick it is settled up to.</summary>
public record struct TransferState(double Done, double At);

/// <summary>
/// A transfer of so many bits at so many bits a tick (Framework 0.640.0; docs/development/computers-kit.md, CK17). Game-free. It keeps two
/// numbers, the bits across and the tick it was settled to, and is settled only when asked: nothing is worked out between looks.
/// <para>These are the sums the Radio's mail used for its direct legs since Radio 0.153.0 (radio-data-links.md, DL2), moved here so the mail
/// and the colony's own transfers (files coming from the radio station to a home's store) are worked out alike.</para>
/// </summary>
public static class TransferRule
{
    /// <summary>A tick in game seconds: an hour is 2,500 ticks. The Radio's data links' figure since Radio 0.144.0 (SkyFigures), kept here once.</summary>
    public const double SecondsPerTick = 3600.0 / 2500.0;

    /// <summary>
    /// Moves a transfer of <paramref name="size"/> bits on to the tick <paramref name="to"/>. Whether it is whole by then; when it is,
    /// <see cref="TransferState.At"/> is the tick it was whole, which may be before <paramref name="to"/>, for what comes after it to go on from.
    /// At no speed it does not move.
    /// </summary>
    public static bool Settle(ref TransferState state, double size, double to, double bitsPerTick)
    {
        if (bitsPerTick <= 0) return false;
        double needs = (size - state.Done) / bitsPerTick;
        if (needs > to - state.At)
        {
            state.Done += (to - state.At) * bitsPerTick;
            state.At = Math.Max(state.At, to);
            return false;
        }
        state.At += Math.Max(0, needs);
        state.Done = size;
        return true;
    }

    /// <summary>How many ticks what is left of it takes at so many bits a tick; none when nothing moves.</summary>
    public static double? TicksLeft(double size, double done, double bitsPerTick) => bitsPerTick > 0 ? Math.Max(0, size - done) / bitsPerTick : null;

    /// <summary>
    /// The speed of a transfer inside a home (CK17): the slowest of the disk it comes from, each hop of the network, and the disk it goes to, each
    /// in bits a second. A figure at or below nought is something that is not there, so the transfer does not move.
    /// </summary>
    public static double Slowest(params double[] bitsPerSecond)
    {
        if (bitsPerSecond.Length == 0) return 0;
        double slowest = double.MaxValue;
        foreach (double one in bitsPerSecond) slowest = Math.Min(slowest, one);
        return Math.Max(0, slowest);
    }

    /// <summary>Megabytes (1,000,000 bytes) a second as bits a second.</summary>
    public static double MegabytesPerSecond(double megabytes) => megabytes * 8e6;

    /// <summary>Megabits a second as bits a second.</summary>
    public static double MegabitsPerSecond(double megabits) => megabits * 1e6;
}
