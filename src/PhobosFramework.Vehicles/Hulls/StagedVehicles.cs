using Phobos.Framework.Buildings;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A frame built in stages may become a vehicle (YD6, Framework 0.782.0; docs/development/strategic-submarine-yard.md): the core cannot make a
/// vehicle, so this tie-in tells it how, as Vehicle Framework makes one. The strategic submarine's frame becomes her vehicle at stage 4, lying in
/// the drained dock, where a boat cannot move until the dock is flooded.
/// </summary>
[StaticConstructorOnStartup]
public static class StagedVehicles
{
    static StagedVehicles() => StagedBuildMakers.Add(static (def, owner) =>
        def is VehicleDef vehicle ? Make(vehicle, owner ?? Faction.OfPlayer) : null);

    /// <summary>A vehicle made from a frame has her last stages and her trials before her (Framework 0.933.0); one from anywhere else has neither.</summary>
    static VehiclePawn Make(VehicleDef def, Faction owner)
    {
        VehiclePawn made = VehicleSpawner.GenerateVehicle(def, owner);
        HullYards.Of(made)?.Begin();
        return made;
    }
}
