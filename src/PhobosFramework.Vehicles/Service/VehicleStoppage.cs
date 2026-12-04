using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What keeps one of the player's vehicles where it is, and the supplies that would get it going (Framework 0.452.0; docs/development/faction-dispatches.md, FD8). It asks the same places that
/// stop the vehicle: our systems' refusals to start, move or take off, damage to what moves it or flies it, and an empty tank. Worked out when asked for; nothing is kept.
/// </summary>
public sealed class VehicleStoppage
{
    /// <summary>How far from what a service puts back a figure must be to count as low, where the figure that stops the vehicle only follows from it (oil pressure from oil; authored).</summary>
    const float FarOff = 0.4f;

    /// <summary>The fuel, as a share of the tank, at which an aircraft counts as having none: too little to be worth a take-off (authored).</summary>
    const float AircraftLeast = 0.1f;

    /// <summary>How full a dry tank is brought (authored).</summary>
    const float TankShare = 0.5f;

    /// <summary>Why it does not go, a whole sentence each.</summary>
    public readonly List<string> Causes = new();

    /// <summary>What no supplies would mend, a whole sentence each.</summary>
    public readonly List<string> Beyond = new();

    /// <summary>What only work mends, a whole sentence each (Framework 0.454.0).</summary>
    public readonly List<string> OnlyWork = new();

    /// <summary>The work that gets it going, in the order it is best done (Framework 0.454.0). Nothing that needs a tuning rig.</summary>
    public readonly List<DispatchTask> Tasks = new();

    readonly List<IEnumerable<(ThingDef thingDef, int count)>> needs = new();
    readonly HashSet<string> work = new();
    readonly VehiclePawn vehicle;
    readonly CompPhobosVehicleSystems? systems;

    VehicleStoppage(VehiclePawn vehicle)
    {
        this.vehicle = vehicle;
        systems = vehicle.GetComp<CompPhobosVehicleSystems>() is { Usable: true } usable ? usable : null;
    }

    /// <summary>What stops this vehicle, or null when it can go.</summary>
    public static VehicleStoppage? Of(VehiclePawn vehicle)
    {
        if (vehicle.Destroyed || vehicle.Dead || vehicle.Faction != Faction.OfPlayer) return null;
        var stoppage = new VehicleStoppage(vehicle);
        stoppage.Look();
        return stoppage.Causes.Count == 0 ? null : stoppage;
    }

    /// <summary>The supplies still lacking: less what is aboard, or aboard any of its convoy.</summary>
    public List<(ThingDef def, int count)> Lacking() =>
        SupplyRules.Shortfall(needs, def => systems?.CountInCargo(def) ?? vehicle.inventory.innerContainer.Where(t => t.def == def).Sum(t => t.stackCount));

    void Look()
    {
        if (systems != null)
        {
            foreach ((string reason, SystemContext context, StageSpec stage) in systems.RefusalsInForce()) Refused(reason, context, stage);
            bool stopped = Mobility.Line(vehicle, systems.Props) is { } line && Cause(line);
            bool grounded = vehicle.CompVehicleLauncher is { } launcher && launcher.FlightSpeed <= 0f && Cause("PhobosDispatch_VehicleCannotFly".Translate().Resolve());
            if (Causes.Count > 0) DestroyedParts(stopped, grounded);
            // Last, what they fitted included: in the field it goes in roughly.
            if (Causes.Count > 0 && (Tasks.OfType<DispatchTask_VehicleRepair>().Any() || DispatchTask_VehicleMend.Damaged(vehicle).Any())) Tasks.Add(new DispatchTask_VehicleMend(vehicle));
            if (Causes.Count > 0 && systems.StartRefusal != null && systems.JumpStartNeed() != null)
            {
                OnlyWork.Add("PhobosDispatch_VehicleBattery".Translate().Resolve());
                Tasks.Add(new DispatchTask_VehicleStart(vehicle));
            }
        }
        Fuel();
    }

