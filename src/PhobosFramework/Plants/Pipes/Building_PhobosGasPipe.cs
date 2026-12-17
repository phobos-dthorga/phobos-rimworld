using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// One cell of gas pipe (Framework 0.425.0): it takes the colour of its run's gas and reaches out to the pipes and machines beside it. It saves nothing of its own.
/// The liquid pipe is the same piece on the other network (<see cref="Building_PhobosLiquidPipe"/>); the class keeps its name, as saves name it.
/// </summary>
public class Building_PhobosGasPipe : Building
{
    /// <summary>A pipe with nothing on it.</summary>
    static readonly Color Unfed = new(0.55f, 0.56f, 0.58f);

    PhobosPipedDef? carried, clash;
    /// <summary>How many machines its run joins (Framework 0.760.0: machines, not the edge cells they meet it at).</summary>
    int machines;
    Graphic? linked;

    /// <summary>Which pipe it is.</summary>
    public virtual PipeKind Kind => PipeKind.Gas;
    /// <summary>What its run carries.</summary>
    public PhobosPipedDef? Carried => carried;
    /// <summary>It lies under the floor, and is seen only while pipes are being laid.</summary>
    public bool UnderFloor => def.drawerType == DrawerType.None;

    /// <summary>The pipes of its kind on its map.</summary>
    public MapComponent_PhobosPipes Network(Map map) => MapComponent_PhobosPipes.For(map, Kind);

    protected virtual Color UnfedColour => Unfed;
    public override Color DrawColor => carried?.colour ?? UnfedColour;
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

    /// <summary>
    /// What its run carries now. True where its colour changed: its network then redraws it, at once or, where the network was worked out while the map was being
    /// drawn, at the next frame (Framework 0.777.2, UndersideRule rule 5).
    /// </summary>
    internal bool Carry(PhobosPipedDef? now, PhobosPipedDef? second, int joined)
    {
        machines = joined;
        clash = second;
        if (carried == now) return false;
        carried = now;
        return true;
    }

    public override void Notify_ColorChanged()
    {
        linked = null;
        base.Notify_ColorChanged();
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (text.Length > 0) text.AppendLine();
        if (carried != null && clash != null) text.Append("PhobosPipe_Clash".Translate(carried.LabelCap.Named("ONE"), clash.label.Named("OTHER")));
        else if (carried != null) text.Append("PhobosPipe_Carries".Translate(carried.LabelCap.Named("GAS"), machines.Named("COUNT")));
        else text.Append("PhobosPipe_Unfed".Translate());
        return text.ToString();
    }
}

/// <summary>
/// One cell of liquid pipe (Framework 0.743.0; docs/development/tank-farm.md, TF3): rocket kerosene, chemfuel, the heavy cut or liquid oxygen, one to a run. It
/// never joins a gas pipe, so the two may cross on one cell. Its bare steel is darker than the gas pipe's, as its picture is.
/// </summary>
public class Building_PhobosLiquidPipe : Building_PhobosGasPipe
{
    static readonly Color Unfed = new(0.50f, 0.51f, 0.53f);

    public override PipeKind Kind => PipeKind.Liquid;
    protected override Color UnfedColour => Unfed;
}

/// <summary>The pipe's picture, joined to the pipes beside it and to the machines whose edges it lies against.</summary>
public sealed class Graphic_PhobosGasPipe : Graphic_Linked
{
    public Graphic_PhobosGasPipe(Graphic subGraphic) : base(subGraphic) { }

    public override bool ShouldLinkWith(IntVec3 c, Thing parent) =>
        parent.Spawned && parent is Building_PhobosGasPipe pipe && pipe.Network(parent.Map).Joined(parent.Position, c);
}
