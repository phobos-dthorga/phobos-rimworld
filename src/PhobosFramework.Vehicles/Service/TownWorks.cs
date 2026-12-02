using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A low battery started with the town's own leads and charger (Framework 0.404.0, TH4): no donor, kit or booster pack.</summary>
public sealed class RoadTownJumpStart : RoadTownHelp
{
    protected override string SeenVariant => "jump-start";

    public override string Doing() => "PhobosTownHelp_DoingJump".Translate(vehicle!.LabelShort.Named("VEHICLE")).Resolve();

    protected override string Finish() =>
        (vehicle!.GetComp<CompPhobosVehicleSystems>()?.ReceiveTownStart() == true ? "PhobosTownHelp_JumpDone" : "PhobosTownHelp_JumpNotNeeded")
        .Translate(town!.LabelCap.Named("PLACE"), vehicle.LabelShort.Named("VEHICLE")).Resolve();
}

/// <summary>A vehicle's tank filled with the fuel the player has there (TH4): cargo of any of their vehicles, then their tanks.</summary>
public sealed class RoadTownRefuel : RoadTownHelp
{
    public int units;

    protected override string SeenVariant => "refuel";

    public override string Doing() => "PhobosTownHelp_DoingRefuel".Translate(vehicle!.LabelShort.Named("VEHICLE")).Resolve();

    protected override string Finish()
    {
        int poured = TownWorks.Refuel(town!, vehicle!, units);
        return poured > 0
            ? "PhobosTownHelp_RefuelDone".Translate(town!.LabelCap.Named("PLACE"), vehicle!.LabelShort.Named("VEHICLE"), poured.Named("AMOUNT"),
                vehicle.CompFueledTravel.Props.fuelType.label.Named("FUEL")).Resolve()
            : "PhobosTownHelp_RefuelNone".Translate(town!.LabelCap.Named("PLACE"), vehicle!.LabelShort.Named("VEHICLE")).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref units, "PhobosHelpUnits");
    }
}

/// <summary>One fluid pumped from one tanker to another (TH4), as much as fits.</summary>
public sealed class RoadTownPump : RoadTownHelp
{
    public PhobosTankContentsDef? fluid;
    public float units;

    protected override string SeenVariant => "pump";

    public override string Doing() => "PhobosTownHelp_DoingPump".Translate((fluid?.label ?? "").Named("FLUID"), vehicle!.LabelShort.Named("VEHICLE"),
        other!.LabelShort.Named("OTHER")).Resolve();

    public override bool Follow() => base.Follow() && fluid != null && other != null;

    protected override string Finish()
    {
        float moved = vehicle!.GetComp<CompPhobosTank>() is { } from && other!.GetComp<CompPhobosTank>() is { } to ? to.PumpFrom(from, fluid!, units) : 0f;
        return (moved > 0f
            ? "PhobosTownHelp_PumpDone".Translate(town!.LabelCap.Named("PLACE"), moved.ToString("N0").Named("AMOUNT"), fluid!.unitLabel.Named("UNIT"), fluid.label.Named("FLUID"),
                vehicle.LabelShort.Named("VEHICLE"), other!.LabelShort.Named("OTHER"))
            : "PhobosTownHelp_PumpNone".Translate(town!.LabelCap.Named("PLACE"), fluid!.label.Named("FLUID"), other!.LabelShort.Named("OTHER"))).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref fluid, "PhobosHelpFluid");
        Scribe_Values.Look(ref units, "PhobosHelpAmount");
    }
}

/// <summary>One repair done by the town's mechanic with the supplies aboard (TH4); never work for a tuning rig.</summary>
public sealed class RoadTownRepair : RoadTownHelp
{
    public string repair = "";
    /// <summary>What it was called when it was ordered.</summary>
    public string label = "";

    protected override string SeenVariant => "repair";

    public override string Doing() => "PhobosTownHelp_DoingRepair".Translate(vehicle!.LabelShort.Named("VEHICLE"), label.Named("WORK")).Resolve();

    protected override string Finish()
    {
        string by = "PhobosTownHelp_Mechanic".Translate(town!.LabelCap.Named("PLACE")).Resolve();
        // Done, the repair says so itself, as any mechanic's does.
        return vehicle!.GetComp<CompPhobosVehicleSystems>()?.Repairs.CompleteByTown(repair, by) == true ? ""
            : "PhobosTownHelp_RepairNone".Translate(town.LabelCap.Named("PLACE"), vehicle.LabelShort.Named("VEHICLE"), label.Named("WORK")).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref repair, "PhobosHelpRepair", "");
        Scribe_Values.Look(ref label, "PhobosHelpRepairLabel", "");
    }
}

