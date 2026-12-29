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
    /// <summary>The game's own button for offering gifts to a town, which exists in every install: goods are handed to it.</summary>
    static readonly Texture2D GoodsIcon = KitIcons.Get("UI/Commands/OfferGifts");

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
        // 0.43.0 (SO6): goods toward a boat still on order here.
        if (VesselOrders.TakesGoodsAt(town) is not { } ordered) yield break;
        NamedArgument boat = ordered.def.Vessel.label.Named("VEHICLE");
        var pay = new Command_Action
        {
            defaultLabel = "PhobosVesselOrder_GoodsCommand".Translate(boat),
            defaultDesc = "PhobosVesselOrder_GoodsCommandDesc".Translate(boat, VesselOrders.GoodsWords(ordered.def).Named("GOODS"),
                VesselOrders.GoodsRoom(ordered).ToString("N0").Named("SILVER")),
            icon = GoodsIcon,
            action = () => KitWindow.Open(new Dialog_PhobosVesselGoods(ordered, caravan)),
        };
        if (VesselOrders.GoodsRefusal(ordered, caravan) is { } whyNot) pay.Disable(whyNot);
        yield return pay;
    }

    /// <summary>The town's map has closed (0.44.0): a boat of ours left at its quay waits for a caravan again.</summary>
    public override void PostMyMapRemoved()
    {
        base.PostMyMapRemoved();
        if (parent is Settlement town) VesselSales.MapClosed(town);
    }

    public override string? CompInspectStringExtra()
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 } || parent is not Settlement town) return null;
        StringBuilder? lines = null;
        foreach (VesselOrder order in GameComponent_PhobosVesselSales.Current.Orders)
        {
            if (order.town != town.ID || order.seller != town.Faction) continue;
            lines ??= new StringBuilder();
            if (lines.Length > 0) lines.AppendLine();
            lines.Append(VesselSales.Standing(order));
        }
        return lines?.ToString();
    }
}
