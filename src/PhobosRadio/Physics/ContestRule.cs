using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A radio contest's score and placing (Radio 0.119.0; docs/development/radio-contests-and-expeditions.md, the owner's cards of 1 Dec 2026).
/// As real contests score, near enough: each contact a point, times the number of areas worked (the multipliers). The placing is against an
/// authored field of entrants whose scores spread out round a middle score, so doubling a score climbs well up the table. Every figure
/// authored [A]. Game-free, so it is tested.
/// </summary>
public static class ContestRule
{
    /// <summary>How sharply the field thins out above the middle score (authored).</summary>
    public const double Spread = 1.5;

    /// <summary>The score: contacts times areas, with at least one area once anything is worked.</summary>
    public static int Score(int contacts, int areas) => contacts <= 0 ? 0 : contacts * Math.Max(1, areas);

    /// <summary>
    /// The placing among <paramref name="field"/> entrants (1 is first): the share of the field that beats a score falls as the score rises
    /// past the middle one, <c>1 / (1 + (score / middle)^Spread)</c>; nothing scored is last.
    /// </summary>
    public static int Placing(int score, double middleScore, int field)
    {
        if (field <= 1) return 1;
        if (score <= 0 || middleScore <= 0) return field;
        double beaten = 1 / (1 + Math.Pow(score / middleScore, Spread));
        return Math.Max(1, Math.Min(field, 1 + (int)Math.Round(beaten * (field - 1))));
    }
}
