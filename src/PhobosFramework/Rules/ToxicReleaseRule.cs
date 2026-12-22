using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much poisonous gas a weight of something let out into the air makes (Framework 0.859.0; docs/development/tank-farm.md, the owner's card ch-ammonia-leak of
/// 22 Dec 2026, "Yes, always"): cells of the ground filled as thick as the game's gas goes, from the kilograms alone, never from dice. Game-free.
/// </summary>
public static class ToxicReleaseRule
{
    /// <summary>The cells this many kilograms fill, at so many kilograms a cell; none for what is not poisonous (0 a cell).</summary>
    public static double Cells(double kilograms, double kilogramsPerCell) => kilograms <= 0 || kilogramsPerCell <= 0 ? 0 : kilograms / kilogramsPerCell;

    /// <summary>How far round, in cells, that many cells reach as a disc: for a game with no gas of its own to spread.</summary>
    public static double Radius(double cells) => cells <= 0 ? 0 : Math.Sqrt(cells / Math.PI);
}
