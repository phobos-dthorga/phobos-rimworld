using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How a signal is spread over the band, for the Waterfall tab's picture only (Radio 0.145.0; docs/development/radio-visuals.md, "The Waterfall
/// tab's new look"): as wide as its mode's bandwidth, a little rounded on top, falling away steeply past its edges. Until then every signal was
/// the same eleven points wide, whatever its mode. Authored, in the shape a filtered transmitter's signal has; no contact is decided by it.
/// Game-free; compiled into the unit tests.
/// </summary>
public static class SignalShape
{
    /// <summary>How far the signal is down at the edge of its bandwidth, in dB (the usual way a filter's width is quoted).</summary>
    public const double EdgeDb = 6.0;
    /// <summary>How fast it falls past its edge: this many dB for each half-bandwidth further out.</summary>
    public const double SkirtDbPerHalfWidth = 90.0;
    /// <summary>Nothing of it is drawn this far down.</summary>
    public const double LeastDb = 90.0;
    /// <summary>The narrowest half-width drawn, in points, so that a Morse signal still shows.</summary>
    public const double LeastHalfWidth = 1.5;

    /// <summary>How far the signal is down, in dB, this many half-bandwidths from its centre (0 the centre, 1 its edge).</summary>
    public static double DownDb(double halfWidthsOut)
    {
        double x = Math.Abs(halfWidthsOut);
        return x <= 1.0 ? EdgeDb * x * x : EdgeDb + SkirtDbPerHalfWidth * (x - 1.0);
    }

    /// <summary>Half the signal's width in points of a picture <paramref name="points"/> wide over a band.</summary>
    public static double HalfWidthPoints(double bandwidthHz, double bandHz, int points) =>
        bandHz <= 0 ? LeastHalfWidth : Math.Max(LeastHalfWidth, points * Math.Min(1.0, bandwidthHz / bandHz) / 2.0);

    /// <summary>
    /// How far a talker's loudness, 0 (a breath) to 1 (a stressed word), narrows and lowers the signal: the share of its full width, and the dB it
    /// is down. Speech spreads an FM signal wider and an SSB one stronger; one rule stands for both (authored).
    /// </summary>
    public static (double Width, double DownDb) Spoken(double loudness)
    {
        double l = Math.Max(0.0, Math.Min(1.0, loudness));
        return (0.3 + 0.7 * l, 10.0 * (1.0 - l));
    }

    /// <summary>How bright a level is painted, 0 to 1, this many dB over the picture's lowest: steep near the noise, where a weak signal has to
    /// show, and never quite full, so a radio next door (100 dB up) still has a shape. Authored.</summary>
    public static double Brightness(double dbUp) => dbUp <= 0 ? 0.0 : 1.0 - Math.Exp(-dbUp / BrightnessDb);

    private const double BrightnessDb = 42.0;

    /// <summary>How many points out from its centre the signal is drawn.</summary>
    public static int ReachPoints(double halfWidthPoints) =>
        (int)Math.Ceiling(halfWidthPoints * (1.0 + (LeastDb - EdgeDb) / SkirtDbPerHalfWidth));
}
