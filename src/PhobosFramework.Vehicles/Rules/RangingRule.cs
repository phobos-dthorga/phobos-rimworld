using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How a gunship's shells find their target (Framework 0.1009.0; docs/development/aircraft/vehicle-ac130u.md, GS14; the owner's card of 30 Dec 2026: "First
/// shell wide, then closer"). The first at a new place are fired on a guess at the distance and land wide; each one seen to land is a correction, until the
/// gun is as good as it can be. Game-free; every figure is authored.
/// </summary>
public static class RangingRule
{
    /// <summary>The share of its accuracy a gun has at a new place: with the distance guessed, and with it measured by a laser.</summary>
    public const double Guessed = 0.55, Measured = 0.8;

    /// <summary>What one shell or clip corrects of what is still wrong to begin with: followed down by a radar, or seen to land by eye or camera.</summary>
    public const double ByRadar = 1.0, BySight = 0.25;

    /// <summary>How far a target may move from the place the last shells were laid on before that is lost, cells.</summary>
    public const double KeptCells = 4.0;

    /// <summary>The share of the gun's accuracy it has now.</summary>
    /// <param name="corrected">How far it has been corrected at this place, 0 to 1.</param>
    public static double Accuracy(bool measured, double corrected)
    {
        double first = measured ? Measured : Guessed;
        return first + (1.0 - first) * Math.Min(1.0, Math.Max(0.0, corrected));
    }

    /// <summary>How far it is corrected once another shell or clip has been fired there.</summary>
    public static double After(double corrected, bool radarFollows, bool seenToLand) =>
        Math.Min(1.0, Math.Max(0.0, corrected) + (radarFollows ? ByRadar : seenToLand ? BySight : 0.0));

    /// <summary>Whether what was learned still holds for a target this far from where the last shells were laid.</summary>
    public static bool Holds(double movedCells) => movedCells <= KeptCells;
}
