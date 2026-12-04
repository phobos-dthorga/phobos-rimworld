using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// One band on one path by the true sky of today (Radio 0.205.0): what it carries now, for how many hours yet, and when it will next carry something. Hours count from now; nought for
/// <see cref="OpensIn"/> is never within the time looked at, and <see cref="ToTheEnd"/> says that it was still open at the end of it.
/// </summary>
public readonly record struct SkyOpening(HfCarry Now, int HoursLeft, int OpensIn, HfCarry Then, bool ToTheEnd)
{
    public bool IsOpen => Now != HfCarry.None;
}

/// <summary>
/// What an over-the-horizon radar makes of the HF bands (Radio 0.205.0; docs/development/radio-over-the-horizon.md, OH9). It hears its own signal come back through a stretch of sky and so
/// knows that stretch; a path between two others goes through it where it is bent, halfway. Game-free; compiled into the unit tests.
/// </summary>
public static class SkyOpeningRule
{
    /// <summary>
    /// Whether a path's middle lies in the sky a radar looks through, so far from it and along this bearing: half as far out as the ground it sees, as that is where its own signal is bent.
    /// </summary>
    public static bool Through(double middleKm, double bearingDegrees, double facingDegrees, double quarterDegrees, double nearestKm, double farthestKm) =>
        OverHorizonRule.InView(middleKm, bearingDegrees, facingDegrees, quarterDegrees, nearestKm / 2.0, farthestKm / 2.0);

    /// <summary>A band's openings from what it carries now and at each of the hours after.</summary>
    public static SkyOpening Of(IReadOnlyList<HfCarry> hours)
    {
        if (hours.Count == 0) return default;
        int at = 0;
        while (at < hours.Count && hours[at] != HfCarry.None) at++;
        // Open at the last hour looked at: it is known to stay so until then, and no longer.
        if (at == hours.Count) return new SkyOpening(hours[0], at - 1, 0, HfCarry.None, true);
        if (at > 0) return new SkyOpening(hours[0], at, 0, HfCarry.None, false);
        while (at < hours.Count && hours[at] == HfCarry.None) at++;
        return at == hours.Count ? default : new SkyOpening(HfCarry.None, 0, at, hours[at], false);
    }

    /// <summary>The place in a list of bands, from the lowest up, of the one to call on now: the highest that carries speech, or else Morse, as the higher band has the less noise. -1 for none.</summary>
    public static int Best(IReadOnlyList<SkyOpening> bands)
    {
        int best = -1;
        for (int i = 0; i < bands.Count; i++)
            if (bands[i].IsOpen && (best < 0 || bands[i].Now >= bands[best].Now)) best = i;
        return best;
    }
}
