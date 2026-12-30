using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

// Neighbours ask for yours (Radio 0.32.0; docs/development/radio-friends-school-medevac.md, the owner's card of 27 Nov 2026: "Goodwill, now
// and then"). A faction that is not hostile, with a settlement the colony's stations reach, asks by radio for the colony's best doctor or
// mechanic for an hour. Yes earns goodwill when the hour is done; no costs nothing. Since Radio 0.614.0 the storyteller picks when
// (IncidentWorker_PhobosNeighbourAsks; docs/development/world/storyteller-timers.md, ST13).

/// <summary>
/// Neighbours' calls: when one is asked, who is asked for, and the hour at the radio.
/// <para>Cost: a comparison a game hour; a reach search (kept a while) and a look over a colony's colonists only when a storyteller asks.</para>
/// </summary>
public static class RadioNeighbours
{
    private static Dictionary<Pawn, Faction> callFaction = new();
    private static Dictionary<Pawn, SkillDef> callSkill = new();
    /// <summary>Radio 0.121.0 (RN25): for a call that passes traffic on, the faction it goes to.</summary>
    private static Dictionary<Pawn, Faction> relayTo = new();
    private static List<Pawn>? factionKeys, skillKeys, relayKeys;
    private static List<Faction>? factionValues, relayValues;
    private static List<SkillDef>? skillValues;
    /// <summary>When a neighbour whose call nobody heard tries once more (Radio 0.73.0, RN4), or -1. Not saved [A]: a load forgets it.</summary>
    private static int retryAt = -1;
    private static bool retrying;

    /// <summary>Whether the player allows neighbours' calls (a setting, on by default).</summary>
    public static bool On => RadioMod.Settings.neighbourCalls;

    public static void Clear()
    {
        callFaction = new Dictionary<Pawn, Faction>();
        callSkill = new Dictionary<Pawn, SkillDef>();
        relayTo = new Dictionary<Pawn, Faction>();
        retryAt = -1;
        retrying = false;
    }

    /// <summary>Saved: the calls accepted and not yet done, so a load mid-call still earns the goodwill.</summary>
    public static void ExposeData()
    {
        Scribe_Collections.Look(ref callFaction, "PhobosRadioNeighbourFaction", LookMode.Reference, LookMode.Reference, ref factionKeys, ref factionValues);
        Scribe_Collections.Look(ref callSkill, "PhobosRadioNeighbourSkill", LookMode.Reference, LookMode.Def, ref skillKeys, ref skillValues);
        Scribe_Collections.Look(ref relayTo, "PhobosRadioNeighbourRelayTo", LookMode.Reference, LookMode.Reference, ref relayKeys, ref relayValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            callFaction ??= new Dictionary<Pawn, Faction>();
            callSkill ??= new Dictionary<Pawn, SkillDef>();
            relayTo ??= new Dictionary<Pawn, Faction>();
            callFaction.RemoveAll(pair => pair.Key == null || pair.Value == null);
            callSkill.RemoveAll(pair => pair.Key == null || pair.Value == null || !callFaction.ContainsKey(pair.Key));
            relayTo.RemoveAll(pair => pair.Key == null || pair.Value == null || !callFaction.ContainsKey(pair.Key));
        }
    }

    /// <summary>The call a colonist has accepted and is on, or null.</summary>
    public static (Faction faction, SkillDef skill)? CallOf(Pawn colonist) =>
        callFaction.TryGetValue(colonist, out var faction) && callSkill.TryGetValue(colonist, out var skill) ? (faction, skill) : null;

    /// <summary>Once a game hour: calls nobody is on any more end, and a neighbour whose call nobody heard tries once more.</summary>
    public static void Hourly()
    {
        LetGoLost();
        // Radio 0.73.0 (RN4): a neighbour whose call nobody heard tries once more, the rules' hours later: the same call the storyteller picked.
        if (!On || retryAt < 0 || Find.TickManager.TicksGame < retryAt) return;
        retryAt = -1;
        retrying = true;
        try { TryAsk(forced: false); }
        finally { retrying = false; }
    }

    /// <summary>
    /// Ends the calls nobody is on any more (Radio 0.159.0): a colonist called away on the walk to the desk before this version stayed on the call
    /// for ever, in saves too. Cost: the accepted calls, at most a few, once a game hour.
    /// </summary>
    private static void LetGoLost()
    {
        if (callFaction.Count == 0) return;
        foreach (Pawn colonist in callFaction.Keys.ToList())
            if (colonist.CurJobDef != RadioNeighbourDefOf.PhobosRadio_NeighbourCallJob && RadioCallsOnTheGo.Of(colonist) is not NeighbourCallOnTheGo)
                Ended(colonist, done: false);
    }

