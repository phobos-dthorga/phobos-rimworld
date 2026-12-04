using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How kind the storyteller is to a colony that has been hurt, game-free (Framework 0.467.0; docs/development/radio-care-mail.md, CL26): the twin of <see cref="StoryMercyRule"/>. A kindness
/// has to be the storyteller's own: it is there only after real losses, only where they ease off after losses themselves, and never several in a row.
/// </summary>
public static class StoryKindnessRule
{
    /// <param name="untouched">The storyteller's factor for a colony that has neither lost nor prospered. A new game stands exactly here, and has earned nothing.</param>
    /// <param name="lowest">The factor they come down to after the worst losses.</param>
    /// <param name="now">The factor now.</param>
    /// <param name="adaptationEffect">How much of it the difficulty lets count: 1 for all, 0 for none.</param>
    /// <param name="daysSince">Days since the last kindness; infinity for none.</param>
    /// <param name="spacingDays">The storyteller's own least days between two threats, which a kindness keeps as well; 0 where nothing is known of them, and then there is none.</param>
    /// <returns>0 for none, 1 for all there is.</returns>
    public static double Share(double untouched, double lowest, double now, double adaptationEffect, double daysSince, double spacingDays)
    {
        if (spacingDays <= 0.0 || daysSince < spacingDays || untouched - lowest < 0.01) return 0.0;
        return Math.Clamp((untouched - now) / (untouched - lowest), 0.0, 1.0) * Math.Clamp(adaptationEffect, 0.0, 1.0);
    }
}
