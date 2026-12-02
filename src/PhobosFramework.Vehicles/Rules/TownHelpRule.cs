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

    /// <summary>The townsfolk's pace with cargo, kg an hour, and the least time it takes, hours (the owner's card: "about a game hour per 1,000 kg, at
    /// least a quarter hour").</summary>
    public const float CargoKilogramsPerHour = 1000f;
    public const float LeastHours = 0.25f;

    /// <summary>The townsfolk's pump, kg an hour: quicker than carrying (the agent's figure).</summary>
    public const float PumpKilogramsPerHour = 10000f;

    /// <summary>A jump-start, hours, and a repair, hours (the agent's figures).</summary>
    public const float JumpStartHours = 0.25f;
    public const float RepairHours = 1f;

    /// <summary>The town mechanic's Construction skill (the agent's figure).</summary>
    public const int MechanicSkill = 10;

    public static float PumpHours(float kilograms) => Math.Max(LeastHours, Math.Max(0f, kilograms) / PumpKilogramsPerHour);

    /// <summary>Rounding the game's masses may bring, kg: never a reason to refuse.</summary>
    public const float Slack = 0.01f;

    public static float CargoHours(float kilograms) => Math.Max(LeastHours, Math.Max(0f, kilograms) / CargoKilogramsPerHour);

    /// <summary>Whether a vehicle with this much room, kg (below nothing when overloaded already), would be loaded past its capacity by what it gains
    /// and gives in one order; giving alone never is.</summary>
    public static bool Overloads(float room, float gains, float gives) => gains > 0f && gains - gives > room + Slack;

    /// <summary>How many of a stack go into this much room, kg; a thing that weighs nothing always fits.</summary>
    public static int Fits(float massEach, int count, float room) =>
        massEach <= 0f ? count : Math.Clamp((int)Math.Floor(room / massEach), 0, count);
}
