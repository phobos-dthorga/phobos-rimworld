using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Skills;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a far doctor has written about one patient, and until when it is of use. Saved.</summary>
public sealed class AdviceLetter : IExposable
{
    public Pawn? patient;
    public string doctor = "", place = "";
    public int level;
    public long until;

    public void ExposeData()
    {
        Scribe_References.Look(ref patient, "PhobosPatient");
        Scribe_Values.Look(ref doctor, "PhobosDoctor", "");
        Scribe_Values.Look(ref place, "PhobosPlace", "");
        Scribe_Values.Look(ref level, "PhobosLevel");
        Scribe_Values.Look(ref until, "PhobosUntil");
    }
}

/// <summary>
/// A patient's readings to a far doctor (Radio 0.189.0; docs/development/radio-mail.md, ML21): the figures a vitals monitor has at the bedside go by mail to a friendly town, or to
/// another home with a better doctor, and what comes back is advice on that one patient. While it is fresh, whoever tends them or operates on them does it as if talked through
/// by that doctor (<see cref="AdviceRule"/>), at no cost in time. A call is there at once and lasts as long as the line; a letter takes some hours and is there all night.
/// <para>Cost: nothing with no letter. With one, a comparison each time a doctor's work is worked out.</para>
/// </summary>
public static class MailedAdvice
{
    static List<AdviceLetter> letters = new();

    static long Now => Find.TickManager.TicksAbs;

    public static readonly ISkillLiftSource Source = new LetterLiftSource();

