using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How deep the water is against how high a vehicle breathes (slice 32 of the 6 Dec 2026 round, FDP12 in
/// docs/development/vehicle-fittings-depth.md; the owner's card of 6 Dec 2026: "Build the depth model anyway"). Game-free and tested.
/// <list type="bullet">
/// <item><b>Depth</b> from a water terrain's path cost, so other mods' waters count by how hard they are to wade: the game's shallow water
/// (30) is about half a metre and its chest-deep water (42) about 1.2 m [authored: knee-to-thigh and a person's chest], straight between
/// them and on past them at the same slope; from 0 at no cost up to the shallow figure.</item>
/// <item><b>Intake height</b> from the vehicle's weight: a light vehicle (under <see cref="LightClassKg"/>: cars, light utility vehicles,
/// buggies) breathes behind its grille at <see cref="LightIntakeMetres"/>; a heavier one at <see cref="HeavyIntakeMetres"/> from that
/// weight, growing with the cube root of its weight as its size does [authored]. The figures are chosen so that the game's own waters give
/// the answers they gave before the model (Framework 0.113.0's rule): a light vehicle draws water in any river, a heavier one fords them
/// unaided. Real vehicles breathe lower (a HMMWV fords 0.76 m without a kit, TM 9-2320-280-10), which only a mod with deeper fordable water
/// would show.</item>
/// </list>
/// </summary>
public static class WadingRule
{
    /// <summary>The game's shallow water's path cost and depth [authored depth].</summary>
    public const double ShallowPathCost = 30, ShallowMetres = 0.5;

    /// <summary>The game's chest-deep water's path cost and depth [authored depth].</summary>
    public const double ChestDeepPathCost = 42, ChestDeepMetres = 1.2;

    /// <summary>The weight below which a vehicle breathes low (Framework 0.113.0's 2,000 kg; the snorkel is offered below it).</summary>
    public const double LightClassKg = 2000;

    /// <summary>Where a light vehicle breathes, metres above the ground [authored: below the game's shallow river].</summary>
    public const double LightIntakeMetres = 0.45;

    /// <summary>Where a vehicle of <see cref="LightClassKg"/> or more breathes at that weight [authored: above the game's chest-deep river].</summary>
    public const double HeavyIntakeMetres = 1.25;

    /// <summary>How deep water of this path cost is, metres.</summary>
    public static double DepthMetres(double pathCost)
    {
        if (pathCost <= 0) return 0;
        if (pathCost <= ShallowPathCost) return ShallowMetres * pathCost / ShallowPathCost;
        return ShallowMetres + (pathCost - ShallowPathCost) * (ChestDeepMetres - ShallowMetres) / (ChestDeepPathCost - ShallowPathCost);
    }

    /// <summary>How high a vehicle of this weight breathes, metres; <paramref name="lightClassKg"/> is where the heavy class starts.</summary>
    public static double IntakeMetres(double kilograms, double lightClassKg = LightClassKg) =>
        kilograms < lightClassKg ? LightIntakeMetres : HeavyIntakeMetres * Math.Cbrt(kilograms / Math.Max(1, lightClassKg));

    /// <summary>Whether water this deep reaches an intake this high.</summary>
    public static bool Reaches(double depthMetres, double intakeMetres) => depthMetres > intakeMetres;
}
