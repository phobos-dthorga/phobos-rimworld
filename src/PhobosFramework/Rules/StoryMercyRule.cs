using System;
using System.Collections.Generic;
using System.Linq;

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

    /// <summary>How many gaps between large threats are kept, the newest, and how many it takes to know a storyteller by them (authored).</summary>
    public const int GapsKept = 12, GapsToKnow = 3;

    /// <summary>The days after which a storyteller who has never sent a large threat is taken for one who sends none (authored).</summary>
    public const double PeacefulDays = 60.0;

    /// <summary>
    /// The least days a storyteller leaves between two large threats: the shortest gap they have shown, once there are enough to go by, or what is written of them where that is shorter or all there is.
    /// 0 for one of whom nothing is known, as a kindness has to be theirs.
    /// </summary>
    /// <param name="written">What their own file says, or null where it says nothing that can be read.</param>
    /// <param name="gaps">The gaps they have left, in days.</param>
    public static double SpacingDays(double? written, IReadOnlyCollection<float> gaps)
    {
        double? shown = gaps.Count >= GapsToKnow ? gaps.Min() : null;
        return Math.Max(0.0, shown is { } seen && written is { } said ? Math.Min(seen, said) : shown ?? written ?? 0.0);
    }

    /// <summary>What one of the game's own cycles of threats says: its least days, or its quiet half where it brings no more than one each time. Null where it says nothing.</summary>
    public static double? CycleDays(double leastDays, double quietDays, double mostEachTime) =>
        Math.Max(leastDays, mostEachTime <= 1.0 ? quietDays : 0.0) is > 0.0 and var days ? days : null;

    /// <summary>Whether this is a storyteller who sends no large threats at all, as some do not.</summary>
    public static bool Peaceful(int largeThreats, double daysPassed) => largeThreats == 0 && daysPassed > PeacefulDays;
}
