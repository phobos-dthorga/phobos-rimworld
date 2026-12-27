using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft flown in by its seller (D'thorga Framework; docs/development/vehicle-f35b.md, JK19): a raiders' flight in all but its errand, as a visit is. It
/// lands on the place <see cref="DeliveryGround"/> finds and is handed over where it stands; finding none after a few tries, it goes back over the edge
/// and the order waits. What an order is, and what becomes of it, is <see cref="AircraftSales"/>'s.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>Whether it is being delivered now, its seller's pilot aboard.</summary>
    public bool OnDelivery => raider is { order: > 0 };

    /// <summary>Just come in over the edge (FlightArrival.EnterAt), it makes for the place found for it.</summary>
    internal void BeginDelivery(int order)
    {
        raider = new RaiderPlan { order = order, mode = RaidLanding.Closest, stage = RaiderStage.Inbound, exitX = x, exitZ = z };
        // With nowhere to land yet it flies on, and looks again as it thinks; one that cannot hover circles.
        if (!PlanDeliveryLanding() && state == FlightState.Hover) state = FlightState.Moving;
    }

    /// <summary>
    /// The errand's own part of its thinking, asked before its crew are counted: once down it is handed over, whatever became of them. False where it
    /// does as a raiders' aircraft does: with nobody left to fly it, and on its way out.
    /// </summary>
    bool DeliveryThink(RaiderPlan plan)
    {
        if (plan.stage != RaiderStage.Inbound) return false;
        VehiclePawn v = Vehicle;
        if (!Airborne)
        {
            raider = null;
            AircraftSales.HandOver(v, plan.order);
            if (!WantsTicks) StopTicking();
            return true;
        }
        if (!v.HasEnoughOperators) return false;
        bool waiting = !HasTarget && !landCell.IsValid && state is FlightState.Hover or FlightState.Orbit;
        if (!waiting || (++plan.tries <= RaiderTries && PlanDeliveryLanding())) return true;
        Leave();
        Messages.Message("PhobosSale_MsgWentBack".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.NegativeEvent, historical: false);
        return true;
    }

    /// <summary>On its way to land where it can now, straight down or along a strip; false when there is nowhere.</summary>
    bool PlanDeliveryLanding()
    {
        if (DeliveryGround.For(Vehicle, Vehicle.Map) is not { } spot || LandRefusal(spot.Cell, spot.Rot) != null) return false;
        Land(spot.Cell, spot.Rot);
        return landCell == spot.Cell;
    }
}
