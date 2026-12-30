using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Whether somebody able is in a seat that neither drives nor shoots (Framework 0.1009.0): a sensor's operator, a loader. Vehicle Framework asks nothing of
/// whoever sits in such a seat, so this does.
/// </summary>
public static class SeatWork
{
    /// <summary>Whether this one can do the work of the seat: on the vehicle's side, up and with the use of their hands.</summary>
    public static bool Able(VehicleRoleHandler handler, Pawn pawn) =>
        pawn.Faction == handler.vehicle.Faction && VehicleRoleHandler.CanOperateRole(pawn, handler.role.HandlingTypes | HandlingType.Movement);

    /// <summary>Whether somebody able is in one of this role's seats.</summary>
    public static bool Attended(VehiclePawn vehicle, string roleKey)
    {
        foreach (VehicleRoleHandler handler in vehicle.handlers)
        {
            if (handler.role.key != roleKey) continue;
            foreach (Pawn pawn in handler.thingOwner)
                if (Able(handler, pawn)) return true;
        }
        return false;
    }

    /// <summary>The seat's own name, for a reason that says who is missing; null for a role the vehicle has not.</summary>
    public static string? Label(VehiclePawn vehicle, string roleKey)
    {
        foreach (VehicleRoleHandler handler in vehicle.handlers)
            if (handler.role.key == roleKey) return handler.role.label;
        return null;
    }
}
