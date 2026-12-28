using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using Seen = Phobos.VehicleSystems.Seen;

namespace Phobos.Framework.Bridges;

// Framework 0.733.0 (docs/development/rooms-that-close.md, RL12; the hub's SB20): loading through a host's hatch with the game's own loading.
// The player picks goods from a list as for a transport pod or a cave's entrance (the game's TransferableOneWayWidget), haulers carry them
// to the hatch by the game's own haul-to-container job, and each one goes across at the hatch: onto the room's racks while it is open, into
// its stowage while it is shut, so no map is made for a delivery. Written from the game's MapPortal, EnterPortalUtility and
// JobDriver_HaulToPortal [C], which a building of ours cannot be, since the host already has its own class and its own way in.

/// <summary>A hatch goods can be loaded through, on a host that has a room (a far side). Nothing to set in XML.</summary>
public class CompProperties_PhobosHatch : CompProperties
{
    public CompProperties_PhobosHatch() => compClass = typeof(CompPhobosHatch);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!parentDef.comps.Any(static c => c.compClass != null && typeof(IPhobosFarSide).IsAssignableFrom(c.compClass)))
            yield return "a hatch on a thing with no room behind it (no comp of it is an IPhobosFarSide)";
    }
}

/// <summary>
/// The host's hatch: the list of goods still to load, saved, and the door they go through. It is the host's holder of things for the game's
/// haulers (its proxy sends each thing across as it is put in), and it holds the room's stowage as a child, so stowed goods count as the colony's.
/// </summary>
[StaticConstructorOnStartup]
public class CompPhobosHatch : ThingComp, IThingHolder
{
    /// <summary>The game's own button pictures for loading and cancelling it, as a transport pod's and a portal's [C: CompTransporter, MapPortal].</summary>
    static readonly Texture2D LoadIcon = ContentFinder<Texture2D>.Get("UI/Commands/LoadTransporter");
    static readonly Texture2D CancelIcon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel");

    /// <summary>What the player chose to load and is still to come, as the game's portals keep it. Saved.</summary>
    public List<TransferableOneWay>? leftToLoad;

    /// <summary>Told once that nobody can load more, as the game's portals tell it. Not saved: told again after a load, as theirs is.</summary>
    [Unsaved] bool toldCantLoad;

    /// <summary>The door haulers put things through (not saved: made at spawning).</summary>
    [Unsaved] HatchProxy? proxy;

    public IPhobosFarSide? Side => RoomBridges.Of(parent);

    public bool Loading => leftToLoad is { Count: > 0 };

    public ThingOwner GetDirectlyHeldThings() => proxy ??= new HatchProxy(this);

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        if (Side?.Stowage is { } stowage) outChildren.Add(stowage);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        proxy ??= new HatchProxy(this);
        if (Side?.Stowage is { } stowage) stowage.parent = this;
        Phobos.Framework.Environment.MapRegistry<CompPhobosHatch>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Phobos.Framework.Environment.MapRegistry<CompPhobosHatch>.Remove(map, this);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref leftToLoad, "PhobosHatch_LeftToLoad", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) leftToLoad?.RemoveAll(static t => t.AnyThing == null);
    }

    // A host may tick every tick or rarely: a look every 250 ticks either way, spread by its id, and nothing at all while nothing is to load.
    public override void CompTick()
    {
        base.CompTick();
        if (leftToLoad != null && parent.IsHashIntervalTick(GenTicks.TickRareInterval)) Hatches.Look(this, ref toldCantLoad);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (leftToLoad != null) Hatches.Look(this, ref toldCantLoad);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Side is not { } side) yield break;
        NamedArgument host = parent.LabelShort.Named("HOST");
        var load = new Command_Action
        {
            defaultLabel = "PhobosHatch_Load".Translate(),
            defaultDesc = "PhobosHatch_LoadDesc".Translate(host),
            icon = LoadIcon,
            action = () => Find.WindowStack.Add(new Dialog_PhobosLoadHatch(this)),
        };
        if (Hatches.LoadRefusal(side) is string why) load.Disable(why);
        yield return load;
        if (!Loading) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosHatch_CancelLoad".Translate(),
            defaultDesc = "PhobosHatch_CancelLoadDesc".Translate(host),
            icon = CancelIcon,
            action = () => Hatches.CancelLoad(this),
        };
    }

    public override string? CompInspectStringExtra()
    {
        if (!Loading) return null;
        int things = leftToLoad!.Sum(static t => t.CountToTransfer);
        return "PhobosHatch_Loading".Translate(things.Named("COUNT")).Resolve();
    }
}

