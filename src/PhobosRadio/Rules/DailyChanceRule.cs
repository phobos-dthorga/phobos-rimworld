using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A chance spread over days, game-free (Framework 0.515.0; docs/development/radio-mail-answers.md, MA21): the chance each day must have so that something
/// with <c>total</c> odds of happening over <c>days</c> days, rolled once a day, happens with those odds in all. 1 - (1 - total)^(1 / days).
/// </summary>
public static class DailyChanceRule
{
    /// <summary>The day's chance, 0 to 1; 0 where the odds or the days are none, 1 where the odds are certain.</summary>
    public static float Daily(float total, int days)
    {
        if (total <= 0f || days <= 0) return 0f;
        if (total >= 1f) return 1f;
        return (float)(1 - Math.Pow(1 - total, 1.0 / days));
    }
}
