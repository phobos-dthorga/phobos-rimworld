using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One cell of gas pipe (Framework 0.425.0): it takes the colour of its run's gas and reaches out to the pipes and ports beside it. It saves nothing of its own.</summary>
public class Building_PhobosGasPipe : Building
{
    /// <summary>A pipe with nothing on it.</summary>
    static readonly Color Unfed = new(0.55f, 0.56f, 0.58f);

    PhobosGasDef? gas, clash;
    int ports;
    Graphic? linked;

    public PhobosGasDef? Gas => gas;
    /// <summary>It lies under the floor, and is seen only while pipes are being laid.</summary>
    public bool UnderFloor => def.drawerType == DrawerType.None;

    public override Color DrawColor => gas?.colour ?? Unfed;
    public override Graphic Graphic => linked ??= base.Graphic is Graphic_Linked own ? new Graphic_PhobosGasPipe(own.SubGraphic) : base.Graphic;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        map.GetComponent<MapComponent_PhobosGasPipes>().Add(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        Map.GetComponent<MapComponent_PhobosGasPipes>().Remove(this);
        base.DeSpawn(mode);
    }

    /// <summary>What its run carries now.</summary>
    internal void Carry(PhobosGasDef? now, PhobosGasDef? second, int joined)
    {
        ports = joined;
        clash = second;
        if (gas == now) return;
        gas = now;
        Notify_ColorChanged();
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
        if (gas != null && clash != null) text.Append("PhobosPipe_Clash".Translate(gas.LabelCap.Named("ONE"), clash.label.Named("OTHER")));
        else if (gas != null) text.Append("PhobosPipe_Carries".Translate(gas.LabelCap.Named("GAS"), ports.Named("COUNT")));
        else text.Append("PhobosPipe_Unfed".Translate());
        return text.ToString();
    }
}

/// <summary>The pipe's picture, joined to the pipes beside it and to the ports that look at it.</summary>
public sealed class Graphic_PhobosGasPipe : Graphic_Linked
{
    public Graphic_PhobosGasPipe(Graphic subGraphic) : base(subGraphic) { }

    public override bool ShouldLinkWith(IntVec3 c, Thing parent) =>
        parent.Spawned && parent.Map.GetComponent<MapComponent_PhobosGasPipes>().Joined(parent.Position, c);
}
