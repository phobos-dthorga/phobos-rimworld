using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What one voice said on the research net. Saved.</summary>
public sealed class JointNetTurn : IExposable
{
    /// <summary>Null for the colony's own word, and for a town that is gone.</summary>
    public Settlement? town;
    /// <summary>Who spoke, and from where, as they were called then.</summary>
    public string who = "", from = "";
    public string text = "";
    public JointFieldDef? field;
    public bool ours, faint;
    /// <summary>This town could hear the colony too.</summary>
    public bool hearsUs;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosNetTown");
        Scribe_Values.Look(ref who, "PhobosNetWho", "");
        Scribe_Values.Look(ref from, "PhobosNetFrom", "");
        Scribe_Values.Look(ref text, "PhobosNetText", "");
        Scribe_Defs.Look(ref field, "PhobosNetField");
        Scribe_Values.Look(ref ours, "PhobosNetOurs");
        Scribe_Values.Look(ref faint, "PhobosNetFaint");
        Scribe_Values.Look(ref hearsUs, "PhobosNetHearsUs");
    }
}

/// <summary>The last evening of the research net at one home: everything that was heard, and who asked for somebody to work with. Saved.</summary>
public sealed class JointNetEvening : IExposable
{
    public MapParent? home;
    /// <summary>When, in ticks since the year nought.</summary>
    public long at;
    /// <summary>Who listened; "" when the net went by with nobody at the radio.</summary>
    public string listener = "";
    public List<JointNetTurn> turns = new();
    /// <summary>The town that asked for somebody to work with, on what, and the game tick it waits until. The project is null once that is over.</summary>
    public Settlement? caller;
    public ResearchProjectDef? wanted;
    public int until;
    /// <summary>They answered what the colony said it was working on, and did not ask of their own accord.</summary>
    public bool answered;

    public bool Missed => listener.Length == 0;
    public int Towns => turns.Where(turn => !turn.ours).Select(turn => turn.from).Distinct().Count();

    public void ExposeData()
    {
        Scribe_References.Look(ref home, "PhobosNetHome");
        Scribe_Values.Look(ref at, "PhobosNetAt");
        Scribe_Values.Look(ref listener, "PhobosNetListener", "");
        Scribe_Collections.Look(ref turns, "PhobosNetTurns", LookMode.Deep);
        Scribe_References.Look(ref caller, "PhobosNetCaller");
        Scribe_Defs.Look(ref wanted, "PhobosNetWanted");
        Scribe_Values.Look(ref until, "PhobosNetUntil");
        Scribe_Values.Look(ref answered, "PhobosNetAnswered");
        turns ??= new List<JointNetTurn>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) turns.RemoveAll(turn => turn == null);
    }
}

/// <summary>
/// The research net (Radio 0.176.0; docs/development/radio-data-links.md, DL77): every seventh evening the researchers of the towns in reach come on the air one after another
/// and say what they are working on. <b>Listening is enough</b> (DL5): a town is heard where its signal reaches the home, whether or not it could hear the home. Somebody
/// must listen (RN4), and nobody is woken for it. Everybody who listens learns a little. Who is heard changes: the towns worked with, some straight off the air, and those
/// the radio already reaches.
/// <para><b>The call for somebody to work with</b>, one an evening at most: a colonist who can talk and be heard says what the colony is researching, and a town that is good
/// at it may answer; else now and then a town asks, for a project the colony could begin. Beginning it with them before the next net puts more into the first round
/// (<see cref="JointWorkFigures.nextShare"/>, as a favour done does). The towns that heard the colony's own word write first sooner than strangers do
/// (<see cref="JointInitiative"/>).</para>
/// <para>Simplifications [A]: the net takes none of a station's channels and holds no antenna, and an operator is taken to turn a beam to whoever speaks.</para>
/// <para>Cost: a look at the hour, once a game hour a home. On the evening: the reach list that is kept anyway, then one link sum for each antenna and each of a set
/// number of towns (<see cref="RadioRulesDef.jointNetTried"/>), and one run of the grammar a voice.</para>
/// </summary>
public static class JointNet
{
    sealed record Voice(Settlement Town, bool Faint, bool HearsUs);

