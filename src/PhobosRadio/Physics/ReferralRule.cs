using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A referral the other way (Radio 0.322.0; docs/development/radio-mail-answers.md, MA49), game-free: whether a town's doctor would write to ours, and how likely their
/// patient is to live on our advice. Every figure is the agent's [A], for the owner to revise; the patient is a gameplay simplification, not a model of medicine.
/// </summary>
public static class ReferralRule
{
    /// <summary>The chance with no skill on either side, what each of our doctor's levels adds, what each of theirs adds (they carry it out), and the bounds [A].</summary>
    public const double BaseChance = 0.30, PerOurLevel = 0.03, PerTheirLevel = 0.01, LeastChance = 0.30, MostChance = 0.95;

    /// <summary>How far our doctor must know more than theirs before they write [A].</summary>
    public const int LevelsAhead = 3;

    /// <summary>Whether a town whose doctor is at <paramref name="theirLevel"/> would ask ours, at <paramref name="ourLevel"/>: only where ours knows clearly more.</summary>
    public static bool Writes(int ourLevel, int theirLevel) => ourLevel >= theirLevel + LevelsAhead;

    /// <summary>How likely the patient is to live, from both doctors' levels (0 to 20 each).</summary>
    public static double Lives(int ourLevel, int theirLevel) =>
        Math.Clamp(BaseChance + PerOurLevel * Math.Clamp(ourLevel, 0, 20) + PerTheirLevel * Math.Clamp(theirLevel, 0, 20), LeastChance, MostChance);
}
