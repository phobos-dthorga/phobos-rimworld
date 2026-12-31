using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a works' smoke does to those who breathe it for long, game-free (docs/development/machines-and-chemistry/tall-things.md, HM500 to HM503). It is counted, never rolled:
/// so much haze for so long, less what a mask stops, against lungs that clear by themselves. Every figure is authored.
/// </summary>
public static class SmokeIllRule
{
    /// <summary>What a day in whole haze puts on the chest, where 1 leaves lasting harm.</summary>
    public const double ChestADay = 0.2;
    /// <summary>What a chest clears of itself in a day, smoke or no smoke. The condition's Def says the same figure.</summary>
    public const double ClearsADay = 0.02;
    /// <summary>From where it is a cough, and a bad one. The condition's stages say the same figures.</summary>
    public const double Cough = 0.3, BadCough = 0.6;
    /// <summary>From where the harm is lasting: asthma.</summary>
    public const double Lasting = 0.999;

    /// <summary>What some time in a haze adds, before the clearing. A haze nobody minds adds nothing.</summary>
    public static double Adds(double haze, double breathed, double days) =>
        haze < StackRule.Minded || days <= 0 ? 0 : Math.Min(1, haze) * Math.Clamp(breathed, 0, 1) * ChestADay * days;

    /// <summary>How many days of clean air until the cough is gone; 0 for no cough.</summary>
    public static double DaysToClear(double chest) => chest < Cough ? 0 : (chest - Cough) / ClearsADay;
}
