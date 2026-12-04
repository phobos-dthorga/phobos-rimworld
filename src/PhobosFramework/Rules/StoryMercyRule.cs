using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much of a chance of trouble the storyteller allows now, game-free (Framework 0.458.0; docs/development/faction-dispatches.md, FD23). For trouble that comes of the world and not from the
/// storyteller's own list, so that it does not pile on a colony that has just had its share.
/// </summary>
public static class StoryMercyRule
{
    /// <summary>The most a hard difficulty raises a chance, as a share of it (authored).</summary>
    public const double MostShare = 1.25;

    /// <param name="bigThreats">Whether the difficulty allows large threats at all.</param>
    /// <param name="threatScale">The difficulty's own scale of threats.</param>
    /// <param name="adaptation">The storyteller's factor for how the colony has fared: low after losses, above 1 after a long peace. A peace never raises the chance here.</param>
    /// <param name="adaptationEffect">How much of that factor the difficulty lets count, as it does for the size of a raid: 1 for all of it, 0 for none.</param>
    /// <param name="daysSince">Days since the last such trouble; infinity for none.</param>
    /// <param name="spacingDays">The storyteller's own least days between two threats; 0 for one that keeps none.</param>
    public static double Share(bool bigThreats, double threatScale, double adaptation, double adaptationEffect, double daysSince, double spacingDays) =>
        !bigThreats || daysSince < spacingDays ? 0.0 : Math.Min(MostShare, Math.Max(0.0, threatScale)) 
            * Math.Clamp(1.0 + (adaptation - 1.0) * Math.Clamp(adaptationEffect, 0.0, 1.0), 0.0, 1.0);

    /// <summary>The least days one cycle of threats keeps between two of them: what it says itself, or the quiet half of the cycle where it brings no more than one each time.</summary>
    public static double SpacingDays(double leastDays, double quietDays, double mostEachTime) => Math.Max(Math.Max(0.0, leastDays), mostEachTime <= 1.0 ? quietDays : 0.0);
}
