using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Mounts the guns a fitted upgrade never got (Framework 0.958.2; the owner's report of 28 Dec 2026: the C-27J's MC-27J gun kit, fitted with
/// no cannon and no button for one). Vehicle Framework mounts an upgrade's guns once, as the upgrade is fitted, into its turret comp, and
/// after that only saves and loads them. Where the vehicle's Def lacked that comp the mounting threw, the upgrade still counted as fitted,
/// and nothing ever tried again: a Def given the comp later still left every vehicle already fitted without its gun. So when a vehicle is
/// placed on a map, each gun its fitted upgrades add and it does not carry (<see cref="FittedGunRule"/>) is mounted, exactly as Vehicle
/// Framework would have, and the player is told. It works on any faction's vehicle and any author's upgrade tree, mounts nothing twice, and
/// saves nothing: Vehicle Framework saves the gun from then on. A vehicle with no turret comp at all is left alone, as nothing can hold a
/// gun on it; scripts/check-upgrade-trees.py refuses such a Def of ours.
/// </summary>
public static class FittedGunMend
{
    static readonly string[] NoKeys = Array.Empty<string>();

    /// <summary>
    /// Looks once as the vehicle is placed, and mounts what is owed after everything on the map stands: the same moment Vehicle Framework
    /// mounts an upgrade's guns, on a vehicle whose every comp is set up. Costs a pass over its fitted upgrades, at spawn only.
    /// </summary>
    public static void AfterSpawn(VehiclePawn vehicle)
    {
        if (Owed(vehicle) is not { Count: > 0 }) return;
        LongEventHandler.ExecuteWhenFinished(() => Mount(vehicle));
    }

    static List<(string Node, string Gun)>? Owed(VehiclePawn vehicle)
    {
        if (vehicle.CompVehicleTurrets is not { } holder || vehicle.CompUpgradeTree?.Props?.def?.nodes is not { } nodes) return null;
        CompUpgradeTree tree = vehicle.CompUpgradeTree;
        List<FittedGuns>? fitted = null;
        foreach (UpgradeNode node in nodes)
        {
            if (node.upgrades.NullOrEmpty() || !tree.NodeUnlocked(node)) continue;
            foreach (Upgrade upgrade in node.upgrades)
            {
                if (upgrade is not TurretUpgrade guns) continue;
                (fitted ??= new List<FittedGuns>()).Add(new FittedGuns(node.key, Keys(guns.turrets), (IReadOnlyList<string>?)guns.removeTurrets ?? NoKeys));
            }
        }
        if (fitted == null) return null;
        var mounted = new HashSet<string>();
        if (holder.Turrets is { } turrets)
        {
            foreach (VehicleTurret turret in turrets) mounted.Add(turret.key);
        }
        return FittedGunRule.Owed(fitted, mounted);
    }

    static IReadOnlyList<string> Keys(List<VehicleTurret>? guns)
    {
        if (guns.NullOrEmpty()) return NoKeys;
        var keys = new List<string>(guns!.Count);
        foreach (VehicleTurret gun in guns) keys.Add(gun.key);
        return keys;
    }

    static void Mount(VehiclePawn vehicle)
    {
        if (vehicle.Destroyed || !vehicle.Spawned || vehicle.CompVehicleTurrets is not { } holder) return;
        // Worked out again: between the look and now a load may have finished, and nothing is mounted twice.
        if (Owed(vehicle) is not { Count: > 0 } owed) return;
        List<UpgradeNode> nodes = vehicle.CompUpgradeTree.Props.def.nodes;
        string? lastNode = null;
        List<string>? labels = null;
        foreach ((string nodeKey, string gunKey) in owed)
        {
            UpgradeNode? node = nodes.Find(n => n.key == nodeKey);
            VehicleTurret? template = Template(node, gunKey);
            if (node == null || template == null) continue;
            bool carried = false;
            try
            {
                holder.CopyAndAddTurret(template, nodeKey);
                carried = Carries(holder, gunKey);    // read back from the vehicle, never taken from the call
            }
            catch (Exception error)
            {
                VehicleSystemsMod.Logger.Error($"could not mount the {gunKey} of the fitted upgrade {nodeKey} on {vehicle.LabelShort}:", error);
            }
            if (Seen.WantsResult("vehicles.fitted-gun-mounted", carried, vehicle, nodeKey)) Seen.Result("vehicles.fitted-gun-mounted", carried, vehicle, gunKey, nodeKey);
            if (!carried) continue;
            PhobosAutoTargetUpgrade.AfterMounting(vehicle, node, gunKey);
            VehicleSystemsMod.Logger.Info($"mounted the {gunKey} of the fitted upgrade {nodeKey} on {vehicle.LabelShort}: it was fitted without it.");
            if (lastNode != null && lastNode != nodeKey) Tell(vehicle, nodes, lastNode, ref labels);
            lastNode = nodeKey;
            string label = template.def?.label ?? gunKey;
            if (!(labels ??= new List<string>()).Contains(label)) labels.Add(label);
        }
        if (lastNode != null) Tell(vehicle, nodes, lastNode, ref labels);
    }

    static VehicleTurret? Template(UpgradeNode? node, string gunKey)
    {
        if (node?.upgrades == null) return null;
        foreach (Upgrade upgrade in node.upgrades)
        {
            if (upgrade is not TurretUpgrade { turrets: { } guns }) continue;
            foreach (VehicleTurret gun in guns)
            {
                if (gun.key == gunKey) return gun;
            }
        }
        return null;
    }

    static bool Carries(CompVehicleTurrets holder, string gunKey)
    {
        if (holder.Turrets is not { } turrets) return false;
        foreach (VehicleTurret turret in turrets)
        {
            if (turret.key == gunKey) return true;
        }
        return false;
    }

    /// <summary>Tells the player what one upgrade now carries, for their own vehicles; another faction's is mounted without a word.</summary>
    static void Tell(VehiclePawn vehicle, List<UpgradeNode> nodes, string nodeKey, ref List<string>? labels)
    {
        if (labels is { Count: > 0 } && vehicle.Faction == Faction.OfPlayer)
        {
            string upgrade = nodes.Find(n => n.key == nodeKey)?.label ?? nodeKey;
            Messages.Message("PhobosVehicleSystems_FittedGunMounted".Translate(vehicle.LabelShort.Named("VEHICLE"), upgrade.Named("UPGRADE"),
                labels.ToCommaList(useAnd: true).Named("GUNS")), vehicle, MessageTypeDefOf.PositiveEvent, historical: false);
        }
        labels = null;
    }
}