    public static void Clear() => letters = new List<AdviceLetter>();

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) letters.RemoveAll(static letter => letter.until <= Now || letter.patient is null or { Dead: true } or { Discarded: true });
        Scribe_Collections.Look(ref letters, "PhobosRadioAdviceLetters", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        letters ??= new List<AdviceLetter>();
        letters.RemoveAll(static letter => letter?.patient == null);
    }

    // ---- Whose readings there are ----

    /// <summary>Whether a patient lies in a bed with a vitals monitor that has power: the game's, or any mod's that does what it does.</summary>
    static bool Monitored(Pawn patient) => patient.CurrentBed()?.TryGetComp<CompAffectedByFacilities>() is { } bed
        && bed.LinkedFacilitiesListForReading.Any(static facility => Phobos.Framework.Buildings.VitalsMonitors.Working(facility));

    /// <summary>The patients at a home whose readings could go: lying under a monitor with something a doctor could help with.</summary>
    internal static List<SatelliteMailChoice> Patients(Map home) => home.mapPawns.AllPawnsSpawned
        .Where(pawn => pawn.RaceProps.Humanlike && (pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer) && Monitored(pawn) && Worst(pawn) != null)
        .OrderBy(static pawn => pawn.LabelShort).Select(pawn => new SatelliteMailChoice("PhobosRadioAway_Patient".Translate(pawn.LabelShortCap.Named("PATIENT"), Worst(pawn)!.Label.Named("CONDITION")).Resolve(), pawn)).ToList();

    /// <summary>What is worst about a patient: what threatens life first, then bleeding, then whatever still needs tending, then any other illness that can be seen.</summary>
    static Hediff? Worst(Pawn patient)
    {
        Hediff? worst = null;
        float most = 0f;
        foreach (Hediff hediff in patient.health.hediffSet.hediffs)
        {
            if (!hediff.Visible || hediff is Hediff_Addiction or Hediff_AddedPart or Hediff_MissingPart || !hediff.def.isBad) continue;
            float weight = (hediff.IsCurrentlyLifeThreatening ? 100f : 0f) + (ConditionDanger.DangerSeverity(hediff.def) < ConditionDangerRule.NoDanger ? 20f * hediff.Severity : 0f)
                + 40f * hediff.BleedRate + (hediff.TendableNow(ignoreTimer: true) ? 5f : 0f) + (hediff.def.makesSickThought ? 2f : 0f);
            if (weight <= most) continue;
            (worst, most) = (hediff, weight);
        }
        return worst;
    }

    /// <summary>
    /// Whether a patient under a monitor has something that could kill them and that a letter is quick enough for (Radio 0.224.0): an illness their body is losing to, or any other
    /// condition that threatens their life now. Wounds and lost blood are not: whoever waits for a letter about those has waited too long.
    /// </summary>
    internal static bool InDanger(Pawn patient)
    {
        if (patient.Dead || !Monitored(patient)) return false;
        foreach (Hediff hediff in patient.health.hediffSet.hediffs)
        {
            if (!hediff.Visible || hediff is Hediff_Injury or Hediff_MissingPart or Hediff_AddedPart or Hediff_Addiction || hediff.def == HediffDefOf.BloodLoss) continue;
            if (hediff.IsCurrentlyLifeThreatening) return true;
            if (ConditionDanger.DangerSeverity(hediff.def) < ConditionDangerRule.NoDanger && hediff is HediffWithComps withComps && withComps.TryGetComp<HediffComp_Immunizable>() is { FullyImmune: false } immune
                && immune.Immunity < hediff.Severity) return true;
        }
        return false;
    }

    /// <summary>Whether somebody has a doctor's advice that is fresh still, or their readings are on their way.</summary>
    internal static bool Advised(Pawn patient)
    {
        foreach (AdviceLetter letter in letters)
            if (letter.patient == patient && letter.until > Now) return true;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (item.about == patient && item.def?.Worker is SatelliteMailReadings) return true;
        return false;
    }

    // ---- The answer ----

    /// <summary>The skill of whoever would read it at a town; nought where they have no doctor who would.</summary>
    /// <remarks>Radio 0.273.0 (MA19): a city's doctor is better, a village's worse, by <see cref="TownPost.SizeLevels"/>.</remarks>
    internal static int LevelAt(Settlement town) => FactionDoctors.On ? DoctorOf(town) : 0;

    /// <summary>The Medical skill of a town's best doctor, whether towns give advice in this game or not (Radio 0.582.0); nought with none.</summary>
    internal static int DoctorOf(Settlement town) => town.Faction is { } faction && FactionDoctors.Counted(faction, FactionDoctors.LevelOf(faction), SkillDefOf.Medicine) is > 0 and var level
        ? System.Math.Clamp(level + TownPost.SizeLevels(town), 1, SkillRecord.MaxLevel) : 0;

    /// <summary>The best doctor at another home, or null.</summary>
    internal static Pawn? DoctorAt(Map home) => home.mapPawns.FreeColonistsSpawned.Where(static pawn => RoadPost.Able(pawn) && pawn.skills?.GetSkill(SkillDefOf.Medicine) is { TotallyDisabled: false })
        .OrderByDescending(static pawn => pawn.skills.GetSkill(SkillDefOf.Medicine).Level).FirstOrDefault();

    /// <summary>The best level at home: a doctor who knows no more has nothing to write.</summary>
    internal static int LevelAt(Map home) => DoctorAt(home)?.skills.GetSkill(SkillDefOf.Medicine).Level ?? 0;

    internal static void Answered(SatelliteMailItem item, Map home, MapParent from, string doctor, int level)
    {
        if (item.about is not Pawn patient) return;
        NamedArgument who = patient.LabelShortCap.Named("PATIENT");
        bool late = patient.Dead || patient.MapHeld is not { } at || !at.IsPlayerHome;
        Hediff? worst = patient.Dead ? null : Worst(patient);
        string words = patient.Dead ? "PhobosRadioAway_AdviceLate".Translate(who).Resolve() : Words(patient, worst);
        PhobosMessage message = new PhobosMessage(RoadDefOf.PhobosRadio_DoctorsAdvice, item.grade, "PhobosRadioAway_AdviceSubject".Translate(who).Resolve(), words)
        {
            signed = doctor, kilobytes = (float)(item.ReplyBits / 8000.0), marks = item.marks.ToList(), thing = patient.Dead ? null : patient,
        }.From(from).To(home.Parent);
        if (!late)
        {
            float days = RadioRulesDef.Current.mailedAdviceDays;
            letters.RemoveAll(letter => letter.patient == patient);
            letters.Add(new AdviceLetter { patient = patient, doctor = doctor, place = from.LabelCap, level = level, until = Now + (long)(days * GenDate.TicksPerDay) });
            message.note = "PhobosRadioAway_AdviceNote".Translate(who, level.Named("LEVEL"), days.ToString("0.#").Named("DAYS")).Resolve();
        }
        // The advice waits in the quiet Care folder (Radio 0.220.0), unless it cannot wait: the patient has died, or is in danger of their life as it comes.
        PhobosMail.Deliver(message, loud: patient.Dead || worst is { IsCurrentlyLifeThreatening: true });
        // Radio 0.270.0 (MA11): what it gives stands under it as a result, for Sent and the season's tally.
        if (!late)
            PhobosMail.AddResult(message, new MailResult(RadioResultDefOf.PhobosRadioResult_Advice, level, patient.LabelShortCap, home.Parent, level, RadioRulesDef.Current.mailedAdviceDays));
        RadioLog.Add(RadioLogKind.FactionHelp, "PhobosRadioAway_AdviceLog".Translate(doctor.Named("DOCTOR"), from.LabelCap.Named("PLACE"), who).Resolve());
        if (Seen.Wants("radio.mailed-advice", patient, item.town != null ? "town" : "home")) Seen.Note("radio.mailed-advice", patient, doctor + ", level " + level, item.town != null ? "town" : "home");
    }

    /// <summary>What a doctor writes from the figures alone: one paragraph on what is worst, in the order they would ask about it.</summary>
    static string Words(Pawn patient, Hediff? worst)
    {
        NamedArgument who = patient.LabelShortCap.Named("PATIENT");
        if (worst == null) return "PhobosRadioAway_AdviceWell".Translate(who).Resolve();
        NamedArgument what = worst.Label.Named("CONDITION");
        var lines = new List<string> { "PhobosRadioAway_AdviceOpening".Translate(who, what).Resolve() };
        if (patient.health.hediffSet.BleedRateTotal > 0.1f) lines.Add("PhobosRadioAway_AdviceBleeding".Translate(who).Resolve());
        if (worst is HediffWithComps withComps && withComps.TryGetComp<HediffComp_Immunizable>() is { } immune)
            lines.Add((immune.Immunity >= worst.Severity ? "PhobosRadioAway_AdviceAhead" : "PhobosRadioAway_AdviceBehind").Translate(who, what, immune.Immunity.ToStringPercent().Named("IMMUNITY"), worst.Severity.ToStringPercent().Named("SEVERITY")).Resolve());
        else if (worst.IsCurrentlyLifeThreatening) lines.Add("PhobosRadioAway_AdviceGrave".Translate(who, what).Resolve());
        else lines.Add("PhobosRadioAway_AdviceRest".Translate(who, what).Resolve());
        if (patient.health.hediffSet.PainTotal > 0.4f) lines.Add("PhobosRadioAway_AdvicePain".Translate(who).Resolve());
        return string.Join(" ", lines);
    }

    // ---- What it is worth ----

    sealed class LetterLiftSource : ISkillLiftSource
    {
        public SkillLift? Lift(Pawn pawn, SkillDef skill, string act)
        {
            if (letters.Count == 0 || skill != SkillDefOf.Medicine || act is not (SkillActs.Tend or SkillActs.Surgery) || pawn.CurJob?.targetA.Thing is not Pawn patient) return null;
            foreach (AdviceLetter letter in letters)
            {
                if (letter.patient != patient || letter.until <= Now) continue;
                int level = AdviceRule.EffectiveLevel(SkillLifts.OwnLevel(pawn, skill), letter.level, RadioRulesDef.Current.mailedAdviceShare);
                return new SkillLift(level, 1f, "PhobosRadioAway_AdviceReason".Translate(letter.doctor.Named("DOCTOR"), letter.place.Named("PLACE"), patient.LabelShortCap.Named("PATIENT")).Resolve(), Source, false, letter);
            }
            return null;
        }

        public void Used(Pawn pawn, SkillDef skill, string act, SkillLift lift)
        {
            if (lift.Token is AdviceLetter letter && Seen.Wants("radio.mailed-advice-used", pawn, act)) Seen.Note("radio.mailed-advice-used", pawn, lift.Reason + " (" + lift.Level + ", " + letter.doctor + ")", act);
        }
    }
}

