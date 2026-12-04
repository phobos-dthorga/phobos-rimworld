using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How far towns' radios differ from one another (a setting).</summary>
public enum TownMixing
{
    /// <summary>Every town of a faction has the same, as before Radio 0.199.0.</summary>
    Alike,
    Mixed,
    /// <summary>The same odds, each made smaller, so more towns lack something.</summary>
    VeryMixed,
}

/// <summary>
/// One thing a town may have on the air, as the rule weighs it: the town's own roll for it (0 to 1, the same whenever it is asked for), the chance, whether it carries further than the ground around (VHF and up, which is also what a
/// satellite or a fast modem needs), whether it needs one that does, and whether it is only a receiver.
/// </summary>
public readonly record struct TownPartOdds(double Roll, double Chance, bool Near, bool NeedsNear, bool ReceiveOnly);

/// <summary>
/// What a town has on the air (Radio 0.199.0; docs/development/living-region.md, LR1): each part by its own chance against the town's own roll for it, so the same town always gives the same,
/// and a part added later changes none of the others. Game-free.
/// </summary>
public static class TownMixRule
{
    /// <summary>What a chance is multiplied by where towns are very mixed [A].</summary>
    public const double VeryMixedFactor = 0.7;

    /// <summary>A part's chance with what its land, its neighbours and its beliefs add, never below 0 or above 1.</summary>
    public static double Chance(double byPeople, double leans, TownMixing mixing) =>
        Math.Clamp((byPeople + leans) * (mixing == TownMixing.VeryMixed ? VeryMixedFactor : 1.0), 0.0, 1.0);

    /// <summary>Whether each part is there. A receiver only where the town can send on nothing; what needs a band that carries near only where there is one.</summary>
    public static bool[] Draw(IReadOnlyList<TownPartOdds> parts)
    {
        var has = new bool[parts.Count];
        bool sends = false, near = false;
        for (int i = 0; i < parts.Count; i++)
        {
            has[i] = parts[i].Roll < parts[i].Chance;
            if (!has[i] || parts[i].ReceiveOnly || parts[i].NeedsNear) continue;
            sends = true;
            near |= parts[i].Near;
        }
        for (int i = 0; i < parts.Count; i++)
            if (parts[i].ReceiveOnly ? sends : parts[i].NeedsNear && !near) has[i] = false;
        return has;
    }

    /// <summary>A share of a set's power or a mast's height, to the nearest quarter, so that a few kinds of set serve every town.</summary>
    public static double Step(double share) => Math.Max(0.25, Math.Round(share * 4.0) / 4.0);
}
