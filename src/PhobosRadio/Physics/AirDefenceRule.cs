using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The arithmetic of a surface-to-air missile battery (Radio 0.85.0; docs/development/radar-and-air-defence.md, rows RD10 and RD11; the
/// owner's cards of 30 Nov 2026). Game-free, so a next game could take it as it stands.
/// </summary>
public static class AirDefenceRule
{
    /// <summary>
    /// Whether a target at this slant range and height lies inside a launcher's envelope: no closer than its minimum range (the missile
    /// has to arm and turn), no farther than its maximum, and between its lowest and highest heights.
    /// </summary>
    public static bool InEnvelope(double slantMetres, double heightMetres, double minMetres, double maxMetres, double minHeight, double maxHeight) =>
        slantMetres >= minMetres && slantMetres <= maxMetres && heightMetres >= minHeight && heightMetres <= maxHeight;

    /// <summary>The ground distance at which a target at this height is this slant range away (0 when the height alone is farther).</summary>
    public static double GroundMetresAt(double slantMetres, double heightMetres) =>
        slantMetres <= heightMetres ? 0.0 : Math.Sqrt(slantMetres * slantMetres - heightMetres * heightMetres);

    /// <summary>
    /// How much of an inbound target's way, in ground metres, lies inside an envelope as it closes from <paramref name="fromMetres"/> out
    /// to the launcher: none if its height is outside the envelope's heights; otherwise the stretch between the ground distances of the
    /// envelope's maximum and minimum slant ranges, cut at where it was first seen.
    /// </summary>
    public static double WindowMetres(double fromMetres, double heightMetres, double minMetres, double maxMetres, double minHeight, double maxHeight)
    {
        if (heightMetres < minHeight || heightMetres > maxHeight || fromMetres <= 0) return 0.0;
        double far = Math.Min(fromMetres, GroundMetresAt(maxMetres, heightMetres));
        double near = GroundMetresAt(minMetres, heightMetres);
        return Math.Max(0.0, far - near);
    }

    /// <summary>
    /// How many missiles a battery can fire in a window of this many ticks: each channel fires, waits its missile's flight and fires again
    /// (shoot-look-shoot), no more than the missiles loaded.
    /// </summary>
    public static int ShotsInWindow(double windowTicks, double cycleTicks, int channels, int missiles)
    {
        if (windowTicks <= 0 || channels <= 0 || missiles <= 0) return 0;
        int perChannel = 1 + (int)Math.Floor(windowTicks / Math.Max(1.0, cycleTicks));
        return Math.Min(missiles, perChannel * channels);
    }

    /// <summary>
    /// A shot's chance to hit: the system's single-shot kill probability, times the target's own factor (its evasion and countermeasures),
    /// times what jamming leaves the guidance, plus what a watch adds; never certain, never hopeless (2 % to 98 %).
    /// </summary>
    public static double HitChance(double singleShotKill, double targetFactor, double jammingFactor, double watchBonus)
    {
        double chance = singleShotKill * Math.Clamp(targetFactor, 0.0, 1.0) * Math.Clamp(jammingFactor, 0.0, 1.0) + watchBonus;
        return Math.Clamp(chance, 0.02, 0.98);
    }

    /// <summary>
    /// A held raid's points after this many hits: each hit takes out the raiders a missile accounts for (a pod, an aircraft's share), at the
    /// raid's points a raider. Never below zero.
    /// </summary>
    public static double PointsAfterHits(double points, int hits, double raidersPerHit, double pointsPerRaider) =>
        Math.Max(0.0, points - Math.Max(0, hits) * raidersPerHit * pointsPerRaider);

    /// <summary>How many missiles a launcher has on its rails of those it holds (Radio 0.192.0, RU31): the rails are filled before its rack.</summary>
    public static int OnRails(int held, int rails) => Math.Clamp(held, 0, Math.Max(0, rails));

    /// <summary>How many places on its rack are drawn filled, with so many missiles to a place.</summary>
    public static int FilledRackPlaces(int held, int rails, int places, int missilesAPlace)
    {
        int racked = Math.Max(0, held - Math.Max(0, rails));
        return Math.Min(places, (racked + Math.Max(1, missilesAPlace) - 1) / Math.Max(1, missilesAPlace));
    }
}
