using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a town's researcher does of their own accord (Radio 0.171.0; docs/development/radio-data-links.md, DL72 to DL74, slice J5). <b>They write first</b>: now and then one
/// asks the colony for help with the town's own work, or to be taught something the colony has finished. Nothing is owed for saying no. For a yes they know the colony
/// better, and add more to the next round. <b>They disagree</b>: now and then their notes say that the two sets of figures do not fit, and the player has the work run
/// again at a bench, or lets it stand. <b>They give up waiting</b>: a colony that leaves something unanswered for long is asked whether it is still there, and then finds the file
/// closed. That last has a setting of its own (<see cref="RadioSettings.jointGoingQuiet"/>).
/// <para>Cost: with nobody to write, one comparison of numbers a game hour. When one is to write, every two weeks or so, one walk over the towns in reach. For each town
/// worked with, once a game hour, a look at what it waits for.</para>
/// </summary>
public static class JointInitiative
{
    /// <summary>How long an offer waits for an answer before it is gone, in days.</summary>
    const int OfferDays = 6;
    /// <summary>How much more often somebody writes who knows the colony, or has heard it on the research net (Radio 0.176.0).</summary>
    const float KnownWeight = 3f;

    /// <summary>When the next town writes, in game ticks; 0 before it is settled.</summary>
    static int nextWrites;

    static JointWorkFigures Figures => JointResearch.Figures;

    internal static void Clear() => nextWrites = 0;

    internal static void ExposeData() => Scribe_Values.Look(ref nextWrites, "PhobosJointNextWrites");

    // ---- Offers: asked, and not yet answered ----

    /// <summary>Puts something asked to the player: nothing is done about it, and nobody waits for it, until they say yes.</summary>
    internal static JointAsk Offer(JointAsk ask)
    {
        ask.offered = true;
        ask.until = Find.TickManager.TicksGame + OfferDays * GenDate.TicksPerDay;
        return ask;
    }

    public static bool IsCheck(JointAsk? ask) => ask?.def?.Worker is JointAskCheck;