/// <summary>
/// What a friendly town's people can be asked for beside moving cargo (Framework 0.404.0; docs/development/town-help-by-radio.md, TH4; the owner's
/// card of 3 Dec 2026, "All four"): jump-starts, refuelling, pumping and repairs, each from what the player has there. Nothing is searched until the
/// list is opened.
/// </summary>
public static class TownWorks
{
    /// <summary>One thing that can be asked for: what the list calls it, and the work, or why it cannot be had.</summary>
    internal readonly record struct Offer(string Label, RoadTownHelp? Job, string? Refusal);

    /// <summary>Everything that can be asked for this convoy, with each kind of help that has nothing to do saying so.</summary>
    internal static IEnumerable<Offer> For(VehicleCaravan convoy, Settlement town)
    {
        List<VehiclePawn> ours = Hitches.AllVehicles(convoy).ToList();
        return OrNone(JumpStarts(ours, town), "PhobosTownHelp_MenuJumpNone", "PhobosTownHelp_WhyJumpNone")
            .Concat(OrNone(Refuels(ours, town), "PhobosTownHelp_MenuRefuelNone", "PhobosTownHelp_WhyRefuelNone"))
            .Concat(OrNone(Pumps(ours, town), "PhobosTownHelp_MenuPumpNone", "PhobosTownHelp_WhyPumpNone"))
            .Concat(OrNone(Repairs(ours, town), "PhobosTownHelp_MenuRepairNone", "PhobosTownHelp_WhyRepairNone"));
    }

    static IEnumerable<Offer> OrNone(IEnumerable<Offer> offers, string label, string why)
    {
        List<Offer> list = offers.ToList();
        if (list.Count == 0) list.Add(new Offer(label.Translate(), null, why.Translate()));
        return list;
    }

    static IEnumerable<Offer> JumpStarts(List<VehiclePawn> vehicles, Settlement town)
    {
        foreach (VehiclePawn vehicle in vehicles)
        {
            if (vehicle.GetComp<CompPhobosVehicleSystems>()?.JumpStartNeed() == null) continue;
            yield return new Offer("PhobosTownHelp_MenuJump".Translate(vehicle.LabelShort.Named("VEHICLE"), TownHelp.HoursText(TownHelpRule.JumpStartHours).Named("TIME")),
                new RoadTownJumpStart { town = town, vehicle = vehicle, needed = TownHelpRule.JumpStartHours }, null);
        }
    }

    // ---- Refuelling ----

    /// <summary>The fuel of this vehicle's kind in the cargo of the player's vehicles at the town.</summary>
    static IEnumerable<Thing> FuelCargo(Settlement town, ThingDef fuelType) => TownHelp.VehiclesAt(town).SelectMany(TownHelp.CargoOf).Where(t => t.def == fuelType);

    static IEnumerable<Offer> Refuels(List<VehiclePawn> vehicles, Settlement town)
    {
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        foreach (VehiclePawn vehicle in vehicles)
        {
            if (!CargoRefuel.Burns(vehicle)) continue;
            CompFueledTravel fuel = vehicle.CompFueledTravel;
            if (fuel.FuelCapacity - fuel.Fuel < 1f) continue;
            string label = "PhobosTownHelp_MenuRefuelShort".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
            int there = FuelCargo(town, fuel.Props.fuelType).Sum(t => t.stackCount) + CargoRefuel.InTanks(TownHelp.VehiclesAt(town), fuel.Props.fuelType);
            int units = CargoFuelRule.TopUpAmount(fuel.Fuel, fuel.FuelCapacity, there);
            if (units <= 0)
            {
                yield return new Offer(label, null, "PhobosTownHelp_WhyNoFuel".Translate(fuel.Props.fuelType.label.Named("FUEL")));
                continue;
            }
            float hours = Mathf.Max(TownHelpRule.LeastHours, (float)(CargoRefuel.PourTicks(units, fuel, rules) / GenDate.TicksPerHour));
            yield return new Offer("PhobosTownHelp_MenuRefuel".Translate(vehicle.LabelShort.Named("VEHICLE"), units.Named("AMOUNT"), fuel.Props.fuelType.label.Named("FUEL"),
                TownHelp.HoursText(hours).Named("TIME")), new RoadTownRefuel { town = town, vehicle = vehicle, units = units, needed = hours }, null);
        }
    }

