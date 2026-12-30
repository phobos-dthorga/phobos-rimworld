using System;
using System.Collections.Generic;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Gives a vehicle of ours the seats its Def was given after it was built (Framework 0.1008.0; docs/development/aircraft/vehicle-ac130u.md, GS8: the
/// AC-130U's four gunners became one at the 25 mm, one at the 40 mm and two at the 105 mm). Vehicle Framework makes a vehicle's seats once, when the
/// vehicle is made, and afterwards only loads them, so one from an older save would lack them, and an upgrade that gives a seat its gun would fail.
/// When a vehicle is placed on a map, each seat missing is added, and whoever sits where there are now fewer places moves to the new ones, so nobody
/// is put out. Once it has them there is nothing to do, and nothing is saved: Vehicle Framework saves the seats. Only Defs of ours: what another
/// author changes in theirs is theirs to carry over.
/// </summary>
public static class SeatMend
{
    public static void AfterSpawn(VehiclePawn vehicle)
    {
        if (!VehicleWorkLimits.IsOurs(vehicle.VehicleDef) || Missing(vehicle) == null) return;
        LongEventHandler.ExecuteWhenFinished(() => Add(vehicle));
    }

    /// <summary>The Def's seats this one lacks, less those a fitted upgrade takes out on purpose; null with none.</summary>
    static List<VehicleRole>? Missing(VehiclePawn vehicle)
    {
        List<VehicleRole>? missing = null;
        if (vehicle.VehicleDef.properties?.roles is not { } roles || vehicle.handlers == null) return null;
        foreach (VehicleRole role in roles)
        {
            if (vehicle.GetHandler(role.key) == null && !TakenOut(vehicle, role.key)) (missing ??= new List<VehicleRole>()).Add(role);
        }
        return missing;
    }

    static bool TakenOut(VehiclePawn vehicle, string roleKey)
    {
        if (vehicle.CompUpgradeTree is not { Props.def.nodes: { } nodes } tree) return false;
        foreach (UpgradeNode node in nodes)
        {
            if (node.upgrades.NullOrEmpty() || !tree.NodeUnlocked(node)) continue;
            foreach (Upgrade upgrade in node.upgrades)
            {
                if (upgrade is VehicleUpgrade { roles: { } changed } && changed.Exists(one => one.remove && one.editKey.NullOrEmpty() && one.key == roleKey)) return true;
            }
        }
        return false;
    }

    static void Add(VehiclePawn vehicle)
    {
        if (vehicle.Destroyed || !vehicle.Spawned || Missing(vehicle) is not { } missing) return;
        int aboard = vehicle.AllPawnsAboard.Count, moved = 0;
        try
        {
            foreach (VehicleRole role in missing) vehicle.AddRole(role);
            moved = SpreadOut(vehicle, missing);
            vehicle.RecachePawnCount();
        }
        catch (Exception error)
        {
            VehicleSystemsMod.Logger.Error($"could not give {vehicle.LabelShort} the seats its design has gained:", error);
        }
        vehicle.EventRegistry[VehicleEventDefOf.PawnChangedSeats].ExecuteEvents();
        VehicleSystemsMod.Logger.Info($"gave {vehicle.LabelShort} {missing.Count} kind(s) of seat its design has gained, and moved {moved} of its people to them.");
        // Read back from the vehicle: every seat there, nobody lost, and nobody more in a seat than it holds.
        bool held = Missing(vehicle) == null && vehicle.AllPawnsAboard.Count == aboard && !vehicle.handlers.Exists(one => one.thingOwner.Count > one.role.Slots);
        if (Seen.WantsResult("vehicles.seats-added", held, vehicle)) Seen.Result("vehicles.seats-added", held, vehicle, missing.Count + " kinds, " + moved + " moved");
    }

    /// <summary>Moves those a seat no longer has a place for into the new seats. Returns how many moved.</summary>
    static int SpreadOut(VehiclePawn vehicle, List<VehicleRole> added)
    {
        int moved = 0;
        foreach (VehicleRoleHandler full in vehicle.handlers)
        {
            while (full.thingOwner.Count > full.role.Slots)
            {
                VehicleRoleHandler? free = vehicle.handlers.Find(one => one.AreSlotsAvailable && added.Exists(role => role.key == one.role.key));
                if (free == null || !full.thingOwner.TryTransferToContainer(full.thingOwner[full.thingOwner.Count - 1], free.thingOwner, canMergeWithExistingStacks: false)) break;
                moved++;
            }
        }
        return moved;
    }
}
