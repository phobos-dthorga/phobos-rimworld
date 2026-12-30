using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle's queue of upgrades from its Vehicle Framework tree: <see cref="CompPhobosUpgradeQueue"/>'s props. Added at start-up to every
/// vehicle with a tree.</summary>
public class CompProperties_PhobosUpgradeQueue : CompProperties
{
    public CompProperties_PhobosUpgradeQueue() => compClass = typeof(CompPhobosUpgradeQueue);
}

/// <summary>Gives every vehicle with an upgrade tree, whoever made it, a queue for it (Framework 0.886.0; docs/development/upgrade-queues.md, UQ12).</summary>
[StaticConstructorOnStartup]
public static class UpgradeQueueSetup
{
    static UpgradeQueueSetup()
    {
        // Vehicles on the road keep their queues, and the colony's list shows them (0.888.0).
        UpgradeQueues.Away.Add(OnTheRoad);
        UpgradeQueues.Away.Add(Aboard);
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.GetCompProperties<CompProperties_UpgradeTree>()?.def == null || def.GetCompProperties<CompProperties_PhobosUpgradeQueue>() != null) continue;
            var props = new CompProperties_PhobosUpgradeQueue();
            def.comps.Add(props);
            props.ResolveReferences(def);
        }
    }

    static IEnumerable<IUpgradeWork> OnTheRoad()
    {
        foreach (RimWorld.Planet.Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan is not Vehicles.World.VehicleCaravan { IsPlayerControlled: true } convoy) continue;
            // With what they tow, sling and carry (Framework 0.905.0, LL23).
            foreach (VehiclePawn vehicle in SlingLoads.WithLoads(convoy.VehiclesListForReading))
            {
                foreach (IUpgradeWork work in WorkOf(vehicle)) yield return work;
            }
        }
    }

    /// <summary>A vehicle in a hold or on a deck, or on a sling, of one that stands on a map keeps its queues too, and is on no map itself.</summary>
    static IEnumerable<IUpgradeWork> Aboard()
    {
        foreach (Map map in Find.Maps)
        {
            foreach (VehiclePawn carrier in map.mapPawns.AllPawnsSpawned.OfType<VehiclePawn>().Where(v => v.Faction == Faction.OfPlayer))
            {
                foreach (IUpgradeWork work in SlingLoads.CarriedBy(carrier).SelectMany(WorkOf)) yield return work;
            }
        }
    }

    static IEnumerable<IUpgradeWork> WorkOf(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosUpgradeQueue>() is { } tree) yield return tree.Queue;
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is { Usable: true } systems) yield return systems.Fittings.Queue;
    }
}

/// <summary>
/// The upgrades queued for a vehicle from its Vehicle Framework tree (Framework 0.886.0; docs/development/upgrade-queues.md, UQ11 and UQ12). It keeps the list
/// and gives it a look every 250 ticks; the tree and its work stay Vehicle Framework's. Another faction's vehicle has an empty list, which costs one test.
/// </summary>
public sealed class CompPhobosUpgradeQueue : ThingComp, ISteadyLook
{
    TreeUpgradeQueue? queue;

    public TreeUpgradeQueue Queue => queue ??= new TreeUpgradeQueue((VehiclePawn)parent);

    void ISteadyLook.SteadyLook() => Queue.Look();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        MapRegistry<IUpgradeWork>.Add(parent.Map, Queue);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<IUpgradeWork>.Remove(map, Queue);
        // Parked on a gravship as it lifts, what was brought for her upgrades goes along (Framework 0.959.0).
        if (!BuildingWorks.GoesAlong(parent)) Queue.Left(map, parent.Position);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Queue.ExposeData("PhobosVehicleUpgradeQueue");
    }

    public override string? CompInspectStringExtra() => parent.Faction == Faction.OfPlayer ? Queue.RestLine() : null;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        // Shown only while there is a queue: it is filled from the vehicle's Upgrades tab, where the button to add one always stands, and a
        // vehicle's bar has little room (docs/development/gizmo-crowding.md).
        if (parent.Faction != Faction.OfPlayer || !Queue.Any) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosUpgradeQueue_Gizmo".Translate(Queue.Count.Named("COUNT")),
            defaultDesc = "PhobosUpgradeQueue_GizmoDesc".Translate(),
            icon = BuildingUpgrades.Icon,
            action = Queue.Open,
        }.In(BarFamilyDefOf.PhobosBar_Workshop, "shop.queue");
    }
}

