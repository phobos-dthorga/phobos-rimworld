using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// An aircraft's speed between world tiles in real terms, game-free (Framework 0.559.0; the owner, 9 Dec 2026: the Osprey felt "way, WAY,
/// too fast" on the world map). Vehicle Framework moves an aircraft 0.001 globe units a tick for each point of its flight speed (read from
/// its <c>AerialVehicleInFlight.SetSpeed</c>, 1.7); a tile's middle is about <see cref="TileGlobeUnits"/> from its neighbour's, and a tile is
/// <see cref="WorldScaleRule.KilometresPerTile"/> across. So one point of flight speed is about 151 km/h, and the Osprey's 17.5 flew at
/// about 2,650 km/h against its real cruise of 446.
/// </summary>
public static class WorldFlightSpeedRule
{
    /// <summary>Vehicle Framework's step: globe units a tick for each point of flight speed.</summary>
    public const double GlobeUnitsPerTickPerSpeed = 0.001;

    /// <summary>Ticks in an in-game hour.</summary>
    public const double TicksPerHour = 2500;

    /// <summary>
    /// The distance between two tiles' middles on the game's globe (radius 100), arithmetic: a full globe of 590,492 tiles (read from a save,
    /// docs/development/world-elevation-and-descents.md) gives each 0.2128 square units, a hexagon whose middles are 0.4957 apart. The
    /// game measures its own (<c>PlanetLayer.AverageTileSize</c>) from the mesh; this stands in where no world exists yet, at start-up.
    /// </summary>
    public const double TileGlobeUnits = 0.4957;

    /// <summary>The kilometres an hour one point of flight speed flies, at the given scale.</summary>
    public static double KmhPerSpeed(double kilometresPerTile = WorldScaleRule.KilometresPerTile, double tileGlobeUnits = TileGlobeUnits) =>
        tileGlobeUnits <= 0 ? 0 : GlobeUnitsPerTickPerSpeed * TicksPerHour / tileGlobeUnits * kilometresPerTile;

    /// <summary>The flight speed that flies a real cruise speed in km/h; never negative.</summary>
    public static double SpeedFor(double cruiseKmh, double kilometresPerTile = WorldScaleRule.KilometresPerTile, double tileGlobeUnits = TileGlobeUnits)
    {
        double per = KmhPerSpeed(kilometresPerTile, tileGlobeUnits);
        return per <= 0 || cruiseKmh <= 0 ? 0 : cruiseKmh / per;
    }

    /// <summary>The km/h a flight speed flies; never negative.</summary>
    public static double KmhFor(double flightSpeed, double kilometresPerTile = WorldScaleRule.KilometresPerTile, double tileGlobeUnits = TileGlobeUnits) =>
        Math.Max(0, flightSpeed) * KmhPerSpeed(kilometresPerTile, tileGlobeUnits);

    /// <summary>
    /// What the world fuel burn is multiplied by when the speed changes, so the fuel for a distance stays the author's: Vehicle Framework burns
    /// fuel by the tick, so an aircraft at a sixth of its speed spends six times the ticks on a leg and must burn a sixth as much each tick.
    /// 1 when either speed is not a speed.
    /// </summary>
    public static double FuelFactor(double authoredSpeed, double newSpeed) =>
        authoredSpeed <= 0 || newSpeed <= 0 ? 1 : newSpeed / authoredSpeed;
}
