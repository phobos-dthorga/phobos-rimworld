using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much of a day tank goes into a burner's fuel tank at a look (Framework 0.774.0; docs/development/tank-farm.md, TF9, card tf9-asphalt-user): all it holds,
/// or what fills the fuel tank, whichever is less. The fuel tank counts in units of the burner's own (a litre of chemfuel for a generator hall), so a kilogram of
/// what is piped is worth its energy in them. Game-free.
/// </summary>
public static class PipedFuelRule
{
    /// <summary>The kilograms to move from a day tank holding <paramref name="heldKilograms"/> into a fuel tank with room for <paramref name="roomUnits"/>.</summary>
    public static double Kilograms(double heldKilograms, double roomUnits, double unitsPerKilogram) =>
        unitsPerKilogram <= 0 ? 0 : Math.Max(0, Math.Min(heldKilograms, Math.Max(0, roomUnits) / unitsPerKilogram));
}
