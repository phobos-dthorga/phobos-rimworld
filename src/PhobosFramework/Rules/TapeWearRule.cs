using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a recording wears with playing and freshens with rest, game-free (Framework 0.466.0; docs/development/radio-care-mail.md, CL21; the radio station's BR30: tapes go stale and never
/// break). Wear belongs to the recording, so every copy of it shares it. Every figure is authored.
/// </summary>
public static class TapeWearRule
{
    /// <summary>How much staler one playing makes a recording, the days in which half of that is gone again, and the least a recording is ever worth.</summary>
    public const float StalePerPlay = 0.25f, HalfLifeDays = 10f, LeastWorth = 0.2f;

    /// <summary>How stale it is now, from how stale it was when last played. A clock set back counts as no rest.</summary>
    public static float StaleNow(float staleThen, float daysSince) =>
        staleThen <= 0f ? 0f : Math.Min(1f, staleThen) * (float)Math.Pow(0.5, Math.Max(0f, daysSince) / HalfLifeDays);

    /// <summary>How stale it is just after a playing.</summary>
    public static float AfterPlay(float staleNow) => Math.Min(1f, Math.Max(0f, staleNow) + StalePerPlay);

    /// <summary>What a playing is worth now, as a share of what a fresh one is: 1 for fresh, never under <see cref="LeastWorth"/>.</summary>
    public static float Worth(float staleNow) => Math.Max(LeastWorth, 1f - Math.Clamp(staleNow, 0f, 1f));
}
