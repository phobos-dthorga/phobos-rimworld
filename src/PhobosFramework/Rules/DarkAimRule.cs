using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// An attack run in the dark with no night sight (D'thorga Framework 0.947.0; docs/development/aircraft-attack-runs.md, AR48): what is fired or let
/// go lands wider. A gun's rounds are spread to both sides of the line by a fixed pattern; a bomb or a rocket strays by where the crew, who cannot
/// see the ground to correct it, have weaved to at the moment it leaves. Sums only, never a roll. Game-free.
/// </summary>
public static class DarkAimRule
{
    /// <summary>The golden ratio's share and the plastic number's two: steps that fill a stretch, and a plane, evenly however many are taken.</summary>
    const double Golden = 0.6180339887498949, First = 0.7548776662466927, Second = 0.5698402909980532;

    /// <summary>How long the crew's weave takes, out and in and once round, seconds (authored; the two are never in step).</summary>
    const double OutAndIn = 3.1, Round = 4.7;

    /// <summary>How far to the right of the line a gun's round is spread (left where negative), cells: evenly within so many to each side.</summary>
    public static double RoundAside(int round, double wide) => wide <= 0 ? 0 : wide * (2 * Share((round + 0.5) * Golden) - 1);

    /// <summary>
    /// How far along her way and to its right one of a pass strays, cells: anywhere within so many of its mark, near and far alike by area.
    /// <paramref name="index"/> is its place in the pass and <paramref name="seconds"/> the moment it leaves.
    /// </summary>
    public static (double Along, double Aside) Strays(int index, double wide, double seconds)
    {
        if (wide <= 0) return (0, 0);
        double far = wide * Math.Sqrt(Share(seconds / OutAndIn + index * First));
        double turn = 2 * Math.PI * Share(seconds / Round + index * Second);
        return (far * Math.Cos(turn), far * Math.Sin(turn));
    }

    static double Share(double value) => value - Math.Floor(value);
}
