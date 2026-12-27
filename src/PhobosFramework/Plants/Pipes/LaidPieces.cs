using System;
using System.Linq;
using Phobos.Framework.Computing;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What our laid networks (data cable, and the gas, liquid and heated pipes) have in common with the game's own power conduits (Framework 0.915.0; the owner's
/// direction of 28 Dec 2026: hidden "doesn't mean literally invisible from view. It's just hidden from view until you go to build").
/// <para>A piece under the floor is drawn by nothing of its own (its Def's drawer is None), and the game gives a plan the drawer of what it plans, so the plan of a
/// buried pipe or cable was never seen at all. Here each such plan is drawn as any other plan is. The finished piece stays out of sight until its network is shown.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class LaidPieces
{
    static LaidPieces()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.drawerType == DrawerType.None && def.blueprintDef is { } plan && (IsPipe(def) || Building_PhobosDataCable.Is(def))) plan.drawerType = DrawerType.MapMeshOnly;
        }
    }

    public static bool IsPipe(ThingDef? def) => typeof(Building_PhobosGasPipe).IsAssignableFrom(def?.thingClass);
}

/// <summary>
/// Takes up the pieces of one of our networks and nothing else, showing the whole of it meanwhile, as the game's own tool for conduits does (Framework 0.915.0):
/// a buried piece could not be seen to be taken up. An Architect tab names the one it wants among its special designators.
/// </summary>
public abstract class Designator_DeconstructLaid : Designator_Deconstruct
{
    protected Designator_DeconstructLaid(string label, string description)
    {
        defaultLabel = label.Translate();
        defaultDesc = description.Translate();
        // The game's own picture for the same work; the plain deconstruct tool on the same tab keeps the key.
        icon = ContentFinder<Texture2D>.Get("UI/Designators/DeconstructConduit", reportFailure: false) ?? icon;
        hotKey = null;
    }

    protected abstract bool Takes(ThingDef def);
    protected abstract void Show(Map map);

    public override AcceptanceReport CanDesignateThing(Thing t) => Takes(t.def) ? base.CanDesignateThing(t) : false;

    public override void SelectedUpdate()
    {
        base.SelectedUpdate();
        Show(Map);
    }
}

/// <summary>Takes up data cable, laid or buried.</summary>
public sealed class Designator_DeconstructDataCable : Designator_DeconstructLaid
{
    public Designator_DeconstructDataCable() : base("PhobosComputing_DeconstructCable", "PhobosComputing_DeconstructCableDesc") { }

    protected override bool Takes(ThingDef def) => Building_PhobosDataCable.Is(def);
    protected override void Show(Map map) => map.GetComponent<MapComponent_PhobosDataNet>().DrawWhilePlacing();
}

/// <summary>Takes up pipes of every gas and liquid, and their valves, laid or buried: where several goods' pipes share a cell, one at each pass.</summary>
public sealed class Designator_DeconstructPipes : Designator_DeconstructLaid
{
    static readonly PipeKind[] Kinds = Enum.GetValues(typeof(PipeKind)).Cast<PipeKind>().ToArray();

    public Designator_DeconstructPipes() : base("PhobosPipe_Deconstruct", "PhobosPipe_DeconstructDesc") { }

    protected override bool Takes(ThingDef def) => LaidPieces.IsPipe(def);

    protected override void Show(Map map)
    {
        foreach (PipeKind kind in Kinds) MapComponent_PhobosPipes.For(map, kind).DrawWhilePlacing();
    }
}
