using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>What a place's power did while it rested: nets run, fuel burnt, nets that failed, and for each room held by climate machines, its hours with power.</summary>
public sealed class PowerReport
{
    public int nets, failed;
    public float fuelBurnt;
    public readonly Dictionary<Room, List<bool>> rooms = new();
}

/// <summary>
/// Fuel and charge settle (Framework 0.734.0; the owner's answer to card <c>settle-indoor-air</c>, "Air holds now; fuel and charge settle once
/// her sums can say how long a machine ran"; docs/development/strategic-submarine-plant.md, SP3). Each power net of a resting place is run hour
/// by hour through <see cref="PlantSumsRule.Run"/>: generators burn their fuel, solar panels follow each hour's light, batteries charge and
/// drain, and the hours each net had power say when a cooler or heater stopped holding its room's air.
/// <para>Read as it was when the place went to rest [A]: each net's draw stays what it was, and a wind turbine or a watermill gives what it
/// gave then. A generator of ours burns at the rate its load gave it at its last look (<see cref="CompPhobosMachine.FuelPerDay"/>); a game
/// generator at its full rate, as the game burns it. Cost: once on waking, a pass over each net for the spell's hours.</para>
/// </summary>
public static class PlacePower
{
    /// <summary>Runs every net on the map over the hours, burns the fuel, sets the charge, and says which rooms had power when.</summary>
    public static PowerReport Settle(Map map, List<SpellHour> hours)
    {
        var report = new PowerReport();
        var netPowered = new Dictionary<PowerNet, List<bool>>();
        foreach (PowerNet net in map.powerNetManager.AllNetsListForReading.ToList())
        {
            var burners = new List<CompRefuelable?>();
            PlantNet plant = Read(map, net, burners);
            if (plant.Sources.Count == 0 && plant.DrawWatts <= 0.0 && plant.StoredMaxWattDays <= 0.0) continue;
            NetRun run = PlantSumsRule.Run(plant, hours);
            report.nets++;
            if (run.FailedAfterHours != null) report.failed++;
            netPowered[net] = run.Powered;
            for (int i = 0; i < burners.Count; i++)
            {
                if (burners[i] is not { } fuel) continue;
                float burnt = fuel.Fuel - (float)run.FuelLeft[i];
                if (burnt <= 0f) continue;
                fuel.ConsumeFuel(burnt);
                report.fuelBurnt += burnt;
            }
            SetCharge(net, run.StoredAfter);
        }

        // Each room held by a climate machine: powered in an hour while any of its machines' nets was.
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
        {
            if (building.TryGetComp<CompTempControl>() == null || building.TryGetComp<CompPowerTrader>() is not { PowerNet: { } net }) continue;
            if (!netPowered.TryGetValue(net, out List<bool>? powered)) continue;
            foreach (Room room in RoomsOf(building))
            {
                if (!report.rooms.TryGetValue(room, out List<bool>? held)) report.rooms[room] = new List<bool>(powered);
                else
                    for (int i = 0; i < held.Count && i < powered.Count; i++)
                        held[i] |= powered[i];
            }
        }
        return report;
    }

    /// <summary>The rooms a climate machine holds: the room it stands in and those beside it (a cooler sits in a wall between two) [A].</summary>
    static IEnumerable<Room> RoomsOf(Building building)
    {
        var seen = new HashSet<Room>();
        Map map = building.Map;
        foreach (IntVec3 cell in building.OccupiedRect().ExpandedBy(1).Cells)
        {
            if (!cell.InBounds(map) || cell.GetRoom(map) is not { } room || room.UsesOutdoorTemperature || !seen.Add(room)) continue;
            yield return room;
        }
    }

    /// <summary>A net as the sums read it, with each source's fuel store in <paramref name="burners"/> by the same index.</summary>
    static PlantNet Read(Map map, PowerNet net, List<CompRefuelable?> burners)
    {
        var sources = new List<PlantSource>();
        double draw = 0.0, stored = 0.0, max = 0.0, efficiency = 1.0;
        float glow = map.skyManager.CurSkyGlow;
        foreach (CompPowerTrader comp in net.powerComps)
        {
            if (!comp.PowerOn) continue;
            float output = comp.PowerOutput;
            if (output < 0f)
            {
                draw -= output;
                continue;
            }
            if (output <= 0f && comp is not CompPowerPlantSolar) continue;
            CompRefuelable? fuel = comp.parent.TryGetComp<CompRefuelable>();
            double perHour = 0.0;
            if (fuel != null && fuel.HasFuel)
            {
                if (comp.parent.TryGetComp<CompPhobosMachine>() is { IsGenerator: true } machine) perHour = machine.FuelPerDay / 24.0;
                else if (!fuel.Props.consumeFuelOnlyWhenUsed) perHour = fuel.Props.fuelConsumptionRate / 24.0;
            }
            if (comp is CompPowerPlantSolar)
            {
                // Its output now over the light now gives its full-sun figure, its roof included; in the dark, its rating.
                double sun = glow > 0.05f ? output / glow : -comp.Props.PowerConsumption;
                sources.Add(new PlantSource(0.0, SunWatts: sun));
            }
            else sources.Add(new PlantSource(output, fuel?.Fuel ?? 0f, perHour));
            burners.Add(perHour > 0.0 ? fuel : null);
        }
        foreach (CompPowerBattery battery in net.batteryComps)
        {
            stored += battery.StoredEnergy;
            max += battery.Props.storedEnergyMax;
            efficiency = System.Math.Min(efficiency, battery.Props.efficiency);
        }
        return new PlantNet(sources, draw, stored, max, net.batteryComps.Count > 0 ? efficiency : 0.5);
    }

    /// <summary>Shares the net's charge after the spell among its batteries by what each holds [A: the game fills and drains them together].</summary>
    static void SetCharge(PowerNet net, double stored)
    {
        double max = net.batteryComps.Sum(static battery => (double)battery.Props.storedEnergyMax);
        if (max <= 0.0) return;
        float share = (float)System.Math.Min(1.0, System.Math.Max(0.0, stored / max));
        foreach (CompPowerBattery battery in net.batteryComps) battery.SetStoredEnergyPct(share);
    }
}
