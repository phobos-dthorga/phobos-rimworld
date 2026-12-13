using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How far a vehicle's picture spreads past the cells it occupies, game-free (Framework 0.77.0, the owner's report of 11 Nov 2026: a
/// tuning rig could not reach aircraft). A helicopter three cells wide is drawn twelve wide, so its rotor sweeps four and a half cells past
/// its footprint each side, and a station placed clear of it is out of a reach measured from the footprint. Measuring from the drawn
/// extent instead puts anything under the wings or the rotor within reach.
/// </summary>
public static class ReachRule
{
    /// <summary>Whole cells the picture spreads past the footprint on each side, along one axis: none when it is drawn no wider.</summary>
    public static int Margin(double drawnCells, int footprintCells) =>
        drawnCells <= footprintCells ? 0 : (int)Math.Ceiling((drawnCells - footprintCells) / 2.0 - 1e-6);

    /// <summary>
    /// Whether a vehicle is too big to be worked at a dyno bay, and so has its tunes, grades and overhauls worked where it stands (Framework
    /// 0.557.0; owner, 9 Dec 2026: "For really large vehicles, particularly ones like the Globemaster ... disable the requirement of the Dyno
    /// Bay"). Its footprint's longer side reaches the setting's length; a length of 0 or less turns this off.
    /// </summary>
    public static bool TooBigForBay(int sizeX, int sizeZ, int length) => length > 0 && Math.Max(sizeX, sizeZ) >= length;

    /// <summary>
    /// How many tiles an aircraft can still fly on the fuel aboard (Framework 0.114.1; the owner's report of 16 Nov 2026: no range line on an
    /// aircraft in flight). Vehicle Framework's own launch planner (CompVehicleLauncher.FuelNeededToLaunchAtDist, read in its 1.7 build) needs
    /// rate x multiplier x tiles / (0.001 x flight speed) fuel for a flight of so many tiles; this is that, turned round. 0 when it cannot fly
    /// or burns nothing it can measure.
    /// </summary>
    public static double FlightTiles(double fuel, double flightSpeed, double ratePerTick, double worldMultiplier)
    {
        double burn = ratePerTick * worldMultiplier;
        if (fuel <= 0 || flightSpeed <= 0 || burn <= 0) return 0;
        return fuel * Phobos.Framework.Rules.WorldFlightSpeedRule.TilesPerTickPerSpeed * flightSpeed / burn;
    }

    /// <summary>
    /// The angle, in radians at the planet's centre, that so many tiles of flight spans (Framework 0.114.3), from the game's own
    /// conversion (tiles = angle x planet radius / average tile size, so tiles per radian is that ratio). At pi or more the range
    /// covers the whole planet, and there is no circle to draw: see <see cref="CoversPlanet"/>.
    /// </summary>
    public static double FlightAngle(double tiles, double tilesPerRadian) =>
        tiles <= 0 || tilesPerRadian <= 0 ? 0 : tiles / tilesPerRadian;

    /// <summary>Whether a flight range of this angle reaches every point on the planet (half way round is the farthest any point is).</summary>
    public static bool CoversPlanet(double angle) => angle >= Math.PI;
}
