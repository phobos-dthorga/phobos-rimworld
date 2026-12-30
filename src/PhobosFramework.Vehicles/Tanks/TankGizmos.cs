using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The tanker's buttons. Presentation only: each reads the comp and calls one of its service methods.</summary>
public static class TankGizmos
{
    const string Icons = "Phobos/VehicleSystems/Tank/";

    public static IEnumerable<Gizmo> For(CompPhobosTank tank)
    {
        if (tank.Compartments.Count > 1) yield return CompartmentButton(tank).In(BarFamilyDefOf.PhobosBar_Tank, "tank.compartment");
        yield return ContentsButton(tank).In(BarFamilyDefOf.PhobosBar_Tank, "tank.contents");
        yield return DeployButton(tank);
        // Framework 0.283.0: a trailer that pumps packed (the shower trailer) offers its pump without its set-up.
        if (!tank.OffersPumpModes) yield break;
        yield return ModeButton(tank, TankPumpMode.Load, "PhobosVehicleSystems_TankGizmoLoad".Translate(), "PhobosVehicleSystems_TankGizmoLoadDesc".Translate(), "Load").In(BarFamilyDefOf.PhobosBar_Tank, "tank.load");
        yield return ModeButton(tank, TankPumpMode.Unload, "PhobosVehicleSystems_TankGizmoUnload".Translate(), "PhobosVehicleSystems_TankGizmoUnloadDesc".Translate(), "Unload").In(BarFamilyDefOf.PhobosBar_Tank, "tank.unload");
        yield return ModeButton(tank, TankPumpMode.Hold, "PhobosVehicleSystems_TankGizmoHold".Translate(), "PhobosVehicleSystems_TankGizmoHoldDesc".Translate(), "Hold").In(BarFamilyDefOf.PhobosBar_Tank, "tank.hold");
    }

    /// <summary>In a caravan: the compartment button, and at a settlement the bulk order.</summary>
    public static IEnumerable<Gizmo> ForCaravan(CompPhobosTank tank)
    {
        MapParent? settlement = BulkOrders.VisitedSettlement(tank.Vehicle);
        if (settlement == null) yield break;
        if (tank.Compartments.Count > 1) yield return OneTanker(CompartmentButton(tank), tank).In(BarFamilyDefOf.PhobosBar_Tank, "tank.compartment");
        yield return OneTanker(BulkOrderButton(tank, settlement), tank).In(BarFamilyDefOf.PhobosBar_Tank, "tank.order");
        yield return OneTanker(BulkSaleButton(tank, settlement), tank).In(BarFamilyDefOf.PhobosBar_Tank, "tank.sale");
    }

    /// <summary>The sale's own picture (5 Dec 2026: a tap over coins, the owner's pick).</summary>
    static Texture2D SaleIcon => SystemIcons.For(Icons + "BulkSale");