    void Fuel()
    {
        if (vehicle.CompFueledTravel is not { } fuel || !CargoRefuel.Burns(vehicle)) return;
        if (!fuel.EmptyTank && (vehicle.CompVehicleLauncher == null || fuel.Fuel > fuel.FuelCapacity * AircraftLeast)) return;
        Cause("PhobosDispatch_VehicleFuel".Translate(fuel.Props.fuelType.label.Named("FUEL")).Resolve());
        needs.Add(new[] { (fuel.Props.fuelType, UnityEngine.Mathf.CeilToInt(fuel.FuelCapacity * TankShare - fuel.Fuel)) });
        // First: their other tasks put what they brought aboard.
        Tasks.Insert(0, new DispatchTask_VehicleFuel(vehicle));
    }

    bool Cause(string text)
    {
        if (!Causes.Contains(text)) Causes.Add(text);
        return true;
    }

    /// <summary>One refusal of ours, and what puts right the figure or the condition behind it.</summary>
    void Refused(string reason, SystemContext context, StageSpec stage)
    {
        Cause(reason);
        if (systems!.Conditions.All.FirstOrDefault(c => c.CurrentStage == stage) is { } condition)
        {
            if (systems.Repairs.Pending.FirstOrDefault(r => r.Kind == RepairKind.ConditionService && r.Condition == condition) is not { } repair) return;
            if (repair.NeedsRig) Beyond.Add(systems.Repairs.NeedsLine(repair));
            Repair(repair);
            needs.Add(repair.Options[0].Select(line => (line.def, line.count)));
            return;
        }
        if (context.State.Def.quantities.Find(q => q.stages.Contains(stage)) is not { } quantity) return;
        // The service that puts the figure back; where nothing does, the one that puts back a figure of the same system that is far off.
        ServiceSpec? service = Services().Where(s => s.restores.Any(r => r.quantity == quantity.name)).MinBy(Worth)
            ?? Services().Where(s => s.restores.Any(r => context.State.Def.QuantityIndex(r.quantity) >= 0 && systems.TryGetQuantity(r.quantity, out float now)
                && System.Math.Abs(now - r.value) > FarOff)).MinBy(Worth);
        if (service == null) return;
        if (service.needsRig) Beyond.Add("PhobosVehicleSystems_RepairNeedsRig".Translate(service.label.CapitalizeFirst().Named("WORK"), VehicleFittings.RigReach.Named("CELLS")).Resolve());
        else if (systems.States.FirstOrDefault(s => s.Def.service == service) is { } state && work.Add("service/" + state.Def.defName)) Tasks.Add(new DispatchTask_VehicleService(vehicle, state.Def, service));
        needs.Add(service.SuppliesNow.Select(supply => (supply.thingDef, supply.count)));
    }

    /// <summary>A repair a mechanic could do here.</summary>
    void Repair(RepairWork repair)
    {
        if (!repair.NeedsRig && FittingRule.SkilledEnough(DispatchRule.VisitorSkill, repair.MinSkill) && work.Add(repair.Key)) Tasks.Add(new DispatchTask_VehicleRepair(vehicle, repair));
    }

    IEnumerable<ServiceSpec> Services() => systems!.States.Where(systems.IsEnabled).Select(s => s.Def.service).OfType<ServiceSpec>();

    static float Worth(ServiceSpec service) => service.SuppliesNow.Sum(s => s.thingDef.BaseMarketValue * s.count);

    /// <summary>The destroyed parts of a vehicle that does not go: those with a job in its machinery, and those that move it or fly it. A part that something aboard can already replace is left out.</summary>
    void DestroyedParts(bool stopped, bool grounded)
    {
        foreach (RepairWork repair in systems!.Repairs.Pending)
        {
            if (repair.Kind != RepairKind.ReplacePart || repair.Part is not { } part) continue;
            bool needed = systems.Repairs.NoteFor(part) != null || stopped && Serves(part, VehicleStatDefOf.MoveSpeed)
                || vehicle.CompVehicleLauncher != null && (grounded && Serves(part, VehicleStatDefOf.FlightSpeed) || Serves(part, VehicleStatDefOf.FlightControl));
            if (!needed) continue;
            Repair(repair);
            if (systems.Repairs.PaidBySubstitute(repair)) continue;
            Cause("PhobosDispatch_VehiclePart".Translate(part.props.label.Named("PART")).Resolve());
            needs.Add(repair.Options[0].Select(line => (line.def, line.count)));
        }
    }

    static bool Serves(VehicleComponent part, VehicleStatDef stat) => part.props.categories?.Contains(stat) == true;
}
