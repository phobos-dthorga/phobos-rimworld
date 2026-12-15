using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of ice on an outdoor wire or structure (Framework 0.730.0; first for the great VLF station's arrays,
/// docs/development/submarine-signals.md, VL8). Every figure is authored [A], shaped by what is known [I]: freezing rain builds the worst glaze, a
/// few millimetres an hour; wet snow sticks only near freezing; dry snow in deep cold blows off; ice melts in a thaw and is shed by heating.
/// </summary>
public sealed class IcingFigures
{
    /// <summary>The glaze freezing rain builds at full rain, mm an hour.</summary>
    public double RainMmAnHour = 4.0;
    /// <summary>What wet snow builds at full snow, mm an hour.</summary>
    public double WetSnowMmAnHour = 2.0;
    /// <summary>The coldest rain still freezes on contact (supercooled), °C.</summary>
    public double RainColdestC = -12.0;
    /// <summary>The coldest snow is still wet enough to stick, °C.</summary>
    public double WetSnowColdestC = -3.0;
    /// <summary>Above this nothing builds and ice melts, °C.</summary>
    public double WarmestC = 1.0;
    /// <summary>What a thaw melts, mm an hour for each degree above <see cref="WarmestC"/>.</summary>
    public double MeltMmAnHourADegree = 1.0;
    /// <summary>What heating sheds, mm an hour.</summary>
    public double HeatingMmAnHour = 6.0;
    /// <summary>The ice that puts it out of use, mm.</summary>
    public double DetunesAtMm = 6.0;

    /// <summary>The figures as authored.</summary>
    public static readonly IcingFigures Standard = new();
}

/// <summary>
/// How ice builds on, and leaves, an outdoor wire or structure, hour by hour, from the place's own temperature, rain and snow (honest data: the
/// game's weather, never a roll). Game-free; the caller keeps the millimetres and gives each hour's conditions.
/// </summary>
public static class IcingRule
{
    /// <summary>The ice that builds in one hour, in mm: rain freezes on contact from just above freezing down to deep cold; snow sticks only while wet.</summary>
    public static double BuildsMm(IcingFigures f, double tempC, double rainRate, double snowRate)
    {
        if (tempC > f.WarmestC) return 0.0;
        double rain = tempC >= f.RainColdestC ? Math.Max(0.0, rainRate) * f.RainMmAnHour : 0.0;
        double snow = tempC >= f.WetSnowColdestC ? Math.Max(0.0, snowRate) * f.WetSnowMmAnHour : 0.0;
        return rain + snow;
    }

    /// <summary>The ice that leaves in one hour, in mm: a thaw melts it by the degree above freezing; heating sheds it, and also keeps new ice from forming.</summary>
    public static double LeavesMm(IcingFigures f, double tempC, bool heated) =>
        (tempC > f.WarmestC ? (tempC - f.WarmestC) * f.MeltMmAnHourADegree : 0.0) + (heated ? f.HeatingMmAnHour : 0.0);

    /// <summary>The ice after one hour, in mm, never below nothing.</summary>
    public static double Step(IcingFigures f, double iceMm, double tempC, double rainRate, double snowRate, bool heated)
    {
        double builds = heated ? 0.0 : BuildsMm(f, tempC, rainRate, snowRate);
        return Math.Max(0.0, iceMm + builds - LeavesMm(f, tempC, heated));
    }

    /// <summary>Whether so much ice puts it out of use (an aerial detuned, a mechanism stuck).</summary>
    public static bool OutOfUse(IcingFigures f, double iceMm) => iceMm >= f.DetunesAtMm;

    /// <summary>The hours heating takes to shed so much ice, in the cold (no thaw helping), rounded up; 0 with none.</summary>
    public static int HoursToShed(IcingFigures f, double iceMm) =>
        iceMm <= 0.0 || f.HeatingMmAnHour <= 0.0 ? 0 : (int)Math.Ceiling(iceMm / f.HeatingMmAnHour);
}
