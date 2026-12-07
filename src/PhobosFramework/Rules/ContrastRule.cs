using System;

namespace Phobos.Framework.Rules;

/// <summary>A colour as three channels from 0 to 1, game-free (Framework 0.530.0).</summary>
public readonly record struct Rgb(float R, float G, float B)
{
    /// <summary>This colour laid over a ground at a share (its alpha), channel by channel, as the game blends a faded colour.</summary>
    public Rgb Over(Rgb ground, float share) => new(R * share + ground.R * (1f - share), G * share + ground.G * (1f - share), B * share + ground.B * (1f - share));
}

/// <summary>
/// Whether a colour can be read on another (Framework 0.530.0; docs/development/readable-colours.md): WCAG 2.2's relative luminance and contrast
/// ratio, and the least ratio each kind of mark needs, the same three figures D'thorga Companion holds its themes to (its <c>themes.rs</c>):
/// 4.5:1 for words, 3:1 for marks that are not words (a postmark, a signature's stroke, a bar), 1.5:1 for a line that only has to show.
/// Colours that come from elsewhere (a faction's colour from any mod) are made readable as they are drawn with <see cref="Readable"/>.
/// </summary>
public static class ContrastRule
{
    /// <summary>Words, WCAG 2.2's figure for text.</summary>
    public const double Words = 4.5;
    /// <summary>Marks that are not words: WCAG 2.2's figure for graphics.</summary>
    public const double Marks = 3.0;
    /// <summary>A line that only has to show (the Companion's divider figure).</summary>
    public const double Lines = 1.5;

    static double Channel(float value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    /// <summary>WCAG 2.2's relative luminance, from 0 (black) to 1 (white).</summary>
    public static double Luminance(Rgb colour) => 0.2126 * Channel(Clamp(colour.R)) + 0.7152 * Channel(Clamp(colour.G)) + 0.0722 * Channel(Clamp(colour.B));

    /// <summary>The contrast ratio of two colours, from 1 (the same) to 21 (black on white).</summary>
    public static double Ratio(Rgb one, Rgb other)
    {
        double a = Luminance(one), b = Luminance(other);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>The ratio of a faded colour, laid over its ground at a share, against that ground.</summary>
    public static double RatioFaded(Rgb fore, Rgb ground, float share) => Ratio(fore.Over(ground, share), ground);

    /// <summary>
    /// The colour moved towards black or white, whichever reads better on the ground, by the least step that reaches the ratio asked: the
    /// colour itself where it already does. Black or white where nothing short of them does.
    /// </summary>
    public static Rgb Readable(Rgb fore, Rgb ground, double needs)
    {
        if (Ratio(fore, ground) >= needs) return fore;
        var black = new Rgb(0f, 0f, 0f);
        var white = new Rgb(1f, 1f, 1f);
        Rgb towards = Ratio(black, ground) >= Ratio(white, ground) ? black : white;
        if (Ratio(towards, ground) < needs) return towards;
        float low = 0f, high = 1f;
        for (int i = 0; i < 24; i++)
        {
            float middle = (low + high) / 2f;
            if (Ratio(towards.Over(fore, middle), ground) >= needs) high = middle;
            else low = middle;
        }
        return towards.Over(fore, high);
    }

    /// <summary>
    /// A ground moved towards black or white, whichever lets the colour on it read better, until the colour reaches the ratio asked: for a
    /// ground that comes from elsewhere under words of a fixed colour (a stamp's face, in its faction's colour, under cream).
    /// </summary>
    public static Rgb GroundFor(Rgb words, Rgb ground, double needs) => Readable(ground, words, needs);

    static float Clamp(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
}