/// <summary>
/// The hatch as a container to the game's haulers: holds nothing itself, and sends each thing put into it across to the room (as the
/// game's PortalContainerProxy sends things to its pocket map [C]). Refuses what the room cannot take now, so the hauler keeps it.
/// </summary>
public class HatchProxy : ThingOwner
{
    readonly CompPhobosHatch hatch;

    public HatchProxy(CompPhobosHatch hatch) : base(hatch) => this.hatch = hatch;

    public override int Count => 0;

    public override int GetCountCanAccept(Thing item, bool canMergeWithExistingStacks = true) =>
        hatch.Side is { } side && RoomBridges.SendRefusal(side, item) == null ? item.stackCount : 0;

    public override int TryAdd(Thing item, int count, bool canMergeWithExistingStacks = true)
    {
        if (count < item.stackCount) item = item.SplitOff(count);
        return TryAdd(item, canMergeWithExistingStacks) ? count : 0;
    }

    public override bool TryAdd(Thing item, bool canMergeWithExistingStacks = true)
    {
        if (hatch.Side is not { } side) return false;
        int count = item.stackCount;
        // Matched before it goes: merged into a stack held there, the thing itself is gone afterwards.
        TransferableOneWay? row = Hatches.RowFor(hatch, item);
        if (!RoomBridges.Send(side, item)) return false;
        Hatches.Loaded(hatch, row, count);
        return true;
    }

    public override int IndexOf(Thing item) => -1;

    public override bool Remove(Thing item) => false;

    protected override Thing GetAt(int index) => null!;
}

/// <summary>What a hatch does: what it may load, the list, finding the next thing to carry, and telling the player when nobody can.</summary>
public static class Hatches
{
    static readonly HashSet<Thing> Needed = new();
    static readonly Dictionary<TransferableOneWay, int> AlreadyCarried = new();

    /// <summary>Why nothing can be loaded through this hatch now, or null.</summary>
    public static string? LoadRefusal(IPhobosFarSide side)
    {
        NamedArgument host = side.FarHost.LabelShort.Named("HOST");
        if (!side.FarHost.Spawned) return "PhobosBridges_HostGone".Translate(host).Resolve();
        if (side.FarMap == null && (side.Stowage == null || side.RackCells <= 0)) return "PhobosBridges_NoRack".Translate(host).Resolve();
        return null;
    }

