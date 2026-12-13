using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much moves through a plant's link to another mod's network in one look (Framework 0.670.0; fractional-distillation.md, FD4): no more than the link's
/// rate allows for the hours gone, the far side has, and the near side has room for. Pure, so it is tested without the game.
/// </summary>
public static class PlantLinkRule
{
    /// <summary>Less than this many units is not worth a move: it waits for the next look.</summary>
    public const double Least = 0.01;

    /// <summary>The units to move: the rate's share of the hours, capped by what the giving side has and the taking side has room for.</summary>
    public static double Units(double unitsPerHour, double hours, double has, double room)
    {
        if (unitsPerHour <= 0 || hours <= 0 || double.IsNaN(has) || double.IsNaN(room)) return 0;
        double units = Math.Min(unitsPerHour * hours, Math.Min(Math.Max(0, has), Math.Max(0, room)));
        return units < Least ? 0 : units;
    }
}
