using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A caravan that stands at a town, who in it would sit with the town's researcher, and whether they could talk home.</summary>
public sealed record JointVisit(Caravan Caravan, Pawn? Speaker, CallHome Call)
{
    public bool CanRead => Speaker != null && Call.Voice;
}

/// <summary>
/// Rounds of joint research that go by road or by voice (Radio 0.168.0; docs/development/radio-data-links.md, DL51, DL70 and DL71, slice J4), and the towns they make
/// possible: those that keep no radio, whose elders know other things. <b>By voice</b>, a colonist who stays in the town reads the papers out and the notes home again over
/// their caravan's radio, for as long as it reaches. <b>By road</b>, the papers go in a case (<see cref="JointCase"/>), handed over by a caravan or sent as a gift. The notes come back by
/// whatever there is: a visitor's voice, the town's own mail, or a caravan that takes them. A case that is lost is that data lost; the bench work in it stays the colony's
/// and goes with the next round.
/// <para>Cost: nothing with no such round. With one, once a game hour: a look at who stands in the town (a walk over the caravans) and, while somebody reads, their
/// call home, kept a tenth of a game hour. What a town's pane and a station's button ask is kept an hour.</para>
/// </summary>
public static class JointJourneys
{
    static JointWorkFigures Figures => JointResearch.Figures;

    // ---- Which towns ----

    /// <summary>Whether a faction's towns would work with the colony at all: people, who are not hostile. Whether they keep a radio is another matter.</summary>
    public static bool Shares(Faction faction) =>
        !faction.IsPlayer && !faction.Hidden && !faction.defeated && faction.def.humanlikeFaction && FactionDoctors.StandingOf(faction) != FactionStanding.Hostile;

    /// <summary>Whether a town's faction keeps no radio: its researcher is an elder, and nothing reaches them but people.</summary>
    public static bool NoRadio(Settlement? town) => town?.Faction is { } faction && !SettlementRadios.HasRadio(faction);

    /// <summary>Whether people could walk from a home to a town, not farther off than this, in tiles.</summary>
    public static bool ByRoad(Map home, Settlement town, float mostTiles) => WorldPlaces.SameLayer(home.Tile, town.Tile)
        && Find.WorldGrid.ApproxDistanceInTiles(home.Tile, town.Tile) <= mostTiles && Find.WorldReachability.CanReach(home.Tile, town.Tile);

    internal static bool ByRoad(Map home, Settlement town) => ByRoad(home, town, RadioRulesDef.Current.jointRoadTiles);

    /// <summary>The towns a home could share research with: those its mail reaches, those in reach by road, those somebody of the colony's stands in, and those worked with before.</summary>
    public static List<Settlement> Towns(Map home)
    {
        HashSet<Settlement> found = SatelliteMail.Towns(home).ToHashSet();
        foreach (JointPartner known in JointResearch.Partners)
            if (known.town is { Destroyed: false } there) found.Add(there);
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (!found.Contains(town) && town.Faction is { } faction && Shares(faction) && (ByRoad(home, town) || Visit(town) != null)) found.Add(town);
        return found.ToList();
    }

    static readonly TickCache<int, bool> nearHome = new(GenDate.TicksPerHour, 64), nearTown = new(GenDate.TicksPerHour, 64);

    /// <summary>Whether a home has any town to share research with by road: what a station's own button asks, before there is mail. Kept an hour.</summary>
    public static bool TownInReach(Map home)
    {
        if (!JointResearch.On) return false;
        if (nearHome.TryGet(home.uniqueID, out bool any)) return any;
        any = WorldPlaces.OnSurface(home.Tile) && Find.WorldObjects.Settlements.Any(town => town.Faction is { } faction && Shares(faction) && ByRoad(home, town));
        nearHome.Set(home.uniqueID, any);
        return any;
    }

    /// <summary>Whether research could be shared with a town from anywhere of the colony's, by mail or by road. The road is kept an hour.</summary>
    public static bool Workable(Settlement town)
    {
        if (!JointResearch.On || town.Faction is not { } faction || !Shares(faction)) return false;
        if (SettlementRadios.HasRadio(faction) && (SatelliteMail.BySatellite || Find.Maps.Any(map => map.IsPlayerHome && SatelliteMail.RadioWay(map, town) != null))) return true;
        if (nearTown.TryGet(town.ID, out bool near)) return near;
        near = Find.Maps.Any(map => map.IsPlayerHome && ByRoad(map, town));
        nearTown.Set(town.ID, near);
        return near;
    }

