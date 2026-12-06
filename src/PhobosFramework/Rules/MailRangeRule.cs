using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a reply may bring, as a range (Framework 0.506.0; docs/development/radio-mail-answers.md, MA10): "+2 to +4", or "+2" where both ends are one. The figures come from the
/// rule that gives the result, so the words cannot drift from it; this only puts them in order and writes them. Game-free, with tests.
/// </summary>
public static class MailRangeRule
{
    /// <summary>The two ends, the lower first, whichever way they came.</summary>
    public static (float Low, float High) Ordered(float a, float b) => a <= b ? (a, b) : (b, a);

    /// <summary>Whether a range is one figure, as written to a tenth.</summary>
    public static bool Single(float low, float high) => Math.Abs(Math.Round(high, 1) - Math.Round(low, 1)) < 0.05;

    /// <summary>A figure with its sign, to a tenth: "+2", "-4", "0".</summary>
    public static string Signed(float value)
    {
        double rounded = Math.Round(value, 1);
        string text = Math.Abs(rounded).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return rounded > 0 ? "+" + text : rounded < 0 ? "-" + text : text;
    }
}