    /// <summary>
    /// A neighbour asks now, if one can: a colony with a station that reaches a settlement of a faction that would talk, and a colonist there
    /// good enough at Medicine or Construction, free and able to take a call. False when nobody could be asked.
    /// </summary>
    public static bool TryAsk(bool forced)
    {
        foreach (Map map in Find.Maps.Where(WorldPlaces.PlayersPlace).InRandomOrder())
            if (Caller(map) is { } link && Ask(map, link, forced) is { } heard) return heard;
        if (forced) Messages.Message("PhobosRadioNeighbour_NoneToAsk".Translate().Resolve(), MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    /// <summary>The line to the neighbour who would call this place now: null with no station here, or nobody in reach who would talk.</summary>
    private static FactionDoctorLink? Caller(Map map) =>
        RadioNet.For(map).Stations.Count == 0 ? null : FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map));

    /// <summary>Whether a neighbour could ask this home for somebody now (Radio 0.614.0): what a storyteller's pick needs. Whether anybody hears the
    /// call is not asked: one nobody hears is missed, as any call is.</summary>
    internal static bool CouldAsk(Map map) => Caller(map) is { } link && WhoFor(map, link.Faction, out _).Colonist != null;

    /// <summary>A neighbour asks this home now. False when none could; true when one called, heard or missed.</summary>
    internal static bool AskHome(Map map) => Caller(map) is { } link && Ask(map, link, forced: false) != null;

    /// <summary>Who this faction would ask a place for, and for which skill: its best at Medicine or Construction who is free and able to take a call;
    /// a builder first while a town of theirs is <paramref name="silent"/> (Radio 0.208.0, LR4). No colonist when nobody is good enough.</summary>
    private static (Pawn? Colonist, SkillDef? Skill) WhoFor(Map map, Faction faction, out Settlement? silent)
    {
        var rules = RadioRulesDef.Current;
        Pawn? best = null;
        SkillDef? bestSkill = null;
        int bestLevel = rules.neighbourMinSkill - 1;
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
        {
            if (!Free(colonist)) continue;
            foreach (SkillDef skill in new[] { SkillDefOf.Medicine, SkillDefOf.Construction })
            {
                if (colonist.skills?.GetSkill(skill) is not { TotallyDisabled: false } record || record.Level <= bestLevel) continue;
                best = colonist;
                bestSkill = skill;
                bestLevel = record.Level;
            }
        }
        silent = TownHappenings.Broken(faction, map.Tile);
        return silent != null && BestFree(map, SkillDefOf.Construction, rules.neighbourMinSkill) is { } builder ? (builder, SkillDefOf.Construction) : (best, bestSkill);
    }

    /// <summary>
    /// This faction asks over this line (Radio 0.138.0: a far one too, <see cref="RadioFarCalls"/>): null with no colonist here good enough, free and
    /// able, false when nobody heard the call, true when it was asked or answered by order.
    /// </summary>
    public static bool? Ask(Map map, FactionDoctorLink link, bool forced)
    {
        var rules = RadioRulesDef.Current;
        (Pawn? best, SkillDef? bestSkill) = WhoFor(map, link.Faction, out Settlement? silent);
        if (best == null || bestSkill == null) return null;
        // Radio 0.73.0 (RN4, RN4b): the call is heard only if someone listens; one nobody hears is missed, and tried once more later.
        if (RadioWatch.Hear(map, link.Faction.Name, "PhobosRadioWatch_WhatNeighbour".Translate().Resolve(), "neighbour") is not { } listener)
        {
            if (!retrying) retryAt = Find.TickManager.TicksGame + UnityEngine.Mathf.RoundToInt(RadioRulesDef.Current.watchRetryHours * GenDate.TicksPerHour);
            if (forced) Messages.Message("PhobosRadioWatch_NobodyHeard".Translate(link.Faction.Name.Named("CALLER")).Resolve(), MessageTypeDefOf.RejectInput,
                historical: false);
            return false;
        }
        // Radio 0.73.0 (RN5): the standing order to answer neighbours sends the colonist at once, as the letter's yes would.
        if (RadioStandingOrders.AnswersNeighbours(map) && Free(best) && FactionDoctors.Talks(link.Faction))
        {
            Accept(link.Faction, link.Settlement, best, bestSkill);
            if (CallOf(best) != null) RadioStandingOrders.AnsweredNeighbour(listener, best, link.Faction);
            return true;
        }
        var letter = (ChoiceLetter_PhobosNeighbourCall)LetterMaker.MakeLetter(RadioNeighbourDefOf.PhobosRadio_NeighbourCall);
        letter.Set(link.Faction, link.Settlement, best, bestSkill, Find.TickManager.TicksGame + rules.neighbourExpiryTicks);
        if (silent != null && bestSkill == SkillDefOf.Construction) letter.Text += "\n\n" + TownHappenings.AskedAbout(silent);
        Find.LetterStack.ReceiveLetter(letter);
        return true;
    }

