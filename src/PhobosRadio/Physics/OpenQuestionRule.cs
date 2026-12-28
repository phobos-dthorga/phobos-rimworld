using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>What a results paper would like to be told: whether it holds somewhere much colder, hotter, higher or wetter than both places it was written at. Saved by name.</summary>
public enum OpenQuestion { None, Colder, Hotter, Higher, Wetter }

/// <summary>What a place is like all year: its average in °C, its height in metres and its rain in millimetres.</summary>
public readonly record struct PlaceClimate(double Celsius, double Metres, double Millimetres);

/// <summary>
/// The question a joint paper leaves open, and which place answers it (Radio 0.586.0; docs/development/research-letters-and-payback.md, RW22). It is a real one: the figure is worked out from the two
/// places the work was done at, and research done at any place beyond it is the answer. Game-free. [A] How much further is "much": 15 °C, 800 m, 1,000 mm of rain a year.
/// </summary>
public static class OpenQuestionRule
{
    public const double MuchCelsius = 15, MuchMetres = 800, MuchMillimetres = 1000;

    /// <summary>What a place must be below (for colder) or above, rounded so that it reads well and never asks for less than "much".</summary>
    public static double Limit(OpenQuestion question, PlaceClimate one, PlaceClimate other) => question switch
    {
        OpenQuestion.Colder => Math.Floor(Math.Min(one.Celsius, other.Celsius) - MuchCelsius),
        OpenQuestion.Hotter => Math.Ceiling(Math.Max(one.Celsius, other.Celsius) + MuchCelsius),
        OpenQuestion.Higher => Math.Ceiling((Math.Max(one.Metres, other.Metres) + MuchMetres) / 50) * 50,
        OpenQuestion.Wetter => Math.Ceiling((Math.Max(one.Millimetres, other.Millimetres) + MuchMillimetres) / 100) * 100,
        _ => 0,
    };

    /// <summary>Whether research done at a place answers it.</summary>
    public static bool Answers(OpenQuestion question, double limit, PlaceClimate place) => question switch
    {
        OpenQuestion.Colder => place.Celsius <= limit,
        OpenQuestion.Hotter => place.Celsius >= limit,
        OpenQuestion.Higher => place.Metres >= limit,
        OpenQuestion.Wetter => place.Millimetres >= limit,
        _ => false,
    };

    /// <summary>The questions in the order a paper would put them: each paper begins with one of its own.</summary>
    public static IEnumerable<OpenQuestion> Order(int seed)
    {
        int first = (int)((uint)seed % 4u);
        return Enumerable.Range(0, 4).Select(i => (OpenQuestion)(1 + (first + i) % 4));
    }
}
