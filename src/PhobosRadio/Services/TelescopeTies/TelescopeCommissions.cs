using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Research Commission and the huge telescopes (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"): somebody who pays the colony for research is the likelier to ask for hours of
/// a telescope, and what they learn in them moves that research on. By name.
/// <para>Cost: one walk over at most five commissions for each faction that could ask, each time somebody does.</para>
/// </summary>
internal static class TelescopeCommissions
{
    /// <summary>What is found by name, looked up only once its mod is known to be there.</summary>
    static class Its
    {
        public static readonly PropertyInfo? Game = AccessTools.Property(AccessTools.TypeByName("ResearchCommission.GameComponent_ResearchCommission"), "Instance");
        public static readonly FieldInfo? Commissions = AccessTools.Field(AccessTools.TypeByName("ResearchCommission.GameComponent_ResearchCommission"), "commissions");
        public static readonly FieldInfo? Client = AccessTools.Field(AccessTools.TypeByName("ResearchCommission.ActiveCommission"), "client");
        public static readonly FieldInfo? Done = AccessTools.Field(AccessTools.TypeByName("ResearchCommission.ActiveCommission"), "researchDone");
        public static readonly PropertyInfo? Project = AccessTools.Property(AccessTools.TypeByName("ResearchCommission.ActiveCommission"), "Project");
        public static readonly FieldInfo? Research = AccessTools.Field(AccessTools.TypeByName("ResearchCommission.CommissionProject"), "def");
    }

    static readonly OptionalTie Tie = new("mrk.researchcommission", "telescope time moves a commission on",
        static () => new object?[] { Its.Game, Its.Commissions, Its.Client, Its.Done, Its.Project, Its.Research });

    /// <summary>The research a faction pays the colony for and that is not done yet, or null.</summary>
    public static ResearchProjectDef? For(Faction faction) => !Tie.Works || TelescopeFinds.Share <= 0f ? null : Tie.Ask(() =>
    {
        if (Its.Game!.GetValue(null) is not { } game || Its.Commissions!.GetValue(game) is not IEnumerable commissions) return null;
        foreach (object commission in commissions)
        {
            if (Its.Client!.GetValue(commission) != faction || Its.Done!.GetValue(commission) is true || Its.Project!.GetValue(commission) is not { } project) continue;
            if (Its.Research!.GetValue(project) is ResearchProjectDef { IsFinished: false } research) return research;
        }
        return null;
    }, (ResearchProjectDef?)null);

    /// <summary>What some hours of a telescope are worth to a commission, in points: never more than half of it, nor than is left of it.</summary>
    public static float Points(ResearchProjectDef research) =>
        Mathf.Min(TelescopeRulesDef.Current.commissionPoints * TelescopeFinds.Share, 0.5f * research.Cost, research.Cost - Find.ResearchManager.GetProgress(research));

    /// <summary>The hours were promised: the commission moves on, by the game's own call, so it is finished and paid as any other.</summary>
    public static void MoveOn(Faction faction)
    {
        if (For(faction) is not { } research || Points(research) is not (> 0f and var points)) return;
        Find.ResearchManager.AddProgress(research, points);
        Messages.Message("PhobosRadioTelescope_GuestCommissionDone".Translate(faction.Name.Named("FACTION"), research.label.Named("PROJECT"), points.ToString("N0").Named("POINTS")).Resolve(),
            MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.telescope-commission")) Seen.Note("radio.telescope-commission", null, research.label, null, new[] { new KeyValuePair<string, double>("points", points) });
    }
}
