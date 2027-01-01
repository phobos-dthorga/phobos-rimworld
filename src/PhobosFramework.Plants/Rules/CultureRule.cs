using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Something alive that a works keeps (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC81, and the living half of MS22): how a
/// culture grows while it is fed, warm and stirred, how long it comes to no harm once it is not, and how it falls away after that. No dice: it goes by what it was given and
/// nothing else, and the works says the hours left from the first of them. Every figure is authored. Game-free.
/// </summary>
public static class CultureRule
{
    /// <summary>The days it takes to grow from nothing to full strength, fed, warm and stirred. A dead one begins again on this same road.</summary>
    public const double GrowsOverDays = 3;
    /// <summary>The hours it comes to no harm for once it is left, and the days it then takes to fall from full strength to nothing.</summary>
    public const double Grace = 6, FallsOverDays = 1;
    /// <summary>The heat it lives between, °C: colder and it stops, hotter and it is cooked.</summary>
    public const double ColdestCelsius = 10, HottestCelsius = 45;
    /// <summary>Below this strength it gives nothing worth drawing off, and the works says it is starting again.</summary>
    public const double Faint = 0.02;

    /// <summary>Whether the tank is a heat it lives at.</summary>
    public static bool Warm(double celsius) => celsius >= ColdestCelsius && celsius <= HottestCelsius;

    /// <summary>Whether it is being kept: fed, warm, and with the electricity on to stir it.</summary>
    public static bool Kept(bool fed, double celsius, bool powered) => fed && powered && Warm(celsius);

    /// <summary>
    /// How long it has now gone unkept, and how strong it is, after so many hours in which it was kept or was not. Kept, the count goes back to nothing at once: an
    /// hour's cut costs a culture that is fed again nothing at all.
    /// </summary>
    public static (double unkept, double strength) Live(double unkept, double strength, double hours, bool kept)
    {
        if (hours <= 0) return (unkept, strength);
        if (kept) return (0, Math.Min(1, strength + hours / 24 / GrowsOverDays));
        double now = unkept + hours, falling = Math.Min(hours, Math.Max(0, now - Grace));
        return (now, Math.Max(0, strength - falling / 24 / FallsOverDays));
    }

    /// <summary>The hours left before it begins to weaken, or 0 once it has begun to.</summary>
    public static double HoursOfGrace(double unkept) => Math.Max(0, Grace - unkept);

    /// <summary>The hours a culture of this strength has left before there is nothing of it, once it has begun to weaken.</summary>
    public static double HoursLeft(double strength) => Math.Max(0, strength * FallsOverDays * 24);
}
