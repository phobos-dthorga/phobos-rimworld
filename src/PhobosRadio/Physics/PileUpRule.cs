using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Getting through a DX expedition's pile-up (Radio 0.117.0; docs/development/radio-contests-and-expeditions.md, the owner's card of 1 Dec
/// 2026: "a pile-up, so getting through needs margin to spare and an operator's patience"). Every figure authored [A]. Game-free, so it is
/// tested.
/// </summary>
public static class PileUpRule
{
    /// <summary>The margin a caller needs over the expedition's noise to stand out from the other callers, in dB.</summary>
    public const double NeedOverCallersDb = 6;
    /// <summary>A try's chance at Social 0, what each level adds, and the most it can be.</summary>
    public const double BaseChance = 0.08, ChancePerLevel = 0.02, MostChance = 0.4;

    /// <summary>One try's chance of being picked out of the pile-up, for an operator of this Social level, when the signal stands out.</summary>
    public static double ChancePerTry(int socialLevel) => Math.Min(MostChance, BaseChance + ChancePerLevel * Math.Max(0, socialLevel));

    /// <summary>Whether a try can get through at all: the link's margin over what the mode needs, against the callers.</summary>
    public static bool StandsOut(double marginDb) => marginDb >= NeedOverCallersDb;

    /// <summary>The chance of getting through within <paramref name="tries"/> tries, each with the same chance (for the record and the menu).</summary>
    public static double WithinTries(int socialLevel, int tries) => 1 - Math.Pow(1 - ChancePerTry(socialLevel), Math.Max(0, tries));
}
