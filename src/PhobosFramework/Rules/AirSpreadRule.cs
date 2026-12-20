using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Sickness in shared air, game-free (Framework 0.814.0; PE33 of docs/development/strategic-submarine-people.md; the owner's card
/// pe-air-spread, "Flu and plague"). Everyone aboard breathes one air. Each hour that someone aboard carries a disease that passes by breath,
/// everyone else who is not immune gains exposure hours, times their own chance of catching it (the game's DiseaseContractChanceFactor
/// stat); at <see cref="CatchAt"/> they catch it. Nothing is rolled: the same crew and the same hours give the same result. Which diseases
/// pass by breath is a list in data, never here. Every figure is the agent's [A], for the owner to revise.
/// </summary>
/// <remarks>
/// For the next game: hours, whether a carrier was aboard each of them, a person's own chance factor, and whether filters are fitted. Any
/// shared air will do: a boat, a sealed bunker, a station.
/// </remarks>
public static class AirSpreadRule
{
    /// <summary>Exposure hours at which a person catches the disease [A, authored]: a day in her air with a carrier.</summary>
    public const double CatchAt = 24;

    /// <summary>What a scrubber fitted with filters leaves of exposure [A]: half.</summary>
    public const double FilteredShare = 0.5;

    /// <summary>
    /// Exposure gained over these hours with a carrier aboard: the hours, times the person's chance factor (held to 0 or more), times what
    /// filters leave. A carrier gains none from their own disease, and an immune person none at all.
    /// </summary>
    public static double Gain(double hoursWithCarrier, double chanceFactor, bool filtered, bool immune, bool isCarrier)
    {
        if (immune || isCarrier || hoursWithCarrier <= 0) return 0;
        return hoursWithCarrier * Math.Max(0, chanceFactor) * (filtered ? FilteredShare : 1);
    }

    /// <summary>Whether exposure has reached the point of catching it.</summary>
    public static bool Caught(double exposureHours) => exposureHours >= CatchAt;

    /// <summary>Exposure as a share of the way to catching it, 0 to 1, for the person's own line.</summary>
    public static double Share(double exposureHours) => Math.Clamp(exposureHours / CatchAt, 0, 1);

    /// <summary>
    /// Hours more with a carrier aboard before this person catches it, at their factor and filters; infinite for anyone who cannot catch it.
    /// </summary>
    public static double HoursLeft(double exposureHours, double chanceFactor, bool filtered, bool immune)
    {
        double perHour = Gain(1, chanceFactor, filtered, immune, false);
        if (perHour <= 0) return double.PositiveInfinity;
        return Math.Max(0, CatchAt - exposureHours) / perHour;
    }
}
