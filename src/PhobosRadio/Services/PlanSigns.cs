using System.Collections.Generic;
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
/// <item>The town's net made out from home while it gathers, its traffic up (<see cref="Listen"/>): who, and where; a faint one tells nothing. Once a day for each plan gathering,
/// through the one link budget, with someone on watch, as overheard raiders are heard.</item>
/// <item>A raid's net overheard on its way in (<see cref="Overheard"/>): who, and which home it goes for.</item>
/// </list>
/// The rough size FA32 names for a gather waits for slice 4's motor pool: a plan holds no means yet, so there is nothing honest to tell.
/// <para><b>False alarms are honest</b> (FA33): every line says a gathering was seen or heard, never that a raid will come.</para>
/// <para>Cost: nothing per tick. A picture read, a look along the plans (a dozen at most afoot). Once a day, for each plan gathering by a faction that
/// keeps radios, one budget for each of the colony's stations against the town.</para>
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

    /// <summary>The day's look at a plan (Radio 0.492.0): while it gathers, its town's net is busy, and a home of the colony's that can hear it does.</summary>
    static void Listen(PhobosAttackPlan plan)
    {
        if (plan.stage != PlanStage.Gather || plan.faction is not { } faction || !SettlementRadios.KeepsRadio(faction)) return;
        Settlement? town = null;
        foreach (Settlement each in Find.WorldObjects.Settlements)
            if (each.ID == plan.town && !each.Destroyed) town = each;
        if (town == null || SettlementRadios.EndOf(town) is not { } net) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            LinkOutcome best = LinkOutcome.NoContact;
            foreach (RelayNode station in FactionDoctors.StationEnds(map))
                if (LinkBudgetService.EvaluateWorld(station, net, rules) is { } link && link.Outcome > best) best = link.Outcome;
            // Only a net made out tells who gathers there (fault-read of 16 Dec 2026, E8, as the town-loss news splits it): one heard only faintly is
            // busy talk nobody can follow, so it tells nothing, and another home with a better line may still make it out.
            if (!NetworkRule.MadeOut(best) || RadioWatch.Reaches(map) is not { } listener) continue;
            int now = Find.TickManager.TicksGame;
            string line = "PhobosRadioPlan_HeardNotice".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN")).Resolve();
            if (PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayTownNetHeard, PlanTold.Sender, PlanStage.Gather, now, line, town))
                RadioLog.Add(RadioLogKind.World, line);
            if (Seen.Wants("radio.plan-net-heard", listener)) Seen.Note("radio.plan-net-heard", listener, faction.Name + " at " + town.LabelCap + ", " + best);
            return;
        }
    }

    /// <summary>A raid's net was made out on its way in (Radio 0.492.0): if the raid was a plan, the colony knows who sent it and which home it goes for.</summary>
    internal static void Overheard(IncidentParms parms)
    {
        if (AttackPlans.Of(parms) is not { } plan) return;
        PlanKnowledge.Learn(plan, RadioKnowledgeDefOf.PhobosRadio_WayRaidNetOverheard, PlanTold.Sender | PlanTold.Target, PlanStage.Struck, Find.TickManager.TicksGame);
    }
}