    /// <summary>Whether this colonist is on a neighbour's call now.</summary>
    public static bool OnCall(Pawn colonist) => callFaction.ContainsKey(colonist);

    /// <summary>
    /// Whether a colonist can take a neighbour's call now: free to take a call, on a hand-held through the one gate (in bed too), or with a
    /// desk to walk to, never from bed (the owner's rule, 1 Dec 2026).
    /// </summary>
    public static bool Free(Pawn colonist)
    {
        if (!RadioUsers.FreeForCall(colonist)) return false;
        if (colonist.Spawned && RadioRoutes.OnTheGo(colonist, RadioCallNeeds.Local, out _) == null) return true;
        return RadioUsers.FreeForCall(colonist, toDesk: true) && colonist.Map != null && RadioAdvice.NearestDesk(colonist, RadioNet.For(colonist.Map)) != null;
    }

    /// <summary>
    /// The colonist on this map best at the skill, at this level or more, who is free to take a call now, or null. <paramref name="calling"/> counts
    /// as free: they are on the radio with them already.
    /// </summary>
    public static Pawn? BestFree(Map map, SkillDef skill, int minLevel, Pawn? calling = null)
    {
        Pawn? best = null;
        int bestLevel = minLevel - 1;
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
        {
            if (colonist.skills?.GetSkill(skill) is not { TotallyDisabled: false } record || record.Level <= bestLevel) continue;
            if (colonist != calling && !Free(colonist)) continue;
            best = colonist;
            bestLevel = record.Level;
        }
        return best;
    }

    /// <summary>
    /// Who would take a call that asked for <paramref name="asked"/>, now (Radio 0.166.0, the owner's yes of 3 Dec 2026): them if they are free, else
    /// the best of those at that home who is; or null.
    /// </summary>
    public static Pawn? WhoAnswers(Pawn? asked, Map? home, SkillDef skill, int minLevel)
    {
        if (asked is { Spawned: true } && Free(asked)) return asked;
        return (home ?? asked?.MapHeld) is { } map && Find.Maps.Contains(map) ? BestFree(map, skill, minLevel) : null;
    }

