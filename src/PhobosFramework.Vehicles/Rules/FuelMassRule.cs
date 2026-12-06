namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// What the fuel aboard weighs (slice 33 of the 6 Dec 2026 round; FDP13 in docs/development/vehicle-fittings-depth.md). A vehicle's Def gives
/// the mass of a full tank of its design (<c>fuelKilogramsFull</c>) and Vehicle Framework the tank's design capacity; each unit then weighs
/// their ratio, so fuel held in an auxiliary or ferry tank weighs as much a unit as the main tank's. Before, the fuel was weighed as a share
/// of the tank, so a full ferry tank weighed no more than a full main tank. Game-free and tested.
/// </summary>
public static class FuelMassRule
{
    /// <summary>Kilograms a unit of fuel weighs: the design's full tank over its design capacity; 0 where either is unknown.</summary>
    public static double KgPerUnit(double kgFull, double designCapacity) => kgFull > 0 && designCapacity > 0 ? kgFull / designCapacity : 0;

    /// <summary>Kilograms of <paramref name="units"/> of fuel.</summary>
    public static double Kg(double units, double kgFull, double designCapacity) => units <= 0 ? 0 : units * KgPerUnit(kgFull, designCapacity);
}
