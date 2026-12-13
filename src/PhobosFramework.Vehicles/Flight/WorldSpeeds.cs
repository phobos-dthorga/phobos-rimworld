using System.Collections.Generic;
using Phobos.Framework.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Real cruise speeds for aircraft between world tiles (Framework 0.559.0; the owner, 9 Dec 2026: the Osprey felt "way, WAY, too fast", and
/// chose every aircraft, with a setting on by default). Rows name a vehicle by defName, so a row for an aircraft not installed does nothing
/// and other modders add their own rows in XML. An aircraft with no row has its authored speed divided by <see cref="unlistedDivisor"/>.
/// </summary>
public class PhobosAircraftCruiseDef : Def
{
    public class Row
    {
        /// <summary>The vehicle's defName.</summary>
        public string vehicle = "";
        /// <summary>Its real cruise speed, km/h.</summary>
        public float cruiseKmh;
    }

    public List<Row> aircraft = new();

    /// <summary>What an unlisted aircraft's authored world speed is divided by (agent default, Framework 0.679.0: the listed fleet was about 3 times its real speed, median 2.9).</summary>
    public float unlistedDivisor = 3f;
}

/// <summary>
/// Sets every aircraft's world speed from <see cref="PhobosAircraftCruiseDef"/> and scales its world fuel burn by the same factor, so the fuel
/// for a distance, and so its range, stay the author's (<see cref="WorldFlightSpeedRule.FuelFactor"/>). Changes Vehicle Framework's Def data,
/// not its code: the stat's base value and the launcher's world fuel figure, then clears the stat's cache, so everything that reads the speed
/// (world flight, fuel checks, reach, our cruise and sling patches, missile tracks) follows. Live: the setting puts the authored figures back.
/// </summary>
[StaticConstructorOnStartup]
public static class WorldSpeeds
{
    static readonly Dictionary<VehicleDef, (float Speed, float Fuel)> authored = new();

    static WorldSpeeds() => Apply();

    /// <summary>Applies the table, or puts back the authors' figures, by the setting.</summary>
    public static void Apply()
    {
        PhobosAircraftCruiseDef? table = DefDatabase<PhobosAircraftCruiseDef>.AllDefsListForReading.Count > 0
            ? DefDatabase<PhobosAircraftCruiseDef>.AllDefsListForReading[0] : null;
        var kmh = new Dictionary<string, float>();
        if (table != null)
            foreach (var defs in DefDatabase<PhobosAircraftCruiseDef>.AllDefsListForReading)
                foreach (var row in defs.aircraft)
                    if (row.cruiseKmh > 0) kmh[row.vehicle] = row.cruiseKmh;
        bool on = VehicleSystemsMod.Settings.realWorldSpeeds;
        int changed = 0;
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            var launcher = def.GetCompProperties<CompProperties_VehicleLauncher>();
            VehicleStatModifier? stat = def.vehicleStats?.Find(s => s.statDef == VehicleStatDefOf.FlightSpeed);
            if (launcher == null || stat == null || stat.value <= 0) continue;
            if (!authored.TryGetValue(def, out var was))
                authored[def] = was = (stat.value, launcher.fuelConsumptionWorldMultiplier);
            float speed = was.Speed;
            if (on)
                speed = kmh.TryGetValue(def.defName, out float real)
                    ? (float)WorldFlightSpeedRule.SpeedFor(real)
                    : was.Speed / System.Math.Max(1f, table?.unlistedDivisor ?? 1f);
            stat.value = speed;
            launcher.fuelConsumptionWorldMultiplier = was.Fuel * (float)WorldFlightSpeedRule.FuelFactor(was.Speed, speed);
            VehicleStatDefOf.FlightSpeed.Worker.ClearCachedBaseValues(def);
            changed++;
            if (VehicleSystemsMod.Logger.DebugEnabled)
                VehicleSystemsMod.Logger.Debug($"World speed {def.defName}: {was.Speed:0.##} -> {speed:0.##} ({WorldFlightSpeedRule.KmhFor(speed):0} km/h), world fuel x{launcher.fuelConsumptionWorldMultiplier:0.###}");
        }
        if (VehicleSystemsMod.Logger.DebugEnabled)
            VehicleSystemsMod.Logger.Debug($"Aircraft world speeds: {(on ? "real" : "as their authors set them")}, {changed} aircraft.");
    }
}
