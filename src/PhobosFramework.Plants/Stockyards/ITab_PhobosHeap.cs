using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A stockyard's Heap tab: what lies in each bay, how much of it lies ready, and the two orders for the whole yard. Presentation only; the yard's own comp does what is asked.</summary>
public class ITab_PhobosHeap : KitTab
{
    HeapFace? face;

    public ITab_PhobosHeap() => labelKey = "PhobosYard_Tab";

    CompPhobosHeap? Heap => (SelThing as ThingWithComps)?.GetComp<CompPhobosHeap>();

    public override bool IsVisible => SelThing is { Faction: { IsPlayer: true } } && Heap != null;
    /// <summary>A yard not built yet has no heap to show; the storage tab is there for its choices.</summary>
    public override bool VisibleInBlueprintMode => false;

    protected override float Width => HeapPane.Width;
    protected override float WantedHeight => (face = Heap is { } heap ? HeapPane.FaceOf(heap) : null) == null ? 100f : HeapPane.Height(face, Width - 2f * Margin) + 2f * Margin;

    protected override void DrawTab(Rect rect)
    {
        if (Heap is not { } heap || face == null) return;
        HeapPane.Draw(rect, face, (place, stacks) => { if (heap.BayAt(place) is { } bay) heap.SetReady(bay, stacks); }, place => Ask(heap, place), heap.BringLooseStone, heap.SetEmptying);
    }

    static void Ask(CompPhobosHeap heap, int place)
    {
        if (heap.BayAt(place) is not { } bay) return;
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosYard_ClearAsk".Translate(bay.Label.Named("GOOD"), bay.count.Named("COUNT")), () => heap.ClearAway(bay), true));
    }
}
