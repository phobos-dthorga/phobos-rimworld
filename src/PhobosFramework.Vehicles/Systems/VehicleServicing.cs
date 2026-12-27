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
/// Service: which of a vehicle's systems are due a service, the supplies and water each takes from the cargo or the convoy, whether it
/// waits for a rig, and finishing one. Whether a service was asked for is saved by the comp. Split out of
/// <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file); the comp holds one and
/// forwards what other code reads.
/// </summary>
internal sealed class VehicleServicing
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleServicing(CompPhobosVehicleSystems comp) => this.comp = comp;

    internal bool Due(SystemState state)
    {
        ServiceSpec? service = state.Def.service;
        if (service == null || !comp.Enabled(state)) return false;
        if (comp.serviceRequested && !comp.servicedThisRequest.Contains(state.Def.defName) && !HardlyWorn(state)) return true;
        if (comp.conditions != null && comp.conditions.AnyClearedBy(service)) return true;
        int index = state.Def.QuantityIndex(service.dueQuantity);
        if (index >= 0 && ThresholdRule.Passes(state.values[index], service.dueAbove, service.dueBelow)) return true;
        foreach (ServiceDueRule rule in service.alsoDue)
        {
            if (rule.setting != null && !VehicleSystemsMod.Settings.FlagOn(rule.setting)) continue;
            if (comp.TryGetQuantity(rule.quantity, out float value) && ThresholdRule.Passes(value, rule.above, rule.below))
            {
                // Seen in play (Framework 0.301.0, row 28): a service called by a player's setting, such as low oil calling one.
                if (rule.setting != null) Seen.Note("vehicles.setting-calls-service", comp.Vehicle, rule.quantity, rule.setting);
                return true;
            }
        }
        return false;
    }

    /// <summary>Whether a service that was asked for passes this system over, since there is hardly any wear it would take off (Framework 0.935.0): on an old
    /// hull, whose refits leave some behind, that is counted from what it would leave.</summary>
    internal bool HardlyWorn(SystemState state)
    {
        if (state.Def.service is not { } service || float.IsNaN(service.skipBelow) || state.Def.QuantityIndex(service.dueQuantity) is not (>= 0 and var index)) return false;
        QuantityRestore? restore = service.restores.Find(each => each.quantity == service.dueQuantity);
        float age = 0f;
        if (restore?.floorQuantity is { } floor) comp.TryGetQuantity(floor, out age);
        return !HullUpkeepRule.WorthRefit(state.values[index], service.skipBelow, restore?.value ?? 0f, age, restore?.floorFactor ?? 0f);
    }

    /// <summary>Whether her yard has her in hand (Framework 0.935.0): being built or overhauled, a hull is not serviced, since her stages renew it all.</summary>
    bool InTheYard => HullYards.Standing(comp.Vehicle) is HullStanding.Building or HullStanding.Overhaul;

    /// <summary>Whether asking for service would find anything to do now.</summary>
    internal bool AnythingToService
    {
        get
        {
            comp.EnsureStates();
            return comp.states != null && comp.states.Any(state => state.Def.service != null && comp.Enabled(state) && !HardlyWorn(state));
        }
    }

    /// <summary>The work a service takes now: its own figure, or for one worked by wear, its share by how worn the system is.</summary>
    internal float WorkOf(SystemState state)
    {
        ServiceSpec service = state.Def.service!;
        if (!service.workByWear || state.Def.QuantityIndex(service.dueQuantity) is not (>= 0 and var index)) return service.work;
        return (float)HullUpkeepRule.RefitWork(service.work, state.values[index]);
    }

    /// <summary>The first system whose service is due, or null.</summary>
    public SystemState? DueService()
    {
        foreach (SystemState state in DueServices()) return state;
        return null;
    }

    /// <summary>Every system whose service is due, in the loadout's order.</summary>
    public IEnumerable<SystemState> DueServices()
    {
        if (!comp.Usable || InTheYard) yield break;
        comp.EnsureStates();
        if (comp.states == null) yield break;
        foreach (SystemState state in comp.states)
        {
            if (Due(state)) yield return state;
        }
    }

    public IEnumerable<ServiceSpec> AllServices() => comp.Props.systems.Select(s => s.def.service).OfType<ServiceSpec>();

    /// <summary>How many of a supply the work store and the cargo hold between them (the store since Framework 0.272.0); a building named
    /// as a supply is counted packed (PackedThings, Framework 0.265.0).</summary>
    internal int CountInCargo(ThingDef def) =>
        Phobos.Framework.Items.PackedThings.Count(CargoNow(), def) + (comp.WorkStore is { Empty: false } store ? Phobos.Framework.Items.PackedThings.Count(store.Held, def) : 0);

    /// <summary>The convoy this vehicle travels in away from any map, whose cargo its repairs and services may use; null on a map, where
    /// haulers bring supplies to the vehicle itself.</summary>
    Caravan? ConvoyCaravan() => comp.Vehicle != null && !comp.Vehicle.Spawned ? comp.Vehicle.GetCaravan() : null;

    internal IEnumerable<Thing>? CargoNow() => ConvoyCaravan() is { } caravan ? Stranding.ConvoyCargo(caravan) : comp.Vehicle.inventory?.innerContainer;

    /// <summary>Everything every due service still lacks in the vehicle's cargo, added up by kind (the core's SupplyRules), so the
    /// haulers fetch it all and the vehicle says it all.</summary>
    public List<(ThingDef def, int count)> MissingSupplies() => SupplyRules.Shortfall(SupplyNeeds(), CountInCargo);

    /// <summary>What the due services and the repairs nothing aboard can pay for each ask, one list each.</summary>
    internal IEnumerable<IEnumerable<(ThingDef thingDef, int count)>> SupplyNeeds() =>
        DueServices().Where(s => s.Def.service != null)
            .Select(s => s.Def.service!.SuppliesNow.Select(supply => (supply.thingDef, supply.count))).Concat(comp.Repairs.UnmetPayments());

    /// <summary>What all the waiting work could use, met or not (Framework 0.286.2): the due services' supplies and each repair's payment, so the
    /// work store keeps that much and sets down the rest. Always covers <see cref="SupplyNeeds"/>, so nothing set down is fetched again.</summary>
    internal IEnumerable<IEnumerable<(ThingDef thingDef, int count)>> WorkSupplyNeeds() =>
        DueServices().Where(s => s.Def.service != null)
            .Select(s => s.Def.service!.SuppliesNow.Select(supply => (supply.thingDef, supply.count))).Concat(comp.Repairs.Payments());

    /// <summary>The first supply the due services still lack, for a hauler to fetch.</summary>
    public bool MissingSupply(out ThingDef? def, out int count)
    {
        def = null;
        count = 0;
        List<(ThingDef def, int count)> missing = MissingSupplies();
        if (missing.Count == 0) return false;
        (def, count) = missing[0];
        return true;
    }

    /// <summary>Whether one service's own supplies are all aboard.</summary>
    bool SuppliesAboard(SystemState state) =>
        state.Def.service == null || state.Def.service.SuppliesNow.All(supply => CountInCargo(supply.thingDef) >= supply.count);

    /// <summary>Whether the due service's water can be had now (always, unless a water source such as plumbing is required and none
    /// is beside the vehicle).</summary>
    public bool WaterReady(out string? reason) => WaterReady(DueService(), out reason);

    /// <summary>Whether this service's water can be had now.</summary>
    public bool WaterReady(SystemState? state, out string? reason)
    {
        reason = null;
        float litres = ServiceWater(state);
        if (litres <= 0f) return true;
        return VehicleWater.CanDraw(comp.Vehicle, litres, out reason);
    }

    /// <summary>The litres a due service draws: its fixed figure or its parameter, and only the shortfall when it says so.</summary>
    public float ServiceWater(SystemState? state)
    {
        ServiceSpec? service = state?.Def.service;
        if (state == null || service == null) return 0f;
        float litres = service.waterLitres;
        string? parameter = service.scaledWaterLitresParameter != null && !VehicleSystemsMod.Settings.FlagOn(service.realisticWaterSetting)
            ? service.scaledWaterLitresParameter : service.waterLitresParameter;
        if (parameter != null && state.system.parameters.TryGetValue(parameter, out double fromParameter))
        {
            litres = (float)fromParameter;
        }
        // Framework 0.300.0: a compressor wash rinses each engine, so a four-engined aircraft takes four times a single's water.
        if (service.waterPerEngine) litres *= Powertrain.EngineRolesOf(comp).Length;
        if (litres > 0f && service.waterForShortfall)
        {
            QuantityRestore? restore = service.restores.FirstOrDefault(r => r.quantity == service.dueQuantity);
            if (restore != null && restore.value > 0f && comp.TryGetQuantity(service.dueQuantity, out float now))
            {
                litres *= Mathf.Clamp01((restore.value - now) / restore.value);
            }
        }
        return litres;
    }

    /// <summary>The first due service whose own supplies are all aboard, whose water can be had, and which needs no rig it is away from,
    /// or null: a mechanic need not wait for another service's supplies.</summary>
    public SystemState? ReadyService()
    {
        foreach (SystemState state in DueServices())
        {
            if (state.Def.service != null && SuppliesAboard(state) && WaterReady(state, out _) && !WaitsForRig(state) && !WaitsForDock(state)) return state;
        }
        return null;
    }

    /// <summary>Whether a due service is serious work this vehicle must be at a tuning rig for and is not (cross-links S3, Framework 0.124.0).</summary>
    public bool WaitsForRig(SystemState state) => state.Def.service is { needsRig: true } && !comp.Fittings.AtRig();

    /// <summary>Whether a due service is work on what lies under the water, and she stands in no drained dock (Framework 0.935.0, YD19).</summary>
    public bool WaitsForDock(SystemState state) => state.Def.service is { inDock: true } && !HullYards.InDryDock(comp.Vehicle);

    /// <summary>The first due service that waits only for a drained dry dock, for the inspect line; null when none does.</summary>
    public SystemState? ServiceWaitingForDock() => DueServices().FirstOrDefault(WaitsForDock);

    /// <summary>The first due service that waits only for a tuning rig, for the inspect line; null when none does.</summary>
    public SystemState? ServiceWaitingForRig() => DueServices().FirstOrDefault(WaitsForRig);

    /// <summary>This system's service, while it is due and can be done now; null once it can't (Framework 0.935.0). A mechanic finishes the service they worked
    /// on, whichever others became ready meanwhile.</summary>
    internal SystemState? ReadyServiceOf(string system)
    {
        foreach (SystemState state in DueServices())
            if (state.Def.defName == system) return state.Def.service != null && SuppliesAboard(state) && WaterReady(state, out _) && !WaitsForRig(state) && !WaitsForDock(state) ? state : null;
        return null;
    }

    /// <summary>The work this system's service takes, due or not; 0 for one she has not got.</summary>
    internal float WorkOf(string system) => comp.states?.Find(state => state.Def.defName == system) is { Def.service: not null } state ? WorkOf(state) : 0f;

    /// <summary>Uses the supplies from the cargo, restores the quantities, and says so. <paramref name="system"/>: whose service was worked on; null for whichever is ready.</summary>
    public bool CompleteService(Pawn mechanic, string? system = null)
    {
        SystemState? state = system == null ? ReadyService() : ReadyServiceOf(system);
        if (state?.Def.service == null) return false;
        float water = ServiceWater(state);
        if (water > 0f && !VehicleWater.TryDraw(comp.Vehicle, water)) return false;
        return FinishService(state, mechanic, mechanic.LabelShort);
    }

    /// <summary>One system's service by somebody another faction sent (Framework 0.454.0), due or not, with its supplies aboard. They bring their own water. False when it cannot be done
    /// here.</summary>
    public bool CompleteServiceByHelper(string system, string helper)
    {
        comp.UpdateNow();
        SystemState? state = comp.states?.Find(s => s.Def.defName == system && comp.Enabled(s));
        return state?.Def.service != null && SuppliesAboard(state) && !WaitsForRig(state) && !WaitsForDock(state) && FinishService(state, null, helper);
    }

    /// <summary>Whether the service the player asked for still has a system to see to: one not done yet, switched on, and worn enough to be worth it.</summary>
    bool StillAsked() => comp.Props.systems.Any(s => s.def.service != null && !comp.servicedThisRequest.Contains(s.def.defName)
        && !VehicleSystemsMod.Settings.disabledSystems.Contains(s.def.defName) && !(comp.states?.Find(state => state.Def == s.def) is { } state && HardlyWorn(state)));

    bool FinishService(SystemState state, Pawn? mechanic, string name)
    {
        ServiceSpec service = state.Def.service!;
        comp.TryGetQuantity(service.dueQuantity, out float wornBefore);
        foreach (ThingDefCountClass supply in service.SuppliesNow) comp.TakeFromCargo(supply.thingDef, supply.count);
        // Seen in play (Framework 0.301.0, row 37): a service that takes kits or raw materials, done with whichever the colony's choice says.
        if (service.rawSupplies.Count > 0) Seen.Note("vehicles.service-kit-used", comp.Vehicle, service.label, GameComponent_PhobosServiceKits.RawAccepted ? "raw" : "kit");
        foreach (QuantityRestore restore in service.restores)
        {
            // Framework 0.374.0 (docs/development/vehicle-fuel-filter.md, FF6): a partial fix leaves a figure already better than it alone.
            if (restore.onlyLowers)
            {
                if (!comp.TryGetQuantity(restore.quantity, out float before) || before <= restore.value) continue;
                if (Seen.Wants("vehicles.partial-restore", comp.Vehicle, restore.quantity))
                {
                    Seen.Note("vehicles.partial-restore", comp.Vehicle, service.label, restore.quantity, new[] { new KeyValuePair<string, double>("before", before) });
                }
            }
            // Framework 0.247.0, generic since 0.248.0: a quantity kept per part is restored on the most worn part (or its axle) alone.
            if (comp.PartFigures.RestoreMostWorn(restore.quantity, restore.value) is { } parts)
            {
                if (Seen.Wants("vehicles.part-restored", comp.Vehicle)) Seen.Note("vehicles.part-restored", comp.Vehicle, restore.quantity + ": " + parts);
                continue;
            }
            comp.SetQuantity(restore.quantity, restore.floorQuantity != null && comp.TryGetQuantity(restore.floorQuantity, out float floor) && comp.TryGetQuantity(restore.quantity, out float worn)
                ? (float)HullUpkeepRule.RestoredTo(worn, restore.value, floor, restore.floorFactor) : restore.value);
        }
        comp.Conditions.ClearBy(service);
        comp.servicedThisRequest.Add(state.Def.defName);
        comp.RecordEvent(VehicleEventKind.Service, state.Def.defName);
        VehicleStory.Repaired(comp, mechanic, name, service.label, service: true);
        if (service.needsRig) Seen.Note("vehicles.rig-service-done", comp.Vehicle, service.label);
        if (service.workByWear && Seen.Wants("vehicles.hull-refit.done", comp.Vehicle, service.inDock ? "dock" : "berth"))
        {
            comp.TryGetQuantity(service.dueQuantity, out float wornAfter);
            Seen.Note("vehicles.hull-refit.done", comp.Vehicle, service.label, service.inDock ? "dock" : "berth",
                new[] { new KeyValuePair<string, double>("before", wornBefore), new KeyValuePair<string, double>("after", wornAfter) });
        }
        if (comp.serviceRequested && !StillAsked())
        {
            comp.serviceRequested = false;
            comp.servicedThisRequest.Clear();
        }
        comp.UpdateNow();
        if (comp.Vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosVehicleSystems_Serviced".Translate(name.Named("MECHANIC"), comp.Vehicle.LabelShort.Named("VEHICLE"),
                service.label.Named("SERVICE")), comp.Vehicle, MessageTypeDefOf.TaskCompletion);
        }
        return true;
    }
}
