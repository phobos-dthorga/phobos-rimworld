using System;

namespace Phobos.Framework.Rules;

/// <summary>What is being done to a piece at the press.</summary>
public enum ForgingStep
{
    Heating,
    Pressing,
    HeatingAgain,
    Finishing,
}

/// <summary>
/// A forging's steps and how long it cools, game-free (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM313 and HM314). A press works
/// slowly, and the piece goes back to be heated between passes. It then cools covered, slowly, so that the hydrogen in the steel leaves it and no cracks open inside: a day
/// for a great piece, a night for a small one. Nothing fails. Figures authored.
/// </summary>
public static class ForgingRule
{
    /// <summary>The share of a job's work at which each step after the first begins.</summary>
    public const float PressFrom = 0.2f, AgainFrom = 0.5f, FinishFrom = 0.65f;
    /// <summary>Hours in the pit for any piece, and more for each kilogram pressed at once; and what the pit takes.</summary>
    public const float LeastHours = 6f, HoursPerKilogram = 0.12f, PitKilograms = 1000f;

    /// <summary>The step a job is at, by how much of its work is done.</summary>
    public static ForgingStep Step(float done) => done < PressFrom ? ForgingStep.Heating : done < AgainFrom ? ForgingStep.Pressing : done < FinishFrom ? ForgingStep.HeatingAgain : ForgingStep.Finishing;

    public static float CoolingHours(float kilograms) => LeastHours + HoursPerKilogram * Math.Max(0f, kilograms);

    /// <summary>Whether another piece may be begun: the pit is not yet full. The one begun always has room, so nothing hot is ever left out.</summary>
    public static bool RoomInPit(float held) => held < PitKilograms;
}
