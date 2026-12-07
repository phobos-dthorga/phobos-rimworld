using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Friends drowned out by our jamming (Radio 0.312.0; docs/development/radio-mail-answers.md, MA28), game-free: how likely the colony's best talker is to make a town bear
/// the noise, and which place in the band nearest the town's own is clear of it. Every figure is the agent's [A], for the owner to revise; persuasion is a gameplay
/// simplification, not a model of people.
/// </summary>
public static class JammedFriendsRule
{
    /// <summary>The chance at social level nought, what each level adds, what an ally adds, and the least and most it can be [A].</summary>
    public const double BaseChance = 0.10, PerLevel = 0.04, AllyBonus = 0.15, LeastChance = 0.10, MostChance = 0.90;

    /// <summary>How likely the explanation is to be accepted, from the talker's social level (0 to 20) and whether the faction is an ally.</summary>
    public static double Chance(int socialLevel, bool ally) =>
        Math.Clamp(BaseChance + PerLevel * Math.Clamp(socialLevel, 0, 20) + (ally ? AllyBonus : 0.0), LeastChance, MostChance);

    /// <summary>
    /// The place on the band nearest <paramref name="from"/> (0 to <paramref name="count"/> - 1) where <paramref name="clear"/> holds, the lower first when two are as near;
    /// -1 where none is. The town's own place is never offered: it is the one drowned.
    /// </summary>
    public static int NearestClear(int from, int count, Func<int, bool> clear)
    {
        for (int step = 1; step < count; step++)
        {
            if (from - step >= 0 && clear(from - step)) return from - step;
            if (from + step < count && clear(from + step)) return from + step;
        }
        return -1;
    }
}
