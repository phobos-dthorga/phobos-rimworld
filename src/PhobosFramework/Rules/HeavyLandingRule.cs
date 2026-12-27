using System;

namespace Phobos.Framework.Rules;

/// <summary>What the player chose for an aircraft coming home too heavy to land straight down.</summary>
public enum HeavyAnswer
{
    /// <summary>Nothing chosen: it lands rolling where a strip is clear, and else circles.</summary>
    None,
    /// <summary>Onto a strip, rolling.</summary>
    Roll,
    /// <summary>It circles until it has burnt enough fuel, then lands straight down.</summary>
    Burn,
    /// <summary>It circles and lets fuel go until it is light enough, then lands straight down.</summary>
    Dump,
    /// <summary>It lets go of what hangs outside, and is then light enough to land straight down.</summary>
    DropStores,
}

/// <summary>
/// An aircraft too heavy to hover onto its landing spot, and what each way out of it costs (D'thorga Framework; docs/development/vehicle-f35b.md,
/// JT13): fuel to be rid of, how long burning or dumping it takes, and whether there is that much to spare. It adds no figure of its own: the
/// weight over the hover's limit is <see cref="OverKilograms"/> of the hover margin, and the rates are the aircraft's. Game-free.
/// </summary>
/// <param name="OverKg">How far over the most it could hover at it would be, kilograms; 0 or less when it could hover.</param>
/// <param name="KgPerUnit">What a unit of its fuel weighs, kilograms.</param>
/// <param name="Aboard">The fuel it will have aboard there.</param>
/// <param name="Keep">The fuel it must keep to land with.</param>
/// <param name="BurnPerSecond">Fuel it burns circling, each second at normal speed.</param>
/// <param name="DumpPerSecond">Fuel it can let go each second at normal speed; 0 for one that cannot.</param>
public readonly record struct HeavyLanding(double OverKg, double KgPerUnit, double Aboard, double Keep, double BurnPerSecond, double DumpPerSecond)
{
    /// <summary>The hover margin asked for once it has lightened: a hundredth in hand, so the next change of the air does not undo it (authored).</summary>
    public const double MarginInHand = 1.01;

    public bool TooHeavy => OverKg > 0;

    /// <summary>The fuel that must go for it to be light enough; not a number where its fuel weighs nothing.</summary>
    public double UnitsOver => OverKg <= 0 ? 0 : KgPerUnit > 0 ? OverKg / KgPerUnit : double.NaN;

    /// <summary>The fuel it could be rid of and still land.</summary>
    public double UnitsToSpare => Math.Max(0, Aboard - Math.Max(0, Keep));

    /// <summary>Whether being rid of fuel is enough by itself.</summary>
    public bool FuelIsEnough => UnitsOver <= UnitsToSpare;

    /// <summary>Whether it can let fuel go at all.</summary>
    public bool Dumps => DumpPerSecond > 0;

    /// <summary>Seconds of circling, at normal speed, until it has burnt what must go; not a number where it burns none.</summary>
    public double BurnSeconds => BurnPerSecond > 0 ? UnitsOver / BurnPerSecond : double.NaN;

    /// <summary>Seconds of circling, at normal speed, until it has let go and burnt what must go.</summary>
    public double DumpSeconds => Dumps ? UnitsOver / (DumpPerSecond + Math.Max(0, BurnPerSecond)) : double.NaN;

    /// <summary>What would still have to come out of it with all its spare fuel gone, kilograms.</summary>
    public double StillOverKg => Math.Max(0, OverKg - UnitsToSpare * Math.Max(0, KgPerUnit));

    /// <summary>
    /// How far a weight is over the most a hover can hold, kilograms: by its hover margin, which follows weight in a straight line for one held up
    /// by thrust and to the power -1.5 for a rotor (<see cref="RollRule.WeightShareToRoll"/>). 0 for one that can hover, or is not judged.
    /// </summary>
    public static double OverKilograms(double margin, double massKg, bool byThrust)
    {
        if (double.IsNaN(margin) || margin >= 1 || massKg <= 0) return 0;
        return massKg * (1 - RollRule.WeightShareToRoll(margin, MarginInHand, !byThrust));
    }

    /// <summary>
    /// Whether it should still circle to lighten itself: not once it can hover with a hundredth in hand, nor once what it has left is only what
    /// it must land with.
    /// </summary>
    public static bool KeepsCircling(double margin, double aboard, double keep) => margin < MarginInHand && aboard > keep;
}