    /// <summary>Pours up to this much into a vehicle, cargo first, then tanks; returns what went in.</summary>
    internal static int Refuel(Settlement town, VehiclePawn vehicle, int most)
    {
        if (!CargoRefuel.Burns(vehicle)) return 0;
        CompFueledTravel fuel = vehicle.CompFueledTravel;
        int want = CargoFuelRule.TopUpAmount(fuel.Fuel, fuel.FuelCapacity, most), poured = 0;
        foreach (Thing stack in FuelCargo(town, fuel.Props.fuelType).ToList())
        {
            if (poured >= want) break;
            int take = Mathf.Min(want - poured, stack.stackCount);
            stack.SplitOff(take).Destroy();
            poured += take;
        }
        if (poured < want) poured += CargoRefuel.TakeFromTanks(TownHelp.VehiclesAt(town), fuel.Props.fuelType, want - poured);
        if (poured > 0) fuel.Refuel(poured);
        return poured;
    }

    // ---- Pumping ----

    static IEnumerable<Offer> Pumps(List<VehiclePawn> vehicles, Settlement town)
    {
        List<CompPhobosTank> tanks = TownHelp.VehiclesAt(town).Select(v => v.GetComp<CompPhobosTank>()).Where(t => t?.Fitted != null).ToList()!;
        foreach (CompPhobosTank from in tanks)
        {
            foreach (PhobosTankContentsDef fluid in from.Compartments.Where(c => c.HasLoad).Select(c => c.contents!).Distinct().ToList())
            {
                foreach (CompPhobosTank to in tanks)
                {
                    if (to == from || !vehicles.Contains(from.Vehicle) && !vehicles.Contains(to.Vehicle)) continue;
                    string label = "PhobosTownHelp_MenuPumpShort".Translate(fluid.label.Named("FLUID"), from.Vehicle.LabelShort.Named("VEHICLE"), to.Vehicle.LabelShort.Named("OTHER")).Resolve();
                    if (to.TakeRefusal(fluid) is { } why)
                    {
                        yield return new Offer(label, null, why);
                        continue;
                    }
                    float units = Mathf.Min(to.RoomFor(fluid), from.Compartments.Where(c => c.contents == fluid).Sum(c => c.amount));
                    float hours = TownHelpRule.PumpHours(units * fluid.kilogramsPerUnit);
                    yield return new Offer("PhobosTownHelp_MenuPump".Translate(units.ToString("N0").Named("AMOUNT"), fluid.unitLabel.Named("UNIT"), fluid.label.Named("FLUID"),
                            from.Vehicle.LabelShort.Named("VEHICLE"), to.Vehicle.LabelShort.Named("OTHER"), TownHelp.HoursText(hours).Named("TIME")),
                        new RoadTownPump { town = town, vehicle = from.Vehicle, other = to.Vehicle, fluid = fluid, units = units, needed = hours }, null);
                }
            }
        }
    }

    // ---- Repairs ----

    static IEnumerable<Offer> Repairs(List<VehiclePawn> vehicles, Settlement town)
    {
        foreach (VehiclePawn vehicle in vehicles)
        {
            if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp || comp.Repairs.Pending.Count == 0) continue;
            if (comp.Repairs.TownReady(TownHelpRule.MechanicSkill) is { } ready)
            {
                yield return new Offer("PhobosTownHelp_MenuRepair".Translate(vehicle.LabelShort.Named("VEHICLE"), ready.Label.Named("WORK"), TownHelp.HoursText(TownHelpRule.RepairHours).Named("TIME")),
                    new RoadTownRepair { town = town, vehicle = vehicle, repair = ready.Key, label = ready.Label, needed = TownHelpRule.RepairHours }, null);
                continue;
            }
            RepairWork first = comp.Repairs.Pending[0];
            yield return new Offer("PhobosTownHelp_MenuRepairShort".Translate(vehicle.LabelShort.Named("VEHICLE")), null,
                first.NeedsRig ? "PhobosTownHelp_WhyRig".Translate(first.Label.Named("WORK")) : first.MinSkill > TownHelpRule.MechanicSkill
                    ? "PhobosTownHelp_WhySkill".Translate(first.Label.Named("WORK")) : comp.Repairs.NeedsLine(first));
        }
    }
}
