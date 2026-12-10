using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>A pulsar of a world's sky: its beat, the gas between here and there (its dispersion, in parsecs to the cubic centimetre), its strength at 1,400 MHz and its pulse.</summary>
public sealed record Pulsar(int Number, Vec3 Direction, double PeriodMs, double Dispersion, double FluxMJy, double Width, int Shape)
{
    public bool Fast => PeriodMs < 20;
    /// <summary>How far off it is, in light-years, from its dispersion: 0.03 electrons in a cubic centimetre on the way [the usual single figure].</summary>
    public double LightYears => Dispersion / 0.03 * 3.2616;
    /// <summary>Its own name, by where it stands, as real ones have: J and its hours and minutes round the sky, then its degrees.</summary>
    public string Code
    {
        get
        {
            double round = Math.Atan2(Direction.Z, Direction.X) / (2 * Math.PI);
            int minutes = (int)((round - Math.Floor(round)) * 1440) % 1440, degrees = (int)Math.Truncate(TelescopeRule.DeclinationDegrees(Direction));
            return $"J{minutes / 60:00}{minutes % 60:00}{(Direction.Y < 0 ? '-' : '+')}{Math.Abs(degrees):00}";
        }
    }
}

/// <summary>
/// A world's pulsars, and how they are found and timed (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT4 and HT5). Game-free.
/// <para>Fifty a world, from its seed, near its galaxy's plane, each four fifths as strong as the last [authored]. The beat, the smear and the strength above the noise are the textbook's:
/// a low note arrives 4.15 ms × dispersion × (f₁⁻² − f₂⁻²) late, f in GHz.</para>
/// </summary>
public static class PulsarRule
{
    public const int Count = 50;
    /// <summary>The width listened in, in Hz, its two edges, in MHz, and how many times over the noise one must stand.</summary>
    public const double WidthHz = 3e8, LowMHz = 1250, HighMHz = 1550, Sure = 8;

    public static IReadOnlyList<Pulsar> Of(int seed, Galaxy galaxy)
    {
        var made = new List<Pulsar>(Count);
        for (int i = 0; i < Count; i++)
        {
            var dice = new SkyDice(seed, 1000 + i);
            bool fast = i >= 14 && i % 4 == 2;
            // Thickest towards the galaxy's middle, and within some degrees of its plane; the old fast ones stray farther.
            double longitude = dice.Between(0, 1) < 0.55 ? dice.Bell() * 0.7 : dice.Between(0, 2 * Math.PI), latitude = dice.Bell() * (fast ? 22 : 11) * Math.PI / 180;
            double beat = fast ? Math.Exp(dice.Between(Math.Log(1.5), Math.Log(12))) : Math.Exp(dice.Between(Math.Log(90), Math.Log(2300)));
            made.Add(new Pulsar(i, galaxy.Toward(longitude, latitude), beat, dice.Between(12, 90) + dice.Between(0, 1) * dice.Between(0, 1) * 320, 300 * Math.Pow(0.8, i),
                fast ? dice.Between(0.05, 0.11) : dice.Between(0.025, 0.06), dice.Below(3)));
        }
        return made;
    }

    /// <summary>How many times over the noise it stands where <paramref name="weight"/> (<see cref="TelescopeRule.PulsarWeight"/>) has been listened.</summary>
    public static double Stands(Pulsar pulsar, double weight) => weight <= 0 ? 0 : pulsar.FluxMJy / 1000 * Math.Sqrt(2 * WidthHz * weight / pulsar.Width);

    /// <summary>The same from pointing one telescope at it for so many hours.</summary>
    public static double Stands(Pulsar pulsar, double litMetres, double systemK, double hours) =>
        Stands(pulsar, hours * 3600 / Math.Pow(TelescopeRule.SefdJy(litMetres, systemK), 2));

    /// <summary>How many tapes it takes to time one as a clock, by how it stands in one of them: 0 for one too faint for this telescope.</summary>
    public static int TapesToTime(double stands) => stands < 5 ? 0 : Math.Clamp((int)Math.Ceiling(160 / stands), 2, 8);

    /// <summary>How much later its low notes arrive than its high ones, in milliseconds.</summary>
    public static double SmearMs(double dispersion, double lowMHz, double highMHz) => 4.15 * dispersion * (1e6 / (lowMHz * lowMHz) - 1e6 / (highMHz * highMHz));

    /// <summary>The shape of one pulse: how strong it is at a place of its turn (0 to 1), its highest peak about 1.</summary>
    public static double Pulse(Pulsar pulsar, double turn)
    {
        double w = pulsar.Width / 2.5;
        return pulsar.Shape switch
        {
            0 => Hump(0.5, w, 1) + Hump(0.5 + w * 1.6, w * 0.7, 0.45),
            1 => Hump(0.4, w * 0.7, 1) + Hump(0.8, w * 1.5, 0.45),
            _ => Hump(0.5 - w * 1.4, w * 0.8, 0.8) + Hump(0.5 + w * 1.3, w * 0.8, 1) + Hump(0.02, w, 0.25),
        };

        double Hump(double at, double wide, double high)
        {
            double off = Math.Abs(at - turn);
            off -= Math.Floor(off);
            off = Math.Min(off, 1 - off);
            return high * Math.Exp(-off * off / (2 * wide * wide));
        }
    }

    /// <summary>The shortest turn, in seconds, in which no second holds more than two of its brightenings. One, two or three of them make a turn, unevenly spaced.</summary>
    public static double LeastTurnSeconds(Pulsar pulsar) => pulsar.Shape switch { 0 => 0.5, 1 => 1.0, _ => 2.2 };

    /// <summary>How many times slower than it is a pulsar must be shown as light, so that nothing flashes more than twice in any second: faster flashing can harm people.</summary>
    public static int ShownSlower(Pulsar pulsar) => Math.Max(1, (int)Math.Ceiling(LeastTurnSeconds(pulsar) * 1000 / pulsar.PeriodMs));
}
