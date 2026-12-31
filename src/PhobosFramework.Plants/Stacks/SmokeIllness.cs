using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Effects;
using Phobos.Framework.Gases;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

[DefOf]
public static class SmokeIllDefOf
{
    public static HediffDef PhobosFramework_SmokeOnChest = null!, Asthma = null!;

    static SmokeIllDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SmokeIllDefOf));
}

/// <summary>
/// Smoke at home that makes people ill (Framework 0.1048.0, slice hm-s12.5, HM500 to HM503), behind a setting that is off by default. What is breathed out of doors gathers on
/// the chest: first unseen, then a cough, a bad cough, and at the end the game's own asthma, which doctors already know how to treat. No dice. A gas mask stops it, and whoever
/// has no lungs that smoke can hurt is spared.
/// </summary>
static class SmokeIllness
{
    internal static bool On => FrameworkMod.Settings.worksSmokeMakesIll;

    /// <summary>So many ticks of a haze, breathed by one person.</summary>
    internal static void Breathe(Pawn pawn, double haze, int ticks)
    {
        if (pawn.IsMutant && !pawn.mutant.Def.breathesAir) return;
        double adds = SmokeIllRule.Adds(haze, MaskFactor.Smoke(pawn), ticks / (double)GenDate.TicksPerDay);
        if (adds <= 0 || !GasUtility.GetLungRotAffectedBodyParts(pawn).Any()) return;
        Hediff chest = pawn.health.GetOrAddHediff(SmokeIllDefOf.PhobosFramework_SmokeOnChest);
        double before = chest.Severity;
        chest.Severity += (float)adds;
        if (chest.TryGetComp<HediffComp_PhobosSmokeChest>() is { } comp) comp.lastSmoke = Find.TickManager.TicksGame;
        if (before < SmokeIllRule.Cough && chest.Severity >= SmokeIllRule.Cough) Note(pawn, "cough", haze, chest.Severity);
        if (chest.Severity >= SmokeIllRule.Lasting) Harm(pawn, haze);
    }

    /// <summary>The lasting harm: asthma in each lung that has none, as the game gives it, and one letter.</summary>
    static void Harm(Pawn pawn, double haze)
    {
        if (pawn.health.hediffSet.HasHediff(SmokeIllDefOf.Asthma) || pawn.health.immunity.AnyGeneMakesFullyImmuneTo(SmokeIllDefOf.Asthma)) return;
        foreach (BodyPartRecord lung in GasUtility.GetLungRotAffectedBodyParts(pawn).ToList()) pawn.health.AddHediff(SmokeIllDefOf.Asthma, lung);
        Note(pawn, "asthma", haze, 1);
        if (PawnUtility.ShouldSendNotificationAbout(pawn))
            Find.LetterStack.ReceiveLetter("PhobosSmokeIll_AsthmaLabel".Translate(pawn.LabelShortCap.Named("NAME")), "PhobosSmokeIll_AsthmaText".Translate(pawn.LabelShortCap.Named("NAME")), LetterDefOf.NegativeEvent, pawn);
    }

    static void Note(Pawn pawn, string how, double haze, double chest)
    {
        if (Seen.Wants("chemistry.smoke-ill", pawn, how))
            Seen.Note("chemistry.smoke-ill", pawn, pawn.LabelShort, how, new[] { new KeyValuePair<string, double>("haze", haze), new KeyValuePair<string, double>("chest", chest) });
    }
}

/// <summary>On the condition that a works' smoke gives: remembers when the smoke was last breathed, and tells the player how long clean air takes to clear it.</summary>
public class HediffCompProperties_PhobosSmokeChest : HediffCompProperties
{
    public HediffCompProperties_PhobosSmokeChest() => compClass = typeof(HediffComp_PhobosSmokeChest);
}

/// <summary>When this person last breathed a works' smoke, and how long clean air takes to clear the cough. <b>Saved</b>: never rename its key.</summary>
public class HediffComp_PhobosSmokeChest : HediffComp
{
    internal int lastSmoke = -GenDate.TicksPerDay * 2;

    /// <summary>Whether they breathed it within the last day.</summary>
    internal bool StillInIt => Find.TickManager.TicksGame - lastSmoke < GenDate.TicksPerDay;

    public override string? CompTipStringExtra => parent.Severity < SmokeIllRule.Cough ? null
        : "PhobosSmokeIll_Clears".Translate(Mathf.Max(1, Mathf.CeilToInt((float)SmokeIllRule.DaysToClear(parent.Severity))).Named("DAYS")).Resolve();

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref lastSmoke, "phobosLastSmoke", -GenDate.TicksPerDay * 2);
    }
}

/// <summary>A cough on the mind, and worse for a bad one. Nothing before it can be heard.</summary>
public class ThoughtWorker_PhobosSmokeCough : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        float chest = p.health.hediffSet.GetFirstHediffOfDef(SmokeIllDefOf.PhobosFramework_SmokeOnChest)?.Severity ?? 0f;
        return chest < SmokeIllRule.Cough ? ThoughtState.Inactive : ThoughtState.ActiveAtStage(chest >= SmokeIllRule.BadCough ? 1 : 0);
    }
}

/// <summary>Names everybody with a cough who still breathes the smoke; it goes a day after they stop. Presentation only.</summary>
public class Alert_PhobosSmokeCough : Alert_PhobosNamed
{
    public Alert_PhobosSmokeCough() : base("PhobosSmokeIll_Alert".Translate(), AlertPriority.High) { }

    protected override TaggedString Intro => "PhobosSmokeIll_AlertDesc".Translate();
    protected override int RecheckTicks => 250;
    protected override int MostLines => 12;
    protected override string More(int count) => "PhobosSmokeIll_AlertMore".Translate(count.Named("COUNT")).Resolve();

    protected override void Collect()
    {
        if (!SmokeIllness.On) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            List<Pawn> people = map.mapPawns.FreeColonistsAndPrisonersSpawned;
            for (int i = 0; i < people.Count; i++)
            {
                if (people[i].health.hediffSet.GetFirstHediffOfDef(SmokeIllDefOf.PhobosFramework_SmokeOnChest) is not { } chest || chest.Severity < SmokeIllRule.Cough) continue;
                if (chest.TryGetComp<HediffComp_PhobosSmokeChest>() is { StillInIt: true }) Name(people[i], "PhobosSmokeIll_AlertLine".Translate(people[i].LabelShortCap.Named("NAME"), chest.CurStage.label.Named("COUGH")).Resolve());
            }
        }
    }
}
