using RimWorld;
using Phobos.Framework.Vehicles.Rules;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// "Idle to charge" (Framework 0.568.0; the owner's card of 10 Dec 2026, after a camp's HEMTT and Osprey stood at 5% with their radios held
/// off by the charge reserve): a parked vehicle with its switch on runs its engine while its battery is below the route loops' start line, or
/// while the reserve holds anything off, and stops once above their stop line. Fuel burns at idle as it would on the road. The switch is the
/// vehicle's own (<see cref="CompPhobosVehicleSystems.IdleToCharge"/>); <see cref="ParkedChargeRule"/> decides.
/// </summary>
public static class ParkedCharging
{
    /// <summary>Whether the engine idles to charge now. Read at each systems update; no allocation.</summary>
    public static bool Runs(CompPhobosVehicleSystems comp, bool parked)
    {
        if (!parked || !comp.IdleToCharge)
        {
            comp.ChargingParked = false;
            return false;
        }
        PhobosRemoteControlRulesDef rules = PhobosRemoteControlRulesDef.Current;
        double charge = comp.TryGetQuantity("charge", out float held) ? held : double.NaN;
        bool before = comp.ChargingParked;
        comp.ChargingParked = ParkedChargeRule.Runs(before, charge, comp.ReserveDepth > 0, rules.loopChargeStartBelow, rules.loopChargeStopAbove);
        // Seen in play (row 2176): a parked vehicle started its engine to charge its battery; the case says why.
        if (comp.ChargingParked && !before && comp.Vehicle is { } vehicle && Seen.Wants("vehicles.idle-to-charge", vehicle))
            Seen.Note("vehicles.idle-to-charge", vehicle, vehicle.LabelShort, variant: comp.ReserveDepth > 0 ? "reserve" : "low");
        return comp.ChargingParked;
    }

    /// <summary>Turns the switch on or off, and has the vehicle look again at once, so the engine starts or stops now.</summary>
    public static void Set(CompPhobosVehicleSystems comp, bool on)
    {
        if (comp.IdleToCharge == on) return;
        comp.IdleToCharge = on;
        comp.UpdateNow();
    }

    /// <summary>The vehicle's "Idle to charge" switch, on a parked vehicle with a battery and an engine. Presentation: it calls <see cref="Set"/>.</summary>
    public static Gizmo Toggle(CompPhobosVehicleSystems comp)
    {
        var toggle = new Command_Toggle
        {
            defaultLabel = "PhobosVehicleSystems_IdleToCharge".Translate(),
            defaultDesc = "PhobosVehicleSystems_IdleToChargeDesc".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")),
            icon = SystemIcons.For("Phobos/VehicleSystems/Dash/Battery"),
            isActive = () => comp.IdleToCharge,
            toggleAction = () => Set(comp, !comp.IdleToCharge),
        };
        // What is possible stays in view (phobos-modkit rules/designs.md): an engine that will not start says why. Once on, it can always go off.
        if (!comp.IdleToCharge && comp.StartRefusal is { } why)
            toggle.Disable("PhobosVehicleSystems_IdleToChargeNoStart".Translate(why.Named("WHY")).Resolve());
        return toggle;
    }
}
