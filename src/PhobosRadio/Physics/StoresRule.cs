using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// What a home is short of, and how much to ask for (Radio 0.189.0; docs/development/radio-mail.md, ML18). From two counts some days apart and a floor for each thing. Game-free.
/// </summary>
public static class StoresRule
{
    /// <summary>What one person eats in a day, in nutrition: the game's own figure for an adult colonist (1.6).</summary>
    public const double NutritionADay = 1.6;

    /// <summary>Stores that would last fewer days than this at the rate they have been going are running low, and what is asked for is to last this long again [authored].</summary>
    public const double LowDays = 8, AskDays = 15;

    static readonly int[] Round = { 1, 2, 5 };

    public static double DaysOfFood(double nutrition, int people) => people <= 0 ? double.PositiveInfinity : nutrition / (people * NutritionADay);

    /// <summary>How many go in a day, from two counts; nought where there are as many as before or more, or no earlier count.</summary>
    public static double GoingADay(int have, int? before, double days) => before is { } then && days > 0 && then > have ? (then - have) / days : 0;

    /// <summary>Whether a thing runs low: below its floor, or gone within days at the rate it has been going. <paramref name="floor"/> nought: only by its rate.</summary>
    public static bool Low(int have, int floor, double goingADay) => have < floor || goingADay > 0 && have / goingADay < LowDays;

    /// <summary>How much to ask for: to twice the floor, or to last so many days at the rate it goes, whichever is more, as a round figure.</summary>
    public static int Ask(int have, int floor, double goingADay) => RoundUp((int)Math.Ceiling(Math.Max(floor * 2.0, goingADay * AskDays) - have));

    /// <summary>The next of 1, 2, 5, 10, 20, 50, 100 and so on; nought for nothing.</summary>
    public static int RoundUp(int amount)
    {
        if (amount <= 0) return 0;
        for (int ten = 1; ; ten *= 10)
            foreach (int step in Round)
                if (step * ten >= amount) return step * ten;
    }
}
