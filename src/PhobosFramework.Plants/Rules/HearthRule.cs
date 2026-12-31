using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A blast furnace's hearth that must not go cold with its charge in it (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM210 to HM213): when
/// its iron counts as running, when it has set, and how long that is off at the rate it cools now. Every figure is authored.
/// </summary>
public static class HearthRule
{
    /// <summary>The heat at which its iron runs, and the one below which it has set solid, °C.</summary>
    public const double RunsAbove = 1250, SetsBelow = 1100;

    /// <summary>The kilograms of iron and slag it may go cold with and come to no harm: a skin on the brick, and no block.</summary>
    public const double Harmless = 15;

    /// <summary>The hours left at which it is said, and said again.</summary>
    public const double FirstWord = 24, LastWord = 6;

    /// <summary>The share of the newest look in the cooling reckoned with, so one look's swing says nothing, for looks of <see cref="LookHours"/>.</summary>
    const double Newest = 0.1, LookHours = 0.1;
    /// <summary>Slower than this, °C an hour, it is not cooling at all.</summary>
    const double Still = 0.5;

    /// <summary>The degrees an hour it cools, smoothed over about its last hour; below nothing while it warms.</summary>
    public static double Cooling(double before, double wasCelsius, double celsius, double hours)
    {
        if (hours <= 0) return before;
        double share = 1 - Math.Pow(1 - Newest, hours / LookHours);
        return before + ((wasCelsius - celsius) / hours - before) * share;
    }

    /// <summary>The hours until it sets at this rate; endless while it is not cooling.</summary>
    public static double HoursLeft(double celsius, double cooling) =>
        cooling < Still ? double.PositiveInfinity : Math.Max(0, (celsius - SetsBelow) / cooling);

    public static bool Sets(double celsius) => celsius < SetsBelow;

    /// <summary>Whether it holds enough to be a block once it sets.</summary>
    public static bool Charged(double kilograms) => kilograms > Harmless;

    /// <summary>How much has been said now, 0 to 2, from what was said before: forgotten once it has a day and more again.</summary>
    public static int Said(int before, double hoursLeft) =>
        hoursLeft <= LastWord ? 2 : hoursLeft <= FirstWord ? Math.Max(1, before) : 0;

    /// <summary>The whole pigs in so many kilograms of iron.</summary>
    public static int Pigs(double kilograms, double each) => each <= 0 ? 0 : (int)Math.Floor(kilograms / each + 1e-6);
}
