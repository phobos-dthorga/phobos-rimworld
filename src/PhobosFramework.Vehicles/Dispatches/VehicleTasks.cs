using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Items;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Work that a mechanic another faction sent does at one of the player's vehicles (Framework 0.454.0; docs/development/faction-dispatches.md, FD10). Each ends in what a colonist's or a town
/// mechanic's work ends in; what was brought goes aboard first, as either's does.
/// </summary>
public abstract class DispatchTask_Vehicle : DispatchTask
{
    protected DispatchTask_Vehicle() { }

    protected DispatchTask_Vehicle(VehiclePawn vehicle) => thing = vehicle;

    protected VehiclePawn? Vehicle => thing as VehiclePawn;

    protected CompPhobosVehicleSystems? Systems => Vehicle?.GetComp<CompPhobosVehicleSystems>() is { Usable: true } usable ? usable : null;

    // On a map, or in a convoy on the road.
    public override bool Wanted => Vehicle is { Dead: false, Destroyed: false } vehicle && (vehicle.Spawned || vehicle.GetVehicleCaravan() != null);

    /// <summary>How the vehicle's own messages name them.</summary>
    protected static string NameOf(DispatchVisit visit) => visit.Visitor?.LabelShort ?? visit.Order.sender.Name;

    protected void PutAboard(DispatchVisit visit)
    {
        foreach (Thing thing in visit.TakeGoods()) Vehicle!.inventory.innerContainer.TryAdd(thing);
    }
}

/// <summary>Fuel into the tank: what they brought, then what is aboard.</summary>
public sealed class DispatchTask_VehicleFuel : DispatchTask_Vehicle
{
    public DispatchTask_VehicleFuel() { }

    public DispatchTask_VehicleFuel(VehiclePawn vehicle) : base(vehicle) { }

    CompFueledTravel? Tank => Vehicle is { } vehicle && CargoRefuel.Burns(vehicle) ? vehicle.CompFueledTravel : null;

    public override string Label => "PhobosDispatch_TaskFuel".Translate((Tank?.Props.fuelType.label ?? "").Named("FUEL")).Resolve();

    public override bool Wanted => base.Wanted && Tank is { } tank && tank.FuelCapacity - tank.Fuel >= 1f;

    public override bool Do(DispatchVisit visit)
    {
        CompFueledTravel tank = Tank!;
        ThingDef fuel = tank.Props.fuelType;
        int brought = visit.Goods.Where(g => g.thingDef == fuel).Sum(g => g.count);
        int pour = CargoFuelRule.TopUpAmount(tank.Fuel, tank.FuelCapacity, brought);
        if (pour > 0 && !visit.Use(fuel, pour)) return false;
        int room = CargoFuelRule.TopUpAmount(tank.Fuel + pour, tank.FuelCapacity, int.MaxValue);
        if (room > 0) pour += Stacks.Spend(Vehicle!.inventory.innerContainer.Where(t => t.def == fuel).ToList(), room);
        if (pour > 0) tank.Refuel(pour);
        return pour > 0;
    }
}

/// <summary>One repair from the vehicle's own list, with the supplies aboard.</summary>
public sealed class DispatchTask_VehicleRepair : DispatchTask_Vehicle
{
    string key = "", label = "";

    public DispatchTask_VehicleRepair() { }

    public DispatchTask_VehicleRepair(VehiclePawn vehicle, RepairWork repair) : base(vehicle)
    {
        key = repair.Key;
        label = repair.Label;
    }

    public override string Label => label.CapitalizeFirst();

    public override int WorkTicks => Mathf.RoundToInt(TownHelpRule.RepairHours * GenDate.TicksPerHour);

    public override bool Wanted => base.Wanted && Systems?.Repairs.Pending.Any(r => r.Key == key) == true;

    public override bool Do(DispatchVisit visit)
    {
        PutAboard(visit);
        return Systems!.Repairs.CompleteByTown(key, NameOf(visit));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Values.Look(ref label, "label", "");
    }
}

/// <summary>One system's service: oil, coolant, a filter.</summary>
public sealed class DispatchTask_VehicleService : DispatchTask_Vehicle
{
    string system = "", label = "";

    public DispatchTask_VehicleService() { }

    public DispatchTask_VehicleService(VehiclePawn vehicle, PhobosVehicleSystemDef system, ServiceSpec service) : base(vehicle)
    {
        this.system = system.defName;
        label = service.label;
    }

    public override string Label => label.CapitalizeFirst();

    public override bool Do(DispatchVisit visit)
    {
        if (Systems == null) return false;
        PutAboard(visit);
        return Systems.CompleteServiceByHelper(system, NameOf(visit));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref system, "system", "");
        Scribe_Values.Look(ref label, "label", "");
    }
}

/// <summary>The parts that move it or fly it made whole, where they are badly damaged: work alone, as a colonist's repair is. It comes after the replacements, which go in roughly in the field.</summary>
public sealed class DispatchTask_VehicleMend : DispatchTask_Vehicle
{
    /// <summary>The health, as a share, under which a part is badly damaged (authored).</summary>
    const float BadlyDamaged = 0.5f;

    public DispatchTask_VehicleMend() { }

    public DispatchTask_VehicleMend(VehiclePawn vehicle) : base(vehicle) { }

    /// <summary>The badly damaged parts that getting along depends on. Destroyed ones need replacing, and what is put right with goods of its own is left out.</summary>
    public static IEnumerable<VehicleComponent> Damaged(VehiclePawn vehicle)
    {
        CompPhobosVehicleSystems? systems = vehicle.GetComp<CompPhobosVehicleSystems>();
        return vehicle.statHandler?.components.Where(part => part.Health > 0f && part.HealthPercent < BadlyDamaged && !OwnGoodsParts.Is(part.props.key)
            && (systems?.Repairs.NoteFor(part) != null || part.props.categories?.Any(c => c == VehicleStatDefOf.MoveSpeed || c == VehicleStatDefOf.FlightSpeed || c == VehicleStatDefOf.FlightControl) == true))
            ?? Enumerable.Empty<VehicleComponent>();
    }

    public override string Label => "PhobosDispatch_TaskMend".Translate().Resolve();

    public override bool Wanted => base.Wanted && Damaged(Vehicle!).Any();

    public override bool Do(DispatchVisit visit)
    {
        foreach (VehicleComponent part in Damaged(Vehicle!).ToList()) part.SetHealth(part.MaxHealth);
        Systems?.RememberAllPartHealths();
        Vehicle!.statHandler.MarkAllDirty();
        return true;
    }
}

/// <summary>A weak battery started from their own charger, as a town's mechanic does.</summary>
public sealed class DispatchTask_VehicleStart : DispatchTask_Vehicle
{
    public DispatchTask_VehicleStart() { }

    public DispatchTask_VehicleStart(VehiclePawn vehicle) : base(vehicle) { }

    public override string Label => "PhobosDispatch_TaskStart".Translate().Resolve();

    public override int WorkTicks => Mathf.RoundToInt(TownHelpRule.JumpStartHours * GenDate.TicksPerHour);

    public override bool Wanted => base.Wanted && Systems?.JumpStartNeed() != null;

    public override bool Do(DispatchVisit visit) => Systems!.ReceiveTownStart();
}
