using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// An aircraft's speed between world tiles in real terms, game-free (Framework 0.559.0; the owner, 9 Dec 2026: the Osprey felt "way, WAY,
/// too fast" on the world map). Vehicle Framework moves an aircraft <see cref="TilesPerTickPerSpeed"/> tiles a tick for each point of its
/// flight speed: its <c>AerialVehicleInFlight.SetSpeed</c> adds 0.001 × speed ÷ the leg's length to the leg's progress each tick, and the
/// length comes from <c>Ext_Math.SphericalDistance</c>, which returns tiles (<c>WorldGrid.ApproxDistanceInTiles</c>), read from Vehicle
/// Framework 1.7. A tile is <see cref="WorldScaleRule.KilometresPerTile"/> across, so one point of flight speed is 75 km/h, and the Osprey's
/// 17.5 flew at about 1,310 km/h against its real cruise of 446.
/// Framework 0.679.0: until then this counted the leg in globe units rather than tiles, so every aircraft flew at about half its real
/// speed (the C-17 at about 410 km/h against its 830, measured in the owner's save of 14 Dec 2026).
/// </summary>
public static class WorldFlightSpeedRule
{
    /// <summary>Vehicle Framework's step: tiles a tick for each point of flight speed. Air combat and reach read the same figure.</summary>
    public const double TilesPerTickPerSpeed = 0.001;

    /// <summary>Ticks in an in-game hour.</summary>
    public const double TicksPerHour = 2500;

    /// <summary>The kilometres an hour one point of flight speed flies, at the given scale.</summary>
    public static double KmhPerSpeed(double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        Math.Max(0, TilesPerTickPerSpeed * TicksPerHour * kilometresPerTile);

    /// <summary>The flight speed that flies a real cruise speed in km/h; never negative.</summary>
    public static double SpeedFor(double cruiseKmh, double kilometresPerTile = WorldScaleRule.KilometresPerTile)
    {
        double per = KmhPerSpeed(kilometresPerTile);
        return per <= 0 || cruiseKmh <= 0 ? 0 : cruiseKmh / per;
    }

    /// <summary>The km/h a flight speed flies; never negative.</summary>
    public static double KmhFor(double flightSpeed, double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        Math.Max(0, flightSpeed) * KmhPerSpeed(kilometresPerTile);

    /// <summary>
    /// What the world fuel burn is multiplied by when the speed changes, so the fuel for a distance stays the author's: Vehicle Framework burns
    /// fuel by the tick, so an aircraft at a sixth of its speed spends six times the ticks on a leg and must burn a sixth as much each tick.
    /// 1 when either speed is not a speed.
    /// </summary>
    public static double FuelFactor(double authoredSpeed, double newSpeed) => Share(authoredSpeed, newSpeed);

    /// <summary>
    /// What a point of flight speed in an author's terms comes to in the aircraft's new ones (Framework 0.1007.4). 1 when either speed is not a speed.
    /// </summary>
    public static double Share(double authoredSpeed, double newSpeed) =>
        authoredSpeed <= 0 || newSpeed <= 0 ? 1 : newSpeed / authoredSpeed;

    /// <summary>
    /// A speed with its upgrades counted in the measure of the speed they add to. An upgrade is written as a flat amount on its author's own
    /// speed (+1 on 10, "about 10% faster"), and Vehicle Framework adds that amount last, whatever the speed has become: on the SuperCobra's real
    /// 3.65 the same +1 was 27% (PV9). <paramref name="withOffsets"/> is the speed after it was added, <paramref name="offsets"/> what was added.
    /// </summary>
    public static double WithUpgrades(double withOffsets, double offsets, double share) => withOffsets + offsets * (share - 1);
}
