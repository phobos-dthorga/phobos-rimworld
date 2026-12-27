using System;
using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Shore power for a hull's batteries (Framework 0.935.0; YD20 of docs/development/strategic-submarine-yard.md): at a berth whose post gives services she takes it
/// from the power net beside her, and in a dock from the dock's own. It is settled once an hour with her batteries' own sums, from what the net makes
/// above its own use and what its batteries hold above half, so she never leaves the colony dark, and nothing is laid under a hull this size. Her
/// batteries may stand in an open room or a closed one. Every figure is authored [A].
/// </summary>
public static class HullShorePower
{
    /// <summary>What her lead carries, in watts, and the share of its fill the net's batteries always keep.</summary>
    public const double LeadWatts = 10000, NetKeeps = 0.5;

    /// <summary>The net she could take power from where she lies, or null: at a berth with services, the one run to the post that serves her (or, along a jetty,
    /// the first beside her hull); in a dock, the dock's.</summary>
    public static PowerNet? Net(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned) return null;
        if (CompPhobosDryDock.Holding(vehicle) is { } dock) return dock.parent.GetComp<CompPowerTrader>()?.PowerNet;
        if (Moorings.PostOf(vehicle) is not { GivesServices: true } post) return null;
        return NetIn(post.parent.OccupiedRect().ExpandedBy(1), vehicle.Map) ?? NetIn(vehicle.OccupiedRect().ExpandedBy(1), vehicle.Map);
    }

    static PowerNet? NetIn(CellRect rect, Map map)
    {
        foreach (IntVec3 cell in rect)
        {
            if (cell.InBounds(map) && map.powerNetGrid.TransmittedPowerNetAt(cell) is { } net) return net;
        }
        return null;
    }

    /// <summary>Takes the hours' shore power into her batteries, and remembers how much for her window.</summary>
    internal static void Look(CompPhobosHullRooms comp, List<CompPowerBattery> batteries, double hours)
    {
        comp.shoreWatts = 0;
        if (hours <= 0 || batteries.Count == 0 || comp.Vehicle.Faction != Faction.OfPlayer || Net(comp.Vehicle) is not { } net) return;
        double room = 0;
        foreach (CompPowerBattery battery in batteries) room += battery.AmountCanAccept;
        double stored = 0, full = 0;
        foreach (CompPowerBattery battery in net.batteryComps)
        {
            stored += battery.StoredEnergy;
            full += battery.Props.storedEnergyMax;
        }
        double surplus = net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick;
        double take = HullUpkeepRule.ShoreTake(hours, LeadWatts, room, surplus, stored, full, NetKeeps);
        if (take <= 0) return;
        double drawn = HullUpkeepRule.FromGridBatteries(take, hours, surplus, stored, full);
        if (drawn > 0 && stored > 0)
        {
            foreach (CompPowerBattery battery in net.batteryComps)
            {
                float from = Math.Min(battery.StoredEnergy, (float)(battery.StoredEnergy * Math.Min(1, drawn / stored)));
                if (from > 0f) battery.DrawPower(from);
            }
        }
        foreach (CompPowerBattery battery in batteries)
        {
            float into = (float)(take * battery.AmountCanAccept / room);
            if (into > 0f) battery.AddEnergy(into);
        }
        comp.shoreWatts = take * 24 / hours;
        if (Seen.Wants("vehicles.hull-shore-power", comp.Vehicle))
            Seen.Note("vehicles.hull-shore-power", comp.Vehicle, null, null, new[]
            {
                new KeyValuePair<string, double>("wattDays", take), new KeyValuePair<string, double>("watts", comp.shoreWatts), new KeyValuePair<string, double>("fromBatteries", drawn),
            });
    }

    /// <summary>Her window's line while she takes shore power.</summary>
    public static string? Line(CompPhobosHullRooms comp) =>
        comp.shoreWatts > 0 ? "PhobosHullYard_ShorePower".Translate(comp.shoreWatts.ToString("N0").Named("WATTS")).Resolve() : null;
}
