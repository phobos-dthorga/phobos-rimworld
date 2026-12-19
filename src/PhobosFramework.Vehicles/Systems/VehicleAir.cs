using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Thin air (Framework 0.132.0; docs/development/vehicle-altitude-and-turbines.md): the height a vehicle stands or flies at, the
/// air's pressure there and what it does to its engines and its cooling. Split out of <see cref="CompPhobosVehicleSystems"/> by
/// concern (Framework 0.804.1, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleAir
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleAir(CompPhobosVehicleSystems comp) => this.comp = comp;

    // ---- Thin air (Framework 0.132.0; docs/development/vehicle-altitude-and-turbines.md) ----

    /// <summary>How high the vehicle stands, in metres above the sea: its map's tile, or its caravan's. 0 with the player's setting off.
    /// A local map has no height of its own. Derived, never saved.</summary>
    public float Elevation { get; private set; }

    /// <summary>The air's pressure here as a share of sea level's, for an engine that breathes it; 1 at the sea, with the setting off,
    /// and for an electric motor or a thruster. A turbine's output and a rotor's lift read it.</summary>
    public float AirPressure { get; private set; } = 1f;

    /// <summary>The share of its rated power thin air leaves the engine here: 1 at the sea and for a turbocharged engine below the
    /// height it holds power to. The drivetrain model takes it as lost power (step S4's way), where the vehicle has the full model.</summary>
    public float AirPowerFactor { get; private set; } = 1f;

    /// <summary>How well the air here carries a radiator's heat away, as a share of sea level's.</summary>
    public float AirCooling { get; private set; } = 1f;

    PlanetTile airTile = PlanetTile.Invalid;
    bool airRead;

    internal void RefreshAir(VehiclePawn vehicle, Vehicles.World.VehicleCaravan? caravan)
    {
        if (!VehicleSystemsMod.Settings.thinAir)
        {
            Elevation = 0f;
            AirPressure = AirPowerFactor = AirCooling = 1f;
            airRead = false;
            return;
        }
        // In flight between tiles a vehicle's comps do not tick: it keeps the air of the tile it left.
        PlanetTile tile = vehicle.Spawned ? vehicle.Map.Tile : caravan != null ? caravan.Tile : airTile;
        if (!airRead || tile != airTile)
        {
            airRead = true;
            airTile = tile;
            Elevation = Phobos.Framework.WorldMap.TileAir.ElevationMetres(tile);
        }
        Powertrain? train = comp.Powertrain;
        AirPressure = train is { BreathesAir: true } ? (float)AirRule.PressureRatio(Elevation) : 1f;
        AirPowerFactor = train == null ? 1f : (float)train.AirPowerShare(Elevation);
        AirCooling = (float)AirRule.Cooling(Elevation, CompPhobosVehicleSystems.Rules.airCoolingExponent);
        if (AirPowerFactor < CompPhobosVehicleSystems.ThinAirNoticed && comp.EngineRunning && SeenInPlay.On)
        {
            Seen.Note("vehicles.thin-air", vehicle, Elevation.ToString("0") + " m x" + AirPowerFactor.ToString("0.##"));
        }
    }
}
