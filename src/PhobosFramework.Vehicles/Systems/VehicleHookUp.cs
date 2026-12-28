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
/// Shore power: whether a parked vehicle is hooked up to the colony's power grid, which then carries its loads and charges it, and the
/// watts it takes. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card
/// rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleHookUp
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleHookUp(CompPhobosVehicleSystems comp) => this.comp = comp;

    internal bool? shorePowered;

    /// <summary>
    /// Whether the grid carries this parked vehicle's loads now (Framework 0.120.0; owner, 17 Nov 2026): its hook-up conduit lies under it, is
    /// on a grid with power to give, and the grid has not cut it off. Read at most once per update.
    /// </summary>
    public bool GridCarriesLoads
    {
        get
        {
            if (gridCarries.HasValue) return gridCarries.Value;
            // Not while the engine runs (Framework 0.120.5, fault-read G4): the alternator carries the loads then, and the engine burns fuel for
            // them, so the grid paying too was paying twice.
            gridCarries = !comp.EngineRunning && !comp.AccessoryPower.OutletGiving && GridHookedUp();
            return gridCarries.Value;
        }
    }

    internal bool? gridCarries;

    /// <summary>The watts the grid gives this vehicle now (0 when it is not hooked up), noted when seen in play. Derived, never saved.</summary>
    public float GridWatts { get; private set; }

    /// <summary>
    /// Sets the hook-up's draw on the colony's grid (Framework 0.120.0): the loads the grid carries and the battery's charge, at the vehicle's
    /// voltage through the supply's efficiency (HookUpRule). The other pieces under the vehicle draw nothing. Off the grid, nothing.
    /// Framework 0.120.5 (fault-read G3 and G4): the draw is asked of the grid whenever the meter's own net has power to give, so the grid
    /// can turn the meter on or off by its own rules; nothing is asked while the engine runs, and no charge while a service lead gives it.
    /// </summary>
    internal void UpdateHookUp()
    {
        CompPowerTrader? meter = VehicleConduits.Meter(comp);
        GridWatts = 0f;
        comp.AccessoryPower.OutletWatts = 0f;
        comp.AccessoryPower.OutletGiving = false;
        if (meter == null) return;
        // The power outlet (Framework 0.129.0, Y1): switched on, it turns the same meter round, giving the camp's devices what they ask, up to
        // its rating. The vehicle then draws nothing from that grid.
        if (comp.AccessoryPower.OutletWanted && comp.AccessoryPower.LoadRuns(CampOutlet.LoadName))
        {
            comp.AccessoryPower.OutletGiving = true;
            comp.AccessoryPower.OutletWatts = (float)CampRule.OutletWatts(CampOutlet.CampAsks(meter), CampRule.OutletRating(CompPhobosVehicleSystems.Rules.outletWattsAt12Volts, comp.EngineLoads.ElectricalVolts()));
            meter.PowerOn = true;
            meter.PowerOutput = comp.AccessoryPower.OutletWatts;
            if (comp.AccessoryPower.OutletWatts > 0f && Seen.Wants("vehicles.outlet-giving", comp.Vehicle)) Seen.Note("vehicles.outlet-giving", comp.Vehicle, comp.AccessoryPower.OutletWatts.ToString("0") + " W");
            return;
        }
        double carried = 0, charging = 0, houseCharging = 0, heaterWatts = 0;
        if (!comp.EngineRunning && NetOffers(meter))
        {
            carried = HookUpRule.CarriedAmps(comp.loadAmps, CompPhobosVehicleSystems.Rules.hookUpRatingAmps);
            double chargerAmps = 0, charge = 1;
            if (!ServiceLeads.Feeding(comp.Vehicle))
            {
                foreach (SystemState state in comp.states!)
                {
                    int q = state.Def.QuantityIndex("charge");
                    if (q < 0 || !comp.Enabled(state)) continue;
                    charge = state.values[q];
                    chargerAmps = comp.ReadingContext(state).Parameter("shoreChargeAmps");
                    break;
                }
                // Framework 0.334.0 (the fittings audit of 27 Nov 2026): the house battery's shore charger is paid for too. Before, only the
                // starting battery's charger was billed, and the house battery filled from nowhere. What flowed into it at the last update,
                // which with the engine off is the shore charger's alone, so its taper and a lithium one's refusal in frost are followed.
                if (comp.AccessoryPower.HouseBatteryFitted) houseCharging = comp.EngineLoads.HouseIntoAmps();
                // Framework 0.334.0 (the fittings audit): the block heater and the battery warmer run off the mains, so they are billed at
                // their own watts, with no 12-volt supply between. A service lead's generator gives them their warmth, as it does the charge.
                if (comp.states is { Count: > 0 }) heaterWatts = comp.Fittings.GridDrawWatts(comp.ReadingContext(comp.states[0]));
            }
            charging = HookUpRule.ChargeAmps(chargerAmps, charge) + houseCharging;
            GridWatts = (float)(HookUpRule.GridWatts(carried, charging, comp.EngineLoads.ElectricalVolts(), CompPhobosVehicleSystems.Rules.hookUpEfficiency) + PowerUnits.ToGameWatts(heaterWatts));
        }
        meter.PowerOutput = -GridWatts;
        // Framework 0.137.3: noted only for a real draw. A full battery on the grid settles where the charger's last trickle matches the
        // battery's self-discharge, a float charge of a few milliamps (a tenth of a watt), which noted every parked vehicle as "0 W".
        // Framework 0.138.0: its figures as numbers, and carrying loads or only charging as its case, so each is noted once a session.
        if (Seen.On && GridWatts >= SeenGridWatts)
        {
            Seen.Note("vehicles.grid-hook-up", comp.Vehicle, GridWatts.ToString("0") + " W: loads " + carried.ToString("0.0") + " A, charging " + charging.ToString("0.0") + " A",
                carried >= SeenLoadsAmps ? "carrying loads" : "charging only",
                new[] { Figure("W", GridWatts), Figure("loadsA", carried), Figure("chargingA", charging), Figure("houseA", houseCharging),
                    Figure("heaterW", heaterWatts) });
        }
        // Framework 0.340.1: the house battery's charge and the heaters each note themselves, only when the grid pays for them. Before,
        // rows 647 and 648 judged the general note above by a figure, so every hooked-up vehicle with no house battery or heater showed
        // on the test list as seen with the wrong figures (the owner's Cherokee, 27 Nov 2026).
        if (houseCharging >= SeenHouseAmps && Seen.Wants("vehicles.grid-pays-house-charge", comp.Vehicle))
        {
            Seen.Note("vehicles.grid-pays-house-charge", comp.Vehicle, houseCharging.ToString("0.0") + " A of " + GridWatts.ToString("0") + " W",
                values: new[] { Figure("houseA", houseCharging), Figure("W", GridWatts) });
        }
        if (heaterWatts > 0 && Seen.Wants("vehicles.grid-pays-heaters", comp.Vehicle))
        {
            Seen.Note("vehicles.grid-pays-heaters", comp.Vehicle, heaterWatts.ToString("0") + " W of " + GridWatts.ToString("0") + " W",
                values: new[] { Figure("heaterW", heaterWatts), Figure("W", GridWatts) });
        }
    }

    /// <summary>The least house battery charge, in amps, the seen-in-play note counts as the grid paying for it (testing only): past the
    /// float trickle of a full battery.</summary>
    const double SeenHouseAmps = 0.5;

    /// <summary>The least grid draw the seen-in-play note counts as the hook-up at work, in the game's watts (testing only, never play).</summary>
    const float SeenGridWatts = 1f;

    /// <summary>The loads, in amps, from which the grid note's case is "carrying loads" rather than "charging only" (testing only).</summary>
    const double SeenLoadsAmps = 1;

    internal static KeyValuePair<string, double> Figure(string name, double value) => new(name, System.Math.Round(value, 3));

    /// <summary>Whether the meter's own net has power to give beyond what the meter itself draws: stored energy, or a surplus.</summary>
    static bool NetOffers(CompPowerTrader meter)
    {
        PowerNet? net = meter.PowerNet;
        if (net == null) return false;
        if (net.CurrentStoredEnergy() > 1f) return true;
        float ours = meter.PowerOn ? meter.PowerOutput * CompPower.WattsToWattDaysPerTick : 0f;
        return net.CurrentEnergyGainRate() - ours > 0f;
    }

    /// <summary>Whether the grid hook-up delivers now: the meter beneath the vehicle is switched on by its grid, and that grid has power.</summary>
    bool GridHookedUp()
    {
        CompPowerTrader? meter = VehicleConduits.Meter(comp);
        return meter != null && meter.PowerOn && NetOffers(meter);
    }

    /// <summary>
    /// Why nothing charges this vehicle's battery as it stands (Framework 0.965.1; ElectricsRule.WhyNotCharging). A boat afloat is left out: no
    /// conduit goes on water, and her mooring's own words say where she takes power. Costs a look over the hook-up's own power net, only for a
    /// parked vehicle short of charge.
    /// </summary>
    internal ChargingGap WhyNotCharging(bool shortOfFull, bool charging)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (!shortOfFull || charging || comp.EngineRunning || !comp.ParkedForPipes || vehicle.VehicleDef.type == VehicleType.Sea) return ChargingGap.None;
        if (comp.AccessoryPower.OutletGiving) return ChargingGap.None;
        CompPowerTrader? meter = VehicleConduits.Meter(comp);
        bool beside = meter == null ? VehicleConduits.ConduitBeneath(vehicle) : LineBeside(meter);
        return ElectricsRule.WhyNotCharging(parked: true, comp.EngineRunning, shortOfFull, charging, meter != null, beside, meter != null && NetOffers(meter));
    }

    /// <summary>Whether the meter's net is more than vehicles' own hook-ups: something of the player's touches it.</summary>
    static bool LineBeside(CompPowerTrader meter)
    {
        if (meter.PowerNet is not { } net) return false;
        for (int i = 0; i < net.transmitters.Count; i++)
        {
            if (net.transmitters[i].parent.def != VehicleConduits.Conduit) return true;
        }
        return false;
    }

    /// <summary>
    /// Whether the parked vehicle has shore power: a generator set's service lead feeding it, or its grid hook-up delivering. Read at most once
    /// per update. Framework 0.120.5 (fault-read G3): it was any powered net within a cell, the meter on or not, so the battery charged
    /// with nothing billed beside a powered appliance, on a grid short of surplus, or in a brown-out. A vehicle standing where every cell
    /// already has a conduit has no meter of its own, and so no shore power from that grid.
    /// </summary>
    public bool ShorePowered()
    {
        if (shorePowered.HasValue) return shorePowered.Value;
        shorePowered = false;
        VehiclePawn vehicle = comp.Vehicle;
        if (!vehicle.Spawned || comp.Moving) return false;
        shorePowered = ServiceLeads.Feeding(vehicle) || (!comp.AccessoryPower.OutletGiving && GridHookedUp());
        return shorePowered.Value;
    }
}
