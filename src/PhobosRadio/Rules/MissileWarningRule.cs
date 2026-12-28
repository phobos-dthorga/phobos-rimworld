using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How long before it lands a radar at the target sees a missile coming (Framework 0.850.0; LC23c in docs/development/launch-control.md). The missile is
/// followed along its flight, and the first moment the radar's own sum (<see cref="SkyRule.SeesTiles"/>: its reach for something that small, never past
/// the horizon) covers the ground still between them is when the warning begins. A ballistic missile climbs over the horizon early and is small and
/// fast, so its size decides; a cruise missile stays under the horizon until it is near. High ground is left out [a simplification]: it would only
/// shorten the warning. Game-free, nothing rolled.
/// </summary>
public static class MissileWarningRule
{
    /// <summary>How finely the flight is followed: each step a share of it (authored; a third of a minute of a 3,000 km flight's 14).</summary>
    public const int Steps = 400;

    /// <summary>
    /// The ticks left when a radar at the target first sees it; 0 when it never does. <paramref name="heightKm"/> gives its height at a share of its
    /// flight, 0 to 1; <paramref name="radarTiles"/> is how far the radar sees something of <see cref="SkyRule.WrittenFor"/> square metres.
    /// </summary>
    public static int Ticks(double groundKm, int flightTicks, Func<double, double> heightKm, double radarTiles, double squareMetres)
    {
        if (groundKm <= 0.0 || flightTicks <= 0 || radarTiles <= 0.0) return 0;
        for (int i = 0; i < Steps; i++)
        {
            double share = i / (double)Steps, tilesLeft = groundKm * (1.0 - share) / WorldScaleRule.KilometresPerTile;
            if (tilesLeft <= SkyRule.SeesTiles(radarTiles, heightKm(share) * 1000.0, squareMetres)) return (int)Math.Round(flightTicks * (1.0 - share));
        }
        return 0;
    }
}
