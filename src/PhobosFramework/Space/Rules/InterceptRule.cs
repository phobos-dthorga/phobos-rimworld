namespace Phobos.Framework.Space;

/// <summary>When a missile can be fired up at something in orbit from a place (Framework 0.634.0; docs/development/recon-satellites.md, RS23's missile).</summary>
public enum InterceptChance
{
    /// <summary>It is over the place now, with time enough left in its pass for the missile to reach it.</summary>
    Now,
    /// <summary>Not now: on its next pass, or later in this one.</summary>
    Later,
    /// <summary>It orbits higher than the missile climbs.</summary>
    TooHigh,
    /// <summary>It never stands high enough over the place.</summary>
    NeverOver,
}

/// <summary>
/// The anti-satellite missile's sums (Framework 0.634.0; the owner's cards of 12 Dec 2026: hostile owners only, each shot ordered). A missile climbs
/// straight up from its launcher and meets the satellite while it is over that place, so it may be fired only while the pass has the flight's time
/// still to run. No roll: it reaches what it is fired at [A]. Game-free.
/// </summary>
public static class InterceptRule
{
    /// <summary>Whether a thing orbiting at <paramref name="heightMetres"/> is within a missile's reach.</summary>
    public static bool InReach(double heightMetres, double reachMetres) => heightMetres > 0 && heightMetres <= reachMetres;

    /// <summary>
    /// Whether it may be fired now, at <paramref name="clock"/>, at a thing whose pass under way or next rises and sets at those ticks; a thing
    /// that never sets (always over) may be fired at whenever it is within reach.
    /// </summary>
    public static InterceptChance Chance(bool inReach, bool passes, bool always, double clock, double rises, double sets, int flightTicks)
    {
        if (!passes) return InterceptChance.NeverOver;
        if (!inReach) return InterceptChance.TooHigh;
        if (always) return InterceptChance.Now;
        return rises <= clock && sets - clock >= flightTicks ? InterceptChance.Now : InterceptChance.Later;
    }
}