/// <summary>
/// Vehicle Framework's upgrade tree as a host of the shared queue: its jobs are nodes, by their keys, and it asks the tree's own checks, with our any-of links
/// and research (<see cref="UpgradeAnyOf"/>, <see cref="UpgradeResearchGate"/>). Starting one makes Vehicle Framework undraft the vehicle and turn everyone
/// out, so the next starts only while it stands parked at home and empty, with everything for it on the map (the owner's card of 24 Dec 2026).
/// </summary>
public sealed class TreeUpgradeQueue : UpgradeQueue
{
    readonly VehiclePawn vehicle;

    public TreeUpgradeQueue(VehiclePawn vehicle) => this.vehicle = vehicle;

    CompUpgradeTree? Tree => vehicle.CompUpgradeTree;
    UpgradeNode? NodeOf(string key) => Tree?.Props.def.GetNode(key);

    public override ThingWithComps Thing => vehicle;
    protected override string HostName => "vehicle";
    protected override bool Workable => vehicle.Spawned && vehicle.Faction == Faction.OfPlayer && Tree != null;
    protected override bool Stands => false;
    protected override bool HoldsWhenCalledOff => true;
    protected override (string key, bool remove)? UnderWay => Tree?.NodeUnlocking is { } node ? (node.key, Tree.upgrade.Removal) : null;

    public override string? WaitsToStart
    {
        get
        {
            if (vehicle.Map is not { IsPlayerHome: true } map) return "PhobosUpgradeQueue_WaitHome".Translate().Resolve();
            if (BayTrips.Busy(vehicle, null)) return "PhobosUpgradeQueue_WaitParked".Translate().Resolve();
            return GenHostility.AnyHostileActiveThreatToPlayer(map) ? "PhobosUpgradeQueue_WaitEnemies".Translate().Resolve() : null;
        }
    }

    // ---- What may join ----

    /// <summary>Whether two nodes fill the same place, named on either side.</summary>
    static bool Rival(UpgradeNode a, UpgradeNode b) => a != b && (Excludes(a, b.key) || Excludes(b, a.key));

    static bool Excludes(UpgradeNode node, string key) =>
        node.disableIfUpgradeNodeEnabled == key || (node.disableIfUpgradeNodesEnabled?.Contains(key) ?? false);

    /// <summary>A fitted upgrade that keeps this one off.</summary>
    UpgradeNode? RivalFitted(UpgradeNode node) => Tree!.Props.def.nodes.FirstOrDefault(other => other != node && Excludes(node, other.key) && Tree.NodeUnlocked(other));

    /// <summary>A fitted upgrade that needs this one.</summary>
    UpgradeNode? Dependant(UpgradeNode node, bool staying = false) => Tree!.Props.def.nodes.FirstOrDefault(other =>
        other.prerequisiteNodes?.Contains(node.key) == true && Tree.NodeUnlocked(other) && !(staying && Has(other.key, remove: true)));