/// <summary>
/// The terms on which a town helps somebody of ours by mail (gathered here in Radio 0.222.0, for a patient's readings and for somebody's troubles alike): those a call to their doctor
/// would have. An ally's help is free, any other's costs goodwill, and a hostile one's is not to be had.
/// </summary>
internal static class MailedHelpTerms
{
    /// <summary>Why a town would not help, or null.</summary>
    internal static string? Refusal(Faction faction) => !FactionDoctors.On ? "PhobosRadioAway_DoctorsOff".Translate().Resolve()
        : FactionDoctors.TermsOf(faction) == FactionTerms.Refused ? "PhobosRadioAway_DoctorRefuses".Translate(faction.Name.Named("FACTION")).Resolve() : null;

    /// <summary>Takes what it costs, and remembers it with the piece, so that it comes back if the piece is called back before it has left.</summary>
    internal static void Charge(SatelliteMailItem item, Settlement town)
    {
        if (town.Faction is not { } faction || FactionDoctors.TermsOf(faction) != FactionTerms.Goodwill) return;
        int cost = RadioRulesDef.Current.factionNeutralGoodwillCost;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, -cost, canSendMessage: true, canSendHostilityLetter: false, reason: RadioAdviceDefOf.PhobosRadio_DoctorByRadio);
        item.goodwillSpent = cost;
    }
}

