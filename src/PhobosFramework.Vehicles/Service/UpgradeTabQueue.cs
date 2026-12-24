using System;
using HarmonyLib;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// The queue in Vehicle Framework's Upgrades tab (Framework 0.886.0; docs/development/upgrade-queues.md): its button on a selected upgrade, drawn by
/// <see cref="UpgradeRefusalButtonPatch"/> in place of Vehicle Framework's where that would replace the work under way or refuse. Presentation only.
/// </summary>
public static class UpgradeTabQueue
{
    /// <summary>
    /// Draws the queue's button for the selected upgrade, and acts on it; false to leave the button to Vehicle Framework: nothing is before this upgrade and it
    /// can start now, or the tab is another faction's, or god mode is on.
    /// </summary>
    public static bool Button(Rect rect, VehiclePawn vehicle, CompUpgradeTree tree, UpgradeNode node)
    {
        if (DebugSettings.godMode || vehicle.Faction != Faction.OfPlayer || vehicle.GetComp<CompPhobosUpgradeQueue>()?.Queue is not { } queue) return false;
        bool fitted = tree.NodeUnlocked(node);
        if (queue.Find(node.key) != null)
        {
            TooltipHandler.TipRegion(rect, "PhobosUpgradeQueue_OutTip".Translate());
            if (!Widgets.ButtonText(rect, "PhobosUpgrade_TakeOutButton".Translate())) return true;
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            queue.TakeOut(node.key);
            Messages.Message("PhobosUpgrade_TakenOut".Translate(node.label.Named("UPGRADE")), vehicle, MessageTypeDefOf.SilentInput, historical: false);
            return true;
        }
        UpgradeVerdict? barred = queue.Barred(node, fitted);
        if (!queue.Any && !tree.Upgrading && barred == null) return false;
        string? refused = queue.Refusal(node, fitted);
        // An upgrade held on by another: the button that says so already stands.
        if (refused != null && fitted && UpgradeAnyOf.RemovalRefusal(tree, node) != null) return false;
        string tip = refused ?? barred?.Says ?? "PhobosUpgradeQueue_AddTip".Translate().Resolve();
        TooltipHandler.TipRegion(rect, tip);
        if (!Widgets.ButtonText(rect, (fitted ? "PhobosUpgrade_QueueRemoveButton" : "PhobosUpgrade_QueueButton").Translate())) return true;
        if (refused != null)
        {
            Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return true;
        }
        SoundDefOf.Tick_High.PlayOneShotOnCamera();
        queue.Add(node.key, fitted);
        string says = "PhobosUpgrade_Queued".Translate(node.label.Named("UPGRADE"), vehicle.LabelShort.Named("BUILDING"), queue.PlaceOf(node.key).Named("PLACE")).Resolve();
        if (barred?.Says is { } waits) says += " " + waits;
        Messages.Message(says, vehicle, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("vehicles.upgrade-queued", vehicle)) Seen.Note("vehicles.upgrade-queued", vehicle, node.label + ", place " + queue.PlaceOf(node.key));
        if (barred is { Wait: UpgradeWait.Research }) Seen.Note("vehicles.upgrade-needs-research", vehicle, barred.Value.Says);
        else if (UpgradeAnyOf.Refusal(tree, node) is { } needs) Seen.Note("vehicles.upgrade-needs-one-of", vehicle, needs);
        return true;
    }
}

/// <summary>Marks each queued upgrade in Vehicle Framework's tab with its place in the queue, as a number in the corner of its picture. Adds to what is drawn;
/// a vehicle with no queue costs one lookup.</summary>
[HarmonyPatch(typeof(ITab_Vehicle_Upgrades), "DrawUpgradeNodes", new[] { typeof(Rect) })]
public static class UpgradeQueuePlacesPatch
{
    const float Mark = 18f;

    internal static readonly Func<ITab_Vehicle_Upgrades, VehiclePawn> VehicleOf =
        AccessTools.MethodDelegate<Func<ITab_Vehicle_Upgrades, VehiclePawn>>(AccessTools.PropertyGetter(typeof(ITab_Vehicle_Upgrades), "Vehicle"));

    static readonly Func<ITab_Vehicle_Upgrades, IntVec2, Vector2, Vector2> NodeCorner =
        AccessTools.MethodDelegate<Func<ITab_Vehicle_Upgrades, IntVec2, Vector2, Vector2>>(
            AccessTools.Method(typeof(ITab_Vehicle_Upgrades), "GridCoordinateToScreenPosAdjusted", new[] { typeof(IntVec2), typeof(Vector2) }));

    public static void Postfix(ITab_Vehicle_Upgrades __instance)
    {
        VehiclePawn? vehicle = VehicleOf(__instance);
        if (vehicle?.GetComp<CompPhobosUpgradeQueue>()?.Queue is not { Any: true } queue) return;
        for (int i = 0; i < queue.Jobs.Count; i++)
        {
            if (vehicle.CompUpgradeTree?.Props.def.GetNode(queue.Jobs[i].key) is not { hidden: false } node) continue;
            Vector2 corner = NodeCorner(__instance, node.GridCoordinate, node.drawSize);
            var at = new Rect(corner.x + node.drawSize.x - Mark, corner.y + node.drawSize.y - Mark, Mark, Mark);
            Widgets.DrawBoxSolid(at, new Color(0f, 0f, 0f, 0.8f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.white)) Widgets.Label(at, (i + 1).ToString());
        }
    }
}

/// <summary>A button at the top of Vehicle Framework's Upgrades tab that opens the vehicle's queue, while it has one. Adds to what is drawn.</summary>
[HarmonyPatch(typeof(ITab_Vehicle_Upgrades), "FillTab")]
public static class UpgradeQueueTabButtonPatch
{
    const float Width = 180f, Height = 20f;

    public static void Postfix(ITab_Vehicle_Upgrades __instance, Vector2 ___size)
    {
        if (Find.Selector.SingleSelectedThing is not VehiclePawn { CompUpgradeTree: not null } vehicle || vehicle.Faction != Faction.OfPlayer) return;
        if (vehicle.GetComp<CompPhobosUpgradeQueue>()?.Queue is not { Any: true } queue) return;
        var at = new Rect((___size.x - Width) / 2f, 1f, Width, Height);
        TooltipHandler.TipRegionByKey(at, "PhobosUpgradeQueue_GizmoDesc");
        if (Widgets.ButtonText(at, "PhobosUpgradeQueue_Heading".Translate(queue.Count.Named("COUNT")))) queue.Open();
    }
}
