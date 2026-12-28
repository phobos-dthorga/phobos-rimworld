using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Filling a gun by hand (AR41; docs/development/aircraft-attack-runs.md): how much ammunition a gun still takes, and how many rounds what was
/// brought makes. A gun counts rounds; what is carried to it is counted in whole goods, so many (or such a part of one) to a round.
/// Game-free and tested.
/// </summary>
public static class GunLoadRule
{
    /// <summary>Small enough to be a rounding error, never a round.</summary>
    const double Hair = 1e-6;

    /// <summary>The whole goods that fit in a gun's empty places without waste: 0 while less than one is missing.</summary>
    public static int GoodsFor(int magazine, int loaded, double goodsPerRound) =>
        goodsPerRound <= 0 ? 0 : (int)Math.Floor(Math.Max(0, magazine - loaded) * goodsPerRound + Hair);

    /// <summary>
    /// What goods beside the gun make: the rounds that go in, never more than there is room for, and the goods they use. Goods too few for a
    /// round stay where they are.
    /// </summary>
    public static (int Rounds, int Used) Load(int magazine, int loaded, int goods, double goodsPerRound)
    {
        if (goodsPerRound <= 0 || goods <= 0) return (0, 0);
        int rounds = Math.Min(Math.Max(0, magazine - loaded), (int)Math.Floor(goods / goodsPerRound + Hair));
        return rounds <= 0 ? (0, 0) : (rounds, Math.Min(goods, (int)Math.Ceiling(rounds * goodsPerRound - Hair)));
    }

    /// <summary>The least worth a walk: a share of a full gun's goods, never less than one.</summary>
    public static int LeastWalk(int magazine, double goodsPerRound, double share) =>
        Math.Max(1, (int)Math.Ceiling(GoodsFor(magazine, 0, goodsPerRound) * share - Hair));
}