    /// <summary>Why fitting this upgrade, or taking it off, cannot join the queue, in the player's words, or null.</summary>
    public string? Refusal(UpgradeNode node, bool remove)
    {
        NamedArgument upgrade = node.label.Named("UPGRADE");
        bool queued = Find(node.key) != null;
        if (remove)
        {
            UpgradeNode? needs = Dependant(node, staying: true);
            return UpgradeQueueRule.CanQueueRemoval(Tree!.NodeUnlocked(node), queued, needs != null, needingComingOff: false) switch
            {
                UpgradeQueueRefusal.None => Has(node.key, remove: true) ? null : HeldOn(node),
                UpgradeQueueRefusal.Done => "PhobosUpgrade_RefuseNotFitted".Translate(upgrade).Resolve(),
                UpgradeQueueRefusal.Queued => "PhobosUpgrade_RefuseQueued".Translate(upgrade).Resolve(),
                _ => "PhobosUpgrade_RefuseNeeded".Translate(needs!.label.Named("OTHER")).Resolve(),
            };
        }
        UpgradeNode? rival = RivalFitted(node);
        UpgradeNode? rivalQueued = Jobs.Where(job => !job.remove).Select(job => NodeOf(job.key)).FirstOrDefault(other => other != null && Rival(node, other));
        return UpgradeQueueRule.CanQueueFitting(Tree!.NodeUnlocked(node), queued, rival != null, rival != null && Has(rival.key, remove: true), rivalQueued != null) switch
        {
            UpgradeQueueRefusal.None => null,
            UpgradeQueueRefusal.Done => "PhobosUpgrade_RefuseFitted".Translate(upgrade).Resolve(),
            UpgradeQueueRefusal.Queued => "PhobosUpgrade_RefuseQueued".Translate(upgrade).Resolve(),
            UpgradeQueueRefusal.RivalQueued => "PhobosUpgrade_RefuseRivalQueued".Translate(rivalQueued!.label.Named("OTHER")).Resolve(),
            _ => "PhobosUpgrade_RefuseInPlaceOf".Translate(rival!.label.Named("OTHER"), upgrade).Resolve(),
        };
    }

    /// <summary>What an any-of link says holds it on, unless every upgrade fitted beside it is to come off.</summary>
    string? HeldOn(UpgradeNode node) =>
        Tree!.Props.def.nodes.Any(other => other != node && Tree.NodeUnlocked(other) && Has(other.key, remove: true)) ? null : UpgradeAnyOf.RemovalRefusal(Tree, node);

    // ---- What a job waits for ----

    /// <summary>What holds an upgrade besides goods, or null.</summary>
    public UpgradeVerdict? Barred(UpgradeNode node, bool remove)
    {
        CompUpgradeTree tree = Tree!;
        if (remove)
        {
            if (!tree.NodeUnlocked(node)) return UpgradeVerdict.Done;
            if (Dependant(node) is { } dependant)
                return new UpgradeVerdict(UpgradeWait.Needed, "PhobosUpgradeQueue_WaitNeeded".Translate(dependant.label.Named("OTHER")).Resolve());
            return UpgradeAnyOf.RemovalRefusal(tree, node) is { } held ? new UpgradeVerdict(UpgradeWait.Needed, held) : null;
        }
        if (tree.NodeUnlocked(node)) return UpgradeVerdict.Done;
        if (tree.Disabled(node))
            return new UpgradeVerdict(UpgradeWait.InPlaceOf, "PhobosUpgradeQueue_WaitInPlaceOf".Translate((RivalFitted(node)?.label ?? "").Named("OTHER")).Resolve());
        if (node.prerequisiteNodes?.Select(NodeOf).FirstOrDefault(first => first != null && !tree.NodeUnlocked(first)) is { } first)
            return new UpgradeVerdict(UpgradeWait.NeedsFirst, (Has(first.key, remove: false) ? "PhobosUpgradeQueue_WaitFirstQueued" : "PhobosUpgradeQueue_WaitFirst")
                .Translate(first.label.Named("FIRST")).Resolve());
        if (UpgradeAnyOf.Refusal(tree, node) is { } anyOf) return new UpgradeVerdict(UpgradeWait.NeedsFirst, anyOf);
        if (UpgradeResearchGate.Missing(node) is { } research)
            return new UpgradeVerdict(UpgradeWait.Research, "PhobosUpgradeQueue_WaitResearch".Translate(research.label.Named("RESEARCH")).Resolve());
        // Another mod's own condition on the tree.
        return tree.PrerequisitesMet(node) ? null : new UpgradeVerdict(UpgradeWait.Other, "PhobosUpgradeQueue_WaitOther".Translate().Resolve());
    }