    /// <summary>
    /// The player said yes: the colonist goes to the radio for the rules' hour. From the letter. Since Radio 0.121.0 (RN25) a call may pass
    /// traffic on to <paramref name="passTo"/>, a second faction: half an hour by the rules, and goodwill with both when done.
    /// </summary>
    public static void Accept(Faction faction, Settlement? settlement, Pawn colonist, SkillDef skill, Faction? passTo = null)
    {
        if (!colonist.Spawned || !Free(colonist) || !FactionDoctors.Talks(faction) || (passTo != null && !FactionDoctors.Talks(passTo)))
        {
            Messages.Message("PhobosRadioNeighbour_CannotNow".Translate(colonist.LabelShort.Named("COLONIST")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // Radio 0.135.0 (OG2): on a hand-held in touch, the call runs beside whatever the colonist is doing.
        bool onTheGo = RadioRoutes.OnTheGo(colonist, RadioCallNeeds.Local, out Thing? carrier) == null;
        Thing? desk = onTheGo ? null : RadioAdvice.NearestDesk(colonist, RadioNet.For(colonist.Map));
        callFaction[colonist] = faction;
        callSkill[colonist] = skill;
        if (passTo != null) relayTo[colonist] = passTo;
        // Radio 0.68.0: a call from a ham shack goes a little faster.
        int ticks = passTo != null ? RadioRulesDef.Current.regionalCallTicks : RadioRulesDef.Current.neighbourCallTicks;
        // Radio 0.177.0: longer over a weak line, as things are said again.
        Map here = colonist.Map;
        FactionDoctorLink? reached = settlement == null ? null : FactionDoctors.ReachToTalk(here, here.Tile, () => FactionDoctors.CallEnds(here), faction);
        if (reached?.Settlement != settlement) reached = null;
        ticks = (int)(ticks * SpeechLines.TimesOver(reached) / HamShack.Factor(desk ?? colonist));
        if (onTheGo) RadioCallsOnTheGo.Start(new NeighbourCallOnTheGo(), colonist, carrier, ticks);
        else
        {
            Job job = JobMaker.MakeJob(RadioNeighbourDefOf.PhobosRadio_NeighbourCallJob, desk == null ? LocalTargetInfo.Invalid : desk);
            job.count = ticks;
            colonist.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: true);
        }
        // Radio 0.38.0: a call with a settlement earns its QSL card, the first time.
        // Radio 0.62.0: the link the stations hold to that faction, kept a while by the search, gives the card its band and mode.
        // Radio 0.94.0: and the log entry its contact's details, for the Log tab's logbook columns.
        FactionDoctorLink? link = settlement == null ? null : reached ?? new FactionDoctorLink(faction, settlement, RadioRulesDef.Current.workableDb);
        string accepted = passTo != null
            ? "PhobosRadioRegional_Accepted".Translate(colonist.LabelShort.Named("COLONIST"), faction.Name.Named("FROM"), passTo.Name.Named("TO")).Resolve()
            : "PhobosRadioLog_NeighbourAccepted".Translate(colonist.LabelShort.Named("COLONIST"), faction.Name.Named("FACTION")).Resolve();
        RadioLog.Add(RadioLogKind.Neighbour, accepted, link == null ? default : RadioQsl.ContactOf(link));
        if (link != null) RadioQsl.Worked(link, colonist, colonist.Map.Tile, QslContact.Neighbour);
        if (link != null) RadioCallSetup.Answer(colonist, link, ticks);
    }

    /// <summary>A tick of the call: the colonist gains a little of the skill and of Social (the rules' rates).</summary>
    public static void Talking(Pawn colonist, int delta)
    {
        if (CallOf(colonist) is not { } call) return;
        var rules = RadioRulesDef.Current;
        colonist.skills?.Learn(call.skill, rules.neighbourSkillXpPerTick * delta);
        colonist.skills?.Learn(SkillDefOf.Social, rules.adviceTeachSocialPerTick * delta);
    }

    /// <summary>The call has ended: done in full, the faction's goodwill rises; cut short, nothing.</summary>
    public static void Ended(Pawn colonist, bool done)
    {
        if (CallOf(colonist) is not { } call) return;
        RadioOnAir.Release(colonist);
        callFaction.Remove(colonist);
        callSkill.Remove(colonist);
        // Radio 0.121.0 (RN25): traffic passed on earns with both factions instead.
        if (relayTo.TryGetValue(colonist, out Faction? to))
        {
            relayTo.Remove(colonist);
            if (done) RadioRegionalNet.Done(colonist, call.faction, to);
            return;
        }
        bool earned = done && FactionDoctors.Talks(call.faction);
        int goodwill = RadioRulesDef.Current.neighbourGoodwill;
        // Radio 0.159.0: an hour given to a town that asked for someone to come counts towards that request.
        RadioRunners.TalkEnded(colonist, earned ? goodwill : 0);
        if (!earned) return;
        RadioFavours.Thank(call.faction, goodwill, RadioNeighbourDefOf.PhobosRadio_HelpedByRadio);
        RadioLog.Add(RadioLogKind.Neighbour, "PhobosRadioLog_NeighbourDone".Translate(colonist.LabelShort.Named("COLONIST"), call.faction.Name.Named("FACTION"),
            goodwill.Named("GOODWILL")).Resolve());
        // Radio 0.208.0 (LR4): an hour's talk of building puts a silent town of theirs right.
        if (call.skill == SkillDefOf.Construction) TownHappenings.TalkedThrough(call.faction, colonist);
        string variant = call.skill == SkillDefOf.Medicine ? "medicine" : "repairs";
        if (Seen.Wants("radio.neighbour-call", colonist, variant)) Seen.Note("radio.neighbour-call", colonist, call.faction.Name, variant);
    }
}

/// <summary>A neighbour's request for a colonist on the radio (Radio 0.32.0): yes or no, gone after the rules' hours.</summary>
public class ChoiceLetter_PhobosNeighbourCall : ChoiceLetter_PhobosOffer
{
    private Faction? faction;
    private Settlement? settlement;
    private Pawn? colonist;
    /// <summary>The home that was called (Radio 0.166.0): someone else there may take the call if the one asked for is busy.</summary>
    private Map? home;
    private SkillDef? skill;
    /// <summary>Radio 0.121.0 (RN25): the faction traffic is passed on to, for a call from the regional net; null for a neighbour's own call.</summary>
    private Faction? passTo;

    public void Set(Faction asking, Settlement from, Pawn asked, SkillDef forSkill, int expires)
    {
        faction = asking;
        settlement = from;
        colonist = asked;
        home = asked.MapHeld;
        skill = forSkill;
        EndsAt(expires);
        relatedFaction = asking;
        lookTargets = new LookTargets(asked);
        radioMode = true;
        string role = (forSkill == SkillDefOf.Medicine ? "PhobosRadioAdvice_RoleDoctor" : "PhobosRadioAdvice_RoleMechanic").Translate().Resolve();
        Label = "PhobosRadioNeighbour_Label".Translate(asking.Name.Named("FACTION"));
        Text = "PhobosRadioNeighbour_Text".Translate(asking.Name.Named("FACTION"), from.LabelCap.Named("SETTLEMENT"), asked.LabelShort.Named("COLONIST"),
            role.Named("ROLE"), forSkill.label.Named("SKILL"), RadioRulesDef.Current.neighbourGoodwill.Named("GOODWILL")).Resolve()
            + RadioFavours.LetterNote(asking, RadioRulesDef.Current.neighbourGoodwill);
    }

    /// <summary>
    /// A neighbour asks us to pass traffic on to another who cannot hear them (Radio 0.121.0, RN25): the colonist best at Social, for the rules'
    /// half hour, for goodwill with both.
    /// </summary>
    public void SetRelay(Faction asking, Settlement from, Pawn asked, Faction to, Settlement toSettlement, string what, int expires)
    {
        faction = asking;
        settlement = from;
        colonist = asked;
        home = asked.MapHeld;
        skill = SkillDefOf.Social;
        passTo = to;
        EndsAt(expires);
        relatedFaction = asking;
        lookTargets = new LookTargets(asked);
        radioMode = true;
        Label = "PhobosRadioRegional_Label".Translate(asking.Name.Named("FROM"), to.Name.Named("TO"));
        Text = "PhobosRadioRegional_Text".Translate(asking.Name.Named("FROM"), from.LabelCap.Named("SETTLEMENT"), to.Name.Named("TO"),
            toSettlement.LabelCap.Named("TOSETTLEMENT"), what.Named("WHAT"), asked.LabelShort.Named("COLONIST"),
            RadioRulesDef.Current.regionalGoodwill.Named("GOODWILL")).Resolve();
    }

    protected override bool StillOpen => faction != null && skill != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            // Radio 0.166.0: who takes it is settled as the letter is read, not as it came: whoever is free then.
            Pawn? who = RadioNeighbours.WhoAnswers(colonist, home, skill!, passTo != null ? 0 : RadioRulesDef.Current.neighbourMinSkill);
            if (who == null)
                yield return Answer("PhobosRadioNeighbour_YesNobody".Translate(), refused: "PhobosRadioNeighbour_NobodyFree".Translate());
            else
                yield return Answer(who == colonist || colonist == null
                        ? "PhobosRadioNeighbour_Yes".Translate(who.LabelShort.Named("COLONIST"))
                        : "PhobosRadioNeighbour_YesInstead".Translate(who.LabelShort.Named("COLONIST"), colonist.LabelShort.Named("ASKED")),
                    () =>
                    {
                        RadioNeighbours.Accept(faction!, settlement, who, skill!, passTo);
                        if (who != colonist && RadioNeighbours.OnCall(who) && Seen.Wants("radio.neighbour-call", who, "instead"))
                            Seen.Note("radio.neighbour-call", who, faction!.Name + ", instead of " + (colonist?.LabelShort ?? "one gone"), "instead");
                    });
            yield return Answer("PhobosRadioNeighbour_No".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosRadioNeighbourFaction");
        Scribe_References.Look(ref settlement, "PhobosRadioNeighbourSettlement");
        Scribe_References.Look(ref colonist, "PhobosRadioNeighbourColonist");
        Scribe_References.Look(ref home, "PhobosRadioNeighbourHome");
        Scribe_Defs.Look(ref skill, "PhobosRadioNeighbourSkill");
        LoadOldEnd("PhobosRadioNeighbourExpires");
        Scribe_References.Look(ref passTo, "PhobosRadioNeighbourPassTo");
    }
}

[DefOf]
public static class RadioNeighbourDefOf
{
    public static LetterDef PhobosRadio_NeighbourCall = null!;
    public static JobDef PhobosRadio_NeighbourCallJob = null!;
    public static HistoryEventDef PhobosRadio_HelpedByRadio = null!;

    static RadioNeighbourDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioNeighbourDefOf));
}
