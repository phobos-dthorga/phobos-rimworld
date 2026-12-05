using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a salvo of flares and chaff looks as it goes (Framework 0.479.0; docs/development/aircraft-countermeasures.md, ACM1 to ACM8): one
/// cartridge is one flare or one chaff bundle, a salvo is a programme of cartridges released over a second or two, and a flare falls from the
/// aircraft's drawn height to the ground as it burns, shrinking. Game-free; every figure the callers pass is authored.
/// </summary>
public static class FlareRule
{
    /// <summary>How many of a programme's cartridges are flares, the rest chaff bundles: at least one of each where there are two or more.</summary>
    public static int Flares(int cartridges, double flareShare)
    {
        if (cartridges <= 0) return 0;
        if (cartridges == 1) return 1;
        int flares = (int)Math.Round(cartridges * Math.Clamp(flareShare, 0.0, 1.0));
        return Math.Clamp(flares, 1, cartridges - 1);
    }

    /// <summary>When the cartridge at <paramref name="index"/> leaves, in ticks after the first, spread evenly over the programme.</summary>
    public static int ReleaseTick(int index, int cartridges, double programmeSeconds, int ticksPerSecond)
    {
        if (cartridges <= 1 || index <= 0) return 0;
        double step = Math.Max(0.0, programmeSeconds) * ticksPerSecond / (cartridges - 1);
        return (int)Math.Round(Math.Min(index, cartridges - 1) * step);
    }

    /// <summary>
    /// How high a flare still is, as a share of the height it left at: it falls slowly at first and faster after, reaching the ground at
    /// <paramref name="fallSeconds"/> (a fall under its own weight, the drag on a burning pellet left out: a labelled simplification).
    /// </summary>
    public static double HeightShare(double seconds, double fallSeconds)
    {
        if (fallSeconds <= 0) return 0.0;
        double t = Math.Clamp(seconds / fallSeconds, 0.0, 1.0);
        return 1.0 - t * t;
    }

    /// <summary>A flare's size as a share of its first, shrinking as it burns down to <paramref name="least"/> at the end of its life.</summary>
    public static double SizeShare(double seconds, double lifeSeconds, double least)
    {
        if (lifeSeconds <= 0) return least;
        double t = Math.Clamp(seconds / lifeSeconds, 0.0, 1.0);
        return 1.0 - (1.0 - Math.Clamp(least, 0.0, 1.0)) * t;
    }

    /// <summary>
    /// A chaff cloud's width as a share of its full width: it blooms over <paramref name="bloomSeconds"/>, then keeps spreading slowly, thinner,
    /// half as fast again over the rest of its life.
    /// </summary>
    public static double ChaffWidthShare(double seconds, double bloomSeconds, double lifeSeconds)
    {
        if (seconds <= 0) return 0.0;
        if (bloomSeconds <= 0 || seconds >= bloomSeconds)
        {
            double rest = Math.Max(1e-6, lifeSeconds - bloomSeconds);
            return 1.0 + 0.5 * Math.Clamp((seconds - bloomSeconds) / rest, 0.0, 1.0);
        }
        double t = seconds / bloomSeconds;
        return 1.0 - (1.0 - t) * (1.0 - t);
    }

    /// <summary>How plainly a chaff cloud shows: full once bloomed, thinning to nothing at the end of its life.</summary>
    public static double ChaffAlphaShare(double seconds, double bloomSeconds, double lifeSeconds)
    {
        if (seconds <= 0 || seconds >= lifeSeconds) return 0.0;
        if (seconds < bloomSeconds) return seconds / bloomSeconds;
        return 1.0 - (seconds - bloomSeconds) / Math.Max(1e-6, lifeSeconds - bloomSeconds);
    }
}
