using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Low vitamin D, game-free (Framework 0.838.0; PE36 of docs/development/strategic-submarine-people.md, slice sub-pe-s7; the owner's card
/// pe-vitamin-d, "Also a slow Vitamin D condition"). A severity from 0 to 1, worked once a day: a day with an hour of sun takes it down, a day
/// with a tablet holds it, a day with neither takes it up. Never lethal. The rates are the agent's [A], after a 76-day patrol on which crews lost
/// vitamin D and six days of sun made up for 49 without [S: Duplessis and others, 2005, abstract only].
/// </summary>
/// <remarks>For the next game: a severity, whether the day had sun, and whether a tablet was taken. Nothing here is RimWorld's.</remarks>
public static class VitaminDRule
{
    /// <summary>The rise a day with no sun and no tablet [A]: a full deficit in eight weeks.</summary>
    public const double RisePerDay = 1.0 / 56;
    /// <summary>The fall a day with an hour or more of sun [A]: about eight times as fast as the rise.</summary>
    public const double FallPerDay = 1.0 / 7;
    /// <summary>The hours under open sky in daylight that make a day of sun [A].</summary>
    public const int SunHoursADay = 1;
    /// <summary>From here the condition is low (rest falls 5% faster) [A].</summary>
    public const double LowFrom = 0.5;
    /// <summary>From here it is deficient (moving 5% slower) [A].</summary>
    public const double DeficientFrom = 0.8;

    /// <summary>The severity after one day: sun takes it down, a tablet holds it, neither takes it up; always within 0 and 1.</summary>
    public static double Day(double severity, int sunHours, bool tablet)
    {
        if (sunHours >= SunHoursADay) return Math.Clamp(severity - FallPerDay, 0, 1);
        if (tablet) return Math.Clamp(severity, 0, 1);
        return Math.Clamp(severity + RisePerDay, 0, 1);
    }

    /// <summary>
    /// The severity after <paramref name="days"/> held in a closed room, where there is no sun (a daylight panel gives light, not ultraviolet),
    /// <paramref name="tabletDays"/> of them with a tablet from its stores.
    /// </summary>
    public static double Held(double severity, double days, double tabletDays)
    {
        if (days <= 0) return Math.Clamp(severity, 0, 1);
        double without = Math.Max(0, days - Math.Max(0, tabletDays));
        return Math.Clamp(severity + without * RisePerDay, 0, 1);
    }

    /// <summary>The tablets a person needs for <paramref name="days"/> held: one a day, a part day counting as a day.</summary>
    public static int TabletsFor(double days) => days <= 0 ? 0 : (int)Math.Ceiling(days - 1e-9);
}
