using System;

namespace Phobos.Framework.Rules;

/// <summary>How a part was made.</summary>
public enum ForgeMark
{
    /// <summary>Cut and welded at a bench, as any part is.</summary>
    None,
    Forged,
    /// <summary>By a master's hand.</summary>
    Fine,
}

/// <summary>
/// What pressing a part from a billet is worth, game-free (docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM315 and HM318). The steel's grain
/// follows the shape instead of being cut across, so the part wears more slowly wherever it is fitted. Skill decides how good it is, never whether it works, and
/// nothing is rolled for. Figures authored.
/// </summary>
public static class ForgedRule
{
    /// <summary>A forged part wears a third slower, and a master's half as fast.</summary>
    public const float ForgedWear = 2f / 3f, FineWear = 0.5f;
    /// <summary>The Crafting skill from which a smith's forgings are fine.</summary>
    public const int FineSkill = 15;

    public static ForgeMark Of(int skill) => skill >= FineSkill ? ForgeMark.Fine : ForgeMark.Forged;

    /// <summary>What its wear is multiplied by.</summary>
    public static float Wear(ForgeMark mark) => mark switch
    {
        ForgeMark.Forged => ForgedWear,
        ForgeMark.Fine => FineWear,
        _ => 1f,
    };

    /// <summary>For something with several of the part: each wears by itself, so the whole wears by their mean. Those not counted here are ordinary.</summary>
    public static float Wear(int forged, int fine, int all)
    {
        if (all <= 0) return 1f;
        fine = Math.Clamp(fine, 0, all);
        forged = Math.Clamp(forged, 0, all - fine);
        return (forged * ForgedWear + fine * FineWear + (all - forged - fine)) / all;
    }
}