    /// <summary>Yes: it is done as anything else a town asks for.</summary>
    public static void Accept(JointPartner partner)
    {
        if (partner.ask is not { offered: true } ask) return;
        ask.offered = false;
        RadioMail.Settled(partner);
        RadioMail.Know(partner);
        partner.Heard();
        Messages.Message(JointAsks.WaitText(partner), new GlobalTargetInfo(partner.town!), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.joint-offer", null, "taken")) Seen.Note("radio.joint-offer", null, partner.townName + ": " + (ask.def?.label ?? "?"), "taken");
    }

    /// <summary>No, or no answer at all: nothing is lost by it. Figures that do not agree are let stand.</summary>
    internal static void Decline(JointPartner partner, bool lapsed = false)
    {
        if (partner.ask is not { } ask) return;
        RadioMail.Settled(partner);
        partner.ask = null;
        NamedArgument researcher = partner.researcher.Named("RESEARCHER"), town = partner.townName.Named("TOWN");
        if (IsCheck(ask))
        {
            ask.stood = true;
            // Their next letter says what they think of it.
            partner.met ??= ask;
            Messages.Message("PhobosRadioJoint_Stood".Translate(researcher), MessageTypeDefOf.TaskCompletion, historical: false);
            if (Seen.Wants("radio.joint-stood")) Seen.Note("radio.joint-stood", null, partner.townName);
            return;
        }
        Messages.Message((lapsed ? "PhobosRadioJoint_OfferLapsed" : "PhobosRadioJoint_OfferDeclined").Translate(researcher, town), MessageTypeDefOf.SilentInput, historical: false);
        string how = lapsed ? "lapsed" : "declined";
        if (Seen.Wants("radio.joint-offer", null, how)) Seen.Note("radio.joint-offer", null, partner.townName + ": " + (ask.def?.label ?? "?"), how);
    }

    /// <summary>The letter at the side of the screen that puts an offer to the player; the mail has it as well (Radio 0.184.0).</summary>
    internal static Letter OfferLetter(JointPartner partner, string label, string text)
    {
        var letter = (ChoiceLetter_PhobosJointOffer)LetterMaker.MakeLetter(JointResearchDefOf.PhobosRadio_JointOffer);
        letter.Set(partner, label, text);
        return letter;
    }

    // ---- They write first (DL72) ----

    static int NextIn() => Find.TickManager.TicksGame + (int)(RadioRulesDef.Current.jointWritesDays.RandomInRange * GenDate.TicksPerDay);

    /// <summary>Once a game hour: whether it is time for a town to write.</summary>
    internal static void Look()
    {
        int now = Find.TickManager.TicksGame;
        if (nextWrites <= 0) nextWrites = NextIn();
        if (now < nextWrites) return;
        // With nobody who could write, it is looked at again tomorrow.
        nextWrites = WriteNow() ? NextIn() : now + GenDate.TicksPerDay;
    }

    /// <summary>One town writes now, if any could. A town busy with the colony, or one that would not work with it, does not.</summary>
    internal static bool WriteNow(bool always = false)
    {
        foreach (Map home in Find.Maps.Where(static map => map.IsPlayerHome).InRandomOrder())
        {
            // Nobody asked them to (Radio 0.582.0, RW28): with no room they are looked at again tomorrow.
            if (!always && !MailBudget.Room(home.Parent)) continue;
            // Nobody asks a place that does no research.
            if (JointResearch.BestPerHour(home, null) <= 0f) continue;
            var towns = JointJourneys.Towns(home).Where(town => Idle(town) && JointResearch.TownRefusal(home, town) == null)
                .Select(town => (Town: town, Weight: JointResearch.PartnerOf(town) != null || JointNet.HasHeardUs(town) ? KnownWeight : 1f)).ToList();
            while (towns.Count > 0)
            {
                var one = towns.RandomElementByWeight(each => each.Weight);
                towns.Remove(one);
                if (HowTheyWrite(home, one.Town) is not { } way) continue;
                Write(home, one.Town, way);
                return true;
            }
        }
        return false;
    }

    /// <summary>Whether there is nothing between a town and the colony just now, and the player has not shut the mail to its researcher (Radio 0.184.0).</summary>
    static bool Idle(Settlement town) => !RadioMail.Blocked(town) && JointResearch.PartnerOf(town) is null or { project: null, ask: null, met: null, round: null, lastWord: null };

    /// <summary>A letter is small: data radio or a satellite that serves both brings it at once, and a traveller does from a town that people could walk from.</summary>
    static JointWay? HowTheyWrite(Map home, Settlement town) =>
        !JointJourneys.NoRadio(town) && JointResearch.MailHours(0, 1, home, town) != null ? JointWay.Mail : JointJourneys.ByRoad(home, town) ? JointWay.Road : null;

    static void Write(Map home, Settlement town, JointWay way)
    {
        JointPartner partner = JointResearch.Meet(town, home);
        partner.ask = Offer(JointAsks.New(partner, home, Figures.favourHours * JointResearch.BestPerHour(home, partner.lastAbout), float.MaxValue, first: true));
        string written = JointLetters.WriteFirst(partner, way, home);
        JointResearch.Keep(partner, "PhobosRadioJoint_AboutFirst".Translate().Resolve(), written);
        NamedArgument researcher = partner.researcher.Named("RESEARCHER"), place = partner.townName.Named("TOWN");
        string facts = (way == JointWay.Mail ? "PhobosRadioJoint_FirstMail" : "PhobosRadioJoint_FirstRoad").Translate(researcher, place).Resolve();
        string gives = "PhobosRadioJoint_FirstGives".Translate(researcher, Figures.nextShare.ToString("P0").Named("MORE"), RadioRulesDef.Current.jointFavourGoodwill.Named("GOODWILL")).Resolve();
        RadioMail.Research(partner, home, MailGrade.Priority, "PhobosRadioJoint_FirstLabel".Translate(researcher).Resolve(), written, facts + " " + JointAsks.AsksText(partner) + "\n\n" + gives
            + RadioFavours.LetterNote(partner.faction!, RadioRulesDef.Current.jointFavourGoodwill), null, way, Find.TickManager.TicksAbs, offer: true);
        MailBudget.Wrote(home.Parent);
        RadioLog.Add(RadioLogKind.Diplomacy, facts);
        string variant = way == JointWay.Mail ? "mail" : "road";
        if (Seen.Wants("radio.joint-first", null, variant)) Seen.Note("radio.joint-first", null, partner.researcher + ", " + partner.townName + ": " + (partner.ask.def?.label ?? "?"), variant);
    }

    /// <summary>They have what they wrote for: what it is worth to the colony, in words.</summary>
    internal static string Repaid(JointPartner partner, JointAsk brought)
    {
        partner.sent += Figures.favourTrust;
        partner.bonus = Mathf.Max(partner.bonus, Figures.nextShare);
        if (partner.faction is { } faction && JointJourneys.Shares(faction)) RadioFavours.Thank(faction, RadioRulesDef.Current.jointFavourGoodwill, JointResearchDefOf.PhobosRadio_JointResearch);
        string text = "PhobosRadioJoint_Repaid".Translate(partner.researcher.Named("RESEARCHER"), Figures.nextShare.ToString("P0").Named("MORE")).Resolve();
        if (Seen.Wants("radio.joint-favour")) Seen.Note("radio.joint-favour", null, partner.townName + ": " + (brought.def?.label ?? "?"), null, new[] { new KeyValuePair<string, double>("trust", partner.Trust) });
        if (brought.lesson is not { } lesson) return text;
        partner.taught.Add(lesson.defName);
        if (Seen.Wants("radio.joint-lesson")) Seen.Note("radio.joint-lesson", null, partner.townName + ": " + lesson.label);
        // What the colony has taught them, their own people have learnt.
        return text + JointResearch.Learnt(partner, lesson);
    }

    /// <summary>What the colony could teach a town: something it has finished, in one of the town's own fields, one step beyond what the town's people know.</summary>
    internal static ResearchProjectDef? Lesson(JointPartner partner)
    {
        if (partner.town is not { Faction: { } faction } town) return null;
        TechLevel next = faction.def.techLevel + 1;
        return DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(project => project.techLevel == next && project.baseCost > 0f && project.knowledgeCategory == null && project.IsFinished
            && !partner.taught.Contains(project.defName) && JointFields.GoodAt(town, project)).RandomElementWithFallback();
    }

    // ---- They disagree (DL74) ----

    /// <summary>For testing: every set of notes that could be doubted is.</summary>
    internal static bool AlwaysDoubts;

    /// <summary>Whether the figures in a set of notes do not agree: then that is what their letter asks about, and nothing else. Null when they do.</summary>
    internal static JointAsk? Doubt(JointPartner partner, JointRound round, float points)
    {
        bool last = partner.doubted;
        partner.doubted = false;
        if (partner.project == null || partner.met != null) return null;
        double roll = AlwaysDoubts ? 0 : Rand.ValueSeeded(Gen.HashCombineInt(partner.id * 7919 + partner.rounds, (int)round.sentAt));
        if (!JointWorkRule.Disagrees(partner.rounds, last, JointResearch.Room(partner) - round.worth - partner.held, roll, Figures)) return null;
        partner.doubted = true;
        if (Seen.Wants("radio.joint-doubt")) Seen.Note("radio.joint-doubt", null, partner.researcher + ", " + partner.townName);
        var ask = new JointAsk { def = JointResearchDefOf.PhobosRadio_AskCheck, points = points, need = points };
        Settle(partner, ask, round.project ?? partner.project, round.work, round.skill, round.bench, round.pace);
        return Offer(ask);
    }

    /// <summary>
    /// Whose figures are right (Radio 0.582.0, RW8): the bench work behind the round against what the town's researcher put into it. No coin: the hours, the hands and the bench on each side
    /// (<see cref="FiguresRule"/>). For work from before that was counted, the colony's best researcher at its best bench stands for it.
    /// </summary>
    static void Settle(JointPartner partner, JointAsk ask, ResearchProjectDef? project, float work, float skill, float bench, float pace)
    {
        if (pace <= 0f && partner.HomeMap is { } home)
        {
            pace = JointResearch.BestPerHour(home, project);
            skill = home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)).Select(static pawn => pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0).DefaultIfEmpty(0).Max();
            bench = home.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench).Select(static thing => thing.GetStatValue(StatDefOf.ResearchSpeedFactor)).DefaultIfEmpty(1f).Max();
        }
        int tech = (int)(partner.faction?.def.techLevel ?? TechLevel.Industrial);
        var ours = new BenchCare(skill, bench, FiguresRule.Hours(work, pace));
        var theirs = new BenchCare(
            FiguresRule.TownSkill(tech, partner.faction is { } faction ? FactionDoctors.LevelOf(faction) : 0, partner.town is { } town ? TownPost.SizeLevels(town) : 0, JointFields.GoodAt(partner.town, project)),
            FiguresRule.TownBench(tech), JointWorkRule.PartnerHours(work, project?.Cost ?? 0f, Figures));
        (ask.oursSkill, ask.oursBench, ask.oursHours) = (skill, bench, (float)ours.Hours);
        (ask.theirsSkill, ask.theirsBench, ask.theirsHours) = ((float)theirs.Skill, (float)theirs.Bench, (float)theirs.Hours);
        ask.ours = FiguresRule.OursRight(ours, theirs);
    }

    /// <summary>The work has been run again: one of the two was wrong, and both know more. In words, for the player, with what stood behind each.</summary>
    internal static string Checked(JointPartner partner, JointAsk ask)
    {
        if (ask.theirsHours <= 0f) Settle(partner, ask, partner.lastAbout ?? partner.project, ask.points / Mathf.Max(0.01f, Figures.askPart * Figures.share), 0f, 0f, 0f);
        partner.bonus = Mathf.Max(partner.bonus, Figures.nextShare);
        string variant = ask.ours ? "ours" : "theirs";
        if (Seen.Wants("radio.joint-checked", null, variant))
            Seen.Note("radio.joint-checked", null, partner.townName, variant, new[]
            {
                new KeyValuePair<string, double>("ours", FiguresRule.Sureness(new BenchCare(ask.oursSkill, ask.oursBench, ask.oursHours))),
                new KeyValuePair<string, double>("theirs", FiguresRule.Sureness(new BenchCare(ask.theirsSkill, ask.theirsBench, ask.theirsHours))),
            });
        NamedArgument researcher = partner.researcher.Named("RESEARCHER");
        return (ask.ours ? "PhobosRadioJoint_CheckedOurs" : "PhobosRadioJoint_CheckedTheirs").Translate(researcher, Figures.nextShare.ToString("P0").Named("MORE")).Resolve()
            + "\n\n" + "PhobosRadioJoint_CheckedWhy".Translate(Behind(ask.oursHours, ask.oursSkill, ask.oursBench).Named("OURS"), researcher, Behind(ask.theirsHours, ask.theirsSkill, ask.theirsBench).Named("THEIRS")).Resolve();
    }

    static string Behind(float hours, float skill, float bench) => "PhobosRadioJoint_CheckedWork".Translate(Mathf.Max(GenDate.TicksPerHour, (int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("TIME"),
        Mathf.RoundToInt(skill).Named("SKILL"), bench.ToString("P0").Named("BENCH")).Resolve();

    // ---- They give up waiting (DL73) ----

    static bool Closes => RadioMod.Settings.jointGoingQuiet;

    enum Turn { Theirs, Ours, Nobodys }

    /// <summary>
    /// Whose turn it is. <b>Nobody's</b> while the papers are on their way or with the town, and while the colony has done its part and no way leads there: time does not
    /// count against a broken link. A town with no radio has never had one, and waits for people; so there it counts, and they are patient.
    /// </summary>
    static Turn TurnOf(JointPartner partner)
    {
        if (partner.town is not { } town || partner.faction is not { } faction || partner.HomeMap == null || !JointJourneys.Shares(faction)) return Turn.Nobodys;
        bool reached = !JointJourneys.NoRadio(town);
        if (partner.round is { stage: not JointRoundStage.Home } round)
            return round.stage is JointRoundStage.Away or JointRoundStage.There || reached && round.stage == JointRoundStage.Ready ? Turn.Nobodys : Turn.Ours;
        if (partner.ask is { offered: false, Met: false }) return Turn.Ours;
        if (partner.project == null) return Turn.Theirs;
        return JointResearch.WaitOf(partner) switch
        {
            JointWait.Bench or JointWait.Reading or JointWait.Ask => Turn.Ours,
            JointWait.Ready => reached && JointResearch.SendRefusal(partner) != null ? Turn.Nobodys : Turn.Ours,
            _ => Turn.Theirs,
        };
    }

    /// <summary>Once a game hour, for each town worked with.</summary>
    internal static void Wait(JointPartner partner)
    {
        int now = Find.TickManager.TicksGame;
        Turn turn = TurnOf(partner);
        if (!Closes || turn == Turn.Theirs || partner.heard <= 0)
        {
            partner.Heard();
            return;
        }
        if (turn == Turn.Nobodys)
        {
            partner.heard += JointResearch.LookTicks;
            if (partner.quietAt > 0) partner.quietAt += JointResearch.LookTicks;
            return;
        }
        switch (JointWorkRule.Quiet(Days(now - partner.heard), partner.quietAt > 0 ? Days(now - partner.quietAt) : null, JointJourneys.NoRadio(partner.town), Figures))
        {
            case JointQuiet.Asks: Ask(partner); break;
            case JointQuiet.Closes: Close(partner); break;
        }
    }

    static double Days(int ticks) => ticks / (double)GenDate.TicksPerDay;

    static string LeftText(JointPartner partner) => Mathf.Max(GenDate.TicksPerHour, (int)(JointWorkRule.QuietLeft(partner.quietAt > 0 ? Days(Find.TickManager.TicksGame - partner.quietAt) : 0,
        JointJourneys.NoRadio(partner.town), Figures) * GenDate.TicksPerDay)).ToStringTicksToPeriod();

    /// <summary>What they wait for, whichever it is.</summary>
    static string WaitsFor(JointPartner partner) =>
        partner.ask is { offered: false } && partner.round is null or { stage: JointRoundStage.Home } ? JointAsks.WaitText(partner) : JointResearch.WaitText(partner);

    /// <summary>A small letter by whichever way one gets through now: worth a letter at the side of the screen.</summary>
    static void Post(JointPartner partner, string subject, string written, string facts)
    {
        if (partner is not { HomeMap: { } home, town: { } town }) return;
        RadioMail.Research(partner, home, MailGrade.Priority, subject, written, facts, null, HowTheyWrite(home, town) ?? JointWay.Road, Find.TickManager.TicksAbs);
    }

    static void Ask(JointPartner partner)
    {
        int silent = Find.TickManager.TicksGame - partner.heard;
        partner.quietAt = Find.TickManager.TicksGame;
        string written = JointLetters.WriteQuiet(partner, closed: false, silent);
        JointResearch.Keep(partner, "PhobosRadioJoint_AboutQuiet".Translate().Resolve(), written);
        string facts = "PhobosRadioJoint_QuietAsks".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), silent.ToStringTicksToPeriod().Named("TIME"), LeftText(partner).Named("LEFT"),
            RadioRulesDef.Current.jointQuietGoodwill.Named("GOODWILL")).Resolve();
        Post(partner, "PhobosRadioJoint_QuietAsksLabel".Translate(partner.researcher.Named("RESEARCHER")).Resolve(), written, facts + "\n\n" + WaitsFor(partner));
        RadioLog.Add(RadioLogKind.Diplomacy, facts);
        if (Seen.Wants("radio.joint-quiet", null, "asked")) Seen.Note("radio.joint-quiet", null, partner.researcher + ", " + partner.townName, "asked", new[] { new KeyValuePair<string, double>("days", Days(silent)) });
    }

    /// <summary>The file is closed: the project is the colony's alone again, nothing more is owed, and they think a little less of the colony. No work is lost.</summary>
    static void Close(JointPartner partner)
    {
        int silent = Find.TickManager.TicksGame - partner.heard, goodwill = RadioRulesDef.Current.jointQuietGoodwill;
        string written = JointLetters.WriteQuiet(partner, closed: true, silent);
        JointResearch.CloseFile(partner);
        partner.sent = (float)JointWorkRule.AfterQuiet(partner.sent, Figures);
        partner.bonus = 0f;
        partner.Heard();
        JointResearch.Keep(partner, "PhobosRadioJoint_AboutClosed".Translate().Resolve(), written);
        if (goodwill > 0) partner.faction?.TryAffectGoodwillWith(Faction.OfPlayer, -goodwill, canSendMessage: false, canSendHostilityLetter: false, reason: JointResearchDefOf.PhobosRadio_JointResearch);
        string facts = "PhobosRadioJoint_QuietCloses".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), goodwill.Named("GOODWILL")).Resolve();
        Post(partner, "PhobosRadioJoint_QuietClosesLabel".Translate(partner.researcher.Named("RESEARCHER")).Resolve(), written, facts);
        RadioLog.Add(RadioLogKind.Diplomacy, facts);
        if (Seen.Wants("radio.joint-quiet", null, "closed")) Seen.Note("radio.joint-quiet", null, partner.researcher + ", " + partner.townName, "closed", new[] { new KeyValuePair<string, double>("days", Days(silent)) });
    }

    /// <summary>That they have asked whether anybody is there, and how long they still wait; "" when they have not.</summary>
    public static string QuietText(JointPartner partner) => partner.quietAt <= 0 ? ""
        : "PhobosRadioJoint_QuietWaits".Translate(partner.researcher.Named("RESEARCHER"), LeftText(partner).Named("LEFT")).Resolve();

    /// <summary>What they add on top of their share in the next round, in words; "" for nothing.</summary>
    public static string BonusText(JointPartner partner) => partner.bonus <= 0f ? ""
        : "PhobosRadioJoint_Bonus".Translate(partner.researcher.Named("RESEARCHER"), partner.bonus.ToString("P0").Named("MORE")).Resolve();

    // ---- Testing ----

    /// <summary>For testing: every town that waits for the colony has waited as long as it takes to ask, or to close the file. How many did.</summary>
    internal static int QuietNow()
    {
        int moved = 0;
        foreach (JointPartner partner in JointResearch.Partners.ToList())
        {
            if (!Closes || TurnOf(partner) != Turn.Ours) continue;
            if (partner.quietAt > 0) Close(partner);
            else
            {
                // As if it had been that long; game ticks may not be as many as that yet.
                partner.heard = Mathf.Max(1, Find.TickManager.TicksGame - (int)(Figures.quietWarnDays * GenDate.TicksPerDay));
                Ask(partner);
            }
            moved++;
        }
        return moved;
    }
}

