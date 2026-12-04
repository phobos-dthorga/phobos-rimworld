using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much of a chance of trouble the storyteller allows now, game-free (Framework 0.458.0; docs/development/faction-dispatches.md, FD23). For trouble that comes of the world and not from the
/// storyteller's own list, so that it does not pile on a colony that has just had its share.
/// </summary>
public static class StoryMercyRule
{
    /// <summary>The days between two such troubles where the storyteller says nothing of its own (authored).</summary>
    public const double UsualSpacingDays = 2.0;

    /// <summary>The most a hard difficulty raises a chance, as a share of it (authored).</summary>
    public const double MostShare = 1.25;

    /// <param name="bigThreats">Whether the difficulty allows large threats at all.</param>
    /// <param name="threatScale">The difficulty's own scale of threats.</param>
    /// <param name="adaptation">The storyteller's factor for how the colony has fared: low after losses, above 1 after a long peace. A peace never raises the chance here.</param>
    /// <param name="daysSince">Days since the last such trouble; infinity for none.</param>
    /// <param name="spacingDays">The storyteller's own least days between two threats.</param>
    public static double Share(bool bigThreats, double threatScale, double adaptation, double daysSince, double spacingDays) =>
        !bigThreats || daysSince < spacingDays ? 0.0 : Math.Min(MostShare, Math.Max(0.0, threatScale)) * Math.Clamp(adaptation, 0.0, 1.0);
}
