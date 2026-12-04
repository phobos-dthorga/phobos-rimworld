using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What the player has chosen for one person, for one kind of writing that people take up by themselves. Saved by name.</summary>
public enum WritersChoice
{
    /// <summary>As the kind's switch in the settings says.</summary>
    Follow,
    /// <summary>Only to the colony's own people, at another home.</summary>
    OwnPeople,
    /// <summary>Never by themselves. The player may still send what they like.</summary>
    Never,
}

/// <summary>
/// Two people who write to each other, game-free (Framework 0.467.0; docs/development/radio-care-mail.md, CL6 to CL8): who is looked at each hour, how their trust grows, and whether another
/// two may begin.
/// </summary>
public static class CorrespondenceRule
{
    /// <summary>How many pairs are looked at each hour, however many there are: on a colony with many, each is looked at less often and nothing slows (authored).</summary>
    public const int EachLook = 4;

    /// <summary>
    /// The pairs to look at now, in turn from where the last look ended, each at most once.
    /// </summary>
    /// <param name="count">How many pairs there are.</param>
    /// <param name="next">Where the last look ended; moved on.</param>
    public static List<int> Turn(int count, ref int next, int most = EachLook)
    {
        var look = new List<int>();
        if (count <= 0)
        {
            next = 0;
            return look;
        }
        if (next < 0 || next >= count) next = 0;
        for (int i = 0; i < Math.Min(most, count); i++)
        {
            look.Add(next);
            next = (next + 1) % count;
        }
        return look;
    }

    /// <summary>The trust between two after something brought them closer, or drove them apart: 0 to 1.</summary>
    public static float Trust(float before, float by) => float.IsNaN(by) ? before : Math.Clamp(before + by, 0f, 1f);

    /// <summary>Which stage a trust is, by the least trust of each stage, in rising order: 0 for the first.</summary>
    public static int Stage(float trust, IReadOnlyList<float> from)
    {
        int stage = 0;
        for (int i = 0; i < from.Count; i++)
            if (trust >= from[i]) stage = i;
        return stage;
    }

    /// <summary>Whether one of the colony's people may write, or be written of, with nobody asking for it.</summary>
    /// <param name="on">The kind's own switch.</param>
    /// <param name="choice">What was chosen for this person.</param>
    /// <param name="outsider">It would go to somebody who is not the colony's.</param>
    public static bool MayByThemselves(bool on, WritersChoice choice, bool outsider) => on && choice != WritersChoice.Never && !(outsider && choice == WritersChoice.OwnPeople);

    /// <summary>
    /// How many there may be of something with so much writing going on (Framework 0.470.0): its own number times the share, and never fewer than one. 0 is no limit, and stays so.
    /// </summary>
    public static int Most(int most, float share) => most <= 0 ? 0 : Math.Max(1, (int)Math.Round(most * share, MidpointRounding.AwayFromZero));

    /// <summary>Whether another two may begin: not twice with the same one, and within the most for one person and for the colony. 0 is no limit.</summary>
    public static bool MayBegin(bool together, int own, int mostEach, int all, int mostAll) =>
        !together && (mostEach <= 0 || own < mostEach) && (mostAll <= 0 || all < mostAll);
}