    protected override UpgradeVerdict Judge(UpgradeJob job)
    {
        if (NodeOf(job.key) is not { } node) return UpgradeVerdict.Done;
        return Barred(node, job.remove) ?? (vehicle.Map is { } map ? UpgradeMeans.Judge(map, NeedsOf(job, underWay: false), skill: 0) : UpgradeVerdict.Ready);
    }

    protected override UpgradeVerdict JudgeUnderWay() => vehicle.Map is { } map ? UpgradeMeans.Judge(map, Missing(), skill: 0) : UpgradeVerdict.Ready;

    /// <summary>What the upgrade under way still wants brought.</summary>
    List<(ThingDef what, int count)> Missing() => Tree!.upgrade.Removal ? new List<(ThingDef, int)>()
        : UpgradeQueueRule.Short(Cost(Tree.NodeUnlocking), what => Tree.upgradeContainer.TotalStackCountOfDef(what));

    static IEnumerable<(ThingDef what, int count)> Cost(UpgradeNode node) =>
        node.ingredients == null ? Enumerable.Empty<(ThingDef, int)>() : node.ingredients.Where(line => line.thingDef != null).Select(line => (line.thingDef, line.count));

    protected override List<(ThingDef what, int count)> NeedsOf(UpgradeJob job, bool underWay) =>
        underWay ? Missing() : job.remove || NodeOf(job.key) is not { } node ? new List<(ThingDef, int)>() : Cost(node).ToList();

    // ---- The work, by Vehicle Framework's own calls ----

    protected override void Start(UpgradeJob job)
    {
        UpgradeNode node = NodeOf(job.key)!;
        if (job.remove) Tree!.RemoveUnlock(node);
        else Tree!.StartUnlock(node);
        Messages.Message("PhobosUpgradeQueue_VehicleStarts".Translate(vehicle.LabelShortCap.Named("VEHICLE"), LabelOf(job).Named("UPGRADE")).Resolve(), vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    protected override void PutAside(UpgradeJob job) => Tree!.ClearUpgrade();

    protected override void CancelUnderWay() => Tree!.ClearUpgrade();

    /// <summary>Vehicle Framework calls an upgrade off on the vehicle's own map, where it sets the materials down: one aboard another vehicle or on
    /// the road has none, and the call threw (Framework 0.958.3). The colony's list shows such a vehicle's queue, so its button says why not.</summary>
    protected override string? CancelRefusal =>
        vehicle.Map == null ? "PhobosUpgradeQueue_RefuseAway".Translate(vehicle.LabelShortCap.Named("VEHICLE")).Resolve() : null;

    protected override string LabelOf(UpgradeJob job)
    {
        string label = NodeOf(job.key)?.label ?? job.key;
        return job.remove ? "PhobosUpgradeQueue_TakeOffLabel".Translate(label.Named("UPGRADE")).Resolve() : label.CapitalizeFirst();
    }

    protected override string UnderWaySays()
    {
        List<(ThingDef what, int count)> missing = Missing();
        if (missing.Count > 0) return "PhobosUpgradeQueue_Bringing".Translate(UpgradeMeans.Listed(missing).Named("MATERIALS")).Resolve();
        float work = Tree!.NodeUnlocking.work;
        return "PhobosUpgradeQueue_Progress".Translate(BuildingUpgradeRule.Progress(work - Tree.upgrade.WorkLeft, work).ToStringPercent().Named("DONE")).Resolve();
    }

    public override void Open() => KitWindow.Open(new Dialog_PhobosUpgradeQueue(this));
}
