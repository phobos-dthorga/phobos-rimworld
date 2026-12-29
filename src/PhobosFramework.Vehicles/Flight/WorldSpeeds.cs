using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Debug;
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
/// What an upgrade adds is changed by the same share (Framework 0.1007.4, PV9): it is a flat amount on the author's speed, so left whole on a
/// real speed about a third as large it counted for three times what it says (<see cref="WithUpgrades"/>).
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
        // The setting was changed in a running game: each vehicle keeps its last speed until something else changes it, so say that it is out of date.
        if (Current.ProgramState == ProgramState.Playing)
            foreach (VehiclePawn vehicle in VehicleSystems.EveryVehicle()) vehicle.statHandler?.MarkStatDirty(VehicleStatDefOf.FlightSpeed);
        if (VehicleSystemsMod.Logger.DebugEnabled)
            VehicleSystemsMod.Logger.Debug($"Aircraft world speeds: {(on ? "real" : "as their authors set them")}, {changed} aircraft.");
    }

    /// <summary>What a point of flight speed in this design's author's terms comes to now: 1 with the setting off, or for an aircraft we changed nothing
    /// of. The base is asked of the stat, so a speed the player set in Vehicle Framework's settings counts.</summary>
    public static float ShareOf(VehicleDef? def) => def != null && authored.TryGetValue(def, out var was)
        ? (float)WorldFlightSpeedRule.Share(was.Speed, VehicleStatDefOf.FlightSpeed.Worker.GetBaseValue(def)) : 1f;

    /// <summary>A vehicle's flight speed with what its upgrades add counted in the measure of its speed (PV9). Asked once Vehicle Framework has
    /// added them (<see cref="AfterUpgradeOffsets"/>), only when the stat is worked out anew.</summary>
    public static float WithUpgrades(VehiclePawn vehicle, float speed)
    {
        float added = vehicle.statHandler.GetStatOffset(VehicleStatDefOf.FlightSpeed);
        if (added == 0f) return speed;
        float share = ShareOf(vehicle.VehicleDef);
        float result = share == 1f ? speed : (float)WorldFlightSpeedRule.WithUpgrades(speed, added, share);
        if (Seen.Wants("aircraft.upgrade-speed", vehicle, share == 1f ? "as-authored" : "real"))
        {
            // The speed without its upgrades is what is left of the result, so a worn engine takes nothing from the comparison.
            float plain = speed - added;
            Seen.Note("aircraft.upgrade-speed", vehicle, vehicle.def.defName, share == 1f ? "as-authored" : "real", new KeyValuePair<string, double>[]
            {
                new("kmh", WorldFlightSpeedRule.KmhFor(result)), new("fasterPercent", plain <= 0f ? 0 : (result / plain - 1f) * 100f),
            });
        }
        return result;
    }
}

/// <summary>
/// The Upgrades tab says what a flight speed upgrade really adds (PV9, Framework 0.1007.4): Vehicle Framework writes the author's own figure there,
/// "+1.0 t/s", beside an aircraft whose speed is a third of what that figure was meant for. A pass-through postfix on the lines it draws, as it has no
/// other way in; with the setting off, or for an upgrade that adds no flight speed, the lines go by untouched.
/// </summary>
[HarmonyPatch(typeof(StatUpgrade), nameof(StatUpgrade.UpgradeDescription))]
public static class RealSpeedOnUpgradesTab
{
    public static IEnumerable<UpgradeTextEntry> Postfix(IEnumerable<UpgradeTextEntry> __result, StatUpgrade __instance, VehiclePawn vehicle)
    {
        if (__instance.vehicleStats.NullOrEmpty()) return __result;
        StatUpgrade.VehicleStatDefUpgrade? speed = __instance.vehicleStats.Find(static s => s.def == VehicleStatDefOf.FlightSpeed && s.type == UpgradeType.Add);
        float share = speed == null ? 1f : WorldSpeeds.ShareOf(vehicle?.VehicleDef);
        return share == 1f ? __result : InRealTerms(__result, speed!, share);
    }

    static IEnumerable<UpgradeTextEntry> InRealTerms(IEnumerable<UpgradeTextEntry> lines, StatUpgrade.VehicleStatDefUpgrade speed, float share)
    {
        string label = speed.def.LabelCap, authored = speed.ValueFormatted;
        foreach (UpgradeTextEntry line in lines)
        {
            if (line.label != label || line.description != authored) yield return line;
            else yield return new UpgradeTextEntry(line.label, UpgradeTextEntry.FormatValue(speed.value * share, speed.type, speed.def.toStringStyle,
                speed.def.toStringNumberSense, speed.def.formatString), line.effectType);
        }
    }
}
