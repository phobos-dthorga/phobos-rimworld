using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the colony's own sensors give away of an enemy's plan (Radio 0.492.0; slice 3 of docs/development/faction-attacks.md, second step: FA32, FA33,
/// FA29's gather and move rows). Each tells only what it could [A]:
/// <list type="bullet">
/// <item>A recon picture of the sending town taken while it gathered: who gathers, and where (<see cref="Pictured"/>). What stood then (FA23): a plan
/// that began gathering after the picture is not in it.</item>
/// <item>The town's net made out from home while it gathers, its traffic up (<see cref="Listen"/>): who, and where; a faint one tells nothing. Since Radio 0.610.0
/// (docs/development/signals-intelligence-desk.md, SI28) "up" is what the colony counted: only once the side's orders were heard far busier than usual, or for the first time
/// (<see cref="Traffic.NetReadings"/>), whose own letter is then the only one.</item>
/// <item>The same net made out by a listening post at a repeater mast (Radio 0.545.0; docs/development/rtg-carried.md, RC17 to RC24): the gathering, and then
/// the lull once they are ready, which may as well mean they gave up.</item>
/// <item>A raid's net overheard on its way in (<see cref="Overheard"/>): who, and which home it goes for.</item>
/// </list>
/// The rough size FA32 names for a gather waits for slice 4's motor pool: a plan holds no means yet, so there is nothing honest to tell.
/// <para><b>False alarms are honest</b> (FA33): every line says a gathering was seen or heard, never that a raid will come.</para>
/// <para>Cost: nothing per tick. A picture read, a look along the plans (a dozen at most afoot). Once a day, for each plan gathering by a faction that
/// keeps radios, one budget for each of the colony's stations against the town, and what a listening post costs (<see cref="MastListening"/>).</para>
/// </summary>
[StaticConstructorOnStartup]
public static class PlanSigns
{
    static PlanSigns() => PlanKnowledge.DayLooked += Listen;

    /// <summary>A picture taken then shows this town (Radio 0.492.0): the colony learns of each plan that was gathering there then. Words to add to
    /// the town's line in the picture, or null for none.</summary>
    internal static string? Pictured(Settlement town, int taken)
    {
        List<PhobosAttackPlan> gathering = PlanKnowledge.At(town, PlanStage.Gather, taken);
        if (gathering.Count == 0) return null;
        foreach (PhobosAttackPlan plan in gathering)
            PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayGatherPictured, PlanTold.Sender, PlanStage.Gather, taken,
                "PhobosRadioPlan_PicturedNotice".Translate(town.Faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN")).Resolve(), town);
        return "PhobosRadioPlan_PicturedLine".Translate().Resolve();
    }

    /// <summary>The orders of these sides were just told of as busier than usual, or as new (Radio 0.610.0): the plans that gather now are known by it, without waiting for the day's look.</summary>
    internal static void OrdersTold(TrafficNet net)
    {
        if (GameComponent_PhobosOperations.Current is not { } operations) return;
        foreach (PhobosAttackPlan plan in operations.Plans)
            if (plan.stage == PlanStage.Gather && plan.faction is { } side && (side.loadID == net.Faction || side.loadID == net.Other)) Listen(plan);
    }

    /// <summary>
    /// The day's look at a plan (Radio 0.492.0): while it gathers, its town's net is busy, and a home of the colony's that can hear it does. Since Radio
    /// 0.545.0 (docs/development/rtg-carried.md, RC21) a listening post at a mast hears it too, and then the lull once they are ready.
    /// </summary>
    static void Listen(PhobosAttackPlan plan)
    {
        if (plan.stage is not (PlanStage.Gather or PlanStage.Ripe) || plan.faction is not { } faction || !SettlementRadios.KeepsRadio(faction)) return;
        bool gathering = plan.stage == PlanStage.Gather;
        // Busy is what somebody counted, never what the plan says (Radio 0.610.0).
        if (gathering && !Traffic.NetReadings.OrdersUnusual(faction)) return;
        NetBusyness? toTell = ListeningPostRule.News(gathering, plan.stage == PlanStage.Ripe, ToldByPost(plan));
        if (!gathering && toTell == null) return;
        Settlement? town = null;
        foreach (Settlement each in Find.WorldObjects.Settlements)
            if (each.ID == plan.town && !each.Destroyed) town = each;
        if (town == null || SettlementRadios.EndOf(town) is not { } net) return;
        int now = Find.TickManager.TicksGame;
        // Only a net made out tells who gathers there (fault-read of 16 Dec 2026, E8, as the town-loss news splits it): one heard only faintly is
        // busy talk nobody can follow, so it tells nothing, and another home with a better line may still make it out.
        bool atHome = false;
        if (gathering && TownEars.AtHome(net, NetworkRule.MadeOut) is { } home)
        {
            atHome = true;
            // The letter about their orders said it already.
            PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayTownNetHeard, PlanTold.Sender, PlanStage.Gather, now, place: town);
            if (Seen.Wants("radio.plan-net-heard", home.Listener)) Seen.Note("radio.plan-net-heard", home.Listener, faction.Name + " at " + town.LabelCap + ", " + home.How);
        }
        if (toTell is { } news && TownEars.AtPost(net, wholeDay: true) is { } post) HeardByPost(plan, faction, town, post, news, log: !atHome, now);
    }

    /// <summary>What the colony's listening posts have told of a plan so far.</summary>
    static NetBusyness ToldByPost(PhobosAttackPlan plan)
    {
        foreach (PhobosKnownFact fact in PlanKnowledge.FactsOf(plan))
            if (fact.way == RadioKnowledgeDefOf.PhobosRadio_WayPostHeard.defName) return PlanKnowledge.SeenBy(fact) == PlanStage.Ripe ? NetBusyness.Lull : NetBusyness.Busy;
        return NetBusyness.Usual;
    }

    /// <summary>
    /// A listening post made the net out, and its word came home (RC21, RC22): that their orders are busy was told as they were counted (Radio 0.610.0), so it only goes in the threats list;
    /// the lull goes in the log too. <paramref name="log"/>: false where a home heard the same today and the log has it already.
    /// </summary>
    static void HeardByPost(PhobosAttackPlan plan, Faction faction, Settlement town, PostHeard post, NetBusyness news, bool log, int now)
    {
        bool busy = news == NetBusyness.Busy;
        string? line = busy ? null : "PhobosRadioPlan_PostLull".Translate(post.Listener.LabelShort.Named("LISTENER"), post.Mast.Label.Named("MAST"), faction.Name.Named("FACTION"),
            town.LabelCap.Named("TOWN")).Resolve();
        PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayPostHeard, PlanTold.Sender, busy ? PlanStage.Gather : PlanStage.Ripe, now, line, town);
        if (log && line != null) RadioLog.Add(RadioLogKind.World, line);
        string kind = (busy ? "busy by " : "lull by ") + (post.By == ListeningAerial.Tall ? "tall" : "wire");
        if (Seen.Wants("radio.mast-listening", null, kind))
            Seen.Note("radio.mast-listening", null, faction.Name + " at " + town.LabelCap + " by " + post.Mast.LabelCap, kind, new[] { new KeyValuePair<string, double>("marginDb", post.MarginDb) });
    }

    /// <summary>A raid's net was made out on its way in (Radio 0.492.0): if the raid was a plan, the colony knows who sent it and which home it goes for.</summary>
    internal static void Overheard(IncidentParms parms)
    {
        if (AttackPlans.Of(parms) is not { } plan) return;
        PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayRaidNetOverheard, PlanTold.Sender | PlanTold.Target, PlanStage.Struck, Find.TickManager.TicksGame);
    }
}