    /// <summary>The player's list from the window, kept on the hatch as the game's portals keep theirs.</summary>
    public static void SetLoadList(CompPhobosHatch hatch, IEnumerable<TransferableOneWay> chosen)
    {
        hatch.leftToLoad = new List<TransferableOneWay>();
        foreach (TransferableOneWay t in chosen)
        {
            if (!t.HasAnyThing || t.CountToTransfer <= 0) continue;
            var kept = new TransferableOneWay();
            kept.things.AddRange(t.things);
            kept.AdjustTo(t.CountToTransfer);
            hatch.leftToLoad.Add(kept);
        }
        if (hatch.leftToLoad.Count == 0) hatch.leftToLoad = null;
        ThingWithComps host = hatch.parent;
        Messages.Message(hatch.Loading
                ? "PhobosHatch_LoadStarted".Translate(host.LabelShort.Named("HOST"), hatch.leftToLoad!.Sum(static t => t.CountToTransfer).Named("COUNT"))
                : "PhobosHatch_LoadNothing".Translate(host.LabelShort.Named("HOST")),
            host, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    public static void CancelLoad(CompPhobosHatch hatch)
    {
        hatch.leftToLoad = null;
        Messages.Message("PhobosHatch_LoadCancelled".Translate(hatch.parent.LabelShort.Named("HOST")), hatch.parent, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>A thing went through: what was carried comes off the list, as the game's portals do it.</summary>
    internal static TransferableOneWay? RowFor(CompPhobosHatch hatch, Thing thing) => hatch.leftToLoad == null ? null
        : TransferableUtility.TransferableMatchingDesperate(thing, hatch.leftToLoad, TransferAsOneMode.PodsOrCaravanPacking);

    internal static void Loaded(CompPhobosHatch hatch, TransferableOneWay? t, int count)
    {
        if (hatch.leftToLoad == null || t == null || !hatch.leftToLoad.Contains(t)) return;
        t.AdjustBy(-Mathf.Min(count, t.CountToTransfer));
        if (t.CountToTransfer <= 0) hatch.leftToLoad.Remove(t);
        if (hatch.leftToLoad.Count > 0) return;
        hatch.leftToLoad = null;
        ThingWithComps host = hatch.parent;
        Messages.Message("PhobosHatch_LoadDone".Translate(host.LabelShort.Named("HOST")), host, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("bridges.hatch-loaded", host)) Seen.Note("bridges.hatch-loaded", host);
    }

    /// <summary>
    /// The next thing a hauler should carry to the hatch, with how many: the nearest thing on the list that nobody else is carrying, as the
    /// game's portals find it [C: EnterPortalUtility.FindThingToLoad]. Goods only: people go in by the host's own way in.
    /// </summary>
    public static ThingCount Next(Pawn pawn, CompPhobosHatch hatch)
    {
        if (hatch.leftToLoad == null) return default;
        Needed.Clear();
        AlreadyCarried.Clear();
        foreach (Pawn other in hatch.parent.Map.mapPawns.PawnsInFaction(Faction.OfPlayer))
        {
            if (other == pawn || other.jobs?.curDriver is not JobDriver_PhobosHaulToHatch driver || driver.Hatch != hatch) continue;
            TransferableOneWay? t = TransferableUtility.TransferableMatchingDesperate(driver.ThingToCarry, hatch.leftToLoad, TransferAsOneMode.PodsOrCaravanPacking);
            if (t != null) AlreadyCarried[t] = AlreadyCarried.TryGetValue(t) + driver.initialCount;
        }
        foreach (TransferableOneWay t in hatch.leftToLoad)
        {
            if (t.CountToTransfer - AlreadyCarried.TryGetValue(t) <= 0) continue;
            foreach (Thing thing in t.things) Needed.Add(thing);
        }
        if (Needed.Count == 0) return default;
        Thing? found = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.HaulableEver), PathEndMode.Touch,
            TraverseParms.For(pawn), 9999f, x => Needed.Contains(x) && pawn.CanReserve(x) && !x.IsForbidden(pawn) && pawn.carryTracker.AvailableStackSpace(x.def) > 0,
            lookInHaulSources: true);
        Needed.Clear();
        if (found == null) return default;
        TransferableOneWay row = hatch.leftToLoad.First(t => t.things.Contains(found));
        return new ThingCount(found, Mathf.Min(row.CountToTransfer - AlreadyCarried.TryGetValue(row), found.stackCount));
    }

    /// <summary>
    /// Every 250 ticks while loading: what is no longer on the map leaves the list, and the player is told once, as by the game's portals,
    /// when the room cannot take more or nobody can reach what is left.
    /// </summary>
    internal static void Look(CompPhobosHatch hatch, ref bool told)
    {
        if (!hatch.Loading)
        {
            told = false;
            return;
        }
        hatch.leftToLoad!.RemoveAll(static t => t.AnyThing == null || t.CountToTransfer <= 0);
        if (hatch.leftToLoad.Count == 0)
        {
            hatch.leftToLoad = null;
            return;
        }
        if (told || hatch.Side is not { } side) return;
        ThingWithComps host = hatch.parent;
        Thing next = hatch.leftToLoad[0].AnyThing;
        string? why = RoomBridges.SendRefusal(side, next);
        bool anyoneCarrying = host.Map.mapPawns.FreeColonistsSpawned.Any(p => p.jobs?.curDriver is JobDriver_PhobosHaulToHatch d && d.Hatch == hatch);
        if (why == null && anyoneCarrying) return;
        told = true;
        Messages.Message(why != null
                ? "PhobosHatch_CannotTake".Translate(host.LabelShort.Named("HOST"), why.Named("REASON"))
                : "PhobosHatch_NobodyLoading".Translate(host.LabelShort.Named("HOST"), next.LabelShort.Named("THING")),
            host, MessageTypeDefOf.CautionInput, historical: false);
    }
}

/// <summary>
/// Carries one thing on the hatch's list to it, and puts it through (target B, the host): the game's own haul-to-container job, as its
/// portals' is [C: JobDriver_HaulToPortal], so several haulers load at once, each taking the next thing nobody else carries.
/// </summary>
public class JobDriver_PhobosHaulToHatch : JobDriver_HaulToContainer
{
    /// <summary>How long putting a thing through takes, ticks, as the game's portals [C].</summary>
    const int DepositTicks = 90;

    /// <summary>How many this job set out to carry, so others leave them to it. Saved, as the game's portals save theirs.</summary>
    public int initialCount;

    public CompPhobosHatch? Hatch => (Container as ThingWithComps)?.GetComp<CompPhobosHatch>();

    protected override int Duration => DepositTicks;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref initialCount, "PhobosHatch_InitialCount");
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.A), job);
        return true;
    }

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        ThingCount next = job.targetA.IsValid ? new ThingCount(job.targetA.Thing, job.targetA.Thing.stackCount)
            : Hatch is { } hatch ? Hatches.Next(pawn, hatch) : default;
        if (next.Thing == null)
        {
            EndJobWith(JobCondition.Incompletable);
            return;
        }
        job.targetA = next.Thing;
        job.count = next.Count;
        initialCount = next.Count;
        pawn.Reserve(next.Thing, job);
    }
}

