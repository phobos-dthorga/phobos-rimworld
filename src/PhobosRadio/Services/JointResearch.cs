using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Where a round of joint research is. Saved by name.</summary>
public enum JointRoundStage
{
    /// <summary>By mail: the papers are on their way, with the town, or on their way back.</summary>
    Away,
    /// <summary>The notes are home and wait to be read in at a bench.</summary>
    Home,
    // By voice and by road, since Radio 0.168.0 (JointJourneys).
    /// <summary>Somebody in the town reads the papers out.</summary>
    ReadingOut,
    /// <summary>The papers are in a case, on their way to the town.</summary>
    Packed,
    /// <summary>The town has the papers and works on them.</summary>
    There,
    /// <summary>The notes wait in the town for somebody to bring them.</summary>
    Ready,
    /// <summary>Somebody in the town reads the notes home.</summary>
    ReadingBack,
    /// <summary>The notes are in a case, on their way home.</summary>
    Returning,
    /// <summary>With a way that keeps it itself and moves it on each hour (Radio 0.583.0; <see cref="JointWayWorker.Hour"/>): none of our three does.</summary>
    Going,
}

/// <summary>One round: the bench work that was sent, and where it is. Saved.</summary>
public sealed class JointRound : IExposable
{
    /// <summary>The piece of mail that carries it.</summary>
    public int mail;
    public float work;
    public JointRoundStage stage;
    /// <summary>What it was about, for its letter.</summary>
    public ResearchProjectDef? project;
    /// <summary>The colonist who did most of it.</summary>
    public string colonist = "";
    /// <summary>The last word on a finished project: no work in it, and no notes come back, only a letter.</summary>
    public bool last;
    /// <summary>What its notes are worth, in points, once they are home.</summary>
    public float worth;
    /// <summary>What the town adds on top, as it was good at the project and taken up with its field when this was sent (Radio 0.161.0).</summary>
    public float extra;
    /// <summary>What they had asked for, when it went with this round (Radio 0.165.0): their letter thanks for it.</summary>
    public JointAsk? brought;
    /// <summary>How it went there, when, and who of the colony's sat with them or brought it (Radio 0.168.0).</summary>
    public JointWayDef? way;
    public JointWayDef Way => way ?? JointKindDefOf.PhobosRadio_RoundByMail;
    public long sentAt;
    public string visitor = "";
    /// <summary>The hours of it read out, or of its notes read home; when the town will have done with it; and the case it is in.</summary>
    public float hours;
    public int readyAt;
    public JointCase? carried;
    /// <summary>What they add to this round besides, because the colony did something for them (Radio 0.171.0).</summary>
    public float bonus;
    /// <summary>The bench work behind it (Radio 0.582.0, RW8): the skill of those who did it, their bench and the points they made in an hour, each averaged over its points; 0 for work done before then.</summary>
    public float skill, bench, pace;

    /// <summary>No papers at all, only what a town had asked for, going by itself (Radio 0.171.0).</summary>
    public bool Own => project == null && !last && work <= 0f;

    /// <summary>Does away with its case, whatever became of what was in it.</summary>
    internal void DropCase()
    {
        JointCase? papers = carried;
        carried = null;
        if (papers is { Destroyed: false, Discarded: false }) papers.Destroy();
    }

    public void ExposeData()
    {
        // A case that is gone cannot be found again when the save is loaded.
        if (Scribe.mode == LoadSaveMode.Saving && carried is { Destroyed: true } or { Discarded: true }) carried = null;
        Scribe_Defs.Look(ref way, "PhobosJointWayKind");
        if (Scribe.mode == LoadSaveMode.LoadingVars && way == null)
        {
            // From before Radio 0.583.0, when it was one of three names. Mail, the usual one, was left out of the save.
            string? old = null;
            Scribe_Values.Look(ref old, "PhobosJointWay");
            way = OldKinds.Way(old);
        }
        Scribe_Values.Look(ref bonus, "PhobosJointRoundBonus");
        Scribe_Values.Look(ref skill, "PhobosJointRoundSkill");
        Scribe_Values.Look(ref bench, "PhobosJointRoundBench");
        Scribe_Values.Look(ref pace, "PhobosJointRoundPace");
        Scribe_Values.Look(ref sentAt, "PhobosJointSentAt");
        Scribe_Values.Look(ref visitor, "PhobosJointVisitor", "");
        Scribe_Values.Look(ref hours, "PhobosJointHours");
        Scribe_Values.Look(ref readyAt, "PhobosJointReadyAt");
        Scribe_References.Look(ref carried, "PhobosJointCarried");
        Scribe_Values.Look(ref mail, "PhobosJointMail");
        Scribe_Values.Look(ref work, "PhobosJointRoundWork");
        Scribe_Values.Look(ref stage, "PhobosJointStage");
        Scribe_Defs.Look(ref project, "PhobosJointRoundProject");
        Scribe_Values.Look(ref colonist, "PhobosJointColonist", "");
        Scribe_Values.Look(ref last, "PhobosJointLast");
        Scribe_Values.Look(ref worth, "PhobosJointWorth");
        Scribe_Values.Look(ref extra, "PhobosJointExtra");
        Scribe_Deep.Look(ref brought, "PhobosJointBrought");
    }
}

/// <summary>A letter from a town's researcher, as it was written. Saved.</summary>
public sealed class JointLetter : IExposable
{
    /// <summary>When it came, in ticks since the year nought.</summary>
    public long at;
    /// <summary>The project it was about, as it was called then.</summary>
    public string about = "";
    public string text = "";
    /// <summary>It came since there has been mail (Radio 0.184.0), which has it as well; one from before is shown there from here.</summary>
    public bool mailed;

    public void ExposeData()
    {
        Scribe_Values.Look(ref mailed, "PhobosJointMailed");
        Scribe_Values.Look(ref at, "PhobosJointAt");
        Scribe_Values.Look(ref about, "PhobosJointAbout", "");
        Scribe_Values.Look(ref text, "PhobosJointText", "");
    }
}

/// <summary>A researcher in another faction's town, and all that the colony has done with them. Saved from the first project on.</summary>
public sealed class JointPartner : IExposable
{
    public int id;
    public Settlement? town;
    public Faction? faction;
    public string townName = "?";
    public string researcher = "?";
    public JointMannerDef? manner;
    /// <summary>The home the papers go from and come back to.</summary>
    public MapParent? home;

    /// <summary>The project under way with them, or null.</summary>
    public ResearchProjectDef? project;
    /// <summary>What they have added to it so far, and its progress when the colony's own work was last counted.</summary>
    public float given, counted;
    /// <summary>Rounds go by themselves as soon as there is work enough.</summary>
    public bool sendsItself = true;
    public JointRound? round;

    /// <summary>Bench work gathered and not yet sent, which outlives a project, and who did it.</summary>
    public float work;
    public Dictionary<string, float> by = new();
    /// <summary>The skill, the bench and the points an hour behind that work, averaged over its points (Radio 0.582.0, RW8): whose figures are right comes from them. 0 before then.</summary>
    public float skill, bench, pace;
    /// <summary>Points of theirs that did not fit in the last project, for the next.</summary>
    public float held;
    /// <summary>What they have asked for and the colony still owes them, or null; what is met and goes with the next papers; and the kind asked for last (Radio 0.165.0).</summary>
    public JointAsk? ask, met;
    public JointAskDef? lastAsk;
    /// <summary>The project whose last word is still to be sent.</summary>
    public ResearchProjectDef? lastWord;
    /// <summary>What the work they were last sent was about: their own problem is worked on at its pace.</summary>
    public ResearchProjectDef? lastAbout;
    /// <summary>Who did most of that work, for a paper's authors (Radio 0.161.0).</summary>
    public string lastColonist = "";

    /// <summary>Projects' worth of bench work sent to them.</summary>
    public float sent;
    public int rounds, finished;
    /// <summary>The field of every project finished together, once for each (Radio 0.165.0): the town's own people are better for it.</summary>
    public List<JointFieldDef> finishedIn = new();
    public List<JointLetter> letters = new();
    /// <summary>Which lines they have used, and how often, so that none comes back before its turn.</summary>
    public Dictionary<int, int> used = new();

