using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a delayed link feels to someone aiming or landing by hand through it (signal delay LT3; docs/development/signal-delay.md, "How the delay is
/// felt"). Operators under delay move, then wait to see the result (Sheridan and Ferrell, 1963), so delay mostly makes the work take longer, with a
/// little lost against a moving target. Game-free; its four figures are the caller's (the radio keeps them in its rules Def, all authored).
/// <list type="bullet">
/// <item>Up to <c>felt</c> seconds there and back: nothing changes.</item>
/// <item>From <c>felt</c> to <c>handOver</c>: aiming and landing take longer, rising evenly to <c>slowest</c> times as long; accuracy against a moving
/// target falls evenly to <c>worst</c>; a still target loses nothing.</item>
/// <item>Past <c>handOver</c>: too slow to work by hand; the curve holds its end figures, and a flight computer takes over where there is one (LT4).</item>
/// </list>
/// </summary>
public static class HandsOnDelayRule
{
    /// <summary>How far along the curve a round trip lies, 0 (not felt) to 1 (its end). A round trip that is not a number counts as none.</summary>
    public static double Along(double roundTripSeconds, double feltSeconds, double handOverSeconds)
    {
        if (double.IsNaN(roundTripSeconds) || roundTripSeconds <= feltSeconds) return 0;
        if (handOverSeconds <= feltSeconds) return 1;
        return Math.Min(1, (roundTripSeconds - feltSeconds) / (handOverSeconds - feltSeconds));
    }

    /// <summary>How many times as long aiming and landing take: 1, rising to <paramref name="slowest"/> at the curve's end (never below 1).</summary>
    public static double AimTime(double roundTripSeconds, double feltSeconds, double handOverSeconds, double slowest) =>
        1 + (Math.Max(1, slowest) - 1) * Along(roundTripSeconds, feltSeconds, handOverSeconds);

    /// <summary>The pace of aiming, the inverse of <see cref="AimTime"/>: 1 as now, 0.5 when it takes twice as long.</summary>
    public static double AimPace(double roundTripSeconds, double feltSeconds, double handOverSeconds, double slowest) =>
        1 / AimTime(roundTripSeconds, feltSeconds, handOverSeconds, slowest);

    /// <summary>What accuracy against a moving target is multiplied by: 1, falling to <paramref name="worst"/> at the curve's end.</summary>
    public static double MovingAim(double roundTripSeconds, double feltSeconds, double handOverSeconds, double worst) =>
        1 - (1 - Math.Clamp(worst, 0, 1)) * Along(roundTripSeconds, feltSeconds, handOverSeconds);

    /// <summary>Whether the round trip is past the curve's end: too slow to fly or aim by hand (LT4).</summary>
    public static bool TooSlowByHand(double roundTripSeconds, double handOverSeconds) => roundTripSeconds > handOverSeconds;

    /// <summary>
    /// A coarse picture's aim and delay's together (the record's cap, kept by the owner's card of 14 Dec 2026): their product, but never below
    /// <paramref name="floor"/>, the picture's own worst; a picture already below the floor keeps what it had, and delay takes nothing more from it.
    /// </summary>
    public static double Together(double pictureAim, double delayAim, double floor) =>
        Math.Max(Math.Min(pictureAim, floor), pictureAim * delayAim);
}
