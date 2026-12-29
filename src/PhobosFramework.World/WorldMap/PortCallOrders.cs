using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A visit a port refuses is greyed with the reason, before she sails there and after (Framework 0.980.0; WM31). A postfix on the three questions the game asks before it
/// offers a visit, a trade or a gift: it only ever turns a yes into a no, and only for a convoy with a boat with missiles in it. The game keeps no other place to refuse one.
/// </summary>
[HarmonyPatch]
static class PortRefusesVisit
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(CaravanArrivalAction_VisitSettlement), nameof(CaravanArrivalAction_VisitSettlement.CanVisit));
        yield return AccessTools.Method(typeof(CaravanArrivalAction_Trade), nameof(CaravanArrivalAction_Trade.CanTradeWith));
        yield return AccessTools.Method(typeof(CaravanArrivalAction_OfferGifts), nameof(CaravanArrivalAction_OfferGifts.CanOfferGiftsTo));
    }

    static void Postfix(Caravan caravan, Settlement settlement, ref FloatMenuAcceptanceReport __result)
    {
        if (__result.Accepted && PortCalls.WhyNot(caravan, settlement) is { } why) __result = FloatMenuAcceptanceReport.WithFailReason(why);
    }
}

/// <summary>
/// Lying at the quay of a port that does not receive her is no visit (Framework 0.980.0; WM31): nobody there trades, mends or talks. A postfix on the one question every visit
/// rests on, the game's and other mods' alike; it only ever takes a visit away. Cost: nothing for a convoy that visits nobody.
/// </summary>
[HarmonyPatch(typeof(CaravanVisitUtility), nameof(CaravanVisitUtility.SettlementVisitedNow))]
static class PortReceivesNobody
{
    static void Postfix(Caravan caravan, ref Settlement? __result)
    {
        if (__result != null && PortCalls.Barred(caravan, __result) != null) __result = null;
    }
}

/// <summary>A boat is seen as she comes in, not an hour later (Framework 0.980.0; WM27). A postfix that only reads.</summary>
[HarmonyPatch]
static class PortSeesHerComeIn
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(CaravanArrivalAction_VisitSettlement), nameof(CaravanArrivalAction.Arrived));
        yield return AccessTools.Method(typeof(CaravanArrivalAction_Trade), nameof(CaravanArrivalAction.Arrived));
        yield return AccessTools.Method(typeof(CaravanArrivalAction_OfferGifts), nameof(CaravanArrivalAction.Arrived));
    }

    static void Postfix(Caravan caravan)
    {
        if (caravan.IsPlayerControlled) PortCalls.Look(caravan);
    }
}

/// <summary>A town's menu for a convoy offers to answer its harbour, where that asks what a boat carries or was told nothing (Framework 0.980.0; WM29). A postfix that only adds.</summary>
[HarmonyPatch(typeof(Settlement), nameof(Settlement.GetFloatMenuOptions))]
static class PortAnswerInMenu
{
    static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> __result, Settlement __instance, Caravan caravan)
    {
        if (PortQuestion.For(caravan, __instance) is { } boat)
            yield return new FloatMenuOption(PortQuestion.Label(__instance), () => PortQuestion.Open(__instance, boat));
        foreach (FloatMenuOption option in __result) yield return option;
    }
}

/// <summary>
/// At the quay, the same by a button, greyed where there is nothing to answer (Framework 0.980.0). A postfix that only adds. The button is a Command_Action, for Vehicle Framework
/// reads every button of a town as one.
/// </summary>
[HarmonyPatch(typeof(Settlement), nameof(Settlement.GetCaravanGizmos))]
static class PortAnswerAtQuay
{
    static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Settlement __instance, Caravan caravan)
    {
        if (caravan.Tile == __instance.Tile && !caravan.pather.Moving && PortCalls.Barred(caravan, __instance) is { } bar)
        {
            var answer = new Command_Action
            {
                defaultLabel = PortQuestion.Label(__instance),
                defaultDesc = "PhobosPort_AnswerDesc".Translate(__instance.Label.Named("TOWN")),
                icon = __instance.Faction.def.FactionIcon,
                defaultIconColor = __instance.Faction.Color,
                action = () => PortQuestion.Open(__instance, bar.Boat),
            };
            if (bar.Door is PortDoor.Nuclear or PortDoor.Under) answer.Disable(PortCalls.WhyNot(caravan, __instance));
            yield return answer;
        }
        foreach (Gizmo gizmo in __result) yield return gizmo;
    }
}

/// <summary>A harbour's question of what a boat carries, and her people's answer (Framework 0.980.0; WM29 in docs/development/strategic-submarine-world.md). It only asks:
/// <see cref="PortCalls"/> keeps the answer.</summary>
static class PortQuestion
{
    /// <summary>The boat of a convoy that this town would ask about, or was told nothing about; null where there is nothing to answer.</summary>
    internal static Pawn? For(Caravan caravan, Settlement town) => PortCalls.Barred(caravan, town) is { Door: PortDoor.Asks or PortDoor.Silent } bar ? bar.Boat : null;

    internal static string Label(Settlement town) => "PhobosPort_Answer".Translate(town.Label.Named("TOWN")).Resolve();

    internal static void Open(Settlement town, Pawn boat)
    {
        NamedArgument vehicle = boat.LabelShort.Named("VEHICLE"), place = town.Label.Named("TOWN");
        var node = new DiaNode("PhobosPort_Question".Translate(place, vehicle, town.Faction.Name.Named("FACTION"), (PortCalls.WhyMinds(town) ?? town.Label).Named("MINDS")));
        node.options.Add(new DiaOption("PhobosPort_Declare".Translate(Loads(KnownArms.LoadsOf(boat)).Named("LOADS"))) { action = () => PortCalls.Declare(town, boat), resolveTree = true });
        var silent = new DiaOption("PhobosPort_Neither".Translate()) { action = () => PortCalls.SayNothing(town, boat), resolveTree = true };
        if (PortCalls.DoorOf(boat, town.Faction) == PortDoor.Silent) silent.Disable("PhobosPort_NeitherSaid".Translate());
        node.options.Add(silent);
        node.options.Add(new DiaOption("PhobosPort_Later".Translate()) { resolveTree = true });
        Find.WindowStack.Add(new Dialog_NodeTree(node, delayInteractivity: true, radioMode: false, town.LabelCap));
    }

    static string Loads(LoadsKnown loads) => (loads switch
    {
        LoadsKnown.Nuclear => "PhobosPort_LoadsNuclear",
        LoadsKnown.Plain => "PhobosPort_LoadsPlain",
        _ => "PhobosPort_LoadsNone",
    }).Translate().Resolve();
}
