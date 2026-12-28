using System;

namespace Phobos.Framework.Rules;

/// <summary>Whom a missile is laid to by those it struck (WM34; the owner's card wm-laid-to: "By what was seen, with suspicion, else nobody"). Saved nowhere.</summary>
public enum LaidTo
{
    /// <summary>They saw nothing of where it came from, and know of nobody's missiles.</summary>
    Nobody,
    /// <summary>They did not see it leave, but know that the one who fired it holds such missiles.</summary>
    Suspicion,
    /// <summary>They saw where it came from.</summary>
    Seen,
}

/// <summary>
/// Whether a radar sees a missile well enough to say where it was fired from (Framework 0.973.0; WM33 in docs/development/strategic-submarine-world.md), by the radar's
/// own sums (<see cref="SkyRule.SeesTiles"/>). A ballistic missile's path is a known curve, so a radar that sees any of it can work back to where it began, as early
/// warning radars do; while its motor burns the whole missile is in sight, and after that only its small warhead. A cruise missile turns and hugs the ground, so it gives
/// its launch place away only to a radar that sees it near there. Game-free; nothing rolled.
/// </summary>
public static class LaunchSightRule
{
    /// <summary>A warhead's radar size once its motor has burnt out, and a cruise missile's, in m² [authored]: small, smaller than a fighter.</summary>
    public const double WarheadSquareMetres = 0.1;

    /// <summary>The whole missile's radar size while its motor burns, in m² [authored]: a body some ten metres long, seen from the side.</summary>
    public const double BurningSquareMetres = 3.0;

    /// <summary>How long a medium-range missile's motor burns, in minutes [authored].</summary>
    public const double BurnMinutes = 2.0;

    /// <summary>How near to where it was fired a cruise missile must be seen to give that place away, in tiles [authored: 60 km].</summary>
    public const double CruiseTiles = 2.0;

    /// <summary>How finely the path is followed: each step a share of it.</summary>
    public const int Steps = 60;

    /// <summary>
    /// The first share of its flight at which the radar sees it, or null when it never does. <paramref name="tilesAway"/> gives how far from the radar the ground under
    /// the missile is at a share of its flight, and <paramref name="heightKm"/> how high it is there.
    /// </summary>
    public static double? FirstSeen(double radarTiles, double groundKm, double flightMinutes, bool cruise, Func<double, double> tilesAway, Func<double, double> heightKm)
    {
        if (radarTiles <= 0 || groundKm <= 0) return null;
        double tiles = groundKm / WorldScaleRule.KilometresPerTile;
        double last = cruise ? Math.Min(1, CruiseTiles / tiles) : 1;
        for (int i = 0; i <= Steps; i++)
        {
            double share = last * i / Steps;
            double size = !cruise && share * flightMinutes <= BurnMinutes ? BurningSquareMetres : WarheadSquareMetres;
            if (tilesAway(share) <= SkyRule.SeesTiles(radarTiles, heightKm(share) * 1000.0, size)) return share;
        }
        return null;
    }

    /// <summary>Whom a missile is laid to: by what was seen, else by what is known, else nobody. Never a third side: nothing here can name one.</summary>
    public static LaidTo Laid(bool sawItLeave, bool knowsOfSuch) => sawItLeave ? LaidTo.Seen : knowsOfSuch ? LaidTo.Suspicion : LaidTo.Nobody;
}
