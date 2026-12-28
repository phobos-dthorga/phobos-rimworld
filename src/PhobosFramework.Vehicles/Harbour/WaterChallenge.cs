using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A side's challenge to a boat of the colony's in its water (Framework 0.974.0; WM24): how long she has, what follows, and what her people can say. It goes when her hours
/// are up or the matter is settled. Presentation only: every answer is <see cref="WaterCases"/>'s.
/// </summary>
public sealed class ChoiceLetter_PhobosWaterChallenge : ChoiceLetter_PhobosOffer
{
    /// <summary>The case, not saved: found again by the two numbers below.</summary>
    WaterCase? about;
    /// <summary>What finds the case again after a load: the boat's number and the side's.</summary>
    int boatId = -1, ownerId = -1;

    WaterCase? About => about ??= GameComponent_PhobosWaterCases.Current?.Cases.Find(one => one.boat?.thingIDNumber == boatId && one.owner?.loadID == ownerId);

    public void Set(WaterCase one)
    {
        about = one;
        boatId = one.boat!.thingIDNumber;
        ownerId = one.owner!.loadID;
        ForeignWaterFigures f = ForeignWaters.F;
        NamedArgument who = one.boat.LabelShort.Named("VEHICLE"), side = one.owner.Name.Named("FACTION"), place = one.place.Named("PLACE");
        Label = "PhobosWater_ChallengeLabel".Translate(who, place);
        TaggedString text = (one.byRadio ? "PhobosWater_ChallengeRadio" : "PhobosWater_ChallengePing").Translate(who, side, place)
            + "\n\n" + "PhobosWater_ChallengeHours".Translate(who, side, WaterCases.Hours(f.leaveHours));
        if (WaterCases.WouldHold(one))
            text += "\n\n" + "PhobosWater_ChallengeHeld".Translate(who, side, Mathf.RoundToInt(ForeignWaterRule.HeldDays(one.owner.GoodwillWith(one.boat.Faction), f)).Named("DAYS"));
        Text = text + "\n\n" + "PhobosWater_ChallengeSay".Translate(who, side);
        lookTargets = one.Caravan is { } caravan ? new LookTargets(caravan) : new LookTargets(one.boat);
        relatedFaction = one.owner;
        EndsAt(one.until);
    }

    protected override bool StillOpen => About is { stage: WaterStage.Challenged } one && !WaterCases.AsksNothing(one) && GameComponent_PhobosWaterCases.Current?.Cases.Contains(one) == true;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            WaterCase one = About!;
            NamedArgument side = one.owner!.Name.Named("FACTION");
            // It stays: saying sorry settles nothing by itself, and she may still have to say more.
            yield return Answer("PhobosWater_AnswerApologise".Translate(side).Resolve(), () => WaterCases.Apologise(one), WaterCases.ApologyRefusal(one), keepsLetter: true);
            yield return Answer("PhobosWater_AnswerDistress".Translate(side).Resolve(), () => WaterCases.Distress(one), WaterCases.DistressRefusal(one));
            if (WaterCases.WouldHold(one) && !one.waits)
                yield return Answer("PhobosWater_AnswerWait".Translate(side).Resolve(), () => WaterCases.WaitForThem(one), WaterCases.WaitRefusal(one), keepsLetter: true);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref boatId, "PhobosWaterLetterBoat", -1);
        Scribe_Values.Look(ref ownerId, "PhobosWaterLetterOwner", -1);
    }
}

/// <summary>
/// No order moves a convoy that is held. A prefix that skips the original, and needs to: this is where every order for a convoy arrives, from a right-click, a menu or a run of
/// ours, and Vehicle Framework offers no way to refuse one. It skips only for a convoy that is held. Cost: one empty check for each order.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan_PathFollower), nameof(VehicleCaravan_PathFollower.StartPath))]
public static class HeldBoatStays
{
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(VehicleCaravan ___caravan, ref bool __result)
    {
        if (Scribe.mode != LoadSaveMode.Inactive || WaterCases.HeldUnder(___caravan) is not { } held) return true;
        __result = false;
        Messages.Message(WaterCases.HeldWhy(held), ___caravan, MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }
}

/// <summary>
/// A held convoy's orders are greyed with the reason, and one is added: to pay for her. A postfix; the orders come from Vehicle Framework, the game and other mods alike, so they
/// can only be reached here. The development mode's own are left alone.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.GetGizmos))]
public static class HeldBoatOrders
{
    public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, VehicleCaravan __instance) =>
        WaterCases.HeldUnder(__instance) is { } held ? Greyed(__result, held) : __result;

    static IEnumerable<Gizmo> Greyed(IEnumerable<Gizmo> orders, WaterCase held)
    {
        yield return PayButton(held);
        string why = WaterCases.HeldWhy(held);
        foreach (Gizmo order in orders)
        {
            if (order is Command { icon: not null } command) command.Disable(why);
            yield return order;
        }
    }

    static Command_Action PayButton(WaterCase held)
    {
        ForeignWaterFigures f = ForeignWaters.F;
        var pay = new Command_Action
        {
            defaultLabel = "PhobosWater_Pay".Translate(f.silverPerPayment.Named("SILVER")),
            defaultDesc = "PhobosWater_PayDesc".Translate(held.boat!.LabelShort.Named("VEHICLE"), held.owner!.Name.Named("FACTION"), f.silverPerPayment.Named("SILVER"),
                Mathf.RoundToInt(f.daysPerPayment).Named("DAYS")),
            icon = ThingDefOf.Silver.uiIcon,
            action = () => WaterCases.Pay(held),
        };
        if (WaterCases.PayRefusal(held) is { } why) pay.Disable(why);
        return pay;
    }
}
