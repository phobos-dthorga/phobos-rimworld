using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much steel a furnace gets out of a steel thing, game-free (docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM301 and HM302). It gives a
/// quarter more than the smelter would, and never more than nine tenths of the steel that is in the thing, so that nothing can be made and melted for gain. A
/// slag chunk gives what the smelter gets from it and no more: that is nearly all its weight already. Shares authored.
/// </summary>
public static class ScrapRule
{
    /// <summary>What the game's smelter gives back of what a thing was made of.</summary>
    public const double SmelterShare = 0.25;
    /// <summary>What a furnace gives against the smelter, and the most it gives of the steel in a thing.</summary>
    public const double Better = 1.25, MostShare = 0.9;
    /// <summary>Kilograms of one of the game's steel.</summary>
    public const double KilogramsPerSteel = 0.5;

    /// <param name="inIt">The steel in it, as the game counts steel.</param>
    /// <param name="smelter">What the smelter would give for it.</param>
    public static double Steel(double inIt, double smelter) => Math.Clamp(smelter * Better, 0, Math.Max(0, inIt) * MostShare);

    /// <summary>Kilograms of steel from one thing.</summary>
    public static double Kilograms(double inIt, double smelter) => Steel(inIt, smelter) * KilogramsPerSteel;

    /// <summary>The steel in a thing by the share of it left: a battered one gives less.</summary>
    public static double Left(double steel, double health) => steel * Math.Clamp(health, 0, 1);
}
