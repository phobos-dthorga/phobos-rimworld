using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How fast wet things dry in the air (Framework 0.619.0; docs/development/colony-gazette.md, GZ24, the drying rack the owner chose on 12 Dec 2026). Game-free.
/// <para>
/// Water leaves a wet sheet as fast as the air can take it up, and warm air takes up far more: the water vapour air can hold rises steeply with temperature
/// (the saturation vapour pressure, by Tetens' formula, over water and over ice below freezing; textbook physics). So the pace here is that pressure against its
/// value at a mild 20 °C: about half the pace at 10 °C, nearly twice at 30 °C, and a tenth when frozen, where the ice only slowly goes straight to vapour.
/// Simplifications, labelled: the air's own humidity is taken as the same everywhere (the pace is then in proportion to the pressure), wind and sun are left
/// out, and the pace is held under <see cref="MostPace"/>, as sheets that dry too fast cockle.
/// </para>
/// </summary>
public static class DryingRule
{
    /// <summary>The temperature a drying time is given at, °C: a mild room.</summary>
    public const double ReferenceCelsius = 20.0;
    /// <summary>The fastest pace, against a mild room [A].</summary>
    public const double MostPace = 4.0;

    /// <summary>The water vapour air can hold at a temperature, in kPa (Tetens' formula; over ice below 0 °C).</summary>
    public static double VapourPressure(double celsius) =>
        celsius >= 0.0
            ? 0.61078 * Math.Exp(17.27 * celsius / (celsius + 237.3))
            : 0.61078 * Math.Exp(21.875 * celsius / (celsius + 265.5));

    /// <summary>How fast things dry here against a mild room: 1 at 20 °C, more when warmer, nothing while rain or snow falls on them.</summary>
    public static double Pace(double celsius, bool wetted)
    {
        if (wetted || double.IsNaN(celsius)) return 0.0;
        return Math.Min(MostPace, VapourPressure(Math.Max(celsius, -60.0)) / VapourPressure(ReferenceCelsius));
    }

    /// <summary>How far along drying is after some hours at a pace, given how long it takes in a mild room; never past 1, which is dry.</summary>
    public static float Advance(float done, double hours, double hoursAtReference, double pace)
    {
        if (hoursAtReference <= 0.0) return 1f;
        if (hours <= 0.0 || pace <= 0.0) return Clamp(done);
        return Clamp((float)(done + hours * pace / hoursAtReference));
    }

    /// <summary>How far along two lots are once put together, weighed by how many of each: what a stack of half-dry sheets is when wet ones join it.</summary>
    public static float Mix(float doneA, int countA, float doneB, int countB)
    {
        int count = Math.Max(0, countA) + Math.Max(0, countB);
        if (count == 0) return 0f;
        return Clamp((doneA * Math.Max(0, countA) + doneB * Math.Max(0, countB)) / count);
    }

    /// <summary>The hours left to dry at a pace, or infinity where nothing dries.</summary>
    public static double HoursLeft(float done, double hoursAtReference, double pace) =>
        pace <= 0.0 ? double.PositiveInfinity : Math.Max(0.0, (1.0 - Clamp(done)) * hoursAtReference / pace);

    static float Clamp(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
}