    // Since Radio 0.171.0 (JointInitiative).
    /// <summary>What they add to the next round besides, because the colony did something for them.</summary>
    public float bonus;
    /// <summary>The last notes were doubted: the next are not.</summary>
    public bool doubted;
    /// <summary>When the colony last did anything for them, and when they asked whether anybody is there, in game ticks; 0 for never.</summary>
    public int heard, quietAt;
    /// <summary>The projects the colony has taught them, by name.</summary>
    public List<string> taught = new();
    /// <summary>Who of the colony's has helped away from the bench since the last results paper, and with what (Radio 0.586.0, RW27).</summary>
    public List<JointHelp> helped = new();
    /// <summary>They have left a sealed envelope with the colony (Radio 0.588.0, RW43): once is enough.</summary>
    public bool envelope;
    /// <summary>Who of the colony's has been in their town for the work, and so has met them.</summary>
    public List<string> visitors = new();

    /// <summary>A sign of life from the colony: whatever they were waiting for, they wait from now.</summary>
    public void Heard()
    {
        heard = Find.TickManager.TicksGame;
        quietAt = 0;
    }

    public float Trust => (float)JointWorkRule.Trust(sent, JointResearch.Figures);
    /// <summary>The next round waits for what they asked for.</summary>
    public bool Owes => ask is { Holds: true };
    public Map? HomeMap => SatelliteMail.HomeOf(home);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosJointId");
        Scribe_References.Look(ref town, "PhobosJointTown");
        Scribe_References.Look(ref faction, "PhobosJointFaction");
        Scribe_Values.Look(ref townName, "PhobosJointTownName", "?");
        Scribe_Values.Look(ref researcher, "PhobosJointResearcher", "?");
        Scribe_Defs.Look(ref manner, "PhobosJointManner");
        Scribe_References.Look(ref home, "PhobosJointHome");
        Scribe_Defs.Look(ref project, "PhobosJointProject");
        Scribe_Values.Look(ref given, "PhobosJointGiven");
        Scribe_Values.Look(ref counted, "PhobosJointCounted");
        Scribe_Values.Look(ref sendsItself, "PhobosJointSendsItself", true);
        Scribe_Deep.Look(ref round, "PhobosJointRound");
        Scribe_Values.Look(ref work, "PhobosJointWork");
        Scribe_Values.Look(ref skill, "PhobosJointWorkSkill");
        Scribe_Values.Look(ref bench, "PhobosJointWorkBench");
        Scribe_Values.Look(ref pace, "PhobosJointWorkPace");
        Scribe_Collections.Look(ref by, "PhobosJointBy", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref held, "PhobosJointHeld");
        Scribe_Deep.Look(ref ask, "PhobosJointAsk");
        Scribe_Deep.Look(ref met, "PhobosJointMet");
        Scribe_Defs.Look(ref lastAsk, "PhobosJointLastAsk");
        Scribe_Collections.Look(ref finishedIn, "PhobosJointFinishedIn", LookMode.Def);
        if (Scribe.mode == LoadSaveMode.LoadingVars && ask == null)
        {
            // Before Radio 0.165.0 the only ask was bench work, kept as two numbers.
            float asked = 0f, askDone = 0f;
            Scribe_Values.Look(ref asked, "PhobosJointAsked");
            Scribe_Values.Look(ref askDone, "PhobosJointAskDone");
            if (asked > 0f && askDone < asked) ask = JointAsks.Bench(asked, askDone / asked);
        }
        Scribe_Defs.Look(ref lastWord, "PhobosJointLastWord");
        Scribe_Defs.Look(ref lastAbout, "PhobosJointLastAbout");
        Scribe_Values.Look(ref lastColonist, "PhobosJointLastColonist", "");
        Scribe_Values.Look(ref sent, "PhobosJointSent");
        Scribe_Values.Look(ref rounds, "PhobosJointRounds");
        Scribe_Values.Look(ref finished, "PhobosJointFinished");
        Scribe_Collections.Look(ref letters, "PhobosJointLetters", LookMode.Deep);
        Scribe_Collections.Look(ref used, "PhobosJointUsed", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref bonus, "PhobosJointBonus");
        Scribe_Values.Look(ref doubted, "PhobosJointDoubted");
        Scribe_Values.Look(ref heard, "PhobosJointHeard");
        Scribe_Values.Look(ref quietAt, "PhobosJointQuietAt");
        Scribe_Collections.Look(ref taught, "PhobosJointTaught", LookMode.Value);
        taught ??= new List<string>();
        Scribe_Collections.Look(ref helped, "PhobosJointHelped", LookMode.Deep);
        helped ??= new List<JointHelp>();
        Scribe_Values.Look(ref envelope, "PhobosJointEnvelope");
        Scribe_Collections.Look(ref visitors, "PhobosJointVisitors", LookMode.Value);
        visitors ??= new List<string>();
        by ??= new Dictionary<string, float>();
        letters ??= new List<JointLetter>();
        used ??= new Dictionary<int, int>();
        finishedIn ??= new List<JointFieldDef>();
        // A field from a mod that is gone.
        if (Scribe.mode == LoadSaveMode.PostLoadInit) finishedIn.RemoveAll(field => field == null);
    }
}

/// <summary>A project that could be worked on with a town, or why not, with its field and whether the town is good at it.</summary>
public sealed record JointChoice(ResearchProjectDef Project, string? Refusal, JointFieldDef? Field, bool GoodAt);

/// <summary>What a joint project waits for, for the player's words.</summary>
public enum JointWait { Bench, Round, Reading, Ask, TheirPart, Ready, None }

/// <summary>
/// Research done with a friendly town's researcher, by mail (Radio 0.160.0; docs/development/radio-data-links.md, "Joint research with friendly towns", slice
/// J1: DL58 to DL62, DL65 and DL66; the owner's idea of 3 Dec 2026). The colony researches as it always does; what its people did is sent up as working papers,
/// the town works on them, and its notes, read in at a bench, add a share of that work to the project. They ask for a little back (<see cref="JointAsks"/>). Nothing is bought
/// or sold: the gain is always a part of the colony's own work, so there is no price to work round. A town adds more in a field it is good at
/// (<see cref="JointFields"/>), and papers are written through a project's run (<see cref="JointPapers"/>; slice J2, Radio 0.161.0). Where mail is slow, or a town keeps no
/// radio, a round goes by a visitor's voice or in a case by road (<see cref="JointJourneys"/>; slice J4, Radio 0.168.0). A town may write first, disagree, or tire of waiting
/// (<see cref="JointInitiative"/>; slice J5, Radio 0.171.0). Every seventh evening the towns say on the air what they are at (<see cref="JointNet"/>; Radio 0.176.0).
/// <para>Any mod's research is handled by the game's own answers (<see cref="ResearchProjectDef.CanStartNow"/> and
/// <see cref="ResearchProjectDef.CanBeResearchedAt"/>), asked again at every step; points go in by the game's own <see cref="ResearchManager.AddProgress"/> and
/// nothing else.</para>
/// <para>Cost: nothing with no joint project. With one, once a game hour: the research record of each colonist read, and a few sums for each project; a round
/// on its way costs what its mail does.</para>
/// </summary>
public static class JointResearch
{
    public const int LookTicks = GenDate.TicksPerHour;
    /// <summary>The most letters kept from one researcher, the oldest dropped first (an agent default).</summary>
    const int MostLetters = 40;

    static List<JointPartner> partners = new();
    static int nextId = 1;
    /// <summary>What each colonist's research record stood at when it was last read.</summary>
    static Dictionary<string, float> records = new();

    public static IReadOnlyList<JointPartner> Partners => partners;
    public static JointWorkFigures Figures => RadioRulesDef.Current.jointWork;

    public static bool On => RadioMod.Settings.jointResearch;

