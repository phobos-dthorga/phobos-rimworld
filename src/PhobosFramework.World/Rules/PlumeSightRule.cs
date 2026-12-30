using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// From how far a works is seen (Framework 0.1021.0, slice hm-s12.3; docs/development/machines-and-chemistry/tall-things.md, HM420 to HM422): by day the top
/// of its smoke or steam, by night its light, each as far as the curve of the ground lets eyes at another height see it
/// (<see cref="FindingRule.HorizonMetres"/>, 3.57 km for the root of each metre). Flat land is taken all round, a simplification. Rain, snow and fog hide
/// it. Game-free; nothing rolled.
/// </summary>
public static class PlumeSightRule
{
    /// <summary>Within this share of that distance they make out what kind of works it is [A].</summary>
    public const double KindShare = 0.5;

    /// <summary>The sky's light, 0 to 1, from which smoke shows [A]: the light at which a mast's red lights go out.</summary>
    public const double DayFrom = 0.5;

    /// <summary>Weather that cuts sight below this share hides it [A], as it lights a mast's red lights; and any rain or snow heavier than <see cref="WetFrom"/>.</summary>
    public const double ClearFrom = 0.75, WetFrom = 0.1;

    /// <summary>How high what shows by day stands, metres: the top of its plume; 0 with no plume.</summary>
    public static double DayMetres(double topMetres, double riseMetres) => riseMetres <= 0 ? 0 : Math.Max(0, topMetres) + riseMetres;

    /// <summary>How high what shows by night stands, metres: the thing itself, where it gives light of its own or carries red lights while it works; else 0.</summary>
    public static double NightMetres(double topMetres, bool shines, bool works, bool redLights) =>
        shines || (works && redLights) ? Math.Max(LeastMetres, topMetres) : 0;

    /// <summary>A light at the ground still stands about as high as the fire's own mouth [A], metres.</summary>
    const double LeastMetres = 2;

    /// <summary>From how far something this high is seen by eyes at a height, km; 0 for nothing to see.</summary>
    public static double ReachKm(double shownMetres, double eyeMetres) => shownMetres <= 0 ? 0 : FindingRule.HorizonMetres(eyeMetres, shownMetres) / 1000.0;

    /// <summary>Whether the weather over it hides it.</summary>
    public static bool Hidden(double rain, double snow, double sight) => rain > WetFrom || snow > WetFrom || sight < ClearFrom;

    /// <summary>Whether eyes this far away see it, and whether they make out what kind it is.</summary>
    public static (bool Seen, bool Kind) Sees(double kilometres, double reachKm) =>
        reachKm <= 0 || kilometres > reachKm ? (false, false) : (true, kilometres <= reachKm * KindShare);
}
