using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// How close two places are by their letters (Framework 0.507.0; docs/development/radio-mail-answers.md, MA14 and MA15): a town and the colony, or two of the colony's homes.
/// A tie is a count of points, one for each exchange answered and more for a promise kept, read in stages; silence lets it fade a stage at a time. The fade is worked out when
/// the tie is read or added to, never by a tick. Game-free, with tests.
/// </summary>
public static class MailTieRule
{
    /// <summary>The points each stage begins at, the agent's starting figures [A]: known, familiar, trusted, close, about 4, 10, 20 and 35 answered exchanges.</summary>
    public static readonly IReadOnlyList<float> StartingStages = new[] { 4f, 10f, 20f, 35f };

    /// <summary>Days of silence that take a stage away [A].</summary>
    public const float DaysToFade = 60f;

    /// <summary>The stage a number of points stands at: nought below the first, up to the number of stages.</summary>
    public static int Stage(float points, IReadOnlyList<float> from)
    {
        int stage = 0;
        while (stage < from.Count && points >= from[stage]) stage++;
        return stage;
    }

    /// <summary>One stage lower: just under where the present stage begins. A tie at nought loses what it has.</summary>
    public static float Dropped(float points, IReadOnlyList<float> from)
    {
        int stage = Stage(points, from);
        return stage == 0 ? 0f : Math.Max(0f, from[stage - 1] - 0.5f);
    }

    /// <summary>The points after so many days of silence: a stage for each <see cref="DaysToFade"/>, worked out at once.</summary>
    public static float Faded(float points, double silentDays, IReadOnlyList<float> from, float daysToFade = DaysToFade)
    {
        if (daysToFade <= 0f || silentDays < daysToFade) return points;
        int stages = (int)Math.Min(from.Count + 1, Math.Floor(silentDays / daysToFade));
        for (int i = 0; i < stages && points > 0f; i++) points = Dropped(points, from);
        return points;
    }

    /// <summary>How much the answer time to a place is shortened at a stage: a fifth from the first stage on [A].</summary>
    public static float AnswerShare(int stage) => stage >= 1 ? 0.8f : 1f;
}
