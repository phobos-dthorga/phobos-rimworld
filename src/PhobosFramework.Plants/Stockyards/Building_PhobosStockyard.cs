using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A stockyard (HM252, HM253): ordinary storage at its loading end, and a heap on the rest (<see cref="CompPhobosHeap"/>). It lists two of the game's interfaces again
/// because the game reads them, not the methods, for every hauler, truck and belt.
/// </summary>
public class Building_PhobosStockyard : Building_Storage, IStoreSettingsParent, IStorageGroupMember
{
    CompPhobosHeap? heap;
    StorageSettings? narrowed;

    public CompPhobosHeap? Heap => heap ??= GetComp<CompPhobosHeap>();

    public override IEnumerable<IntVec3> AllSlotCells() => Spawned ? LoadingCells(def, Position, Rotation) : Enumerable.Empty<IntVec3>();

    public bool IsLoadingCell(IntVec3 cell) => Spawned && AllSlotCellsList().Contains(cell);

    public static IEnumerable<IntVec3> LoadingCells(BuildableDef def, IntVec3 at, Rot4 rot)
    {
        CellRect rect = GenAdj.OccupiedRect(at, rot, def.Size);
        int cells = (def as ThingDef)?.GetCompProperties<CompProperties_PhobosHeap>()?.loadingCells ?? 2;
        foreach ((int x, int z) in HeapRule.LoadingEnd(rect.Width, rect.Height, rot.AsInt, cells)) yield return new IntVec3(rect.minX + x, 0, rect.minZ + z);
    }

    /// <summary>Places at the loading end with nothing in them.</summary>
    public int FreePlaces()
    {
        int free = 0;
        foreach (IntVec3 cell in AllSlotCellsList()) free += Mathf.Max(0, MaxItemsInCell - cell.GetItemCount(Map));
        return free;
    }

    /// <summary>What it can take now: the goods it may ever hold, less those it has no bay for, and nothing while it is emptied.</summary>
    StorageSettings IStoreSettingsParent.GetParentStoreSettings()
    {
        if (narrowed != null) return narrowed;
        if (Heap is not { } comp) return GetParentStoreSettings();   // While it is being made.
        var filter = new HeapFilter(comp);
        filter.CopyAllowancesFrom(GetParentStoreSettings().filter);
        return narrowed = new StorageSettings { filter = filter };
    }

    /// <summary>Its own for each yard, so the game's Link button never joins two: they would share settings that know nothing of their bays.</summary>
    string IStorageGroupMember.StorageGroupTag => ThingID;

    /// <summary>Leaves a group it was linked into as a blueprint, keeping the group's choices. Asked at each look: the game joins the group after the building stands.</summary>
    public void StandAlone()
    {
        if (storageGroup != null) this.SetStorageGroup(null);
    }

    public override AcceptanceReport DeconstructibleBy(Faction faction)
    {
        AcceptanceReport usual = base.DeconstructibleBy(faction);
        if (!usual.Accepted || DebugSettings.godMode || Heap is not { HoldsAnything: true } comp) return usual;
        if (comp.OnlyUnknown is { } unknown) return new AcceptanceReport("PhobosYard_OnlyUnknown".Translate(unknown.Label.Named("GOOD")).Resolve());
        return new AcceptanceReport("PhobosYard_NotWhileHeld".Translate((comp.Held / 1000.0).ToString("0.0").Named("TONNES")).Resolve());
    }

    /// <summary>All of the game's storage buttons but one for every stack that lies here, up to 24: the Heap tab lists the goods, and the bar would fill with them.</summary>
    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
            if (gizmo is not Command_SelectStorage) yield return gizmo;
    }

    public override void DrawExtraSelectionOverlays()
    {
        base.DrawExtraSelectionOverlays();
        if (Spawned) GenDraw.DrawFieldEdges(AllSlotCellsList());
    }
}

/// <summary>What a yard may ever hold, less what it cannot take now. The storage tab goes by Defs, so it still lists them all.</summary>
public sealed class HeapFilter : ThingFilter
{
    readonly CompPhobosHeap heap;
    public HeapFilter(CompPhobosHeap heap) => this.heap = heap;
    public override bool Allows(Thing t) => base.Allows(t) && heap.Takes(t);
}

/// <summary>Open sky only, with the loading end outlined before it is placed.</summary>
public class PlaceWorker_PhobosStockyard : PlaceWorker_NotUnderRoof
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        GenDraw.DrawFieldEdges(Building_PhobosStockyard.LoadingCells(def, center, rot).ToList());
}
