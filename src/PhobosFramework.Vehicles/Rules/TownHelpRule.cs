using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The figures of a friendly town's radio and its people's help (Framework 0.404.0; docs/development/town-help-by-radio.md, the owner's cards of
/// 3 Dec 2026). Game-free and tested.
/// </summary>
public static class TownHelpRule
{
    /// <summary>How long a call the player asks for is held, hours: a game day, as a run's trade stop waits (the agent's figure).</summary>
    public const float CallHours = 24f;

    /// <summary>How long the line is held after the last thing done over it, hours (the agent's figure).</summary>
    public const float LineIdleHours = 1f;

    /// <summary>How many of a stack go into this much room, kg; a thing that weighs nothing always fits.</summary>
    public static int Fits(float massEach, int count, float room) =>
        massEach <= 0f ? count : Math.Clamp((int)Math.Floor(room / massEach), 0, count);
}
