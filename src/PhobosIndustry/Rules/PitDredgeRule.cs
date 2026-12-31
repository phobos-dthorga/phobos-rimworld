using System;

namespace Phobos.Industry.Rules;

/// <summary>A dredger on a pit's floor: how many people it takes, how many times as fast they dig with it, and the part of that it gives now, for its power and its teeth. None: nothing.</summary>
public readonly record struct PitDredge(double Crew, double Times, double Share);

/// <summary>A pit's hands in days of one person, and how much of that is the dredger's doing.</summary>
public readonly record struct PitHands(double All, double Dredged);

/// <summary>
/// The dredger of a pit (D'thorga Industry 0.18.0; docs/development/world/open-cut.md, HM376 to HM378). Game-free, with tests. How its teeth blunt is the Framework's ToolWearRule, as for a digging vehicle.
/// </summary>
public static class PitDredgeRule
{
    /// <summary>What the field holds in all for a pit with a dredger, in kilograms: so many times what the seed laid there, less what earlier pits took. Never less than was open before.</summary>
    public static double Deeper(double whole, double times, double dugBefore, double open) => Math.Max(open, whole * Math.Max(1.0, times) - Math.Max(0.0, dugBefore));

    /// <summary>What its teeth have left, 0 to 1, after so many kilograms.</summary>
    public static double Teeth(double worn, double lasts) => lasts <= 0.0 ? 1.0 : Math.Clamp(1.0 - worn / lasts, 0.0, 1.0);

    /// <summary>What of a day's digging went through its wheel, in kilograms.</summary>
    public static double Through(double brought, double dredged, double hands) => hands <= 0.0 ? 0.0 : Math.Max(0.0, brought) * Math.Clamp(dredged / hands, 0.0, 1.0);
}
