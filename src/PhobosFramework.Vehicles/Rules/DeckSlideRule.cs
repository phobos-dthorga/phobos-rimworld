using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How a vehicle nobody chained down slides across a ship's deck when she is jolted (Framework 0.993.0; docs/development/secured-aboard.md, SA6), game-free. It
/// is thrown as many cells as the crew are, less what its tyres hold, and hits harder the further it slid. The blow itself is <see cref="OverrunRule"/>'s.
/// </summary>
public static class DeckSlideRule
{
    /// <summary>What a vehicle's tyres hold on a steel deck, in g: rubber on dry steel, a round figure [authored].</summary>
    public const double FrictionG = 0.6;
    public const double GravityMetres = 9.80665;
    /// <summary>One slide takes at most this share of a building's full hit points, so a loose vehicle never opens a sound hull to space at one jolt.</summary>
    public const double MostOfABuilding = 0.6;

    /// <summary>How many cells it slides: as many as the jolt throws what is loose, or none while its tyres hold.</summary>
    public static int Cells(double g, int thrown) => g <= FrictionG ? 0 : Math.Max(0, thrown);

    /// <summary>How fast it goes after this many cells, in cells a second, at a metre a cell: the jolt less the friction, over the way it slid.</summary>
    public static double Speed(double g, int cells) => Math.Sqrt(2 * Math.Max(0, g - FrictionG) * GravityMetres * Math.Max(0, cells));

    /// <summary>What a building takes of a blow, by its full hit points.</summary>
    public static double ToBuilding(double damage, double fullHitPoints) => Math.Min(damage, Math.Max(0, fullHitPoints) * MostOfABuilding);
}
