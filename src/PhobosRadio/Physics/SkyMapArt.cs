using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The colours of the sky's map and of the galaxy from above (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL5 and HL17). Game-free, so a test and a preview draw what the game
/// draws. Each colour is red, green and blue, 0 to 1.
/// </summary>
public static class SkyMapArt
{
    /// <summary>The strength at which the faintest sky begins to show, and the most there is, in K km/s.</summary>
    const double Faint = 60, Most = 14000;

    static readonly double[] Stops = { 0, 0.25, 0.5, 0.7, 0.86, 1 };
    static readonly double[][] Ramp =
    {
        new[] { 0.024, 0.035, 0.11 }, new[] { 0.08, 0.15, 0.36 }, new[] { 0.25, 0.28, 0.55 }, new[] { 0.66, 0.44, 0.42 }, new[] { 0.93, 0.70, 0.29 }, new[] { 1, 0.94, 0.75 },
    };

    /// <summary>How bright a strength is drawn, 0 to 1: by its logarithm, as the sky's faintest gas is hundreds of times weaker than its brightest.</summary>
    public static double Brightness(double strengthKKms) => Math.Clamp(Math.Log(1 + Math.Max(0, strengthKKms) / Faint) / Math.Log(1 + Most / Faint), 0, 1);

    /// <summary>From deep blue through rose to gold.</summary>
    public static (float R, float G, float B) Glow(double bright)
    {
        bright = Math.Clamp(bright, 0, 1);
        int i = 1;
        while (i < Stops.Length - 1 && bright > Stops[i]) i++;
        double t = (bright - Stops[i - 1]) / (Stops[i] - Stops[i - 1]);
        return ((float)(Ramp[i - 1][0] + (Ramp[i][0] - Ramp[i - 1][0]) * t), (float)(Ramp[i - 1][1] + (Ramp[i][1] - Ramp[i - 1][1]) * t), (float)(Ramp[i - 1][2] + (Ramp[i][2] - Ramp[i - 1][2]) * t));
    }

    /// <summary>By the gas's speed: blue for coming towards us, red for going away, pale for neither; as bright as it is strong.</summary>
    public static (float R, float G, float B) Shift(double speedKms, double bright)
    {
        double part = Math.Clamp(Math.Abs(speedKms) / 90, 0, 1), light = 0.06 + 0.94 * Math.Pow(Math.Clamp(bright, 0, 1), 1.5);
        part = Math.Sqrt(part);
        (double r, double g, double b) = speedKms < 0 ? (0.22, 0.48, 1.0) : (1.0, 0.30, 0.20);
        return ((float)((0.84 + (r - 0.84) * part) * light), (float)((0.84 + (g - 0.84) * part) * light), (float)((0.84 + (b - 0.84) * part) * light));
    }

    /// <summary>How far from the middle the picture from above reaches, in kiloparsecs.</summary>
    public static double AboveHalfKpc(Galaxy galaxy) => galaxy.EdgeKpc + 4;

    /// <summary>The galaxy from above at a place of a square picture, each way −1 to 1 from the middle: our own star lies straight below the middle.</summary>
    public static (float R, float G, float B) Above(Galaxy galaxy, double across, double up)
    {
        double half = AboveHalfKpc(galaxy), x = -up * half, y = across * half, kpc = Math.Sqrt(x * x + y * y);
        return Glow(Math.Pow(Math.Clamp(galaxy.ClumpyGasAt(kpc, Math.Atan2(y, x)) / 2.2, 0, 1), 0.6));
    }

    /// <summary>Where our own star is drawn on that picture: across and up, −1 to 1.</summary>
    public static (double Across, double Up) Us(Galaxy galaxy) => (0, -galaxy.OurKpc / AboveHalfKpc(galaxy));
}