    // ---- Who is there ----

    /// <summary>The caravan of the colony's that stands at a town, one that can read papers out before any other; null with none.</summary>
    public static JointVisit? Visit(Settlement town)
    {
        JointVisit? first = null;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Tile != town.Tile || !caravan.IsPlayerControlled || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) continue;
            var visit = new JointVisit(caravan, Speaker(caravan), AwayCallHome.From(caravan));
            if (visit.CanRead) return visit;
            first ??= visit;
        }
        return first;
    }

    /// <summary>Who would sit with the town's researcher: able to talk, and the one who knows most of research; failing any who can do research, whoever can read aloud.</summary>
    static Pawn? Speaker(Caravan caravan)
    {
        static bool Reads(Pawn pawn) => !pawn.InMentalState && RadioUsers.Talks(pawn);
        return CaravanHands.Best(caravan, SkillDefOf.Intellectual, Reads) ?? CaravanHands.Best(caravan, null, Reads);
    }

    /// <summary>Why nothing can be read out at a town now, or null.</summary>
    static string? VisitRefusal(Settlement town) => Visit(town) is not { } visit ? "PhobosRadioJoint_NobodyThere".Translate(town.Label.Named("TOWN")).Resolve()
        : visit.Speaker == null ? "PhobosRadioJoint_NobodyTalks".Translate().Resolve() : visit.Call.Voice ? null : visit.Call.Line;

    // ---- Setting out ----

    /// <summary>Why a round cannot go by voice now, or null.</summary>
    internal static string? VoiceRefusal(Settlement town) => VisitRefusal(town);

    /// <summary>Begins to read a round out. False when nobody can.</summary>
    internal static bool SetOutByVoice(JointPartner partner, JointRound round)
    {
        if (partner.town is not { } town || Visit(town) is not { CanRead: true, Speaker: { } speaker }) return false;
        round.stage = JointRoundStage.ReadingOut;
        round.visitor = speaker.LabelShort;
        return true;
    }

    /// <summary>Puts a round's papers in a case beside the bench it was done at, else beside a station.</summary>
    internal static bool Pack(JointPartner partner, JointRound round, Map home)
    {
        Thing? beside = round.project == null ? null : JointResearch.BenchFor(round.project, home);
        beside ??= RadioNet.For(home).Stations.FirstOrDefault()?.parent;
        JointCase papers = CaseFor(partner, notes: false);
        if (!GenPlace.TryPlaceThing(papers, beside?.InteractionCell ?? home.Center, home, ThingPlaceMode.Near)) return false;
        round.stage = JointRoundStage.Packed;
        round.carried = papers;
        return true;
    }

    static JointCase CaseFor(JointPartner partner, bool notes)
    {
        var papers = (JointCase)ThingMaker.MakeThing(JointResearchDefOf.PhobosRadio_JointCase);
        (papers.partner, papers.townName, papers.researcher, papers.notes) = (partner.id, partner.townName, partner.researcher, notes);
        return papers;
    }

    // ---- Every game hour ----

    /// <summary>Moves a round on by an hour. Rounds by mail, and notes that are home, are none of its business.</summary>
    internal static void Hour(JointPartner partner)
    {
        if (partner.round is not { } round || partner.town is not { } town) return;
        switch (round.stage)
        {
            case JointRoundStage.Packed or JointRoundStage.Returning:
                if (Gone(round.carried)) Lost(partner, round);
                else if (round.stage == JointRoundStage.Returning && round.carried!.MapHeld is { IsPlayerHome: true } home) Open(partner, round, home);
                return;
            case JointRoundStage.Away or JointRoundStage.Home:
                return;
        }
        if (partner.faction is not { } faction || !Shares(faction))
        {
            JointResearch.TakeBack(partner, round);
            Messages.Message("PhobosRadioJoint_NoLongerShare".Translate(partner.townName.Named("TOWN"), partner.researcher.Named("RESEARCHER")).Resolve(), MessageTypeDefOf.NegativeEvent, historical: false);
            return;
        }
        switch (round.stage)
        {
            case JointRoundStage.ReadingOut:
                if (Read(round, town)) Arrived(partner, round);
                break;
            case JointRoundStage.There:
                if (Find.TickManager.TicksGame >= round.readyAt) NotesReady(partner, round);
                break;
            case JointRoundStage.Ready:
                Bring(partner, round, town);
                break;
            case JointRoundStage.ReadingBack:
                // With nobody left to read, the town's own mail may still bring them.
                if (Visit(town) is not { CanRead: true }) ByMail(partner, round, town);
                else if (partner.HomeMap is { } there && Read(round, town)) ReadHome(partner, round, there);
                break;
        }
    }

    /// <summary>An hour of reading, for as long as somebody there can be heard at home. True when all of it has been read.</summary>
    static bool Read(JointRound round, Settlement town)
    {
        if (Visit(town) is not { CanRead: true, Speaker: { } speaker }) return false;
        round.hours += 1f;
        round.visitor = speaker.LabelShort;
        speaker.skills?.Learn(SkillDefOf.Intellectual, RadioRulesDef.Current.jointVisitorLearning);
        return round.hours >= JointWorkRule.VoiceHours(round.work, Figures);
    }

    static float TownHours(JointRound round) => round.last ? Figures.partnerLeastHours : (float)JointWorkRule.PartnerHours(round.work, Math.Max(1f, round.project?.Cost ?? 1f), Figures);

    /// <summary>The town has the papers, and sets to work.</summary>
    static void Arrived(JointPartner partner, JointRound round)
    {
        round.stage = JointRoundStage.There;
        round.hours = 0f;
        partner.Heard();
        round.readyAt = Find.TickManager.TicksGame + (int)(TownHours(round) * GenDate.TicksPerHour);
        if (round.way == JointWay.Voice && Seen.Wants("radio.joint-voice", null, "out")) Seen.Note("radio.joint-voice", null, partner.townName + ", " + round.visitor, "out", new[] { new KeyValuePair<string, double>("work", round.work) });
    }

    /// <summary>The notes are done: they set out at once where there is a way, and otherwise the player is told that they wait.</summary>
    static void NotesReady(JointPartner partner, JointRound round)
    {
        round.stage = JointRoundStage.Ready;
        if (partner.town is not { } town) return;
        Bring(partner, round, town);
        if (round.stage != JointRoundStage.Ready) return;
        string text = WaitText(partner, round);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Find.LetterStack.ReceiveLetter("PhobosRadioJoint_NotesWaitLabel".Translate(partner.townName.Named("TOWN")), text, LetterDefOf.NeutralEvent, new GlobalTargetInfo(town), partner.faction);
    }

    static bool ByVoice(JointRound round) => round.work <= Figures.voiceMostWork;

    static void Bring(JointPartner partner, JointRound round, Settlement town)
    {
        if (ByVoice(round) && Visit(town) is { CanRead: true, Speaker: { } speaker })
        {
            round.stage = JointRoundStage.ReadingBack;
            round.hours = 0f;
            round.visitor = speaker.LabelShort;
            return;
        }
        ByMail(partner, round, town);
    }

    static void ByMail(JointPartner partner, JointRound round, Settlement town)
    {
        if (NoRadio(town) || partner.HomeMap is not { } home
            || SatelliteMail.SendBack(JointResearchDefOf.PhobosRadio_MailResearch, home, town, (float)JointWorkRule.Kilobytes(round.work, Figures)) is not { } item) return;
        round.stage = JointRoundStage.Away;
        round.mail = item.id;
        Came("mail", partner);
    }

    static void ReadHome(JointPartner partner, JointRound round, Map home)
    {
        if (Seen.Wants("radio.joint-voice", null, "back")) Seen.Note("radio.joint-voice", null, partner.townName + ", " + round.visitor, "back", new[] { new KeyValuePair<string, double>("work", round.work) });
        Came("voice", partner);
        if (partner.town is { } town && Visit(town)?.Speaker is { needs.mood.thoughts.memories: { } memories } speaker)
        {
            memories.TryGainMemory(JointResearchDefOf.PhobosRadio_SatWithResearcher);
            if (Seen.Wants("radio.joint-visitor", speaker)) Seen.Note("radio.joint-visitor", speaker, partner.townName);
        }
        JointResearch.Answered(partner, round, home, null);
    }

    /// <summary>The case is home: somebody opens it, and it is done with.</summary>
    static void Open(JointPartner partner, JointRound round, Map home)
    {
        round.DropCase();
        Came("case", partner);
        JointResearch.Answered(partner, round, home, null);
    }

    static void Came(string how, JointPartner partner)
    {
        if (Seen.Wants("radio.joint-notes", null, how)) Seen.Note("radio.joint-notes", null, partner.townName, how);
    }

    // ---- A case lost ----

    /// <summary>Whether a case is gone: destroyed, left on a map that is no more, or with somebody who was carried off.</summary>
    static bool Gone(JointCase? papers)
    {
        if (papers is null or { Destroyed: true } or { Discarded: true }) return true;
        for (IThingHolder? holder = papers.ParentHolder; holder != null; holder = holder.ParentHolder)
            if (holder is Pawn_InventoryTracker { pawn: { } pawn } && (PawnUtility.IsKidnappedPawn(pawn) || pawn.Faction != null && !pawn.Faction.IsPlayer)) return true;
        return false;
    }

    static void Lost(JointPartner partner, JointRound round)
    {
        bool notes = round.stage == JointRoundStage.Returning;
        JointResearch.TakeBack(partner, round);
        string text = (notes ? "PhobosRadioJoint_NotesLost" : "PhobosRadioJoint_PapersLost").Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, MessageTypeDefOf.NegativeEvent, historical: false);
        if (Seen.Wants("radio.joint-case-lost")) Seen.Note("radio.joint-case-lost", null, partner.townName + (notes ? ", notes" : ", papers"));
    }

    /// <summary>Whether a round can be called off: one by mail cannot.</summary>
    public static bool CanCallOff(JointPartner partner) => partner.round is { stage: not (JointRoundStage.Away or JointRoundStage.Home) };

    /// <summary>Calls a round by road or by voice off: its work goes back with the rest, and a case is unpacked wherever it is.</summary>
    public static void CallOff(JointPartner partner)
    {
        if (!CanCallOff(partner)) return;
        JointResearch.TakeBack(partner, partner.round!);
        Messages.Message("PhobosRadioJoint_CalledOff".Translate(partner.researcher.Named("RESEARCHER")).Resolve(), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    // ---- At the town ----

    /// <summary>The buttons of a caravan that stands at a town.</summary>
    internal static IEnumerable<Gizmo> Gizmos(WorldObject place, Caravan caravan)
    {
        if (!JointResearch.On || place is not Settlement { Faction: { } faction } town || !caravan.IsPlayerControlled || !Shares(faction) || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) yield break;
        foreach (Gizmo samples in JointAsks.Gizmos(town, caravan)) yield return samples;
        JointPartner? partner = JointResearch.PartnerOf(town);
        NamedArgument there = town.Label.Named("TOWN"), researcher = JointResearchers.Of(town).Name.Named("RESEARCHER");
        if ((partner?.HomeMap ?? SatelliteMail.HomeOf(null)) is { } home)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioJoint_Together".Translate(),
                defaultDesc = "PhobosRadioJoint_TogetherDesc".Translate(researcher, there),
                icon = JointResearchDefOf.PhobosRadio_JointPaper.uiIcon,
                action = () => UI.Window_JointResearch.Open(home, town),
            };
        if (partner == null) yield break;
        if (partner.round == null && partner is { sendsItself: false, project: not null })
        {
            var read = new Command_Action
            {
                defaultLabel = "PhobosRadioJoint_ReadOut".Translate(),
                defaultDesc = "PhobosRadioJoint_ReadOutDesc".Translate(researcher, Figures.voicePointsPerHour.ToString("N0").Named("POINTS"), Figures.voiceMostWork.ToString("N0").Named("MOST")),
                icon = UI.RadioTextures.RadioCalls,
                action = () => JointResearch.Send(partner, JointWay.Voice),
            };
            if (JointResearch.SendRefusal(partner, JointWay.Voice) is { } why) read.Disable(why);
            yield return read;
        }
        if (Aboard(caravan, partner) is { } papers)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioJoint_HandOverPapers".Translate(),
                defaultDesc = "PhobosRadioJoint_HandOverPapersDesc".Translate(researcher, there),
                icon = papers.def.uiIcon,
                defaultIconColor = papers.def.uiIconColor,
                action = () => HandOver(partner, Speaker(caravan)?.LabelShort ?? "", caravan, "caravan"),
            };
        if (partner.round is { stage: JointRoundStage.Ready or JointRoundStage.ReadingBack })
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioJoint_TakeNotes".Translate(),
                defaultDesc = "PhobosRadioJoint_TakeNotesDesc".Translate(researcher),
                icon = JointResearchDefOf.PhobosRadio_JointCase.uiIcon,
                defaultIconColor = JointResearchDefOf.PhobosRadio_JointCase.uiIconColor,
                action = () => TakeNotes(partner, caravan),
            };
    }

    /// <summary>The case a town waits for, when a caravan carries it.</summary>
    static JointCase? Aboard(Caravan caravan, JointPartner partner) =>
        partner.round is { stage: JointRoundStage.Packed, carried: { Destroyed: false } papers } && CaravanInventoryUtility.AllInventoryItems(caravan).Contains(papers) ? papers : null;

    static void HandOver(JointPartner partner, string by, LookTargets look, string how)
    {
        if (partner.round is not { stage: JointRoundStage.Packed } round) return;
        round.DropCase();
        round.visitor = by;
        Arrived(partner, round);
        string text = "PhobosRadioJoint_PapersThere".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), ((int)(TownHours(round) * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("TIME")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, look, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.joint-case", null, how)) Seen.Note("radio.joint-case", null, partner.townName, how, new[] { new KeyValuePair<string, double>("work", round.work) });
    }

    static void TakeNotes(JointPartner partner, Caravan caravan)
    {
        if (partner.round is not { stage: JointRoundStage.Ready or JointRoundStage.ReadingBack } round) return;
        JointCase notes = CaseFor(partner, notes: true);
        round.stage = JointRoundStage.Returning;
        round.carried = notes;
        CaravanInventoryUtility.GiveThing(caravan, notes);
        Messages.Message("PhobosRadioJoint_NotesTaken".Translate(partner.researcher.Named("RESEARCHER"), caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>A case among what reaches its town as a gift, by drop pod, by airdrop or by a supply run: it is taken out first, and the rest is the gift.</summary>
    internal static void FromGift(List<ActiveTransporterInfo> pods, Settlement town)
    {
        if (town == null || pods == null || !JointResearch.On || JointResearch.PartnerOf(town) is not { round: { stage: JointRoundStage.Packed, carried: { } papers } } partner) return;
        if (pods.Any(pod => pod.innerContainer.Contains(papers))) HandOver(partner, "", town, "gift");
    }

    // ---- How long each way takes ----

    static readonly TickCache<(int Home, int Town), int> roads = new(GenDate.TicksPerDay, 64);

    /// <summary>The ticks people on foot take from a home to a town; null with no way. Kept a day.</summary>
    static int? RoadTicks(Map home, Settlement town)
    {
        int ticks = roads.Get((home.uniqueID, town.ID), _ => WorldPlaces.SameLayer(home.Tile, town.Tile) && Find.WorldReachability.CanReach(home.Tile, town.Tile)
            ? CaravanArrivalTimeEstimator.EstimatedTicksToArrive(home.Tile, town.Tile, null) : 0);
        return ticks > 0 ? ticks : null;
    }

    /// <summary>The hours a round by voice is away, with somebody in the town all the while.</summary>
    internal static double VoiceHours(double work, double cost) => 2 * JointWorkRule.VoiceHours(work, Figures) + JointWorkRule.PartnerHours(work, cost, Figures);

    /// <summary>Every way a round could go to a town and how long it would be away, the quickest first, in words.</summary>
    public static string WaysText(JointPartner? partner, Map home, Settlement town, ResearchProjectDef project)
    {
        double cost = Math.Max(1f, project.Cost);
        double Work(JointWay way) => Math.Max(JointResearch.LeastWork(project, way), partner == null ? 0f : JointResearch.NextWork(partner, way));
        var ways = new List<(double Hours, string Text)>();
        if (!NoRadio(town) && JointResearch.MailHours(Work(JointWay.Mail), cost, home, town) is { } mail) ways.Add((mail, "PhobosRadioJoint_WayMail".Translate(Period(mail).Named("TIME")).Resolve()));
        double voice = VoiceHours(Work(JointWay.Voice), cost);
        ways.Add((voice, "PhobosRadioJoint_WayVoice".Translate(Period(voice).Named("TIME")).Resolve()));
        if (RoadTicks(home, town) is { } there)
        {
            double road = 2.0 * there / GenDate.TicksPerHour + JointWorkRule.PartnerHours(Work(JointWay.Road), cost, Figures);
            ways.Add((road, "PhobosRadioJoint_WayRoad".Translate(Period(road).Named("TIME")).Resolve()));
        }
        return "PhobosRadioJoint_Ways".Translate(ways.OrderBy(way => way.Hours).Select(way => way.Text).ToCommaList().Named("WAYS")).Resolve();
    }

    static string Period(double hours) => Mathf.Max(GenDate.TicksPerHour, (int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod();

    // ---- Words ----

    /// <summary>What a round by road or by voice waits for.</summary>
    internal static string WaitText(JointPartner partner, JointRound round)
    {
        NamedArgument researcher = partner.researcher.Named("RESEARCHER"), town = partner.townName.Named("TOWN");
        switch (round.stage)
        {
            case JointRoundStage.ReadingOut or JointRoundStage.ReadingBack:
                bool outward = round.stage == JointRoundStage.ReadingOut;
                NamedArgument left = Period(Math.Max(0, JointWorkRule.VoiceHours(round.work, Figures) - round.hours)).Named("TIME");
                if (partner.town == null || VisitRefusal(partner.town) is not { } why)
                    return (outward ? "PhobosRadioJoint_WaitReadingOut" : "PhobosRadioJoint_WaitReadingBack").Translate(round.visitor.Named("VISITOR"), researcher, left).Resolve();
                return (outward ? "PhobosRadioJoint_WaitReadingOutStopped" : "PhobosRadioJoint_WaitReadingBackStopped").Translate(researcher, left, why.Named("WHY")).Resolve();
            case JointRoundStage.Packed: return "PhobosRadioJoint_WaitPacked".Translate(town, researcher, WhereText(round.carried).Named("WHERE")).Resolve();
            case JointRoundStage.There:
                return "PhobosRadioJoint_WaitThere".Translate(researcher, Period(Math.Max(0, round.readyAt - Find.TickManager.TicksGame) / (double)GenDate.TicksPerHour).Named("TIME")).Resolve();
            case JointRoundStage.Ready:
                string text = (ByVoice(round) ? "PhobosRadioJoint_WaitNotesVoice" : "PhobosRadioJoint_WaitNotes").Translate(researcher, town).Resolve();
                return NoRadio(partner.town) ? text : text + " " + "PhobosRadioJoint_WaitNotesMail".Translate().Resolve();
            default: return "PhobosRadioJoint_WaitReturning".Translate(researcher, WhereText(round.carried).Named("WHERE")).Resolve();
        }
    }

    /// <summary>Where a case is, in words.</summary>
    static string WhereText(JointCase? papers)
    {
        if (papers?.MapHeld is { } map) return "PhobosRadioJoint_CaseAt".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve();
        for (IThingHolder? holder = papers?.ParentHolder; holder != null; holder = holder.ParentHolder)
            if (holder is WorldObject carrier) return "PhobosRadioJoint_CaseWith".Translate(carrier.LabelCap.Named("CARRIER")).Resolve();
        return "PhobosRadioJoint_CaseOnWay".Translate().Resolve();
    }

    /// <summary>What a case is for, under its name.</summary>
    internal static string CaseText(JointCase papers) => JointResearch.ById(papers.partner) is not { round: { } round } || round.carried != papers ? "PhobosRadioJoint_CaseOld".Translate().Resolve()
        : (papers.notes ? "PhobosRadioJoint_CaseNotesFor" : "PhobosRadioJoint_CasePapersFor").Translate(papers.researcher.Named("RESEARCHER"), papers.townName.Named("TOWN")).Resolve();

    // ---- Testing ----

    /// <summary>For testing: finishes what every round by road or by voice is doing now. How many there are.</summary>
    internal static int StepNow()
    {
        int moved = 0;
        foreach (JointPartner partner in JointResearch.Partners.ToList())
        {
            if (!CanCallOff(partner) || partner.round is not { } round || partner.town is not { } town) continue;
            moved++;
            switch (round.stage)
            {
                case JointRoundStage.ReadingOut: Arrived(partner, round); break;
                case JointRoundStage.Packed: HandOver(partner, "", town, "testing"); break;
                case JointRoundStage.There: NotesReady(partner, round); break;
                case var _ when partner.HomeMap is { } home: Open(partner, round, home); break;
            }
        }
        return moved;
    }
}