/// <summary>Haulers' work: carry what a hatch's list still wants to it. Under Hauling, as the game's loading of portals and pods is.</summary>
public class WorkGiver_PhobosHaulToHatch : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !Phobos.Framework.Environment.MapRegistry<CompPhobosHatch>.On(pawn.Map).Any(static h => h.Loading);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) =>
        Phobos.Framework.Environment.MapRegistry<CompPhobosHatch>.On(pawn.Map).Where(static h => h.Loading).Select(static h => (Thing)h.parent);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if ((t as ThingWithComps)?.GetComp<CompPhobosHatch>() is not { Loading: true } hatch) return false;
        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || !pawn.CanReach(t, PathEndMode.Touch, pawn.NormalMaxDanger())) return false;
        return Hatches.Next(pawn, hatch).Thing != null;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Job job = JobMaker.MakeJob(BridgesDefOf.PhobosFramework_HaulToHatch, LocalTargetInfo.Invalid, t);
        job.ignoreForbidden = true;
        return job;
    }
}

/// <summary>
/// The list of goods to load through a hatch: the game's own transfer list, with the colony's reachable goods, as a cave entrance's
/// [C: Dialog_EnterPortal]. Goods only: people go in by the host's own way in. A kit dialog: it pauses, and a click outside closes it.
/// Presents only; the hatch's service keeps the list.
/// </summary>
public class Dialog_PhobosLoadHatch : Phobos.Framework.Kit.KitDialog
{
    readonly CompPhobosHatch hatch;
    List<TransferableOneWay> transferables = new();
    TransferableOneWayWidget? widget;
    static readonly Vector2 ButtonSize = new(160f, 40f);

    public Dialog_PhobosLoadHatch(CompPhobosHatch hatch) => this.hatch = hatch;

    protected override Vector2 WantedSize => new(1024f, UI.screenHeight);

    protected override string? Title => "PhobosHatch_LoadTitle".Translate(hatch.parent.LabelShort.Named("HOST")).Resolve();

    public override void PostOpen()
    {
        base.PostOpen();
        Recache();
    }

    void Recache()
    {
        transferables = new List<TransferableOneWay>();
        Map map = hatch.parent.Map;
        foreach (Thing thing in CaravanFormingUtility.AllReachableColonyItems(map, map.IsPocketMap, map.IsPocketMap))
        {
            TransferableOneWay? row = TransferableUtility.TransferableMatching(thing, transferables, TransferAsOneMode.PodsOrCaravanPacking);
            if (row == null)
            {
                row = new TransferableOneWay();
                transferables.Add(row);
            }
            if (!row.things.Contains(thing)) row.things.Add(thing);
        }
        if (hatch.leftToLoad != null)
        {
            foreach (TransferableOneWay kept in hatch.leftToLoad)
            {
                if (kept.AnyThing is not { } any) continue;
                TransferableOneWay? row = TransferableUtility.TransferableMatching(any, transferables, TransferAsOneMode.PodsOrCaravanPacking);
                if (row != null && row.CanAdjustTo(kept.CountToTransfer).Accepted) row.AdjustTo(kept.CountToTransfer);
            }
        }
        widget = new TransferableOneWayWidget(transferables, null, null, "PhobosHatch_CountTip".Translate(), drawMass: true,
            IgnorePawnsInventoryMode.IgnoreIfAssignedToUnload, includePawnsMassInMassUsage: false, () => float.MaxValue, 0f,
            ignoreSpawnedCorpseGearAndInventoryMass: false, map.Tile);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.yMax - ButtonSize.y;
        if (Widgets.ButtonText(new Rect(body.x, y, ButtonSize.x, ButtonSize.y), "CancelButton".Translate())) Close();
        if (Widgets.ButtonText(new Rect(body.center.x - ButtonSize.x / 2f, y, ButtonSize.x, ButtonSize.y), "ResetButton".Translate()))
        {
            SoundDefOf.Tick_Low.PlayOneShotOnCamera();
            Recache();
        }
        if (Widgets.ButtonText(new Rect(body.xMax - ButtonSize.x, y, ButtonSize.x, ButtonSize.y), "AcceptButton".Translate()))
        {
            Hatches.SetLoadList(hatch, transferables);
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            Close(doCloseSound: false);
        }
        Rect list = body;
        list.yMax = y - 10f;
        Widgets.DrawMenuSection(list);
        widget?.OnGUI(list.ContractedBy(8f), out _);
    }
}

[DefOf]
public static class BridgesDefOf
{
    public static JobDef PhobosFramework_HaulToHatch = null!;

    static BridgesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BridgesDefOf));
}
