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
/// The systems' quantities as other code reads and sets them: a running system's figure, set or added to by name, the floors fittings put
/// under a parameter, and whether a reading means anything on this vehicle. Split out of <see cref="CompPhobosVehicleSystems"/> by concern
/// (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleQuantities
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleQuantities(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>The least a system's parameter may be, set by what is fitted (a large battery). Derived, never saved.</summary>
    public void SetParameterFloor(string name, float floor) => (ParameterFloors ??= new Dictionary<string, float>())[name] = floor;

    internal Dictionary<string, float>? ParameterFloors { get; private set; }

    /// <summary>Whether a reading means anything on this vehicle, for the tabs and the diagnosis: a ground-only one does not on an aircraft.</summary>
    public bool Shows(QuantitySpec quantity) => !quantity.groundOnly || comp.Powertrain?.IsAircraft != true;

    // ---- Quantities ----

    /// <summary>A quantity of any system running on this vehicle. A system switched off in the settings, or a cab system on an open
    /// vehicle, reads as absent: its last value is frozen, and other systems must not go on reading it (the crew kept feeling a
    /// switched-off cab's last temperature, and a cab heater would have read a switched-off cooling system's frozen coolant).</summary>
    public bool TryGetQuantity(string name, out float value)
    {
        if (comp.states != null)
        {
            foreach (SystemState state in comp.states)
            {
                if (!comp.Enabled(state)) continue;
                int index = state.Def.QuantityIndex(name);
                if (index >= 0)
                {
                    value = (float)state.values[index];
                    return true;
                }
            }
        }
        value = 0f;
        return false;
    }

    public void SetQuantity(string name, float value) => ChangeQuantity(name, _ => value);

    public void AddToQuantity(string name, float amount) => ChangeQuantity(name, current => current + amount);

    void ChangeQuantity(string name, System.Func<double, double> change)
    {
        comp.BreakRest();
        comp.EnsureStates();
        if (comp.states == null) return;
        foreach (SystemState state in comp.states)
        {
            int index = state.Def.QuantityIndex(name);
            if (index < 0 || state.Def.quantities[index].Derived) continue;
            state.values[index] = SystemIntegrator.Clamp(change(state.values[index]), state.min[index], state.max[index]);
            state.Def.Worker.UpdateDerived(comp.ReadingContext(state));
            return;
        }
    }
}
