using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a place an engineless aircraft may come down at is to its crew, best first (the owner's answer <c>am-glide-pick</c>, 14 Dec 2026).</summary>
public enum GlidePlace
{
    /// <summary>A place of the colony's own with a map.</summary>
    Home,
    /// <summary>A settlement of another faction that is not hostile.</summary>
    Friend,
    /// <summary>Open land.</summary>
    Open,
    /// <summary>Open land in country where little lives, an ice sheet or the worst of a desert: only when nothing better is in reach.</summary>
    Harsh,
    /// <summary>Ground of people hostile to the player: the last choice of all, before a crash (the owner, 29 Dec 2026: "only the last choice").</summary>
    Hostile,
}

/// <summary>One place within a glide: what it is to the crew, how far off it lies, and how rough it is to land on (<see cref="RoughGroundRule.Rough"/>).</summary>
public readonly record struct GlideSpot(GlidePlace Kind, double Tiles, double Rough = 0);

/// <summary>
/// An aircraft between places with no engine turning (D'thorga Framework 0.979.0; docs/development/airmanship.md, AM1): how far it glides from the
/// height it has, how high it still is on the way, and which of the places in reach its crew makes for. Game-free.
///
/// <para>The glide figure is metres forward for each metre down, one for each kind of aircraft (the owner's answer <c>am-glide-figure</c>). An
/// aircraft with holes in it glides less far, by the same share as over a map (<see cref="ForcedLandingRule.HolesTake"/>). Wind, and what a turn
/// costs, are left out: a tile is 30 km across, and a turn takes a few of them.</para>
/// </summary>
public static class GlideRule
{
    /// <summary>The figure and the speed (metres a second) for wings that give none of their own: a transport's (authored).</summary>
    public const double WingFigure = 14, WingMetresPerSecond = 62;

    /// <summary>The same for rotors, turned by the air as it comes down (authored).</summary>
    public const double RotorFigure = 4, RotorMetresPerSecond = 30;

    /// <summary>A tile is reached anywhere on it, not only at its middle: half a tile.</summary>
    public const double WithinTile = 0.5;

    /// <summary>The figure an aircraft has left with so much of its airframe whole (0 to 1).</summary>
    public static double Figure(double glideFigure, double airframe) =>
        Math.Max(0, glideFigure) * (1 - ForcedLandingRule.HolesTake * (1 - Math.Min(1, Math.Max(0, airframe))));

    /// <summary>How far it glides from a height down to ground at another, both over the sea, kilometres.</summary>
    public static double ReachKilometres(double heightMetres, double groundMetres, double figure) =>
        Math.Max(0, heightMetres - Math.Max(0, groundMetres)) * Math.Max(0, figure) / 1000;

    /// <summary>The same in tiles.</summary>
    public static double ReachTiles(double heightMetres, double groundMetres, double figure, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        kilometresPerTile <= 0 ? 0 : ReachKilometres(heightMetres, groundMetres, figure) / kilometresPerTile;

    /// <summary>Whether it reaches a tile so far off, whose ground stands so high.</summary>
    public static bool Reaches(double heightMetres, double groundMetres, double figure, double tiles, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        tiles <= ReachTiles(heightMetres, groundMetres, figure, kilometresPerTile) + WithinTile;

    /// <summary>Its height over the sea after gliding so many tiles, metres; never below 0.</summary>
    public static double HeightAfter(double fromMetres, double tilesFlown, double figure, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        figure <= 0 ? 0 : Math.Max(0, fromMetres - Math.Max(0, tilesFlown) * Math.Max(0, kilometresPerTile) * 1000 / figure);

    /// <summary>
    /// The first of the tiles on its way whose ground stands higher than it would be there, or -1 when none does. The ground is given for each
    /// tile of the way in order, both ends included, over a way so many tiles long; the ends are <see cref="Reaches"/>'s to judge.
    /// </summary>
    public static int Blocked(double fromMetres, double figure, double tiles, IReadOnlyList<double> groundMetres, double kilometresPerTile = WorldScaleRule.KilometresPerTile)
    {
        for (int i = 1; i < groundMetres.Count - 1; i++)
        {
            if (HeightAfter(fromMetres, tiles * i / (groundMetres.Count - 1), figure, kilometresPerTile) < groundMetres[i]) return i;
        }
        return -1;
    }

    /// <summary>The figure that brings it down on ground so many tiles on, whatever it glides: for one that comes down where it is.</summary>
    public static double FigureTo(double fromMetres, double groundMetres, double tiles, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        Math.Max(1e-6, Math.Max(0, tiles) * Math.Max(0, kilometresPerTile) * 1000 / Math.Max(1, fromMetres - Math.Max(0, groundMetres)));

    /// <summary>
    /// How fast it moves over the ground, metres a second, when it comes down so few tiles on that it would be there long before it had come down:
    /// slowed so that the way takes as long as the descent does. For one with nowhere to land; one that can land goes straight there.
    /// </summary>
    public static double Pace(double fromMetres, double groundMetres, double figure, double tiles, double metresPerSecond, double kilometresPerTile = WorldScaleRule.KilometresPerTile)
    {
        double reach = ReachTiles(fromMetres, groundMetres, figure, kilometresPerTile);
        return reach <= 0 ? metresPerSecond : metresPerSecond * Math.Min(1, Math.Max(0, tiles) / reach);
    }

    /// <summary>
    /// Which of two places its crew would sooner make for, the better one first: the better kind, then the smoother ground, then the nearer. Ground counts
    /// as smoother only by a whole <see cref="RoughStep"/>, so it never flies past a good place for a hair's breadth.
    /// </summary>
    public static int Compare(GlideSpot a, GlideSpot b)
    {
        int kind = a.Kind.CompareTo(b.Kind);
        if (kind != 0) return kind;
        int rough = Math.Round(a.Rough / RoughStep).CompareTo(Math.Round(b.Rough / RoughStep));
        return rough != 0 ? rough : a.Tiles.CompareTo(b.Tiles);
    }

    /// <summary>The least difference in roughness worth flying farther for (authored).</summary>
    public const double RoughStep = 0.1;

    /// <summary>How long a way of so many tiles takes at a speed, ticks: a tick is 1.44 s of the world's time.</summary>
    public static double TicksFor(double tiles, double metresPerSecond, double kilometresPerTile = WorldScaleRule.KilometresPerTile)
    {
        double speed = FlightSpeed(metresPerSecond, kilometresPerTile);
        return speed <= 0 ? 0 : Math.Max(0, tiles) / (WorldFlightSpeedRule.TilesPerTickPerSpeed * speed);
    }

    /// <summary>The world map's flight speed for a real speed in metres a second.</summary>
    public static double FlightSpeed(double metresPerSecond, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        WorldFlightSpeedRule.SpeedFor(metresPerSecond * 3.6, kilometresPerTile);

    /// <summary>
    /// How much of its height over a map it still has as it glides in over the edge, 0 to 1: what is left over the ground against the height it
    /// flies at there, and never less than <see cref="LeastComingIn"/>, so there is something to steer with.
    /// </summary>
    public static double ComingIn(double heightMetres, double groundMetres, double mapFlightMetres) =>
        mapFlightMetres <= 0 ? 1 : Math.Min(1, Math.Max(LeastComingIn, (heightMetres - Math.Max(0, groundMetres)) / mapFlightMetres));

    /// <summary>The least of its height over a map it comes in with (authored).</summary>
    public const double LeastComingIn = 0.4;

    /// <summary>
    /// The fuel that counts as none, units: the glide begins on the last drops, which no pump lifts out of a tank.
    /// </summary>
    public static double LastDrops(double burnPerTick) => Math.Max(UnusableFuel, Math.Max(0, burnPerTick) * LastDropTicks);

    /// <summary>What is always left in the bottom of a tank, units (authored).</summary>
    public const double UnusableFuel = 0.01;

    /// <summary>How many ticks' burn counts as the last drops (authored: enough that no tick ever finds the tank empty).</summary>
    public const double LastDropTicks = 3;
}
