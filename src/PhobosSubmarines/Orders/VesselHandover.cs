using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Submarines;

public class WorldObjectCompProperties_PhobosVesselHandover : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosVesselHandover() => compClass = typeof(WorldObjectComp_PhobosVesselHandover);
}

/// <summary>
/// A town where a bought boat lies (D'thorga Submarines 0.42.0; docs/development/strategic-submarine-order.md, SO14 and SO15): its own line says that she is
/// there, and a caravan of ours that has stopped at it gets the button that takes her over. On every settlement by an XML patch, as the town's shops are;
/// it holds nothing and saves nothing, and with no boat bought it answers nothing. Presentation only: <see cref="VesselSales"/> answers and acts.
/// <para>Cost: with no boat bought, one look at an empty list for a selected town or a caravan standing at one.</para>
/// </summary>
[StaticConstructorOnStartup]
public class WorldObjectComp_PhobosVesselHandover : WorldObjectComp
{
    /// <summary>The game's own button for forming a caravan, which exists in every install: she sets out as one.</summary>
    static readonly Texture2D TakeIcon = KitIcons.Get("UI/Commands/FormCaravan");

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 } || parent is not Settlement town || !VesselSales.LiesAt(caravan, town)) yield break;
        foreach (VesselOrder order in VesselSales.WaitingAt(town))
        {
            VesselOrder bought = order;
            NamedArgument vehicle = bought.def.Vessel.label.Named("VEHICLE");
            // A Command_Action: Vehicle Framework reads every button of a town as one.
            var take = new Command_Action
            {
                defaultLabel = "PhobosVesselSale_TakeButton".Translate(vehicle),
                defaultDesc = "PhobosVesselSale_TakeDesc".Translate(vehicle, town.Label.Named("TOWN")),
                icon = TakeIcon,
                action = () => KitWindow.Open(new Dialog_PhobosVesselTakeOver(bought, caravan)),
            };
            if (VesselSales.TakeOverRefusal(bought, caravan) is { } why) take.Disable(why);
            yield return take;
        }
    }

    public override string? CompInspectStringExtra()
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 } || parent is not Settlement town) return null;
        StringBuilder? lines = null;
        foreach (VesselOrder order in VesselSales.WaitingAt(town))
        {
            lines ??= new StringBuilder();
            if (lines.Length > 0) lines.AppendLine();
            lines.Append(VesselSales.Standing(order));
        }
        return lines?.ToString();
    }
}