    static List<JointNetEvening> evenings = new();
    /// <summary>How often each line has been said, so that none comes back before its turn.</summary>
    static Dictionary<int, int> used = new();

    internal static void Clear()
    {
        evenings = new List<JointNetEvening>();
        used = new Dictionary<int, int>();
    }

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref evenings, "PhobosJointNetEvenings", LookMode.Deep);
        Scribe_Collections.Look(ref used, "PhobosJointNetUsed", LookMode.Value, LookMode.Value);
        evenings ??= new List<JointNetEvening>();
        used ??= new Dictionary<int, int>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) evenings.RemoveAll(evening => evening?.home == null);
    }

    static RadioRulesDef Rules => RadioRulesDef.Current;

    // ---- When ----

    /// <summary>Whether this home could hear a net at all, so that its window is offered.</summary>
    public static bool Offered(Map home) => JointResearch.On && Rules.jointNetHour >= 0 && RadioNet.For(home).Stations.Count > 0;

    /// <summary>Ticks since the year nought by the home's own clock.</summary>
    static long LocalTicks(Map home) => Find.TickManager.TicksAbs + GenDate.LocalTicksOffsetFromLongitude(Find.WorldGrid.LongLatOf(home.Tile).x);

    static int DaysTo(Map home) => JointNetRule.DaysTo(LocalTicks(home) / GenDate.TicksPerDay, Find.World.info.Seed, Rules.jointNetEveryDays);

    /// <summary>Ticks from now to the next net at a home; once this evening's hour has begun, that is the one after it.</summary>
    static int TicksToNext(Map home)
    {
        int into = (int)(LocalTicks(home) % GenDate.TicksPerDay), at = Rules.jointNetHour * GenDate.TicksPerHour, days = DaysTo(home);
        if (days == 0 && into >= at) days = Math.Max(1, Rules.jointNetEveryDays);
        return days * GenDate.TicksPerDay + at - into;
    }

    /// <summary>When the next one is, in words.</summary>
    public static string NextText(Map home) => "PhobosRadioResearchNet_Next".Translate(Mathf.Max(GenDate.TicksPerHour, TicksToNext(home)).ToStringTicksToPeriod().Named("TIME"),
        Rules.jointNetHour.ToString("00").Named("HOUR")).Resolve();

    /// <summary>Once a game hour: at each home's hour on the net's evening, the net.</summary>
    internal static void Look()
    {
        if (Rules.jointNetHour < 0) return;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && GenLocalDate.HourOfDay(map) == Rules.jointNetHour && DaysTo(map) == 0 && RadioNet.For(map).Stations.Count > 0) Hear(map);
    }

    // ---- What was heard ----

    /// <summary>The last evening at a home, heard or missed; null before the first.</summary>
    public static JointNetEvening? LastAt(Map home) => evenings.FirstOrDefault(evening => evening.home == home.Parent);

    /// <summary>The evening on which a town asked for somebody to work with, while it still waits for an answer.</summary>
    public static JointNetEvening? CallOf(Settlement? town) => town == null ? null
        : evenings.FirstOrDefault(evening => evening.caller == town && evening.wanted is { IsFinished: false } && Find.TickManager.TicksGame < evening.until);

    /// <summary>What a town asked for on the net, and what it gives, in words; "" for nothing.</summary>
    public static string CallText(Settlement? town) => CallOf(town) is not { wanted: { } project } evening ? ""
        : (evening.answered ? "PhobosRadioResearchNet_Answered" : "PhobosRadioResearchNet_Wanted").Translate(town!.Label.Named("TOWN"), project.label.Named("PROJECT"),
            (evening.until - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME"), JointResearch.Figures.nextShare.ToString("P0").Named("MORE")).Resolve();

    /// <summary>Whether a town heard the colony's own word on the last net.</summary>
    internal static bool HasHeardUs(Settlement town) => evenings.Any(evening => evening.turns.Any(turn => turn.ours) && evening.turns.Any(turn => turn.town == town && turn.hearsUs));

    /// <summary>A project has been begun with a town: if it is what they asked for on the net, they put more into it. In words, or nothing.</summary>
    internal static string Begun(JointPartner partner, ResearchProjectDef project)
    {
        if (CallOf(partner.town) is not { } evening || evening.wanted != project) return "";
        evening.wanted = null;
        partner.bonus = Mathf.Max(partner.bonus, JointResearch.Figures.nextShare);
        string variant = evening.answered ? "answered" : "asked";
        if (Seen.Wants("radio.joint-net-taken", null, variant)) Seen.Note("radio.joint-net-taken", null, partner.townName + ": " + project.label, variant);
        return " " + JointInitiative.BonusText(partner);
    }

    // ---- The evening itself ----

    /// <summary>The net at this home now: why nothing was heard, in the player's words, or null when it was.</summary>
    internal static string? Hear(Map home)
    {
        List<Voice> voices = Voices(home);
        if (voices.Count == 0) return "PhobosRadioResearchNet_NoneInReach".Translate().Resolve();
        var evening = new JointNetEvening { home = home.Parent, at = Find.TickManager.TicksAbs };
        evenings.RemoveAll(each => each.home == home.Parent || each.home is not { HasMap: true });
        evenings.Add(evening);
        // Every call needs a listener (RN4); nobody is got out of bed to hear others talk.
        if (RadioWatch.Hear(home, "PhobosRadioResearchNet_Caller".Translate().Resolve(), "PhobosRadioResearchNet_What".Translate().Resolve(), "research net", wakes: false) is not { } listener)
            return "PhobosRadioResearchNet_Missed".Translate().Resolve();
        evening.listener = listener.LabelShort;

        ResearchProjectDef? own = RadioUsers.Talks(listener) && voices.Any(voice => voice.HearsUs) ? Find.ResearchManager.GetProject() : null;
        FindCall(home, voices, evening, own);

        // Whoever asks or answers has enough to say without keeping the net, where there is anybody else.
        Voice keeper = voices.Where(voice => !voice.Faint && voice.Town != evening.caller).RandomElementWithFallback() ?? voices.FirstOrDefault(voice => !voice.Faint) ?? voices[0];
        Say(home, evening, keeper, JointNetWords.Keeps);
        bool Asks(Voice voice) => voice.Town == evening.caller && !evening.answered;
        if (Asks(keeper)) Say(home, evening, keeper, JointNetWords.Wanted, wanted: evening.wanted);
        Voice before = keeper;
        foreach (Voice voice in voices.Where(voice => voice != keeper).InRandomOrder())
        {
            Say(home, evening, voice, JointNetWords.Turn, before, Asks(voice) ? evening.wanted : null);
            before = voice;
        }
        if (own != null)
        {
            evening.turns.Add(new JointNetTurn { ours = true, who = RadioOperators.Name(listener), from = home.Parent.Label, field = JointFields.Of(own), text = JointNetWords.Ours(listener.LabelShort, home.Parent.Label, own, used) });
            if (evening.answered && voices.FirstOrDefault(voice => voice.Town == evening.caller) is { } answers) Say(home, evening, answers, JointNetWords.Answer, wanted: own);
        }
        Say(home, evening, keeper, JointNetWords.Closes);
        Tell(home, evening, listener, Notice(home, evening));
        return null;
    }

    /// <summary>
    /// Who is heard, no more than the rules allow to speak: the towns worked with; then some straight off the air, the nearest and some from anywhere, so that the bands
    /// decide; then those the radio reaches anyway, by relay or satellite too.
    /// </summary>
    static List<Voice> Voices(Map home)
    {
        var found = new List<Voice>();
        List<RelayNode> ends = FactionDoctors.CallEnds(home);
        if (ends.Count == 0) return found;
        Dictionary<Settlement, FactionDoctorLink> reached = RadioDiplomacy.InReach(home).Where(link => Speaks(link.Settlement)).ToDictionary(link => link.Settlement);

        Voice? Heard(Settlement town)
        {
            if (reached.TryGetValue(town, out FactionDoctorLink? link)) return new Voice(town, link.MarginDb < Rules.cleanDb, true);
            if (SettlementRadios.EndOf(town) is not { } there) return null;
            double hear = double.NegativeInfinity, heard = double.NegativeInfinity;
            BandDef? on = null;
            foreach (RelayNode end in ends)
            {
                if (LinkBudgetService.EvaluateWorld(end, there, Rules) is not { } way) continue;
                if (way.Budget.Reverse.MarginDb > hear) (hear, on) = (way.Budget.Reverse.MarginDb, way.Band);
                heard = Math.Max(heard, way.Budget.Forward.MarginDb);
            }
            NetHeard how = JointNetRule.Heard(hear, SpeechLines.LeastDb(there.End.Mode, Rules), Rules.cleanDb);
            if (how != NetHeard.No) TownRadios.Heard(town, on);
            return how == NetHeard.No ? null : new Voice(town, how == NetHeard.Faint, heard >= SpeechLines.LeastDb(there.End.Mode, Rules));
        }

        var tried = new HashSet<Settlement>();
        void Try(IEnumerable<Settlement> towns, int most)
        {
            foreach (Settlement town in towns)
                if (found.Count < most && tried.Add(town) && Heard(town) is { } voice) found.Add(voice);
        }

        int all = Math.Max(1, Rules.jointNetMostTowns), tries = Math.Max(0, Rules.jointNetTried);
        Try(JointResearch.Partners.Select(partner => partner.town).OfType<Settlement>().Where(Speaks).ToList(), all);
        List<Settlement> others = Find.WorldObjects.Settlements.Where(town => !tried.Contains(town) && !reached.ContainsKey(town) && Speaks(town) && SpacePath.InView(home.Tile, town.Tile))
            .OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).ToList();
        others = others.Take(tries / 3).Concat(others.Skip(tries / 3).InRandomOrder().Take(tries - tries / 3)).InRandomOrder().ToList();
        // Half of the places left go to them, so that it is not the same few every time; and what nobody else takes.
        Try(others, found.Count + (all - found.Count) / 2);
        Try(reached.Keys.InRandomOrder().ToList(), all);
        Try(others, all);
        return found;
    }

    /// <summary>Whether a town has a researcher who could come on the air, and would talk to the colony.</summary>
    static bool Speaks(Settlement town) => town is { Destroyed: false, Faction: { } faction } && JointJourneys.Shares(faction) && !JointJourneys.NoRadio(town);

    /// <summary>
    /// Who wants somebody to work with, if anybody: a town that is good at what the colony says it is doing; else now and then one that wants help with
    /// something in its own season's field. Only what could really be begun with them now, and only a voice that comes in clearly.
    /// </summary>
    static void FindCall(Map home, List<Voice> voices, JointNetEvening evening, ResearchProjectDef? own)
    {
        HashSet<Settlement> listed = JointJourneys.Towns(home).ToHashSet();
        List<Voice> free = voices.Where(voice => !voice.Faint && listed.Contains(voice.Town) && JointResearch.TownRefusal(home, voice.Town) == null).InRandomOrder().ToList();
        if (own != null && free.FirstOrDefault(voice => voice.HearsUs && JointFields.GoodAt(voice.Town, own) && JointResearch.StartRefusal(own, home, voice.Town) == null) is { } answers)
            (evening.caller, evening.wanted, evening.answered) = (answers.Town, own, true);
        else if (free.Count > 0 && (AlwaysCalls || Rand.Chance(Rules.jointNetCallChance)))
            foreach (Voice voice in free)
            {
                if (JointFields.InterestOf(voice.Town) is not { } field) continue;
                ResearchProjectDef? project = DefDatabase<ResearchProjectDef>.AllDefsListForReading
                    .Where(each => JointFields.Of(each) == field && JointResearch.StartRefusal(each, home, voice.Town) == null).RandomElementWithFallback();
                if (project == null) continue;
                (evening.caller, evening.wanted) = (voice.Town, project);
                break;
            }
        if (evening.wanted != null) evening.until = Find.TickManager.TicksGame + TicksToNext(home);
    }

    /// <summary>What a town is at: the project shared with the colony, else one of the season's field that its people could have, the same all quadrum.</summary>
    static ResearchProjectDef? WorkOf(Settlement town, JointFieldDef? field)
    {
        if (JointResearch.PartnerOf(town)?.project is { } shared) return shared;
        if (field == null || town.Faction is not { } faction) return null;
        List<ResearchProjectDef> all = DefDatabase<ResearchProjectDef>.AllDefsListForReading
            .Where(project => project.baseCost > 0f && project.knowledgeCategory == null && project.techLevel <= faction.def.techLevel && JointFields.Of(project) == field).ToList();
        return all.Count == 0 ? null : all[SeededPickRule.One(JointResearchers.SeedOf(town), JointFields.Quadrum + 1000, all.Count)];
    }

    static void Say(Map home, JointNetEvening evening, Voice voice, string part, Voice? before = null, ResearchProjectDef? wanted = null)
    {
        Settlement town = voice.Town;
        JointFieldDef? field = JointFields.InterestOf(town);
        bool withUs = wanted == null && JointResearch.PartnerOf(town)?.project != null;
        ResearchProjectDef? project = wanted ?? WorkOf(town, field);
        JointResearcher person = JointResearchers.Of(town);
        string text = JointNetWords.Write(part, new JointNetFacts(town, person, home.Parent.Label, field, project, withUs, wanted != null, voice.Faint, before?.Town.Label ?? "",
            before != null && field != null && JointFields.InterestOf(before.Town) == field), used);
        evening.turns.Add(new JointNetTurn
        {
            town = town, who = person.Name, from = town.Label, field = part == JointNetWords.Closes ? null : withUs ? JointFields.Of(project) : field, faint = voice.Faint, hearsUs = voice.HearsUs, text = text,
        });
    }

    // ---- Who notices ----

    /// <summary>Everybody listening learns a little; a colonist whose work a town speaks of on the air is glad of it. How many were named.</summary>
    static int Notice(Map home, JointNetEvening evening)
    {
        RadioWatchState state = RadioWatch.Of(home);
        foreach (Pawn pawn in state.AtDesks.Concat(state.OnHandhelds)) pawn.skills?.Learn(SkillDefOf.Intellectual, Rules.jointNetLearning);
        int named = 0;
        foreach (JointPartner partner in JointResearch.Partners)
        {
            if (partner.project == null || partner.lastColonist.NullOrEmpty()) continue;
            string name = @"(?<!\w)" + Regex.Escape(partner.lastColonist) + @"(?!\w)";
            if (!evening.turns.Any(turn => turn.town == partner.town && Regex.IsMatch(turn.text, name))) continue;
            if (Persons.Once(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists).FirstOrDefault(pawn => pawn.LabelShort == partner.lastColonist) is not { needs.mood.thoughts.memories: { } memories } colonist) continue;
            memories.TryGainMemory(JointResearchDefOf.PhobosRadio_NamedOnNet);
            named++;
            if (Seen.Wants("radio.joint-net-named", colonist)) Seen.Note("radio.joint-net-named", colonist, partner.townName);
        }
        return named;
    }

    /// <summary>The logbook's line; a letter when a town wants somebody, and a message when none does.</summary>
    static void Tell(Map home, JointNetEvening evening, Pawn listener, int named)
    {
        string towns = evening.turns.Where(turn => !turn.ours).GroupBy(turn => turn.from).Select(of => of.First())
            .Select(turn => turn.field == null ? turn.from : "PhobosRadioResearchNet_TownAt".Translate(turn.from.Named("TOWN"), turn.field.label.Named("FIELD")).Resolve()).ToCommaList();
        string call = CallText(evening.caller);
        string log = "PhobosRadioResearchNet_Log".Translate(listener.LabelShort.Named("LISTENER"), towns.Named("TOWNS")).Resolve();
        RadioLog.Add(RadioLogKind.World, call.Length > 0 ? log + " " + call : log);
        string heard = "PhobosRadioResearchNet_Heard".Translate(listener.LabelShort.Named("LISTENER"), evening.Towns.Named("COUNT")).Resolve();
        if (call.Length > 0 && evening.caller is { } caller)
        {
            var letter = (ChoiceLetter_PhobosResearchNet)LetterMaker.MakeLetter(JointResearchDefOf.PhobosRadio_ResearchNetLetter);
            letter.Set(home, caller, "PhobosRadioResearchNet_LetterLabel".Translate(caller.Label.Named("TOWN")).Resolve(), heard + "\n\n" + call + "\n\n" + WordsOf(evening, caller));
            Find.LetterStack.ReceiveLetter(letter);
        }
        else Messages.Message(heard + " " + "PhobosRadioResearchNet_HeardWhere".Translate().Resolve(), new LookTargets(listener), MessageTypeDefOf.SilentInput, historical: false);

        string variant = evening.wanted == null ? "no call" : evening.answered ? "answered" : "asked";
        if (Seen.Wants("radio.joint-net", listener, variant))
            Seen.Note("radio.joint-net", listener, towns, variant, new[]
            {
                new KeyValuePair<string, double>("towns", evening.Towns), new KeyValuePair<string, double>("faint", evening.turns.Count(turn => turn.faint)),
                new KeyValuePair<string, double>("spoke", evening.turns.Count(turn => turn.ours)), new KeyValuePair<string, double>("named", named),
            });
        if (evening.turns.Any(turn => turn.ours) && Seen.Wants("radio.joint-net-spoke", listener)) Seen.Note("radio.joint-net-spoke", listener, towns);
        if (evening.turns.FirstOrDefault(turn => turn.faint) is { } faint && Seen.Wants("radio.joint-net-faint", listener)) Seen.Note("radio.joint-net-faint", listener, faint.from);
        if (evening.turns.FirstOrDefault(turn => !turn.ours && !turn.hearsUs) is { } deaf && Seen.Wants("radio.joint-net-one-way", listener)) Seen.Note("radio.joint-net-one-way", listener, deaf.from);
    }

    /// <summary>What the calling town said, and the colony where it was answered, as it was heard.</summary>
    static string WordsOf(JointNetEvening evening, Settlement caller) => evening.turns.Where(turn => turn.town == caller || evening.answered && turn.ours)
        .Select(turn => "PhobosRadioResearchNet_Said".Translate(turn.who.Named("WHO"), turn.from.Named("FROM"), turn.text.Named("WORDS")).Resolve()).ToLineList();

    // ---- Testing ----

    /// <summary>For testing: a town asks for somebody on every net where one could.</summary>
    internal static bool AlwaysCalls;
}

/// <summary>A town on the research net wants somebody to work with (Radio 0.176.0): the project is one button away, and everything that was heard another.</summary>
public class ChoiceLetter_PhobosResearchNet : ChoiceLetter
{
    MapParent? home;
    Settlement? town;

    public void Set(Map at, Settlement from, string label, string text)
    {
        home = at.Parent;
        town = from;
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        Label = label;
        Text = text;
    }

    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (!ArchivedOnly && JointResearch.On && home is { HasMap: true, Map: { IsPlayerHome: true } map })
            {
                if (JointNet.CallOf(town) is { wanted: { } project })
                    yield return new DiaOption("PhobosRadioResearchNet_Open".Translate())
                    {
                        action = () =>
                        {
                            UI.Window_JointResearch.Open(map, town, project);
                            Find.LetterStack.RemoveLetter(this);
                        },
                        resolveTree = true,
                    };
                yield return new DiaOption("PhobosRadioResearchNet_ReadAll".Translate()) { action = () => UI.Window_ResearchNet.Open(map), resolveTree = true };
            }
            yield return Option_Close;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref home, "PhobosNetLetterHome");
        Scribe_References.Look(ref town, "PhobosNetLetterTown");
    }
}
