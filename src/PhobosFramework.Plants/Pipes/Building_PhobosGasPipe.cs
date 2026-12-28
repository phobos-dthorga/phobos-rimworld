using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// One cell of pipe (Framework 0.425.0). Since 0.805.0 each good has pipes of its own, as the game has one conduit for power (the owner's direction of 20 Dec
/// 2026, <see cref="PhobosPipeCarries"/>): a pipe is drawn in its good's colour, joins only pipes and machines of its good, and may cross a pipe of any other
/// good on one cell. It saves nothing of its own. A pipe whose Def names no good is one of the single pipes of before: it joins nothing, and its network turns it
/// into its good's pipe at the next look. The class keeps its name, as saves name it.
/// </summary>
public class Building_PhobosGasPipe : Building
{
    /// <summary>A single pipe of before, waiting to be turned into its good's.</summary>
    static readonly Color Unfed = new(0.55f, 0.56f, 0.58f);

    /// <summary>How many machines its run joins (Framework 0.760.0: machines, not the edge cells they meet it at).</summary>
    int machines;
    Graphic? linked;
    PhobosPipedDef? good;
    bool looked;

    /// <summary>Which pipe it is: by its good, or, for a single pipe of before, by its class.</summary>
    public PipeKind Kind => Good is { } carried ? PhobosPipeCarries.KindOf(carried) : ClassKind;
    /// <summary>Which pipe a piece of this class is when its Def names no good.</summary>
    protected virtual PipeKind ClassKind => PipeKind.Gas;
    /// <summary>What it carries, from its Def; null for a single pipe of before.</summary>
    public PhobosPipedDef? Good
    {
        get
        {
            if (looked) return good;
            looked = true;
            good = PhobosPipeCarries.Of(def);
            return good;
        }
    }
    /// <summary>The defName of what it carries, the layer of the network it lies on; "" for a single pipe of before.</summary>
    public string GoodName => Good?.defName ?? "";
    /// <summary>What it carries (the name kept for the heated pipe and the network).</summary>
    public PhobosPipedDef? Carried => Good;
    /// <summary>It lies under the floor, and is seen only while pipes are being laid.</summary>
    public bool UnderFloor => def.drawerType == DrawerType.None;

    /// <summary>The pipes of its kind on its map.</summary>
    public MapComponent_PhobosPipes Network(Map map) => MapComponent_PhobosPipes.For(map, Kind);

    /// <summary>
    /// Where it is drawn: its cell's middle, at its good's own height on the conduits' layer (Framework 0.806.1, <see cref="PipeMarks.Lift"/>), so a pipe or valve
    /// of one good on a cell with another good's always draws on the same side of it. Only the height changes.
    /// </summary>
    public override Vector3 DrawPos => base.DrawPos + new Vector3(0f, PipeMarks.Lift(Kind, Good), 0f);

    protected virtual Color UnfedColour => Unfed;
    public override Color DrawColor => Good?.colour ?? UnfedColour;
    public override Graphic Graphic => linked ??= base.Graphic is Graphic_Linked own ? new Graphic_PhobosGasPipe(own.SubGraphic) : base.Graphic;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        Network(map).Add(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        Network(Map).Remove(this);
        base.DeSpawn(mode);
    }

    /// <summary>How many machines its run joins now.</summary>
    internal void Joins(int joined) => machines = joined;

    public override void Notify_ColorChanged()
    {
        linked = null;
        base.Notify_ColorChanged();
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (text.Length > 0) text.AppendLine();
        if (Good == null) text.Append("PhobosPipe_OldPipe".Translate());
        else if (machines > 0) text.Append("PhobosPipe_Carries".Translate(Good.LabelCap.Named("GAS"), machines.Named("COUNT")));
        else text.Append("PhobosPipe_Unfed".Translate(Good.LabelCap.Named("GAS")));
        return text.ToString();
    }
}

/// <summary>
/// One cell of liquid pipe (Framework 0.743.0; docs/development/tank-farm.md, TF3). Since 0.805.0 a liquid pipe names its liquid as any pipe does; the class
/// remains for the single liquid pipes of before, and for its darker bare steel.
/// </summary>
public class Building_PhobosLiquidPipe : Building_PhobosGasPipe
{
    static readonly Color Unfed = new(0.50f, 0.51f, 0.53f);

    protected override PipeKind ClassKind => PipeKind.Liquid;
    protected override Color UnfedColour => Unfed;
}

/// <summary>
/// The pipe's picture, joined to the pipes of its good beside it and to the machines whose edges it lies against. Since Framework 0.806.1 each good is printed
/// at a height of its own (<see cref="PipeMarks.Lift"/>), so pipes of two goods on one cell always lie in the same order rather than showing one good on some
/// cells and the other on the rest.
/// </summary>
public sealed class Graphic_PhobosGasPipe : Graphic_Linked
{
    public Graphic_PhobosGasPipe(Graphic subGraphic) : base(subGraphic) { }

    public override void Print(SectionLayer layer, Thing thing, float extraRotation)
    {
        if (thing is not Building_PhobosGasPipe pipe)
        {
            base.Print(layer, thing, extraRotation);
            return;
        }
        Material mat = LinkedDrawMatFrom(thing, thing.Position);
        Printer_Plane.PrintPlane(layer, pipe.DrawPos, new Vector2(1f, 1f), mat, extraRotation);
        if (ShadowGraphic != null) ShadowGraphic.Print(layer, thing, 0f);
    }

    public override bool ShouldLinkWith(IntVec3 c, Thing parent) =>
        parent.Spawned && parent is Building_PhobosGasPipe pipe && pipe.Network(parent.Map).Joined(parent.Position, c, pipe.GoodName);
}
