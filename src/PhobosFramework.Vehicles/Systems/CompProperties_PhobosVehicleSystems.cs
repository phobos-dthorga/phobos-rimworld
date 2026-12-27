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
/// The comp the service puts on each vehicle design a loadout claims. Built in code while Defs load (VehicleSystems.Inject), never
/// written in XML: it carries the resolved systems, which of the vehicle's parts play each role, and what was appended. Its tuning
/// fields appear in Vehicle Framework's per-vehicle settings window (see <see cref="Tuning"/>).
/// </summary>
[VehicleSettingsClass]
public class CompProperties_PhobosVehicleSystems : VehicleCompProperties
{
    // ---- Tuning in Vehicle Framework's settings window: each field is one shipped system's parameter. ----

    [PostToSettings(Label = "PhobosVehicleSystems_TuneBatteryAmpHours", Tooltip = "PhobosVehicleSystems_TuneBatteryAmpHoursDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 1f, MaxValue = 2000f)]
    [TunesParameter("PhobosVehicleSystem_Electrical", "batteryAmpHours")]
    public float batteryAmpHours;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneAlternatorAmps", Tooltip = "PhobosVehicleSystems_TuneAlternatorAmpsDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 1000f)]
    [TunesParameter("PhobosVehicleSystem_Electrical", "alternatorAmps")]
    public float alternatorAmps;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneStarterAmpHours", Tooltip = "PhobosVehicleSystems_TuneStarterAmpHoursDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 10f)]
    [TunesParameter("PhobosVehicleSystem_Electrical", "starterAmpHours")]
    public float starterAmpHours;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneEngineHeat", Tooltip = "PhobosVehicleSystems_TuneEngineHeatDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 5000f)]
    [TunesParameter("PhobosVehicleSystem_Cooling", "heatAtFullLoad")]
    public float engineHeatAtFullLoad;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneRadiatorRate", Tooltip = "PhobosVehicleSystems_TuneRadiatorRateDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 100f)]
    [TunesParameter("PhobosVehicleSystem_Cooling", "radiatorRate")]
    public float radiatorRate;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneThermostat", Tooltip = "PhobosVehicleSystems_TuneThermostatDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 40f, MaxValue = 130f)]
    [TunesParameter("PhobosVehicleSystem_Cooling", "thermostatOpens")]
    public float thermostatOpens;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneOilBurn", Tooltip = "PhobosVehicleSystems_TuneOilBurnDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 1f)]
    [TunesParameter("PhobosVehicleSystem_Lubrication", "oilBurnPerHour")]
    public float oilBurnPerHour;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneTreadWear", Tooltip = "PhobosVehicleSystems_TuneTreadWearDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 1f)]
    [TunesParameter("PhobosVehicleSystem_RunningGear", "wearPerHour")]
    public float treadWearPerHour;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneGearboxHeat", Tooltip = "PhobosVehicleSystems_TuneGearboxHeatDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 5000f)]
    [TunesParameter("PhobosVehicleSystem_Transmission", "heatAtFullLoad")]
    public float gearboxHeatAtFullLoad;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneCompressor", Tooltip = "PhobosVehicleSystems_TuneCompressorDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 100f)]
    [TunesParameter("PhobosVehicleSystem_AirBrakes", "compressorRate")]
    public float compressorRate;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneAirLeak", Tooltip = "PhobosVehicleSystems_TuneAirLeakDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 0f, MaxValue = 10f)]
    [TunesParameter("PhobosVehicleSystem_AirBrakes", "leakPerHour")]
    public float airLeakPerHour;

    [PostToSettings(Label = "PhobosVehicleSystems_TuneEmptyMass", Tooltip = "PhobosVehicleSystems_TuneEmptyMassDesc", Translate = true, UISettingsType = UISettingsType.FloatBox)]
    [NumericBoxValues(MinValue = 10f, MaxValue = 500000f)]
    [TunesParameter(Tuning.Drivetrain, Tuning.EmptyKilograms)]
    public float emptyKilograms;

    public PhobosVehicleLoadoutDef? loadout;
    public List<ResolvedSystem> systems = new();
    public Dictionary<string, List<string>> roleKeys = new();
    /// <summary>The parts this service appended, by key, in order.</summary>
    public List<string> addedKeys = new();
    /// <summary>Appended parts that do not count toward the vehicle's destruction: empty mounting points for fittings (Framework 0.114.5).</summary>
    public HashSet<string> uncountedKeys = new();
    /// <summary>Parts taken out of this design and where they stood (Framework 0.368.0, the vehicle standard's batch 5): a saved vehicle drops
    /// their entries at its first load (PartsOnLoad), and fittings on them come off with their kits (VehicleFittings.SettleRemovedParts).</summary>
    public List<RemovedPart> removedParts = new();
    /// <summary>What kind of vehicle the design is (Framework 0.369.0, VehicleClasses), worked out once at start-up.</summary>
    public Phobos.Framework.Vehicles.Rules.VehicleClass vehicleClass;
    /// <summary>How many of the design's weapons this service tied to a mount at start-up (Framework 0.115.0, T1).</summary>
    public int weaponsTied;
    /// <summary>The design's tracks, by key: a thrown one stops the vehicle (Framework 0.115.0, M2).</summary>
    public List<string> trackKeys = new();
    /// <summary>The part holding the ammunition rack that can blow the turret off, if the design has one (Framework 0.116.0, T8).</summary>
    public string? ammoRackKey;
    /// <summary>How many parts the design had before the service appended any; the uninstall sweep cuts saved vehicles back to it.</summary>
    public int originalPartCount;
    /// <summary>The design is a trailer (Framework 0.133.0): no engine, crew or hitch of its own; it moves when what tows it moves.</summary>
    public bool trailer;
    /// <summary>The design is a hull with rooms (Framework 0.935.0; <see cref="PhobosVehicleLoadoutDef.hull"/>): no cab, no dashboard, and her own mending.</summary>
    public bool hull;
    /// <summary>The loadout's drivetrain (with its overrides) and flight profile, if any.</summary>
    public LoadoutDrivetrain? drivetrain;
    public PhobosVehicleFlightProfileDef? flightProfile;

    public CompProperties_PhobosVehicleSystems()
    {
        compClass = typeof(CompPhobosVehicleSystems);
    }
}