/// <summary>Something a town's researcher has asked, of their own accord or because the figures do not agree (Radio 0.171.0): yes, or no, which costs nothing.</summary>
public class ChoiceLetter_PhobosJointOffer : ChoiceLetter_PhobosOffer
{
    /// <summary>Who asked, and when their ask ends: the two together say it is still the same ask.</summary>
    int partner, until;

    public void Set(JointPartner from, string label, string text)
    {
        partner = from.id;
        until = from.ask?.until ?? 0;
        if (until > 0) EndsAt(until);
        relatedFaction = from.faction;
        if (from.town is { } town) lookTargets = new LookTargets(new GlobalTargetInfo(town));
        Label = label;
        Text = text;
    }

    /// <summary>Whoever asked, while it is still the same thing they ask and it has no answer yet.</summary>
    JointPartner? Open => JointResearch.ById(partner) is { ask: { offered: true } ask } from && ask.until == until ? from : null;

    protected override bool StillOpen => Open != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            JointPartner from = Open!;
            bool check = JointInitiative.IsCheck(from.ask);
            yield return Answer((check ? "PhobosRadioJoint_CheckYes" : "PhobosRadioJoint_OfferYes").Translate(), () => JointInitiative.Accept(from));
            yield return Answer((check ? "PhobosRadioJoint_CheckNo" : "PhobosRadioJoint_OfferNo").Translate(), () => JointAsks.Refuse(from));
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref partner, "PhobosJointOfferFrom");
        Scribe_Values.Look(ref until, "PhobosJointOfferUntil");
        LoadOldEnd("PhobosJointOfferUntil");
    }
}