    /// <summary>Framework 0.401.0: selling the selected compartment's fluid to the town.</summary>
    static Gizmo BulkSaleButton(CompPhobosTank tank, MapParent settlement)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosVehicleSystems_TankGizmoBulkSale".Translate().Resolve(),
            defaultDesc = "PhobosVehicleSystems_TankGizmoBulkSaleDesc".Translate(settlement.LabelCap.Named("SETTLEMENT")).Resolve(),
            icon = SaleIcon,
            action = () =>
            {
                if (BulkOrders.SaleOffer(tank, settlement) is { } offer) Find.WindowStack.Add(new Dialog_PhobosBulkSale(tank, settlement, offer));
            },
        };
        string? refused = BulkOrders.SaleRefusal(tank, settlement);
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>A caravan shows every tanker's buttons at once. Grouped, one click would act on them all, and a bulk order's menu would only ever be the first tanker's.</summary>
    static Gizmo OneTanker(Gizmo gizmo, CompPhobosTank tank)
    {
        if (gizmo is Command command)
        {
            command.groupable = false;
            command.defaultLabel += ": " + tank.Vehicle.LabelShort;
        }
        return gizmo;
    }

    static Gizmo BulkOrderButton(CompPhobosTank tank, MapParent settlement)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosVehicleSystems_TankGizmoBulkOrder".Translate().Resolve(),
            defaultDesc = "PhobosVehicleSystems_TankGizmoBulkOrderDesc".Translate(settlement.LabelCap.Named("SETTLEMENT")).Resolve(),
            icon = SystemIcons.For(Icons + "BulkOrder"),
            action = () => Find.WindowStack.Add(new FloatMenu(OfferOptions(tank, settlement))),
        };
        string? refused = BulkOrders.SettlementRefusal(tank.Vehicle, settlement);
        if (refused != null) command.Disable(refused);
        return command;
    }

    static List<FloatMenuOption> OfferOptions(CompPhobosTank tank, MapParent settlement)
    {
        var options = new List<FloatMenuOption>();
        foreach (BulkOffer offer in BulkOrders.Offers(tank, settlement))
        {
            BulkOffer captured = offer;
            int per100 = BulkOrderRule.Cost(offer.PricePerItem, 100f, offer.Port.unitsPerItem);
            string label = "PhobosVehicleSystems_TankBulkOffer".Translate(offer.Fluid.LabelCap.Named("CONTENTS"), per100.Named("PRICE"), offer.Fluid.unitLabel.Named("UNIT"));
            string? refused = BulkOrders.OfferRefusal(tank, settlement, offer);
            options.Add(refused != null
                ? new FloatMenuOption(label + ": " + refused, null)
                : new FloatMenuOption(label, () => Find.WindowStack.Add(new Dialog_PhobosBulkOrder(tank, settlement, captured))));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosVehicleSystems_TankBulkNothing".Translate(), null));
        return options;
    }

    static Gizmo CompartmentButton(CompPhobosTank tank) => new Command_Action
    {
        defaultLabel = "PhobosVehicleSystems_TankGizmoCompartment".Translate((tank.SelectedIndex + 1).Named("INDEX"), tank.Compartments.Count.Named("COUNT")).Resolve(),
        defaultDesc = "PhobosVehicleSystems_TankGizmoCompartmentDesc".Translate().Resolve(),
        icon = SystemIcons.For(Icons + "Compartment"),
        action = () => tank.SelectNextCompartment(),
    };

    static Gizmo ContentsButton(CompPhobosTank tank) => new Command_Action
    {
        defaultLabel = tank.Contents == null
            ? "PhobosVehicleSystems_TankGizmoChoose".Translate().Resolve()
            : "PhobosVehicleSystems_TankGizmoContents".Translate(tank.Contents.label.Named("CONTENTS")).Resolve(),
        defaultDesc = "PhobosVehicleSystems_TankGizmoChooseDesc".Translate().Resolve(),
        icon = SystemIcons.For(Icons + "Contents"),
        action = () => Find.WindowStack.Add(new FloatMenu(ContentsOptions(tank))),
    };

    static List<FloatMenuOption> ContentsOptions(CompPhobosTank tank)
    {
        var options = new List<FloatMenuOption>();
        foreach (PhobosTankContentsDef def in tank.ContentsChoices())
        {
            PhobosTankContentsDef captured = def;
            string? refused = tank.CannotHold(def);
            options.Add(refused != null
                ? new FloatMenuOption(def.LabelCap + ": " + refused, null)
                : new FloatMenuOption(def.LabelCap, () => tank.ChooseContents(captured)));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosVehicleSystems_TankNothingToCarry".Translate(), null));
        return options;
    }

    static Gizmo DeployButton(CompPhobosTank tank)
    {
        // A trailer's colonist is on the way: the button calls the work off instead (Framework 0.111.0).
        if (tank.HandOrder != HandSetUpOrder.None) return tank.CancelHandOrderGizmo();
        bool on = tank.Deployed;
        string description = tank.SetUpByHand
            ? (on ? "PhobosTrailer_TankGizmoPackUpDesc".Translate().Resolve() : "PhobosTrailer_TankGizmoSetUpDesc".Translate().Resolve())
            : (on ? "PhobosVehicleSystems_TankGizmoPackUpDesc".Translate().Resolve() : "PhobosVehicleSystems_TankGizmoSetUpDesc".Translate().Resolve());
        var command = new Command_Action
        {
            defaultLabel = on ? "PhobosVehicleSystems_TankGizmoPackUp".Translate().Resolve() : "PhobosVehicleSystems_TankGizmoSetUp".Translate().Resolve(),
            defaultDesc = description,
            icon = SystemIcons.For(Icons + (on ? "PackUp" : "SetUp")),
            action = () => tank.SetDeployed(!on),
        };
        // A trailer's parts have their say too (Framework 0.121.0): no room for its tent, or someone at work in it.
        string? refused = on ? tank.PartsRefusal(false) : tank.CannotDeploy() ?? tank.PartsRefusal(true);
        if (refused != null) command.Disable(refused);
        return command;
    }

    static Gizmo ModeButton(CompPhobosTank tank, TankPumpMode mode, string label, string description, string icon)
    {
        var command = new Command_Action
        {
            defaultLabel = label,
            defaultDesc = description,
            icon = SystemIcons.For(Icons + icon),
            action = () => tank.SetMode(mode),
        };
        if (tank.Mode == mode) command.Disable("PhobosVehicleSystems_TankGizmoAlready".Translate().Resolve());
        return command;
    }
}
