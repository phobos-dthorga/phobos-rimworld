using System.Collections.Generic;
using Phobos.Framework.Insides;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Which cabin is being made, for its generation step: set around the game's pocket map generation, as the game's own portal does. Since
/// Framework 0.721.0 the layout is the core's (<see cref="InsideGeneration"/>, docs/development/walk-in-machines.md, WR2): the plan and
/// <see cref="Bare"/> are the core's own, and setting <see cref="Generating"/> tells the core which fittings this cabin has.
/// </summary>
public static class CabinGeneration
{
    static CompPhobosVehicleCabin? generating;

    public static CompPhobosVehicleCabin? Generating
    {
        get => generating;
        set
        {
            generating = value;
            InsideGeneration.Fittings = value == null ? null : cell => GenStep_PhobosVehicleCabin.FittingFor(value, cell);
            InsideGeneration.Fitted = value == null ? null : (thing, _) =>
            {
                if (thing is Building_PhobosCabinWayOut wayOut) wayOut.Vehicle = value.Vehicle;
            };
        }
    }

    public static CabinPlan? Plan
    {
        get => InsideGeneration.Plan;
        set => InsideGeneration.Plan = value;
    }

    /// <summary>A closed cabin opening under the plan it closed under (Framework 0.713.0): the map is left bare, and everything, its floor, wall
    /// and fittings among it, is set down from the cabin's ledger.</summary>
    public static bool Bare
    {
        get => InsideGeneration.Bare;
        set => InsideGeneration.Bare = value;
    }
}

/// <summary>
/// A walk-in cabin's layout step. Since Framework 0.721.0 the layout itself is the core's <see cref="GenStep_PhobosInsideLayout"/>, and the
/// cabin map's Defs are the core's, their names kept; this class keeps its name for any mod that names it, and says which of the cabin's
/// fittings stands on each kind of cell: seats facing the aisle, litters, a deck tent's beds, tanks and the way out.
/// </summary>
public class GenStep_PhobosVehicleCabin : GenStep_PhobosInsideLayout
{
    /// <summary>The cabin's fitting for a kind of cell, or null for none.</summary>
    public static ThingDef? FittingFor(CompPhobosVehicleCabin comp, CabinCell cell) => cell switch
    {
        CabinCell.Seat => VehicleCabinDefOf.PhobosCabinSeat,
        CabinCell.LitterFoot => VehicleCabinDefOf.PhobosCabinLitter,
        // The roomy deck tent's beds are its own, comfier ones (Framework 0.234.0; the owner's choice of 22 Nov 2026).
        CabinCell.BedFoot => DeckTents.Roomy(comp.Vehicle) ? VehicleCabinDefOf.PhobosCabinBedRoomy : VehicleCabinDefOf.PhobosCabinBed,
        CabinCell.Tank => VehicleCabinDefOf.PhobosCabinTank,
        CabinCell.WayOut => VehicleCabinDefOf.PhobosCabinWayOut,
        _ => null,
    };
}

/// <summary>
/// The way out of a walk-in cabin: leads to wherever its vehicle now stands, or refuses with the reason while it is in the air. Saves only its
/// vehicle. Its button jumps the view to the vehicle.
/// </summary>
public class Building_PhobosCabinWayOut : Building
{
    public VehiclePawn? Vehicle;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (Vehicle == null) yield break;
        var view = new Command_Action
        {
            defaultLabel = "PhobosCabin_ViewVehicle".Translate(Vehicle.LabelShort.Named("VEHICLE")),
            defaultDesc = "PhobosCabin_ViewVehicleDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")),
            icon = KitIcons.Or(Vehicle.VehicleDef.uiIcon, SystemIcons.Switch),
            action = () => CameraJumper.TryJumpAndSelect(Vehicle),
        };
        if (!Vehicle.Spawned) view.Disable("PhobosCabin_LeaveInFlight".Translate(Vehicle.LabelShort.Named("VEHICLE")));
        yield return view;
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = VehicleCabins.LeaveRefusal(Vehicle) is { } why ? why : "PhobosCabin_WayOutReady".Translate(Vehicle!.LabelShort.Named("VEHICLE")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref Vehicle, "PhobosCabin_Vehicle");
    }
}