    public static void Clear()
    {
        partners = new List<JointPartner>();
        records = new Dictionary<string, float>();
        nextId = 1;
        JointResearchers.Clear();
        JointFields.Clear();
        JointPapers.Clear();
        JointInitiative.Clear();
        JointNet.Clear();
        bestInWorld = (-1, TechLevel.Undefined);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref partners, "PhobosJointPartners", LookMode.Deep);
        Scribe_Collections.Look(ref records, "PhobosJointRecords", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref nextId, "PhobosJointNextId", 1);
        JointPapers.ExposeData();
        JointInitiative.ExposeData();
        JointNet.ExposeData();
        partners ??= new List<JointPartner>();
        records ??= new Dictionary<string, float>();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        partners.RemoveAll(partner => partner == null);
        foreach (JointPartner partner in partners)
            // A round whose mail is not in the save has nothing to bring it home: its work goes back with the rest.
            if (partner.round is { stage: JointRoundStage.Away } round && SatelliteMail.Items.All(item => item.id != round.mail)) MailLost(partner, round);
            // One that a mod's own way was carrying, and that mod is gone.
            else if (partner.round is { stage: JointRoundStage.Going } lost && lost.Way.Worker.GetType().Assembly == typeof(JointResearch).Assembly) TakeBack(partner, lost);
    }

    public static JointPartner? PartnerOf(Settlement town) => partners.FirstOrDefault(partner => partner.town == town);

    /// <summary>Whether the mail window offers it. A home with no mail yet may still have a town in reach by road (<see cref="JointJourneys.TownInReach"/>).</summary>
    public static bool Offered => On && SatelliteMail.Offered;

    // ---- Which projects, and with whom ----

    /// <summary>Whether a project is one people research at a bench, and could be begun now, by the game's own answers.</summary>
    public static bool Possible(ResearchProjectDef project) => project.baseCost > 0f && project.knowledgeCategory == null && project.CanStartNow;

    /// <summary>The same for the project in hand, asked at most once a second (Radio 0.580.3): the game's answer walks every colonist on every map, and each
    /// reader looking for a paper asks it for each paper there is.</summary>
    static readonly TickCache<ResearchProjectDef, bool> possibleInHand = new(GenTicks.TicksPerRealSecond, 8);

    /// <summary>The powered bench at a home where a project can be researched, or null.</summary>
    public static Building_ResearchBench? BenchFor(ResearchProjectDef project, Map home)
    {
        foreach (Thing thing in home.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench))
            if (thing is Building_ResearchBench bench && project.CanBeResearchedAt(bench, ignoreResearchBenchPowerStatus: false)) return bench;
        return null;
    }

    /// <summary>Every project that could be begun now, with why it cannot be done with this town: the one in hand first, then what the town is good at, then the cheapest.</summary>
    public static List<JointChoice> Choices(Map home, Settlement town)
    {
        ResearchProjectDef? current = Find.ResearchManager.GetProject();
        return DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(Possible)
            .Select(project => new JointChoice(project, ProjectRefusal(project, home, town), JointFields.Of(project), JointFields.GoodAt(town, project)))
            .OrderBy(choice => choice.Refusal != null).ThenBy(choice => choice.Project != current).ThenBy(choice => !choice.GoodAt).ThenBy(choice => choice.Project.Cost).ToList();
    }

    static string? ProjectRefusal(ResearchProjectDef project, Map home, Settlement town)
    {
        if (town.Faction is { } faction && faction.def.techLevel < project.techLevel && !ElderKnows(project, town) && !Stretches(project, faction))
            return "PhobosRadioJoint_BeyondThem".Translate(town.Label.Named("TOWN")).Resolve();
        if (partners.FirstOrDefault(partner => partner.project == project) is { } with)
            return "PhobosRadioJoint_WithAnother".Translate(with.researcher.Named("RESEARCHER"), with.townName.Named("TOWN")).Resolve();
        return BenchFor(project, home) == null ? "PhobosRadioJoint_NoBench".Translate().Resolve() : null;
    }

    /// <summary>A town with no radio knows its own fields better than its tools would say (Radio 0.168.0, DL70).</summary>
    static bool ElderKnows(ResearchProjectDef project, Settlement town) =>
        JointJourneys.NoRadio(town) && project.techLevel <= RadioRulesDef.Current.jointElderMostTech && JointFields.GoodAt(town, project);

    /// <summary>The highest tech level of any faction with a town in this world, and the game hour it was read in.</summary>
    static (int Hour, TechLevel Best) bestInWorld = (-1, TechLevel.Undefined);

    /// <summary>The highest tech level of any other faction with a town in this world, read once a game hour (one pass over the towns).</summary>
    public static TechLevel BestInWorld
    {
        get
        {
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            if (bestInWorld.Hour == hour) return bestInWorld.Best;
            TechLevel best = TechLevel.Undefined;
            foreach (Settlement each in Find.WorldObjects.Settlements)
                if (each.Faction is { IsPlayer: false } faction && faction.def.techLevel > best) best = faction.def.techLevel;
            bestInWorld = (hour, best);
            return best;
        }
    }

    /// <summary>
    /// Whether a faction's towns stretch to help with a project beyond what they know (Radio 0.382.0; the owner's "cap, but slower", 10 Dec 2026): the project is
    /// above every town in this world, and this faction's are among the best there are. Archotech research, say, which no faction anywhere knows, can then be done
    /// with the most advanced towns there are, whatever mods are loaded, for a smaller share (<see cref="RadioRulesDef.jointBeyondShare"/>).
    /// </summary>
    public static bool Stretches(ResearchProjectDef? project, Faction? faction) =>
        project != null && faction != null && project.techLevel > faction.def.techLevel && faction.def.techLevel >= BestInWorld;

    /// <summary>The part of its usual share a town adds to a project: the rules' smaller part where it stretches, else all of it.</summary>
    public static float StretchOf(Settlement? town, ResearchProjectDef? project) => Stretches(project, town?.Faction) ? RadioRulesDef.Current.jointBeyondShare : 1f;

    /// <summary>What to give the plan as a town's extra so its whole share comes to <paramref name="part"/> of what it would be (the plan takes an extra on top, not a part of the whole).</summary>
    static double PartOfExtra(double trust, double extra, float part) =>
        part >= 1f ? extra : JointWorkRule.Share(trust, Figures, extra) * part - JointWorkRule.Share(trust, Figures);

    /// <summary>Why nothing can be begun with a town now, whatever the project; or null.</summary>
    public static string? TownRefusal(Map home, Settlement town)
    {
        if (town.Destroyed || town.Faction is not { } faction || !JointJourneys.Shares(faction)) return "PhobosRadioMail_WillNotTalk".Translate(town.LabelCap.Named("TOWN")).Resolve();
        int least = RadioRulesDef.Current.jointResearchGoodwillLeast;
        if (faction.PlayerGoodwill < least) return "PhobosRadioJoint_GoodwillLow".Translate(faction.Name.Named("FACTION"), least.Named("LEAST")).Resolve();
        return PartnerOf(town)?.project is { } busy ? "PhobosRadioJoint_Busy".Translate(busy.label.Named("PROJECT")).Resolve() : null;
    }

    public static string? StartRefusal(ResearchProjectDef project, Map home, Settlement town) =>
        !On ? "PhobosRadioJoint_Off".Translate().Resolve() : TownRefusal(home, town) ?? (Possible(project) ? ProjectRefusal(project, home, town) : "PhobosRadioJoint_CannotStart".Translate().Resolve());

    /// <summary>Begins a project with a town's researcher. The colony goes on researching it as it always does.</summary>
    public static void Start(ResearchProjectDef project, Map home, Settlement town)
    {
        if (StartRefusal(project, home, town) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Count();
        JointPartner partner = Meet(town, home);
        partner.Heard();
        partner.project = project;
        partner.given = 0f;
        partner.counted = Find.ResearchManager.GetProgress(project);
        RadioMail.Know(partner);
        string text = "PhobosRadioJoint_Started".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), project.label.Named("PROJECT")).Resolve()
            + JointNet.Begun(partner, project);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, new GlobalTargetInfo(town), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.joint-started")) Seen.Note("radio.joint-started", null, partner.researcher + ", " + partner.townName + ": " + project.label);
        if (JointJourneys.NoRadio(town) && Seen.Wants("radio.joint-elder")) Seen.Note("radio.joint-elder", null, partner.researcher + ", " + partner.townName + ": " + project.label);
    }

    /// <summary>Whoever does the research in a town, kept from now on; what they send comes to this home.</summary>
    internal static JointPartner Meet(Settlement town, Map home)
    {
        JointPartner? partner = PartnerOf(town);
        if (partner == null)
        {
            JointResearcher person = JointResearchers.Of(town);
            partners.Add(partner = new JointPartner { id = nextId++, town = town, faction = town.Faction, researcher = person.Name, manner = person.Manner });
        }
        partner.townName = town.Label;
        partner.home = home.Parent;
        return partner;
    }

    /// <summary>Keeps a letter of theirs, as it was written.</summary>
    internal static void Keep(JointPartner partner, string about, string written)
    {
        partner.letters.Add(new JointLetter { at = Find.TickManager.TicksAbs, about = about, text = written, mailed = true });
        if (partner.letters.Count > MostLetters) partner.letters.RemoveAt(0);
    }

    /// <summary>Whether a project's rounds go by themselves, or wait for the player's word.</summary>
    public static void SetSendsItself(JointPartner partner, bool sends) => partner.sendsItself = sends;

    /// <summary>Lets the project go. Work not sent and points not used wait for the next one with them; what they asked for still stands.</summary>
    public static void LetGo(JointPartner partner)
    {
        if (partner.project is not { } project) return;
        Count();
        partner.project = null;
        KeepNotes(partner);
        Messages.Message("PhobosRadioJoint_LetGo".Translate(project.label.Named("PROJECT"), partner.researcher.Named("RESEARCHER")).Resolve(), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>They have closed the file (Radio 0.171.0): a round that is not with them goes back with the colony's work, and nothing more is asked.</summary>
    internal static void CloseFile(JointPartner partner)
    {
        Count();
        if (partner.round is { stage: not JointRoundStage.Home } round) TakeBack(partner, round);
        partner.project = null;
        partner.ask = null;
        partner.met = null;
        KeepNotes(partner);
    }

    // ---- The colony's own work, counted ----

    /// <summary>
    /// Counts the bench work done since the last time: for each joint project the smaller of what it gained and what the colony's people researched, as their
    /// own records have it (DL61), each hour's research counted for one project only. Where nothing writes those records (another mod's own way of researching),
    /// the project's gain stands.
    /// </summary>
    static void Count()
    {
        var done = new List<(Pawn Who, float Points)>();
        var now = new Dictionary<string, float>();
        float all = 0f, kept = 0f;
        foreach (Pawn pawn in Persons.Once(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists))
        {
            string person = Persons.TextOf(pawn);
            float record = pawn.records?.GetValue(RecordDefOf.ResearchPointsResearched) ?? 0f;
            kept += record;
            now[person] = record;
            if (!records.TryGetValue(person, out float before) || record <= before) continue;
            done.Add((pawn, record - before));
            all += record - before;
        }
        records = now;
        float left = all;
        foreach (JointPartner partner in partners)
        {
            if (partner.project is not { } project) continue;
            float progress = project.IsFinished ? project.Cost : Find.ResearchManager.GetProgress(project);
            float work = (float)JointWorkRule.Measured(progress - partner.counted, kept > 0f ? left : (double?)null);
            partner.counted = progress;
            // Switched off, the marks move on and the work is not kept.
            if (work <= 0f || !On) continue;
            partner.work += work;
            partner.Heard();
            if (all <= 0f) continue;
            left -= work;
            float before = partner.work - work;
            foreach ((Pawn pawn, float points) in done)
            {
                float part = work * points / all;
                partner.by[pawn.LabelShort] = partner.by.GetValueOrDefault(pawn.LabelShort) + part;
                if (BenchOf(pawn) is { } at) Behind(partner, before, pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0, at.GetStatValue(StatDefOf.ResearchSpeedFactor), PointsPerTick(pawn, at, project) * GenDate.TicksPerHour, part);
                before += part;
            }
        }
    }

    /// <summary>Counts how good some bench work was into what is known of the work gathered (Radio 0.582.0, RW8).</summary>
    static void Behind(JointPartner partner, float work, float skill, float bench, float pace, float more)
    {
        partner.skill = (float)FiguresRule.Mean(partner.skill, work, skill, more);
        partner.bench = (float)FiguresRule.Mean(partner.bench, work, bench, more);
        partner.pace = (float)FiguresRule.Mean(partner.pace, work, pace, more);
    }

    /// <summary>The bench somebody does research at now, else the quickest one where they are; null with none.</summary>
    static Building_ResearchBench? BenchOf(Pawn pawn)
    {
        if (pawn.CurJobDef == JobDefOf.Research && pawn.CurJob.targetA.Thing is Building_ResearchBench at) return at;
        Building_ResearchBench? best = null;
        if (pawn.MapHeld is not { } map) return null;
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench))
            if (thing is Building_ResearchBench bench && (best == null || bench.GetStatValue(StatDefOf.ResearchSpeedFactor) > best.GetStatValue(StatDefOf.ResearchSpeedFactor))) best = bench;
        return best;
    }

    // ---- Every game hour ----

    public static void Look()
    {
        if (On)
        {
            JointInitiative.Look();
            JointNet.Look();
            PaperPromises.Look();
        }
        if (partners.Count == 0) return;
        for (int i = partners.Count - 1; i >= 0; i--)
        {
            JointPartner partner = partners[i];
            if (partner.town is { Destroyed: false } town && town.Faction == partner.faction) continue;
            partners.RemoveAt(i);
            Fell(partner);
        }
        if (partners.Any(partner => partner.project != null)) Count();
        if (!On) return;
        foreach (JointPartner partner in partners)
        {
            if (partner.project is { IsFinished: true }) Finished(partner);
            JointAsks.Hour(partner);
            JointJourneys.Hour(partner);
            JointInitiative.Wait(partner);
            if (partner.round != null) continue;
            // A last word that cannot go yet holds nothing else up.
            if (partner.lastWord is { } about && SendWord(partner, about) || ByItself(partner) && SendWord(partner, null)) continue;
            if (partner.sendsItself && partner.project != null && WayNow(partner) is { } way) Send(partner, way);
        }
    }

    static void Fell(JointPartner partner)
    {
        partner.round?.DropCase();
        string text = "PhobosRadioJoint_TownGone".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve() + PaperPromises.Fell(partner) + SealedEnvelopes.Fell(partner);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, MessageTypeDefOf.NegativeEvent, historical: false);
        // Radio 0.588.0 (RW39): whatever waits for a town to fall is looked at now.
        LongAffairs.Look(LongDefOf.PhobosRadio_FactTownFell);
    }

    /// <summary>For testing: a researcher is gone as if their town had fallen, though it stands.</summary>
    internal static void FallNow(int id)
    {
        if (ById(id) is not { } partner) return;
        partners.Remove(partner);
        Fell(partner);
    }

    /// <summary>
    /// A researcher whose town fell has been found, at another (Radio 0.588.0, RW43): all that was between them and the colony goes on from there. Where the colony works with somebody there already,
    /// what they had not finished goes to those two. Whoever the colony writes to there now.
    /// </summary>
    internal static JointPartner Return(JointPartner partner, Settlement town)
    {
        if (PartnerOf(town) is { } there)
        {
            there.held += partner.held;
            return there;
        }
        (partner.town, partner.faction, partner.townName) = (town, town.Faction, town.Label);
        // Somebody else may have taken the project up meanwhile, or the colony finished it alone; and what the colony did meanwhile it did alone.
        if (partner.project is { } project && (project.IsFinished || partners.Any(other => other.project == project))) partner.project = null;
        if (partner.project is { } open) partner.counted = Find.ResearchManager.GetProgress(open);
        partner.Heard();
        partners.Add(partner);
        return partner;
    }

    /// <summary>With nobody left to go on with, what they had not finished goes into their project, as far as it fits (Radio 0.588.0). Which, or null where it can't.</summary>
    internal static ResearchProjectDef? LastWork(JointPartner partner)
    {
        if (partner.project is not { IsFinished: false } project || !Possible(project) || partner.held <= 0f) return null;
        Count();
        Find.ResearchManager.AddProgress(project, Math.Min(partner.held, project.Cost - Find.ResearchManager.GetProgress(project)));
        return project;
    }

    /// <summary>With no project to read them into, notes that are home are kept for the next.</summary>
    static void KeepNotes(JointPartner partner)
    {
        if (partner.project != null || partner.round is not { stage: JointRoundStage.Home } round) return;
        partner.held += round.worth;
        partner.round = null;
    }

    static void Finished(JointPartner partner)
    {
        if (partner.project is not { } project) return;
        // Worked on together only if they added to it, or have its papers now; points left over from another project are no part of this one.
        bool together = partner.given > 0f || partner.round?.project == project;
        partner.project = null;
        KeepNotes(partner);
        string gain = "";
        if (together)
        {
            partner.finished++;
            gain = JointPaybacks.Pay(JointPaybackWhen.Finished, new JointDone(partner, project, partner.HomeMap), " ");
            // A round still with them brings their last word with it; otherwise one is sent for.
            if (partner.round == null) partner.lastWord = project;
        }
        string text = "PhobosRadioJoint_Finished".Translate(project.LabelCap.Named("PROJECT"), partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"),
            partner.given.ToString("N0").Named("POINTS")).Resolve() + gain;
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.joint-finished"))
            Seen.Note("radio.joint-finished", null, project.label + " with " + partner.townName, null, new[] { new KeyValuePair<string, double>("theirShare", partner.given / Math.Max(1f, project.Cost)) });
    }

    // ---- What the town's own people gain (Radio 0.165.0, DL69) ----

    /// <summary>How many levels better a faction's doctor or mechanic is in their skill, for what its towns have finished with the colony.</summary>
    public static int HelperLevels(Faction faction, SkillDef skill)
    {
        int finished = 0;
        foreach (JointPartner partner in partners)
            if (partner.faction == faction)
                foreach (JointFieldDef field in partner.finishedIn)
                    if (field.helperSkill == skill) finished++;
        return JointWorkRule.HelperLevels(finished, Figures);
    }

    /// <summary>The town's people have learnt from a project finished together: what that does for the help they give, in words, or nothing.</summary>
    internal static string Learnt(JointPartner partner, ResearchProjectDef project)
    {
        if (JointFields.Of(project) is not { } field) return "";
        int before = field.helperSkill is { } skill && partner.faction is { } faction ? HelperLevels(faction, skill) : 0;
        partner.finishedIn.Add(field);
        if (field.helperSkill is not { } of || partner.faction is not { } theirs || HelperLevels(theirs, of) is var after && after <= before || !FactionDoctors.On || FactionDoctors.LevelOf(theirs) <= 0) return "";
        if (Seen.Wants("radio.joint-helper", null, field.defName))
            Seen.Note("radio.joint-helper", null, theirs.Name, field.defName, new[] { new KeyValuePair<string, double>("levels", after) });
        return " " + HelperText(theirs, of);
    }

    /// <summary>How good a faction's doctor or mechanic is now, after what was finished together.</summary>
    static string HelperText(Faction faction, SkillDef skill)
    {
        int own = FactionDoctors.LevelOf(faction), counted = FactionDoctors.Counted(faction, own, skill);
        return "PhobosRadioJoint_HelperBetter".Translate(FactionDoctors.RoleOf(skill).Named("ROLE"), faction.Name.Named("FACTION"), skill.label.Named("SKILL"), counted.Named("LEVEL"), (counted - own).Named("MORE")).Resolve();
    }

    /// <summary>The same for everyone of theirs who is better for it, a line each; "" for nobody.</summary>
    public static string HelpersText(Faction? faction)
    {
        if (faction == null || !FactionDoctors.On || FactionDoctors.LevelOf(faction) <= 0) return "";
        var skills = new HashSet<SkillDef>();
        foreach (JointFieldDef field in JointFieldDef.InOrder)
            if (field.helperSkill is { } skill && HelperLevels(faction, skill) > 0) skills.Add(skill);
        return skills.Select(skill => HelperText(faction, skill)).ToLineList();
    }

    // ---- Rounds ----

    internal static float KilobytesOf(float work) => (float)JointWorkRule.Kilobytes(work, Figures);

    /// <summary>What goes up with the next papers because they asked for it, as far as a satellite has room for it.</summary>
    internal static float AttachedTo(JointPartner partner, float work) => Mathf.Clamp(partner.met?.def?.kilobytes ?? 0f, 0f, Mathf.Max(0f, Figures.mostKilobytes - KilobytesOf(work)));

    /// <summary>How long a town works on a round of a project, in hours.</summary>
    internal static float PartnerHours(float work, ResearchProjectDef project) => (float)JointWorkRule.PartnerHours(work, project.Cost, Figures);

    /// <summary>The work the next round would carry: as much as can be read out, as much as a satellite takes, or all there is.</summary>
    public static float NextWork(JointPartner partner, JointWayDef way) => (float)JointWorkRule.RoundWork(partner.work, Figures, way.Worker.MostWork);

    /// <summary>The least work that makes a round of a project. A case by road goes as soon as a round by mail would.</summary>
    public static float LeastWork(ResearchProjectDef project, JointWayDef way) => (float)JointWorkRule.LeastWork(project.Cost, Figures, way.Worker.Small ? way.Worker.MostWork : null);

    /// <summary>How rounds go to a town unless the player says otherwise: by mail, or by voice where they keep no radio.</summary>
    public static JointWayDef UsualWay(Settlement? town)
    {
        foreach (JointWayDef way in JointWayDef.InOrder)
            if (way.Worker.Usual(town)) return way;
        return JointKindDefOf.PhobosRadio_RoundByMail;
    }

    /// <summary>What the town may still add to the project in hand.</summary>
    public static float Room(JointPartner partner) => partner.project is not { } project ? 0f
        : (float)JointWorkRule.Room(project.Cost, Find.ResearchManager.GetProgress(project), partner.given, Figures);

    /// <summary>What a joint project waits for now.</summary>
    public static JointWait WaitOf(JointPartner partner) =>
        partner.round is { stage: not JointRoundStage.Home } ? JointWait.Round
        : partner.round != null ? JointWait.Reading
        : partner.Owes ? JointWait.Ask
        : partner.project == null ? JointWait.None
        : Room(partner) <= 0f ? JointWait.TheirPart
        : partner.work < LeastWork(partner.project, UsualWay(partner.town)) ? JointWait.Bench : JointWait.Ready;

    /// <summary>The way a round would go now if the player left it to itself, or null with none: by mail before anybody is asked to read it out, and never by road, which is for the player to say.</summary>
    public static JointWayDef? WayNow(JointPartner partner)
    {
        foreach (JointWayDef way in JointWayDef.InOrder)
            if (way.byItself && SendRefusal(partner, way) == null) return way;
        return null;
    }

    /// <summary>Why a round cannot go now, by the town's usual way, or null when it can by that or by voice.</summary>
    public static string? SendRefusal(JointPartner partner) => WayNow(partner) != null ? null : SendRefusal(partner, UsualWay(partner.town));

    /// <summary>Why a round cannot go now by one way, or null.</summary>
    public static string? SendRefusal(JointPartner partner, JointWayDef way)
    {
        if (!On) return "PhobosRadioJoint_Off".Translate().Resolve();
        if (WaitOf(partner) is not JointWait.Ready || partner.project is not { } project) return WaitText(partner);
        if (!Possible(project)) return "PhobosRadioJoint_CannotStart".Translate().Resolve();
        if (partner.town is not { Destroyed: false, Faction: { } faction } town || partner.HomeMap is not { } home || !JointJourneys.Shares(faction))
            return "PhobosRadioMail_WillNotTalk".Translate(partner.townName.Named("TOWN")).Resolve();
        return way.Worker.Refusal(partner, project, home, town);
    }

    /// <summary>Sends the work gathered so far by whichever way there is.</summary>
    public static void Send(JointPartner partner) => Send(partner, WayNow(partner) ?? UsualWay(partner.town));

    /// <summary>Sends the work gathered so far, as much as fits in one round: by mail, by a visitor's voice, or packed in a case for the road.</summary>
    public static void Send(JointPartner partner, JointWayDef way)
    {
        Count();
        if (SendRefusal(partner, way) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        ResearchProjectDef project = partner.project!;
        // Papers sent are an answer too: figures nobody has run again are let stand.
        if (partner.ask is { offered: true } && JointInitiative.IsCheck(partner.ask)) JointInitiative.Decline(partner);
        float work = NextWork(partner, way);
        var round = new JointRound { way = way, bonus = partner.bonus, sentAt = Find.TickManager.TicksAbs, work = work, project = project, colonist = MostBy(partner), extra = JointFields.ExtraFor(partner.town, project),
            skill = partner.skill, bench = partner.bench, pace = partner.pace };
        if (!way.Worker.SetOut(partner, round, project, partner.HomeMap!, partner.town!)) return;
        partner.round = round;
        partner.bonus = 0f;
        partner.Heard();
        Enclose(partner, round);
        if (partner.ask != null) partner.ask.rounds++;
        partner.lastColonist = round.colonist;
        partner.work -= work;
        partner.by.Clear();
        partner.rounds++;
        partner.lastAbout = project;
        string text = way.Worker.SentText(partner, round);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, round.carried != null ? round.carried : new LookTargets(new GlobalTargetInfo(partner.town!)), round.carried != null ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.joint-sent"))
            Seen.Note("radio.joint-sent", null, project.label + " to " + partner.townName, null, new[] { new KeyValuePair<string, double>("work", work), new KeyValuePair<string, double>("part", work / Math.Max(1f, project.Cost)) });
        if (round.extra > 0f && Seen.Wants("radio.joint-field"))
            Seen.Note("radio.joint-field", null, project.label + " (" + JointFields.Of(project)?.label + ") to " + partner.townName, null, new[] { new KeyValuePair<string, double>("extra", round.extra) });
    }

    static string MostBy(JointPartner partner) => partner.by.Count == 0 ? "" : partner.by.MaxBy(pair => pair.Value).Key;

    /// <summary>Puts what they had asked for and have not had with the papers. A picture or a log of echoes cannot be read out, and waits for the next papers that go some other way.</summary>
    static void Enclose(JointPartner partner, JointRound round)
    {
        if (partner.met is not { } met || round.Way.readOut && met.def is { needsRadio: true }) return;
        round.brought = met;
        partner.met = null;
    }

    /// <summary>What they asked for is ready, and there are no papers for it to go with (Radio 0.171.0). Figures that were run again wait for the next papers: they are about them.</summary>
    public static bool ByItself(JointPartner partner) =>
        partner is { met: { } met, project: null, round: null, lastWord: null } && !JointInitiative.IsCheck(met) && partner.faction is { } faction && JointJourneys.Shares(faction);

    /// <summary>What can be done with it, in words; "" when nothing waits to go by itself.</summary>
    public static string ByItselfText(JointPartner partner) => !ByItself(partner) ? ""
        : (JointJourneys.NoRadio(partner.town) ? "PhobosRadioJoint_OwnWaitsElder" : "PhobosRadioJoint_OwnWaits").Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve();

    /// <summary>Packs what they asked for in a case, with no papers, for the road.</summary>
    public static void PackByItself(JointPartner partner)
    {
        if (!ByItself(partner) || partner.HomeMap is not { } home) return;
        JointRound round = Word(partner, null);
        round.way = JointKindDefOf.PhobosRadio_RoundByRoad;
        if (!JointJourneys.Pack(partner, round, home)) return;
        partner.round = round;
        Enclose(partner, round);
        Messages.Message("PhobosRadioJoint_OwnPacked".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")), round.carried, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    static JointRound Word(JointPartner partner, ResearchProjectDef? last) =>
        new() { sentAt = Find.TickManager.TicksAbs, project = last, colonist = MostBy(partner) is { Length: > 0 } most ? most : partner.met?.helper ?? "", last = last != null };

    /// <summary>
    /// Asks for a town's last word on a finished project, or with none sends only what they had asked for: by mail, or by somebody who is there. False when there is no
    /// way now. What cannot be read out is no errand for a voice alone.
    /// </summary>
    static bool SendWord(JointPartner partner, ResearchProjectDef? last)
    {
        if (partner.HomeMap is not { } home || partner.town is not { } town) return false;
        JointRound round = Word(partner, last);
        if (!JointJourneys.NoRadio(town)
            && SatelliteMail.SendSized(JointResearchDefOf.PhobosRadio_MailResearch, home, town, KilobytesOf(0f), Figures.partnerLeastHours, AttachedTo(partner, 0f)) is { } item) round.mail = item.id;
        else if ((last != null || partner.met?.def is not { needsRadio: true }) && JointJourneys.SetOutByVoice(partner, round)) round.way = JointKindDefOf.PhobosRadio_RoundByVoice;
        else return false;
        partner.round = round;
        Enclose(partner, round);
        if (last != null) partner.lastWord = null;
        return true;
    }

    static JointPartner? Carrying(SatelliteMailItem item) => partners.FirstOrDefault(partner => partner.round is { stage: JointRoundStage.Away } round && round.mail == item.id);

    /// <summary>A round that will not come back: the bench work is still the colony's, and goes with the next one.</summary>
    internal static void Lost(SatelliteMailItem item)
    {
        if (Carrying(item) is { round: { } round } partner) MailLost(partner, round);
    }

    /// <summary>The mail with a round in it is gone. Papers that went there by road are still there, and so are the notes on them: they go again.</summary>
    static void MailLost(JointPartner partner, JointRound round)
    {
        if (round.Way == JointKindDefOf.PhobosRadio_RoundByMail) TakeBack(partner, round);
        else round.stage = JointRoundStage.Ready;
    }

    internal static void TakeBack(JointPartner partner, JointRound round)
    {
        partner.round = null;
        round.DropCase();
        if (round.pace > 0f) Behind(partner, partner.work, round.skill, round.bench, round.pace, round.work);
        partner.work += round.work;
        partner.met ??= round.brought;
        partner.bonus = Math.Max(partner.bonus, round.bonus);
        if (round.work > 0f)
        {
            partner.rounds--;
            if (partner.ask is { rounds: > 0 }) partner.ask.rounds--;
        }
        if (round.colonist.Length > 0) partner.by[round.colonist] = partner.by.GetValueOrDefault(round.colonist) + round.work;
        if (round.last) partner.lastWord = round.project;
    }

    /// <summary>The mail with a round in it is home.</summary>
    internal static void Answered(SatelliteMailItem item, Map home)
    {
        if (Carrying(item) is not { round: { } round } partner) return;
        // One sent before Radio 0.168.0 knows only from its mail when it went.
        if (round.sentAt == 0) round.sentAt = item.sentAt;
        Answered(partner, round, home, item.satellite, item);
    }

    /// <summary>The notes are home, with a letter and what they ask for.</summary>
    internal static void Answered(JointPartner partner, JointRound round, Map home, WorldObject_PhobosSatellite? satellite, SatelliteMailItem? item = null)
    {
        ResearchProjectDef? about = round.project;
        float cost = Math.Max(1f, about?.Cost ?? 1f);
        // What they add is by how well they knew the colony when they worked on it.
        // A town stretching beyond what it knows gives a smaller part of it (Radio 0.382.0).
        float stretch = StretchOf(partner.town, about);
        round.worth = round.work * (float)JointWorkRule.Share(partner.Trust, Figures, round.extra + round.bonus) * stretch;
        if (stretch < 1f && Seen.Wants("radio.joint-stretch"))
            Seen.Note("radio.joint-stretch", null, partner.townName + ": " + about?.label, null,
                new[] { new KeyValuePair<string, double>("part", stretch), new KeyValuePair<string, double>("worth", round.worth) });
        round.stage = JointRoundStage.Home;
        partner.sent += Math.Min(1f, round.work / cost);
        bool done = about is { IsFinished: true };
        // One thing at a time: while the last is still owed, their letter only speaks of it again.
        bool again = partner.ask != null;
        if (round.worth > 0f && !again)
        {
            float asked = (float)JointWorkRule.Ask(round.worth, Figures);
            partner.ask = JointInitiative.Doubt(partner, round, asked) ?? JointAsks.New(partner, home, asked, round.worth / Mathf.Max(0.01f, BestPerHour(home, about)));
        }
        partner.Heard();
        // What they give back for a project that is done comes with the last word on it: their thanks, and the last paper, which the letter speaks of.
        JointDone? payment = done ? new JointDone(partner, about!, home) : null;
        string paid = payment == null ? "" : JointPaybacks.Pay(JointPaybackWhen.LastWord, payment, "\n\n");
        string written = JointLetters.Write(partner, round, satellite, home, done, payment is { Paper: true }, again);
        Keep(partner, about?.LabelCap ?? "PhobosRadioJoint_AboutOwn".Translate().Resolve(), written);
        NamedArgument researcher = partner.researcher.Named("RESEARCHER"), town = partner.townName.Named("TOWN"), project = (about?.label ?? "?").Named("PROJECT");
        string facts = round.Own ? "PhobosRadioJoint_LetterOwn".Translate(researcher, town).Resolve()
            : round.worth <= 0f ? "PhobosRadioJoint_LetterLast".Translate(researcher, town, project).Resolve()
            : (partner.project != null ? "PhobosRadioJoint_LetterNotes" : "PhobosRadioJoint_LetterHeld").Translate(researcher, town, project, (round.worth + partner.held).ToString("N0").Named("POINTS")).Resolve();
        if (round.worth > 0f && JointAsks.AsksText(partner) is { Length: > 0 } asks) facts += "\n\n" + asks;
        if (round.brought is { first: true } favour) facts += "\n\n" + JointInitiative.Repaid(partner, favour);
        facts += paid;
        // Radio 0.184.0: in the mail. A question they put, and a project that is done, are worth a letter at the side of the screen; notes wait for whoever next looks.
        bool asking = round.worth > 0f && !again && partner.ask is { offered: true };
        RadioMail.Research(partner, home, asking || done ? MailGrade.Priority : MailGrade.Routine, asking ? "PhobosRadioJoint_DoubtLabel".Translate(researcher).Resolve()
            : round.Own ? "PhobosRadioPost_SubjectThanks".Translate().Resolve() : (round.worth > 0f ? "PhobosRadioPost_SubjectNotes" : "PhobosRadioPost_SubjectDone").Translate(project).Resolve(),
            written, facts, item, round.Way, round.sentAt, offer: asking);
        RadioLog.Add(RadioLogKind.Diplomacy, round.Own ? facts : "PhobosRadioJoint_LetterLog".Translate(researcher, town, project).Resolve());
        if (Seen.Wants("radio.joint-letter", null, partner.manner?.defName)) Seen.Note("radio.joint-letter", null, partner.researcher + ", " + partner.townName, partner.manner?.defName);
        if (round.brought?.def is { } thanked && Seen.Wants("radio.joint-thanked", null, thanked.defName)) Seen.Note("radio.joint-thanked", null, partner.researcher + ", " + partner.townName, thanked.defName);
        if (round.worth <= 0f) partner.round = null;
        KeepNotes(partner);
    }

    // ---- At the bench ----

    /// <summary>The notes that wait to be read in at a home, the first of them; null with none.</summary>
    public static JointPartner? Notes(Map home)
    {
        if (!On) return null;
        foreach (JointPartner partner in partners)
            if (partner is { round.stage: JointRoundStage.Home, project: { } project } && partner.HomeMap == home && Possible(project) && !BeingRead(partner, home)) return partner;
        return null;
    }

    static bool BeingRead(JointPartner partner, Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == JointResearchDefOf.PhobosRadio_ReadJointNotes && pawn.CurJob.count == partner.id) return true;
        return false;
    }

    /// <summary>The first town's problem that waits for bench work at a home; null with none.</summary>
    public static JointPartner? Problem(Map home)
    {
        if (!On) return null;
        foreach (JointPartner partner in partners)
            if (AtBench(partner) && partner.HomeMap == home) return partner;
        return null;
    }

    /// <summary>Whether they wait for work at a bench.</summary>
    public static bool AtBench(JointPartner partner) => partner.ask is { Met: false, offered: false } ask && ask.def?.Worker is JointAskBench;

    public static JointPartner? ById(int id) => partners.FirstOrDefault(partner => partner.id == id);

    public static bool CanRead(JointPartner partner, Building_ResearchBench bench) =>
        partner is { round.stage: JointRoundStage.Home, project: { } project } && Possible(project) && project.CanBeResearchedAt(bench, ignoreResearchBenchPowerStatus: false);

    /// <summary>A researcher has read the notes in: the project gains their points, by the game's own call, and what does not fit waits for the next.</summary>
    public static void ReadIn(JointPartner partner, Pawn reader)
    {
        if (partner is not { round: { stage: JointRoundStage.Home } round, project: { } project } || !Possible(project)) return;
        Count();
        partner.Heard();
        float worth = round.worth + partner.held, points = Math.Min(worth, Room(partner));
        partner.round = null;
        partner.held = worth - points;
        partner.given += points;
        Find.ResearchManager.AddProgress(project, points, reader);
        // Theirs is never counted as the colony's own.
        partner.counted = project.IsFinished ? project.Cost : Find.ResearchManager.GetProgress(project);
        if (Seen.Wants("radio.joint-read", reader))
            Seen.Note("radio.joint-read", reader, project.label + ", " + partner.townName, null, new[] { new KeyValuePair<string, double>("points", points), new KeyValuePair<string, double>("work", round.work) });
        if (project.IsFinished)
        {
            Finished(partner);
            return;
        }
        Messages.Message("PhobosRadioJoint_ReadIn".Translate(reader.LabelShort.Named("PAWN"), partner.researcher.Named("RESEARCHER"), project.label.Named("PROJECT"), points.ToString("N0").Named("POINTS")),
            reader, MessageTypeDefOf.PositiveEvent, historical: false);
        if (partner.HomeMap is { } home) JointPapers.AfterNotes(partner, project, reader, home);
    }

    // ---- The start a paper gives ----

    /// <summary>
    /// What a paper's small start would go to now, and how many points it would be: the project in hand, when it is in the paper's field and is not the paper's own. One shared
    /// with a town has room only for what a partner may still add. Null when there is none, and the start waits.
    /// </summary>
    public static (ResearchProjectDef Project, float Points)? StartFor(JointPaper paper, float part)
    {
        if (Find.ResearchManager.GetProject() is not { } project || project.defName == paper.ProjectName || JointFields.Of(project) != paper.Field
            || !possibleInHand.Get(project, Possible)) return null;
        float points = Math.Min(part * project.Cost, project.Cost - Find.ResearchManager.GetProgress(project));
        if (partners.FirstOrDefault(partner => partner.project == project) is { } with) points = Math.Min(points, Room(with));
        return points > 0f ? (project, points) : null;
    }

    /// <summary>Gives a paper's start to the project in hand. Where a town shares that project, the points count as a partner's, never as bench work to send. False when the start waits.</summary>
    internal static bool GiveStart(JointPaper paper, float part, Pawn reader)
    {
        if (StartFor(paper, part) == null) return false;
        Count();
        if (StartFor(paper, part) is not { } start) return false;
        Find.ResearchManager.AddProgress(start.Project, start.Points, reader);
        if (partners.FirstOrDefault(partner => partner.project == start.Project) is { } with)
        {
            with.given += start.Points;
            with.counted = start.Project.IsFinished ? start.Project.Cost : Find.ResearchManager.GetProgress(start.Project);
        }
        Messages.Message("PhobosRadioPapers_StartGiven".Translate(reader.LabelShort.Named("PAWN"), paper.Title.Named("TITLE"), start.Project.label.Named("PROJECT"), start.Points.ToString("0.#").Named("POINTS")),
            reader, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.joint-paper-start", reader))
            Seen.Note("radio.joint-paper-start", reader, paper.Title + ": " + start.Project.label, null, new[] { new KeyValuePair<string, double>("points", start.Points) });
        return true;
    }

    /// <summary>The points a colonist does in a tick at a bench on a project: the game's own sum.</summary>
    public static float PointsPerTick(Pawn pawn, Thing bench, ResearchProjectDef? project) =>
        pawn.GetStatValue(StatDefOf.ResearchSpeed) * bench.GetStatValue(StatDefOf.ResearchSpeedFactor) * ResearchManager.ResearchPointsPerWorkTick
        * Find.Storyteller.difficulty.researchSpeedFactor / Math.Max(0.01f, project?.CostFactor(Faction.OfPlayer.def.techLevel) ?? 1f);

    /// <summary>Bench work on the town's own problem. It gives the colony no points and is never counted as work to send. True once it is done.</summary>
    public static bool WorkOnProblem(JointPartner partner, Pawn pawn, Thing bench, int ticks)
    {
        if (!AtBench(partner)) return true;
        partner.ask!.done += PointsPerTick(pawn, bench, partner.lastAbout) * ticks;
        partner.Heard();
        if (!partner.ask.Met) return false;
        JointThanks.Note(partner, pawn, JointDeed.Bench);
        JointAsks.Met(partner, pawn.LabelShort, pawn);
        return true;
    }

    // ---- What it would gain ----

    /// <summary>The best a colonist at a home does in an hour at its best bench for a project; nought with nobody or no bench.</summary>
    public static float BestPerHour(Map home, ResearchProjectDef? project)
    {
        float best = 0f;
        foreach (Thing thing in home.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench))
        {
            if (thing is not Building_ResearchBench bench || project != null && !project.CanBeResearchedAt(bench, ignoreResearchBenchPowerStatus: false)) continue;
            foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
                if (!pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)) best = Math.Max(best, PointsPerTick(pawn, bench, project));
        }
        return best * GenDate.TicksPerHour;
    }

    /// <summary>How long a project would take alone and with this town, with the home's best researcher at the bench for the rules' hours a day.</summary>
    public static JointWorkPlan? Plan(ResearchProjectDef project, Map home, Settlement town)
    {
        JointPartner? partner = PartnerOf(town);
        float given = partner?.project == project ? partner!.given : 0f;
        // With no mail between the two, it is reckoned with somebody who stays in the town and reads it all out.
        // Radio 0.480.1 (the owner's recording of 15 Dec 2026: a 266 ms freeze opening the window): the plan steps hour by hour and asks how long
        // a round of each size would be away whenever one could set out, again every hour while the answer is "never". Each size's answer is
        // kept for this plan, as nothing it is worked out from changes while the plan is made.
        var mailFor = new Dictionary<double, double?>();
        double? Mail(double work)
        {
            if (mailFor.TryGetValue(work, out double? hours)) return hours;
            return mailFor[work] = MailHours(work, project.Cost, home, town);
        }
        bool mail = !JointJourneys.NoRadio(town) && Mail(LeastWork(project, JointKindDefOf.PhobosRadio_RoundByMail)) != null;
        return JointWorkRule.Plan(project.Cost, Find.ResearchManager.GetProgress(project), given, partner?.Trust ?? 0f, BestPerHour(home, project), RadioRulesDef.Current.jointBenchHoursADay,
            work => mail ? Mail(work) : JointJourneys.VoiceHours(work, project.Cost), Figures,
            PartOfExtra(partner?.Trust ?? 0f, JointFields.ExtraFor(town, project), StretchOf(town, project)), mail ? null : JointKindDefOf.PhobosRadio_RoundByVoice.Worker.MostWork);
    }

    /// <summary>The hours a round by mail would be away; null when neither data radio nor a satellite joins the two.</summary>
    internal static double? MailHours(double work, double cost, Map home, Settlement town) =>
        SatelliteMail.Estimate(JointResearchDefOf.PhobosRadio_MailResearch, home, town, KilobytesOf((float)work), (float)JointWorkRule.PartnerHours(work, cost, Figures)) is { } ticks ? ticks / (double)GenDate.TicksPerHour : null;

    // ---- Words ----

    /// <summary>Work in points as hours of the home's best researcher, in words: "about 3 hours".</summary>
    public static string HoursText(Map? home, ResearchProjectDef? project, float points)
    {
        float hourly = home == null ? 0f : BestPerHour(home, project);
        if (hourly <= 0f) hourly = ResearchManager.ResearchPointsPerWorkTick * GenDate.TicksPerHour;
        int hours = Mathf.Max(1, Mathf.RoundToInt(points / hourly));
        return hours == 1 ? "PhobosRadioJoint_AnHour".Translate().Resolve() : "PhobosRadioJoint_Hours".Translate(hours.Named("HOURS")).Resolve();
    }

    /// <summary>How well they know the colony, in words.</summary>
    public static string TrustText(float trust) => (trust <= 0f ? "PhobosRadioJoint_TrustNone" : trust < 0.34f ? "PhobosRadioJoint_TrustNew" : trust < 1f ? "PhobosRadioJoint_TrustKnown" : "PhobosRadioJoint_TrustFriend")
        .Translate().Resolve();

    /// <summary>The one thing a joint project waits for.</summary>
    public static string WaitText(JointPartner partner)
    {
        NamedArgument researcher = partner.researcher.Named("RESEARCHER");
        switch (WaitOf(partner))
        {
            case JointWait.Round when partner.round!.stage != JointRoundStage.Away: return JointJourneys.WaitText(partner, partner.round);
            case JointWait.Round:
                SatelliteMailItem? item = SatelliteMail.Items.FirstOrDefault(each => each.id == partner.round!.mail);
                return item == null ? "PhobosRadioJoint_WaitRound".Translate(researcher).Resolve() : SatelliteMail.WaitText(item);
            case JointWait.Reading: return "PhobosRadioJoint_WaitReading".Translate(partner.round!.worth.ToString("N0").Named("POINTS")).Resolve();
            case JointWait.Ask: return "PhobosRadioJoint_WaitAsk".Translate(researcher).Resolve();
            case JointWait.TheirPart: return "PhobosRadioJoint_WaitTheirPart".Translate(researcher).Resolve();
            case JointWait.Bench:
                return "PhobosRadioJoint_WaitBench".Translate(partner.work.ToString("N0").Named("DONE"), LeastWork(partner.project!, UsualWay(partner.town)).ToString("N0").Named("LEAST")).Resolve();
            case JointWait.Ready: return "PhobosRadioJoint_WaitReady".Translate().Resolve();
            default: return "PhobosRadioJoint_WaitNone".Translate(researcher).Resolve();
        }
    }

    // ---- Testing ----

    /// <summary>For testing: gives every joint project the bench work a round needs.</summary>
    internal static int GatherNow()
    {
        int gathered = 0;
        foreach (JointPartner partner in partners)
        {
            if (partner.project is not { } project) continue;
            partner.work = Math.Max(partner.work, LeastWork(project, UsualWay(partner.town)));
            gathered++;
        }
        return gathered;
    }
}

/// <summary>A round of joint research by mail: what it brings is <see cref="JointResearch"/>'s.</summary>
public sealed class SatelliteMailJointResearch : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => JointResearch.Answered(item, home);
    public override void Lost(SatelliteMailItem item) => JointResearch.Lost(item);
    public override void Printed(Thing content)
    {
        if (content is JointPaper paper) JointPapers.Printed(paper);
    }
}
