using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A crew of aircraft going from tile to tile along a line (Framework 0.896.0; docs/development/world-lines.md, WL19). Game-free. It flies at the speed the aircraft has between places, straight over
/// whatever lies below, and burns what it burns in flight.
/// </summary>
public static class AirHopRule
{
    /// <summary>The ticks one tile takes at this flight speed; 0 for one that cannot fly.</summary>
    public static double TicksPerTile(double flightSpeed) => flightSpeed <= 0 ? 0 : Math.Max(1, 1 / (WorldFlightSpeedRule.TilesPerTickPerSpeed * flightSpeed));

    /// <summary>Whether a tank holds enough for so many tiles and what is kept besides.</summary>
    public static bool Reaches(double fuel, double kept, double perTick, double ticksPerTile, double tiles) =>
        perTick <= 0 || fuel - Math.Max(0, kept) >= perTick * ticksPerTile * Math.Max(0, tiles);
}
