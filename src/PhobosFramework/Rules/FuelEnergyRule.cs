using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A burner that takes any fuel it knows by the fuel's energy, and burns by the share of its power that is used (Framework 0.722.0;
/// docs/development/walk-in-machines.md, WR17; the owner's card wi-generator-fuel of 15 Dec 2026: "any fuel our fuel model knows, by its
/// energy"). Game-free.
/// <para>A burner's tank is counted in units of one reference fuel (a litre of chemfuel for the generator hall); an item of another fuel
/// gives as many of those units as its energy is worth, so a weaker fuel fills less of the tank and burns away sooner.</para>
/// <para>An engine driving a generator burns fuel by its electrical load, not by what it could give: a diesel set idling burns about a
/// quarter to a third of its full-load fuel (general knowledge of diesel generator sets; the share each burner uses is its own, authored
/// figure). So a burner with its rate written at full load burns <see cref="BurnShare"/> of it.</para>
/// </summary>
public static class FuelEnergyRule
{
    /// <summary>The most units of the reference fuel one item may give (authored: ten times, far beyond any real fuel against another).</summary>
    public const double MaxUnitsPerItem = 10;

    /// <summary>How many units of the reference fuel one item gives: its energy over the reference's, 0 where either is unknown.</summary>
    public static double UnitsPerItem(double itemMegajoules, double referenceMegajoules)
    {
        if (!(itemMegajoules > 0) || !(referenceMegajoules > 0) || double.IsInfinity(itemMegajoules) || double.IsInfinity(referenceMegajoules)) return 0;
        return Math.Min(MaxUnitsPerItem, itemMegajoules / referenceMegajoules);
    }

    /// <summary>The share of its full-load rate a burner burns at this load (0 to 1): its idle share with nothing used, all of it at full
    /// load, straight between. Nothing when it gives no power at all.</summary>
    public static double BurnShare(double load, double idleShare, bool giving)
    {
        if (!giving) return 0;
        idleShare = Clamp01(idleShare);
        return idleShare + (1 - idleShare) * Clamp01(load);
    }

    /// <summary>Units burned over <paramref name="days"/> at a full-load rate of <paramref name="perDayAtFull"/> and this burn share.</summary>
    public static double Burned(double perDayAtFull, double days, double burnShare) =>
        perDayAtFull <= 0 || days <= 0 || burnShare <= 0 ? 0 : perDayAtFull * days * burnShare;

    static double Clamp01(double value) => double.IsNaN(value) ? 0 : value < 0 ? 0 : value > 1 ? 1 : value;
}
