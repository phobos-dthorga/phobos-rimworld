using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How fast a shallow pan of water dries by the weather it lies in (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, HM141): by the sun on it and the air's heat, and not
/// at all in rain, snow or frost. The weather is the map's own, never dice. Every figure is authored, set so that a hot clear noon is one. Game-free.
/// </summary>
public static class SunDryingRule
{
    /// <summary>The heat at which a clear noon counts as one, and the most a hotter day gives.</summary>
    public const double FullCelsius = 30, Most = 1.5;

    /// <summary>The share of its best day it dries at now: the sky's light 0 to 1, the share of it with no roof over it, °C, and rain or snow as the game rates them.</summary>
    public static double Share(double light, double open, double celsius, double rain, double snow)
    {
        if (celsius <= 0 || light <= 0 || open <= 0 || rain > 0.01 || snow > 0.01) return 0;
        return Math.Clamp(light, 0, 1) * Math.Clamp(open, 0, 1) * Math.Min(Most, celsius / FullCelsius);
    }
}
