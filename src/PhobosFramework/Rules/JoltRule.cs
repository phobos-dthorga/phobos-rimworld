using System;

namespace Phobos.Framework.Rules;

/// <summary>What jolted a ship (Framework 0.993.0; docs/development/secured-aboard.md, SA1).</summary>
public enum JoltCause
{
    /// <summary>Her own engines, burning hard.</summary>
    Burn,
    /// <summary>Another ship ran into her, or she into it.</summary>
    Ramming,
    /// <summary>She came down hard.</summary>
    RoughLanding,
}

/// <summary>
/// How hard a jolt is felt, and how far it throws what is loose, game-free (Framework 0.993.0; docs/development/secured-aboard.md, SA1 to SA3). In g, by how
/// far a place stands from the blow. The two figures of a ramming that a ship mod has of its own are passed in; the rough landing's are ours, authored.
/// </summary>
public static class JoltRule
{
    /// <summary>A rough landing at the thruster that dug in, and at <see cref="LandingCells"/> from it, in g; it falls evenly between, and on past it.</summary>
    public const double LandingG = 6, LandingFarG = 2;
    public const double LandingCells = 20;
    /// <summary>What throws a loose thing one cell further in a collision or a rough landing, in g, and the most cells it goes.</summary>
    public const double ImpactGPerCell = 2.5;
    public const int ImpactMostCells = 6;
    /// <summary>What is felt of a jolt at all as a throw: under this, everything stays where it is.</summary>
    public const double LeastG = 1;

    /// <summary>A ramming's g this many cells from the point struck: up to <paramref name="nearFactor"/> times its peak there, and the peak itself from
    /// <paramref name="nearCells"/> on.</summary>
    public static double Ramming(double peakG, double cellsAway, double nearCells, double nearFactor)
    {
        double near = nearCells <= 0 ? 0 : Math.Max(0, Math.Min(1, 1 - Math.Max(0, cellsAway) / nearCells));
        return Math.Max(0, peakG) * (1 + (Math.Max(1, nearFactor) - 1) * near);
    }

    /// <summary>A rough landing's g this many cells from the thruster that dug in.</summary>
    public static double RoughLanding(double cellsAway) =>
        Math.Max(0, LandingG - (LandingG - LandingFarG) * Math.Max(0, cellsAway) / LandingCells);

    /// <summary>How many cells a blow of so many g throws what is loose.</summary>
    public static int CellsThrown(double g, double gPerCell = ImpactGPerCell, int mostCells = ImpactMostCells) =>
        g < LeastG ? 0 : (int)Math.Max(1, Math.Min(Math.Max(1, mostCells), Math.Floor(g / Math.Max(0.1, gPerCell))));

    /// <summary>One cell along a direction of any length, straight or on the diagonal; nought both ways when there is no direction.</summary>
    public static (int X, int Z) Step(double x, double z)
    {
        double length = Math.Sqrt(x * x + z * z);
        return length < 1e-6 ? (0, 0) : (Math.Sign(Math.Round(x / length)), Math.Sign(Math.Round(z / length)));
    }

    /// <summary>
    /// How many cells a rough landing throws what is loose, by where it stands: none under <see cref="LandingFarG"/>, so nothing slides further than
    /// <see cref="LandingCells"/> from the thruster.
    /// </summary>
    public static int CellsThrownLanding(double g) => g < LandingFarG ? 0 : CellsThrown(g);
}
