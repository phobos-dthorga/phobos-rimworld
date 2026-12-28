using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What lost a hull (LS1, LS4). Saved by name on her wreck: never rename one.</summary>
public enum HullLossCause
{
    /// <summary>More water aboard than blown tanks can lift.</summary>
    Flooded,
    /// <summary>Deeper than her pressure hull could stand.</summary>
    TooDeep,
    /// <summary>Fire destroyed her.</summary>
    Fire,
    /// <summary>Kept down until nobody aboard was left alive.</summary>
    AirOut,
    /// <summary>Destroyed by a hit.</summary>
    Destroyed,
}

/// <summary>A hull's own figures for being lost, from its Def. Every one is authored [A].</summary>
/// <param name="CollapseFactor">Her collapse depth as a share of her limit (test depth times her pressure hull's health).</param>
/// <param name="BlowMargin">How much overweight blown tanks can still bring up, as a share of her lift.</param>
/// <param name="HoursAfloat">How long she stays afloat on the surface, whole and with every compartment dry, in hours.</param>
/// <param name="HoursGoingDown">How long she takes to go down once too heavy to blow up, in hours.</param>
public readonly record struct HullLossFigures(double CollapseFactor, double BlowMargin, double HoursAfloat, double HoursGoingDown);

/// <summary>One compartment at the moment of loss, in one of her rooms.</summary>
public readonly record struct CompartmentState(string Room, double HoleCm2, double WaterM3, double VolumeM3, bool Shut);

/// <summary>
/// How a hull is lost, and what is left dry (the strategic submarine's Part K, SB63 and LS1 to LS7;
/// docs/development/strategic-submarine-loss.md). Game-free, and nothing here is rolled: her depth, her hull's health, the water, the doors and the
/// sea's floor decide. Every figure is authored [A] unless its comment names a source. Any vessel with rooms and a depth may use it.
/// </summary>
/// <remarks>For the next game: a caller needs a depth and a floor in metres, a hull's health from 0 to 1, a lift in kilograms, and its compartments'
/// holes, water, volumes and doors.</remarks>
public static class HullLossRule
{
    /// <summary>Her figures where a Def gives none [A]. The collapse factor is the owner's answer to ls-collapse (about one and a half times is
    /// commonly said of naval practice; no source opened); the hours afloat are Komsomolets's, about five.</summary>
    public static readonly HullLossFigures Default = new(CollapseFactor: 1.5, BlowMargin: 2, HoursAfloat: 5, HoursGoingDown: 1);

    /// <summary>The least time a stricken hull floats [A]: half an hour, so an order to leave her always has time to be given.</summary>
    public const double LeastHoursAfloat = 0.5;

    /// <summary>The share of her hours afloat a hull keeps with no health left [A]: the rest goes with her pressure hull's health.</summary>
    public const double HealthlessShare = 0.4;

    /// <summary>A stricken hull is out of danger once her parts together are mended to this share of their health [A].</summary>
    public const double MendedShare = 0.1;

    /// <summary>A compartment this full, or fuller, is flooded even with its hole closed [A].</summary>
    public const double FloodedShare = 0.5;

    /// <summary>The depth her pressure hull gives way at (LS2): her limit now (test depth times its health) times the factor. A hull with no limit of its
    /// own has none.</summary>
    public static double CollapseDepth(double hullLimitMetres, double factor) =>
        double.IsPositiveInfinity(hullLimitMetres) ? double.PositiveInfinity : Math.Max(0, hullLimitMetres) * Math.Max(1, factor);

    /// <summary>Whether she lies whole on a floor this deep (LS3): not deeper than her collapse depth. With no floor known she is taken to lie at the
    /// depth she was lost at.</summary>
    public static bool LiesWhole(double floorMetres, double depthMetres, double collapseMetres) => LiesAt(floorMetres, depthMetres) <= collapseMetres;

    /// <summary>How deep she ends: the floor, or the depth she was at where no floor is known.</summary>
    public static double LiesAt(double floorMetres, double depthMetres) => double.IsPositiveInfinity(floorMetres) ? Math.Max(0, depthMetres) : Math.Max(0, floorMetres);

    /// <summary>Whether blown tanks can no longer bring her up: her spare lift is below nothing by more than the margin of her lift.</summary>
    public static bool TooHeavyToBlow(double spareLiftKg, double liftKg, double blowMargin) => spareLiftKg < 0 && -spareLiftKg > Math.Max(0, liftKg) * Math.Max(0, blowMargin);

    /// <summary>
    /// How long she stays afloat once stricken on the surface, in hours (LS5): her own hours, by her pressure hull's health and by the share of her
    /// compartments not open to the sea, never less than <see cref="LeastHoursAfloat"/>.
    /// </summary>
    public static double HoursAfloat(HullLossFigures figures, double pressureHullHealth, int compartments, int openToSea)
    {
        double health = HealthlessShare + (1 - HealthlessShare) * Math.Clamp(pressureHullHealth, 0, 1);
        double dry = compartments <= 0 ? 1 : Math.Clamp(1 - openToSea / (double)compartments, 0, 1);
        return Math.Max(LeastHoursAfloat, figures.HoursAfloat * health * dry);
    }

    /// <summary>
    /// Which compartments are open to the sea when she is lost (LS7): every one if she broke up; else each with a hole or half full of water, and,
    /// through the doors left open, every other in the same room whose own doors are open when a compartment there with open doors is flooded.
    /// </summary>
    public static bool[] Flooded(IReadOnlyList<CompartmentState> compartments, bool brokeUp)
    {
        var flooded = new bool[compartments.Count];
        var poolFlooded = new HashSet<string>();
        for (int i = 0; i < compartments.Count; i++)
        {
            CompartmentState c = compartments[i];
            flooded[i] = brokeUp || c.HoleCm2 > 0 || (c.VolumeM3 > 0 && c.WaterM3 >= c.VolumeM3 * FloodedShare);
            if (flooded[i] && !c.Shut) poolFlooded.Add(c.Room);
        }
        for (int i = 0; i < compartments.Count; i++)
            if (!compartments[i].Shut && poolFlooded.Contains(compartments[i].Room)) flooded[i] = true;
        return flooded;
    }

    /// <summary>
    /// How deep she is on her way between two rungs, in metres: the share of the way done, straight between them. Her holes let in less as she rises.
    /// </summary>
    public static double DepthBetween(double fromMetres, double toMetres, double progress) => fromMetres + (toMetres - fromMetres) * Math.Clamp(progress, 0, 1);
}
