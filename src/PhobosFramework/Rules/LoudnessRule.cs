using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How loud a machine is where somebody is, and whether it keeps them awake or hurts to stand by (Framework 0.618.0; the wood chipper, GZ22 in
/// docs/development/colony-gazette.md). Sound falls by six decibels each time the distance doubles (the inverse-square law, a point source in the open), and a wall
/// takes off a fixed amount. Ground, air and echoes are left out: a simplification. Game-free.
/// </summary>
public static class LoudnessRule
{
    /// <summary>The loudest a single noise should be indoors at night, decibels (A-weighted, the most at any moment): the World Health Organization's Guidelines for
    /// Community Noise, 1999. Louder than this, a sleeper's rest is broken.</summary>
    public const double SleepLimit = 45;
    /// <summary>The level at which ears need protecting, decibels (A-weighted): the US National Institute for Occupational Safety and Health's limit over a working
    /// day, which is also the European Union's upper action value (Directive 2003/10/EC).</summary>
    public const double HarmLimit = 85;
    /// <summary>What a wall takes off, with its door and windows, decibels [A]. A solid wall alone takes off more; doors and gaps let more through.</summary>
    public const double WallLoss = 30;
    /// <summary>Distances under this many metres count as this: the sound is given at a metre, and nobody stands inside the machine.</summary>
    const double Nearest = 1;

    /// <summary>The generator the figure below is measured from: a large diesel set, unhoused, watts and decibels at a metre (the generator hall's own figures).</summary>
    const double KnownSetWatts = 5000, KnownSetDecibels = 100;

    /// <summary>
    /// How loud a generator that burns fuel is at a metre, decibels, from what it makes, for one whose Def gives no figure of its own (Framework 0.899.0): the
    /// generator hall's, with ten times the power ten decibels louder, as sound power goes with the power it comes from [A: a simplification; no
    /// single set's figure]. Making nothing: silent (negative infinity).
    /// </summary>
    public static double GeneratorLevel(double watts) =>
        watts <= 0 ? double.NegativeInfinity : KnownSetDecibels + 10 * Math.Log10(watts / KnownSetWatts);

    /// <summary>How loud a machine of <paramref name="atMetre"/> decibels at a metre is <paramref name="metres"/> away, through so many walls.</summary>
    public static double Level(double atMetre, double metres, int walls) =>
        atMetre - 20 * Math.Log10(Math.Max(metres, Nearest)) - Math.Max(walls, 0) * WallLoss;

    /// <summary>How loud it is to ears that hear only this share of what healthy ears do (the game's hearing, 0 to more than 1): a share of the pressure, so half
    /// the hearing is six decibels less. A simplification: real hearing loss is not the same at every pitch.</summary>
    public static double Heard(double level, double hearing) => level + 20 * Math.Log10(Math.Clamp(hearing, 0.001, 4));

    /// <summary>The farthest, in metres, at which a machine of <paramref name="atMetre"/> decibels through so many walls still reaches <paramref name="limit"/>.</summary>
    public static double Reach(double atMetre, int walls, double limit) =>
        Math.Max(Nearest, Math.Pow(10, (atMetre - Math.Max(walls, 0) * WallLoss - limit) / 20));

    /// <summary>Whether a sleeper's rest is broken by it.</summary>
    public static bool WakesSleeper(double level) => level >= SleepLimit;

    /// <summary>Whether it is loud enough to hurt somebody awake beside it.</summary>
    public static bool Deafening(double level) => level >= HarmLimit;
}
