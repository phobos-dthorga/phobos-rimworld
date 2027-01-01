using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What food is worth to something alive in a works (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC82): the kilograms of
/// protein, reckoned as lysine, that come of raw food or of a body. Flesh goes twice as far as grain or greens, because it is the protein the culture works on; how
/// rotten it is makes no difference to a culture that is after the protein and not the taste. Every figure is authored. Game-free.
/// </summary>
public static class FoodFeedRule
{
    /// <summary>The kilograms of protein one unit of the game's nutrition brings, from food that is not flesh and from flesh.</summary>
    public const double PerNutrition = 0.1, PerFleshNutrition = 0.2;
    /// <summary>The kilograms of protein in a kilogram of what is left of a body once its water, fat and bone are out: it is reckoned as the protein it mostly is.</summary>
    public const double PerLeavings = 0.2;

    /// <summary>The protein in so much nutrition of raw food.</summary>
    public static double OfFood(double nutrition, bool flesh) => Math.Max(0, nutrition) * (flesh ? PerFleshNutrition : PerNutrition);

    /// <summary>The protein in a body, by the kilograms of dry leavings it comes apart into (<see cref="BodyRule"/>).</summary>
    public static double OfBody(double leavings) => Math.Max(0, leavings) * PerLeavings;
}