/// <summary>A patient's readings to a town's doctor, on <see cref="MailedHelpTerms"/>.</summary>
public sealed class SatelliteMailReadings : SatelliteMailWorker
{
    public override bool ChoiceStays => true;
    public override List<SatelliteMailChoice> Choices(Map home) => MailedAdvice.Patients(home);
    public override string NothingToSend => "PhobosRadioAway_NoPatient".Translate().Resolve();

    public override string? Refusal(Map home, MapParent far)
    {
        if (base.Refusal(home, far) is { } none) return none;
        // A home of ours is a settlement as well, with our own faction: it has no terms to ask for.
        if (far is not Settlement { Faction: { IsPlayer: false } faction } town)
            return MailedAdvice.LevelAt(far.Map) > MailedAdvice.LevelAt(home) ? null : "PhobosRadioAway_NoBetterDoctor".Translate(far.LabelCap.Named("PLACE")).Resolve();
        if (MailedHelpTerms.Refusal(faction) is { } refuses) return refuses;
        return MailedAdvice.LevelAt(town) > MailedAdvice.LevelAt(home) ? null : "PhobosRadioAway_NoBetterDoctor".Translate(town.LabelCap.Named("PLACE")).Resolve();
    }

    public override void Sent(SatelliteMailItem item, Map home, Settlement town)
    {
        MailedHelpTerms.Charge(item, town);
        Noted(item);
    }

    public override void SentHome(SatelliteMailItem item, Map home, Map there) => Noted(item);

    static void Noted(SatelliteMailItem item)
    {
        if (item.about is Pawn patient) CareWriters.Wrote(patient, itsReadings: true);
    }

    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        string doctor = (town.Faction is { } faction ? FactionDoctors.HelperOf(faction, SkillDefOf.Medicine)?.LabelShort : null) ?? "PhobosRadioAway_SomeDoctor".Translate().Resolve();
        MailedAdvice.Answered(item, home, town, doctor, MailedAdvice.LevelAt(town));
    }

    public override void AnsweredHome(SatelliteMailItem item, Map home, Map there)
    {
        if (MailedAdvice.DoctorAt(there) is { } doctor) MailedAdvice.Answered(item, home, there.Parent, doctor.LabelShort, doctor.skills.GetSkill(SkillDefOf.Medicine).Level);
    }
}
