using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// Mapping the sky by its hydrogen, a strip at a time (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL1 and HL4). Game-free.
/// <para>
/// The map is the whole sky: <see cref="Columns"/> places round it and <see cref="Rows"/> strips from the north pole of the sky down. What is known of a strip is one number, its
/// <b>weight</b>: the seconds spent on each place ÷ the square of the telescope's noise in kelvin. By the radiometer equation the smallest thing heard is then 1 ÷ √(width · weight), and
/// looks by different telescopes simply add, each worth what its own noise lets it be.
/// </para>
/// </summary>
public static class SkySurveyRule
{
    public const int Columns = 180, Rows = 60;
    /// <summary>The line's own frequency, in MHz, and light's speed, in km/s.</summary>
    public const double LineMHz = 1420.40575, LightKms = 299792.458;
    /// <summary>The width one channel of the map takes, in Hz: <see cref="Galaxy.ChannelKms"/> of speed.</summary>
    public const double ChannelHz = LineMHz * 1e6 * Galaxy.ChannelKms / LightKms;

    /// <summary>The radiometer equation: the smallest thing heard, in kelvin, after so many seconds at such a noise in such a width.</summary>
    public static double NoiseK(double systemK, double widthHz, double seconds) => widthHz <= 0 || seconds <= 0 ? double.PositiveInfinity : systemK / Math.Sqrt(widthHz * seconds);

    /// <summary>What one strip is worth: the time goes round all its places, less the part of it the planet stands in the way.</summary>
    public static double Weight(double systemK, double hours, double shareSeen) => systemK <= 0 ? 0 : hours * 3600 * shareSeen / Columns / (systemK * systemK);

    /// <summary>
    /// How many hours a telescope can listen with nobody to send its strips to before its memory is full (Radio 0.256.0, the planner's needs):
    /// as many whole strips as the memory holds, each the hours it takes.
    /// </summary>
    public static double HoursItHolds(double memoryBits, double stripBits, double hoursPerStrip) =>
        memoryBits <= 0 || stripBits <= 0 || hoursPerStrip <= 0 ? 0 : Math.Floor(memoryBits / stripBits) * hoursPerStrip;

    /// <summary>The noise left in a channel of a strip so well known, in kelvin.</summary>
    public static double NoiseOf(double weight) => weight <= 0 ? double.PositiveInfinity : 1 / Math.Sqrt(ChannelHz * weight);

    /// <summary>How wide a dish hears on this line, in degrees: 70 times the wavelength over its width.</summary>
    public static double BeamDegrees(double dishMetres) => dishMetres <= 0 ? 180 : Math.Min(180, 70 * (LightKms / 1000 / LineMHz) / dishMetres);

    /// <summary>The frequency a line of this speed is heard on, in MHz: gas going away (above 0) is heard lower.</summary>
    public static double HeardMHz(double speedKms) => LineMHz * (1 - speedKms / LightKms);

    /// <summary>The direction of a place on the map.</summary>
    public static Vec3 Direction(double column, double row)
    {
        double round = 2 * Math.PI * (column + 0.5) / Columns, up = Math.PI / 2 - Math.PI * (row + 0.5) / Rows;
        return new Vec3(Math.Cos(up) * Math.Cos(round), Math.Sin(up), Math.Cos(up) * Math.Sin(round));
    }

    /// <summary>Where a direction lies on the map.</summary>
    public static (double Column, double Row) Spot(Vec3 direction)
    {
        Vec3 d = direction.Normalized;
        double round = Math.Atan2(d.Z, d.X);
        if (round < 0) round += 2 * Math.PI;
        return (round / (2 * Math.PI) * Columns - 0.5, (Math.PI / 2 - Math.Asin(Math.Clamp(d.Y, -1, 1))) / Math.PI * Rows - 0.5);
    }

    /// <summary>How far a strip lies from the sky's equator, in degrees: above 0 to the north.</summary>
    public static double HeightDegrees(int row) => 90.0 - 180.0 * (row + 0.5) / Rows;

    public static int RowOf(Vec3 direction) => Math.Clamp((int)Math.Round(Spot(direction).Row), 0, Rows - 1);

    /// <summary>
    /// The strip to look along next: the least known one of those not yet known well enough, counting what is on its way; among equals the one nearest the sky's middle, so the map grows
    /// outwards. −1 once every strip is known well enough.
    /// </summary>
    public static int Next(IReadOnlyList<double> weights, double enough)
    {
        int best = -1;
        for (int row = 0; row < Rows; row++)
        {
            if (weights[row] >= enough * 0.999) continue;
            if (best < 0 || weights[row] < weights[best] * 0.999 || weights[row] <= weights[best] * 1.001 && Math.Abs(row - 29.4) < Math.Abs(best - 29.4)) best = row;
        }
        return best;
    }

    /// <summary>How much of the galaxy's plane lies in strips that are known at all, 0 to 1.</summary>
    public static double PlaneKnown(Galaxy galaxy, IReadOnlyList<double> weights)
    {
        int known = 0;
        const int Looks = 180;
        for (int i = 0; i < Looks; i++)
            if (weights[RowOf(galaxy.OnPlane(2 * Math.PI * i / Looks))] > 0) known++;
        return known / (double)Looks;
    }

    /// <summary>Whether a cloud stands out of the noise of the strip it lies in: five times above it, as is the custom, over the few channels it fills.</summary>
    public static bool Shows(GalaxyCloud cloud, double weight) => weight > 0 && cloud.PeakK >= 5 * NoiseOf(weight) / Math.Sqrt(5);

    /// <summary>The noise at one place and channel of a map so well known: always the same for the same place, so the grain does not crawl. About −3 to 3, as many times the noise.</summary>
    public static double Grain(int column, int row, int channel)
    {
        uint h = unchecked((uint)(column * 73856093 ^ row * 19349663 ^ channel * 83492791));
        double all = 0;
        for (int i = 0; i < 4; i++)
        {
            h = unchecked((h ^ h >> 15) * 2246822519u + 3266489917u);
            h ^= h >> 13;
            all += h / (double)uint.MaxValue;
        }
        // Four even dice summed, near enough to a bell: mean 2, spread the root of a third.
        return (all - 2) * 1.7320508;
    }
}
