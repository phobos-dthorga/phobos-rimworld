using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The gravship's launch confirmation names vehicles that stand partly off the ship's floor (Framework 0.188.0;
/// docs/development/vehicle-emergent-play.md, EM18). The game carries any vehicle whose centre cell is on the floor, and already lists the
/// ones whose centre is off it among what will be left behind; it says nothing of a vehicle that comes along with part of its body
/// hanging over the edge. The window is the core's (<see cref="GravshipLaunchNotes"/>, since 0.454.0): this only says which.
/// </summary>
[StaticConstructorOnStartup]
public static class GravshipOverhangWarning
{
    static GravshipOverhangWarning() => GravshipLaunchNotes.Register(() => "PhobosVehicleSystems_GravshipOverhang".Translate(), engine =>
    {
        List<VehiclePawn> hanging = Overhanging(engine).ToList();
        if (hanging.Count > 0) Seen.Note("vehicles.gravship-overhang", hanging[0]);
        return hanging.Select(v => v.LabelShortCap.ToString()).ToList();
    });

    /// <summary>The player's vehicles that will ride along (centre on the floor) with a cell of their body off it.</summary>
    public static IEnumerable<VehiclePawn> Overhanging(Building_GravEngine engine)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Players(engine.Map))
        {
            if (!engine.ValidSubstructureAt(vehicle.Position)) continue;
            foreach (IntVec3 cell in vehicle.OccupiedRect())
            {
                if (engine.ValidSubstructureAt(cell)) continue;
                yield return vehicle;
                break;
            }
        }
    }
}
