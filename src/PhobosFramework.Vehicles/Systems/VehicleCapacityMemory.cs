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
/// Amounts kept through a change of capacity (Framework 0.344.0, the fittings audit): the capacities each system had before a fitting
/// changed, so what it holds keeps its share instead of running over or vanishing. Split out of
/// <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file).
/// </summary>
internal sealed class VehicleCapacityMemory
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleCapacityMemory(CompPhobosVehicleSystems comp) => this.comp = comp;

    // ---- Amounts kept through a change of capacity (Framework 0.344.0, the fittings audit) ----

    /// <summary>Each running system's capacities at the last look, by system index and parameter. Derived, never saved: a load reads
    /// the saved shares against the fittings saved with them, so the memory starts from what the systems hold then.</summary>
    Dictionary<(int system, string parameter), float>? capacityMemory;

    /// <summary>Per system Def, its stores kept as a share of one capacity: a Fraction quantity whose every flow divides by the same
    /// parameter (the battery's charge by batteryAmpHours). Read from the Defs once.</summary>
    static readonly Dictionary<PhobosVehicleSystemDef, List<(int quantity, string parameter)>> sharesOfCapacity = new();

    static List<(int quantity, string parameter)> SharesOfCapacity(PhobosVehicleSystemDef def)
    {
        if (sharesOfCapacity.TryGetValue(def, out List<(int, string)>? known)) return known;
        var found = new List<(int, string)>();
        for (int q = 0; q < def.quantities.Count; q++)
        {
            QuantitySpec spec = def.quantities[q];
            if (spec.unit != QuantityUnit.Fraction || spec.Derived) continue;
            string? parameter = null;
            bool mixed = false;
            foreach (FlowSpec flow in def.flows)
            {
                if (flow.quantity != spec.name || flow.divideByParameter == null) continue;
                if (parameter == null) parameter = flow.divideByParameter;
                else if (parameter != flow.divideByParameter) mixed = true;
            }
            if (parameter != null && !mixed) found.Add((q, parameter));
        }
        sharesOfCapacity[def] = found;
        return found;
    }

    internal void RememberCapacities()
    {
        if (comp.states == null) return;
        capacityMemory = new Dictionary<(int, string), float>();
        for (int i = 0; i < comp.states.Count; i++)
        {
            var context = comp.ReadingContext(comp.states[i]);
            foreach ((int _, string parameter) in SharesOfCapacity(comp.states[i].Def)) capacityMemory[(i, parameter)] = context.Parameter(parameter);
        }
    }

    /// <summary>
    /// After fittings change, each store kept as a share of a capacity keeps the amount it held (Framework 0.344.0; the fittings audit of 27
    /// Nov 2026): a deep-cycle battery fitted to a half-charged truck held half of the bigger battery, a free top-up, and taking it off a free
    /// loss. FittingRule.ShareAfterCapacityChange: the share times the old capacity over the new, never above full.
    /// </summary>
    internal void KeepAmountsThroughFittings()
    {
        comp.BreakRest();
        if (comp.states == null) return;
        if (capacityMemory == null)
        {
            RememberCapacities();
            return;
        }
        for (int i = 0; i < comp.states.Count; i++)
        {
            SystemState state = comp.states[i];
            var context = comp.ReadingContext(state);
            foreach ((int quantity, string parameter) in SharesOfCapacity(state.Def))
            {
                float now = context.Parameter(parameter);
                if (capacityMemory.TryGetValue((i, parameter), out float before) && before > 0f && now > 0f && Mathf.Abs(before - now) > 1e-4f)
                {
                    double was = state.values[quantity];
                    state.values[quantity] = SystemIntegrator.Clamp(FittingRule.ShareAfterCapacityChange(was, before, now), state.min[quantity], state.max[quantity]);
                    // Seen in play (Framework 0.344.0, row 671): a capacity changed by a fitting, its amount kept.
                    if (Seen.Wants("vehicles.amount-kept", comp.Vehicle, parameter))
                    {
                        Seen.Note("vehicles.amount-kept", comp.Vehicle, state.Def.quantities[quantity].name + ": " + was.ToString("0.00") + " to "
                            + state.values[quantity].ToString("0.00"), parameter,
                            new[] { VehicleHookUp.Figure("before", before), VehicleHookUp.Figure("after", now), VehicleHookUp.Figure("shareBefore", was), VehicleHookUp.Figure("shareAfter", state.values[quantity]) });
                    }
                }
                capacityMemory[(i, parameter)] = now;
            }
        }
    }
}
