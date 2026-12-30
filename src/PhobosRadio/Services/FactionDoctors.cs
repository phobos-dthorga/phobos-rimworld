using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

// Another faction's doctor by radio (Radio 0.26.0; docs/development/radio-advice-and-relays.md, the owner's cards of 27 Nov 2026: "By real
// radio reach" and "Allies free, others goodwill"). When no colonist of the player's can help, a doctor at another faction's settlement in
// radio reach talks the carer through it: allies free, a new call at most once a day; a neutral faction for a little goodwill, never taking
// it below the rules' floor; a hostile one never. Each faction has one doctor, a person of theirs kept in the world, so the same voice
// answers each time. What the call lifts is advice by radio's own (RadioAdvice); this file finds the doctor and keeps the faction's terms.
// Since Radio 0.27.0 (the owner's answer on the Decisions page, 27 Nov 2026: "Medicine and vehicle repairs") a faction also has a mechanic,
// made and kept the same way, who talks a mechanic through a vehicle repair. A faction's calls share one set of terms, whoever answers.

/// <summary>A settlement of another faction a carer reaches by radio, and the link's margin.</summary>
/// <summary>A settlement reached by radio: its margin, and (Radio 0.62.0, for its QSL card) the band and mode of the first hop from our end and
/// how many relays carried the call; band and mode are null where nobody worked it out.
/// <para>Radio 0.93.0 (the Log tab's S-meter and power): what our receiver hears on that first hop, in dBm (NaN where nobody worked it out),
/// what our end sends into it after the amplifiers on its coax, and the radio's own power before them, in watts (0 where unknown).</para>
/// <para>Radio 0.94.0 (the owner's card of 30 Nov 2026: the card's report follows the S-meter): what the settlement's receiver hears of
/// us, in dBm, on the last hop into it (the first, where no relay carries the call), and that hop's frequency in MHz; NaN and 0 where
/// unknown.</para>
/// <para>Radio 0.137.0: <see cref="Our"/> is our own end of the first hop, so a menu names its antenna and a call turns its beam; null where
/// nobody worked it out.</para></summary>
public sealed record FactionDoctorLink(Faction Faction, Settlement Settlement, double MarginDb, BandDef? Band = null, ModeDef? Mode = null, int Relays = 0,
    double ReceivedDbm = double.NaN, float TransmitWatts = 0f, float RigWatts = 0f, double TheyHearDbm = double.NaN, double TheyHearMHz = 0)
{
    /// <summary>Our own end of the first hop: the station and the antenna that carry it.</summary>
    public RadioEndpoint? Our { get; init; }

    /// <summary>The whole link as one hop on the air (Radio 0.173.0), or null where relays, microwave or satellites carry it: what may carry data.</summary>
    public LinkEvaluation? Direct { get; init; }

    /// <summary>It goes along a telephone cable (Radio 0.555.0, <see cref="CableWays"/>): no radio carries it, so <see cref="Band"/> and <see cref="Our"/> are null.</summary>
    public bool ByCable { get; init; }

    /// <summary>The satellites a call to a far town goes through (Radio 0.139.0), or null for every other way.</summary>
    public SatelliteWay? Way { get; init; }

    /// <summary>A link with what our end of a first hop heard and sent (Radio 0.93.0): <paramref name="first"/>'s A end is ours. Its far end's
    /// hearing too (0.94.0), which stands for the settlement's where the first hop reaches it.</summary>
    public FactionDoctorLink WithOurEnd(LinkEvaluation? first) => first == null ? this : this with
    {
        Our = first.A,
        Direct = Relays == 0 ? first : null,
        ReceivedDbm = first.Budget.Reverse.ReceivedDbm,
        TransmitWatts = first.A.TransmitPowerWatts,
        RigWatts = first.A.Thing?.TryGetComp<CompRadio>()?.Props.transmitPowerWatts ?? 0f,
        TheyHearDbm = first.Budget.Forward.ReceivedDbm,
        TheyHearMHz = first.Band.centreMHz,
    };

    /// <summary>A link with what the settlement hears on the last hop into it (Radio 0.94.0): <paramref name="last"/>'s B end is theirs,
    /// its A end the relay that passes our call on.</summary>
    public FactionDoctorLink WithTheirEnd(LinkEvaluation? last) => last == null ? this : this with
    {
        TheyHearDbm = last.Budget.Forward.ReceivedDbm,
        TheyHearMHz = last.Band.centreMHz,
    };
}

/// <summary>How a settlement may be reached (Radio 0.137.0): by voice alone, for anything that talks; or for a call from the menu, where no voice
/// gets through, also by weak-signal digital, or by Morse first for a caller practised enough to key it.</summary>
public enum ReachBy { Voice, Digital, MorseThenDigital, Faint }

/// <summary>What a settlement is looked for (Radio 0.138.0): to talk with any faction that is not hostile, for its doctor or mechanic on terms it
/// allows now, or to parley with one that is hostile.</summary>
public enum AskFor { Talk, Help, Parley }

/// <summary>
/// The doctors of other factions, their terms and who reaches them.
/// <para>Cost: nothing each tick. A search runs only when a carer finds no colonist to help them, for a map or a convoy at most once every
/// <see cref="RadioRulesDef.factionReachKeepTicks"/> (2500); it looks only at settlements within
/// <see cref="RadioRulesDef.factionSearchTiles"/> (100) tiles of factions that would help now, allies first, and is one relay chain search from
/// every antenna at once. A doctor is made once a faction, at the next look, never during a stat read.</para>
/// <para>Radio 0.137.0 (docs/development/radio-hf-planet.md): HF looks over the whole planet (<see cref="HfReach"/>) wherever the near search found
/// no clean line, and the better of the two carries the call. For a home with stations one faction's reach is worked out afresh every
/// <see cref="RadioRulesDef.factionReachStepTicks"/> (200), in place of every faction's at once on the hour (<see cref="Refresh"/>).</para>
/// <para>Radio 0.580.0: that one faction's reach is spread too, at most <see cref="RadioRulesDef.factionReachBudgetMsPerTick"/> a tick
/// (<see cref="Step"/>). A reach somebody asks for that nobody holds is still worked out at once, so nothing reads "out of reach" wrongly after
/// a load; only the round that keeps answers fresh is spread.</para>
/// </summary>
public static class FactionDoctors
{
    private static Dictionary<Faction, Pawn> doctors = new();
    /// <summary>Each faction's mechanic (Radio 0.27.0), for vehicle repairs.</summary>
    private static Dictionary<Faction, Pawn> mechanics = new();
    /// <summary>Each faction's counsellor (Radio 0.222.0; docs/development/radio-care-mail.md, CL23), who answers by mail and is never on a call.</summary>
    private static Dictionary<Faction, Pawn> counsellors = new();
    private static Dictionary<Faction, int> lastOpened = new();
    private static Dictionary<Faction, int> lastUse = new();
    /// <summary>Each search's answer, kept for the rules' factionReachKeepTicks (passed at each ask, as the rules may change).</summary>
    private static readonly Phobos.Framework.Persistence.TickCache<(object origin, Faction? only, AskFor ask, ReachBy by), FactionDoctorLink?> reach =
        new(GenDate.TicksPerHour, 512);
    /// <summary>How long a map's ends for a call are kept, in ticks: a rare tick, so a search a faction does not build them again.</summary>
    const int EndsKeepTicks = 250;
    private static readonly Phobos.Framework.Persistence.TickCache<Map, List<RelayNode>> callEnds = new(EndsKeepTicks, 8);
    private static readonly HashSet<(Faction faction, SkillDef skill)> wanted = new();
    // Scribe's working lists for the dictionaries above: kept between its passes over a load.
    private static List<Faction>? doctorKeys, mechanicKeys, counsellorKeys, openedKeys, useKeys;
    private static List<Pawn>? doctorValues, mechanicValues, counsellorValues;
    private static List<int>? openedValues, useValues;

    /// <summary>Whether the player allows other factions' doctors (a setting, on by default).</summary>
    public static bool On => RadioMod.Settings.factionAdvice;

    public static void Clear()
    {
        doctors = new Dictionary<Faction, Pawn>();
        mechanics = new Dictionary<Faction, Pawn>();
        counsellors = new Dictionary<Faction, Pawn>();
        lastOpened = new Dictionary<Faction, int>();
        lastUse = new Dictionary<Faction, int>();
        reach.Empty();
        callEnds.Empty();
        refreshNext = 0;
        spreading.Clear();
        wanted.Clear();
    }

    /// <summary>One of a faction's own helpers lives in another body now: it is them there. One with no body is replaced when next asked for.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (Dictionary<Faction, Pawn> helpers in new[] { doctors, mechanics, counsellors })
            foreach ((Faction faction, Pawn held) in helpers.ToList())
            {
                if (Persons.After(move, held) is { } now) helpers[faction] = now;
                else helpers.Remove(faction);
            }
    }

    /// <summary>Saved with the game: each faction's doctor and mechanic, and when its last call was opened and last used.</summary>
    public static void ExposeData()
    {
        Scribe_Collections.Look(ref doctors, "PhobosRadioFactionDoctors", LookMode.Reference, LookMode.Reference, ref doctorKeys, ref doctorValues);
        Scribe_Collections.Look(ref mechanics, "PhobosRadioFactionMechanics", LookMode.Reference, LookMode.Reference, ref mechanicKeys, ref mechanicValues);
        Scribe_Collections.Look(ref counsellors, "PhobosRadioFactionCounsellors", LookMode.Reference, LookMode.Reference, ref counsellorKeys, ref counsellorValues);
        Scribe_Collections.Look(ref lastOpened, "PhobosRadioFactionCallOpened", LookMode.Reference, LookMode.Value, ref openedKeys, ref openedValues);
        Scribe_Collections.Look(ref lastUse, "PhobosRadioFactionCallUsed", LookMode.Reference, LookMode.Value, ref useKeys, ref useValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            doctors ??= new Dictionary<Faction, Pawn>();
            mechanics ??= new Dictionary<Faction, Pawn>();
            counsellors ??= new Dictionary<Faction, Pawn>();
            lastOpened ??= new Dictionary<Faction, int>();
            lastUse ??= new Dictionary<Faction, int>();
            doctors.RemoveAll(pair => pair.Key == null || pair.Value == null);
            mechanics.RemoveAll(pair => pair.Key == null || pair.Value == null);
            counsellors.RemoveAll(pair => pair.Key == null || pair.Value == null);
            lastOpened.RemoveAll(pair => pair.Key == null);
            lastUse.RemoveAll(pair => pair.Key == null);
        }
    }

    // ---- Terms ----

    public static FactionStanding StandingOf(Faction faction) =>
        faction.HostileTo(Faction.OfPlayer) ? FactionStanding.Hostile
        : faction.PlayerRelationKind == FactionRelationKind.Ally ? FactionStanding.Ally
        : FactionStanding.Neutral;

    /// <summary>What the faction asks for its doctor now (see <see cref="FactionDoctorRule.Terms"/>).</summary>
    public static FactionTerms TermsOf(Faction faction)
    {
        var rules = RadioRulesDef.Current;
        return FactionDoctorRule.Terms(StandingOf(faction), faction.PlayerGoodwill, rules.factionNeutralGoodwillCost, rules.factionGoodwillFloor,
            lastOpened.TryGetValue(faction, out var opened) ? opened : -1, lastUse.TryGetValue(faction, out var used) ? used : -1,
            Find.TickManager.TicksGame, rules.factionAllyEveryTicks, rules.factionCallWindowTicks);
    }

    /// <summary>The skill of the faction's doctor or mechanic: 0 for a faction with no radio (before industry). One table for both (agent
    /// default).</summary>
    public static int LevelOf(Faction faction)
    {
        var rules = RadioRulesDef.Current;
        return FactionDoctorRule.DoctorLevel((int)faction.def.techLevel, rules.factionDoctorIndustrial, rules.factionDoctorSpacer, rules.factionDoctorUltra);
    }

    /// <summary>What a faction's helper is called: a doctor for Medicine, else a mechanic.</summary>
    public static string RoleOf(SkillDef skill) => (skill == SkillDefOf.Medicine ? "PhobosRadioAdvice_RoleDoctor" : "PhobosRadioAdvice_RoleMechanic").Translate().Resolve();

    /// <summary>A helper's skill as it counts on a call: their own, and what they learnt from research their towns finished with the colony (Radio 0.165.0, DL69).</summary>
    public static int Counted(Faction faction, int own, SkillDef skill) => own <= 0 ? own : System.Math.Max(own, System.Math.Min(SkillRecord.MaxLevel, own + JointResearch.HelperLevels(faction, skill)));

    /// <summary>
    /// The call has been used: an open one goes on; a new one is opened on the faction's terms (an ally's day starts, a neutral faction's
    /// goodwill falls) and the player is told. False when the faction no longer helps.
    /// </summary>
    public static bool Charge(Faction faction, Pawn helper, Pawn carer, SkillDef skill, bool inPerson = false)
    {
        int now = Find.TickManager.TicksGame;
        FactionTerms terms = TermsOf(faction);
        if (terms == FactionTerms.Refused) return false;
        lastUse[faction] = now;
        if (terms == FactionTerms.Continuing) return true;
        lastOpened[faction] = now;
        int cost = RadioRulesDef.Current.factionNeutralGoodwillCost;
        if (terms == FactionTerms.Goodwill)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -cost, canSendMessage: true, canSendHostilityLetter: false, reason: RadioAdviceDefOf.PhobosRadio_DoctorByRadio);
        string role = RoleOf(skill);
        // Radio 0.81.0 (RN49): a visiting healer by the carer's side, on the same terms, in person.
        string text = (inPerson
            ? (terms == FactionTerms.Free ? "PhobosRadioWoM_HealerCallAlly" : "PhobosRadioWoM_HealerCallNeutral")
            : (terms == FactionTerms.Free ? "PhobosRadioAdvice_FactionCallAlly" : "PhobosRadioAdvice_FactionCallNeutral")).Translate(
            helper.LabelShort.Named("HELPER"), role.Named("ROLE"), faction.Name.Named("FACTION"), carer.LabelShort.Named("CARER"),
            cost.Named("GOODWILL")).Resolve();
        Messages.Message(text, new LookTargets(carer), MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.FactionHelp, text);
        string variant = terms == FactionTerms.Free ? "ally" : "neutral";
        if (inPerson)
        {
            if (Seen.Wants("radio.visiting-healer", carer, "advised")) Seen.Note("radio.visiting-healer", carer, faction.Name + ", " + helper.LabelShort + ", " + variant, "advised");
        }
        else if (Seen.Wants("radio.faction-doctor", carer, variant)) Seen.Note("radio.faction-doctor", carer, faction.Name + ", " + helper.LabelShort + ", " + skill.label, variant);
        return true;
    }

    /// <summary>A live call is still in use: it stays open (Radio 0.26.0, the call window).</summary>
    public static void Using(Faction faction) => lastUse[faction] = Find.TickManager.TicksGame;

    // ---- Doctors and mechanics ----

    /// <summary>Who helps with a skill for a faction: its doctor for Medicine, its mechanic for Construction (Radio 0.27.0), else nobody.</summary>
    private static Dictionary<Faction, Pawn>? HelpersFor(SkillDef skill) =>
        skill == SkillDefOf.Medicine ? doctors : skill == SkillDefOf.Construction ? mechanics : null;

    /// <summary>
    /// The faction's helper for this skill, or null when none is made yet (one is made at the next look, never during a stat read) or the
    /// skill has no helper.
    /// </summary>
    public static Pawn? HelperOf(Faction faction, SkillDef skill)
    {
        if (HelpersFor(skill) is not { } helpers) return null;
        if (helpers.TryGetValue(faction, out var helper) && !helper.Dead && !helper.Destroyed && helper.Faction == faction) return helper;
        wanted.Add((faction, skill));
        return null;
    }

    /// <summary>
    /// Who answers for a faction when somebody's troubles are written to it (Radio 0.222.0): one and the same person for every patient, made the first time with Social at the faction's
    /// level. Apart from its doctor and its mechanic, so that what they advise is as it was. Null for a faction with no radio. From the game's tick only.
    /// </summary>
    public static Pawn? CounsellorOf(Faction faction)
    {
        if (counsellors.TryGetValue(faction, out Pawn? known) && !known.Dead && !known.Destroyed && known.Faction == faction) return known;
        if (faction.defeated || MakePerson(faction, SkillDefOf.Social) is not { } made) return null;
        return counsellors[faction] = made;
    }

    /// <summary>Whether somebody answers for a faction in that way: nobody's friend by letter, and never more.</summary>
    internal static bool IsCounsellor(Pawn pawn) => pawn.Faction is { } faction && counsellors.TryGetValue(faction, out Pawn? counsellor) && counsellor == pawn;

    /// <summary>Makes the helpers asked for since the last look. From the game's tick only.</summary>
    public static void MakeWanted()
    {
        if (wanted.Count == 0) return;
        foreach ((Faction faction, SkillDef skill) in wanted.ToList())
        {
            if (!faction.defeated && HelpersFor(skill) is { } helpers && MakePerson(faction, skill) is { } helper) helpers[faction] = helper;
        }
        wanted.Clear();
    }

    /// <summary>
    /// A person of the faction's own kind, kept in the world: with the helper's skill at the faction's level when <paramref name="skill"/> is
    /// given (up to three tries for one able to do it), or as they come (a radio friend, Radio 0.29.0). From the game's tick only.
    /// </summary>
    public static Pawn? MakePerson(Faction faction, SkillDef? skill)
    {
        PawnKindDef? kind = faction.def.basicMemberKind;
        int level = LevelOf(faction);
        if (kind == null || level <= 0) return null;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true));
            if (skill != null)
            {
                if (pawn.skills?.GetSkill(skill) is not { TotallyDisabled: false } record)
                {
                    Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
                    continue;
                }
                record.Level = level;
            }
            Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
            return pawn;
        }
        return null;
    }

    // ---- Reach ----

    /// <summary>The powered stations' ends on a map, as the start of a search: the tallest aerial first.</summary>
    public static List<RelayNode> StationEnds(Map map)
    {
        var ends = new List<RelayNode>();
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
            // Radio 0.338.0 (EW23): a station with the frequency-hopping upgrade marks its ends, so only a faction that hops can overhear them.
            bool hops = RadioUpgrades.Hops(station.parent);
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                ends.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile), Hops: hops));
        }
        ends.Sort((a, b) => b.End.AntennaHeightMetres.CompareTo(a.End.AntennaHeightMetres));
        return ends;
    }

    /// <summary>
    /// The ends mail goes by at a place (Radio 0.364.0): its stations', and where none works, a laptop desk's radios (<see cref="LaptopDesks"/>).
    /// Only the mail's ways ask this; calls, help and talk stay with stations.
    /// </summary>
    public static List<RelayNode> MailEnds(Map map, bool called) =>
        called ? CallEnds(map) is { Count: > 0 } calls ? calls : LaptopDesks.Ends(map) : StationEnds(map) is { Count: > 0 } ends ? ends : LaptopDesks.Ends(map);

    /// <summary>
    /// The same ends for a call the colony makes or answers (Radio 0.137.0): a beam is counted as turned to whoever it is weighed against, as the
    /// operator turns it for the call (<see cref="RadioEndpoint.Steered"/>). Kept a rare tick.
    /// </summary>
    public static List<RelayNode> CallEnds(Map map) => callEnds.Get(map, static m =>
    {
        List<RelayNode> ends = StationEnds(m);
        foreach (RelayNode end in ends) end.End.Steered = true;
        return ends;
    });

    private static int refreshNext;

    /// <summary>The homes whose reach to one faction is being worked out afresh, the first of them a little each tick (Radio 0.580.0); not saved,
    /// as it only keeps answers fresh that anything asking would work out for itself.</summary>
    private static readonly List<Spread> spreading = new();

    /// <summary>
    /// One more faction's reach started afresh for each home with stations (Radio 0.137.0), every
    /// <see cref="RadioRulesDef.factionReachStepTicks"/>: each faction in turn, so all are fresh while their answers are kept, and nothing that asks
    /// for every faction at once (the logbook, the trade net, the hourly news) has to work them all out in one tick.
    /// <para>Radio 0.580.0: one faction's reach was itself a hitch on a world with many towns, 74 ms in one tick in the owner's recording of
    /// 28 Dec 2026. It is now only started here and worked through by <see cref="Step"/>, and a faction's turn waits while the one before is
    /// still under way.</para>
    /// </summary>
    public static void Refresh()
    {
        if (spreading.Count > 0) return;
        List<Faction> all = Find.FactionManager.AllFactionsListForReading;
        for (int tried = 0; tried < all.Count; tried++)
        {
            refreshNext = (refreshNext + 1) % all.Count;
            Faction faction = all[refreshNext];
            if (!Talks(faction)) continue;
            foreach (Map map in Find.Maps)
            {
                if (!WorldPlaces.PlayersPlace(map) || RadioNet.For(map).Stations.Count == 0) continue;
                spreading.Add(new Spread(map, faction, CallEnds(map), RadioRulesDef.Current));
            }
            return;
        }
    }

    /// <summary>
    /// A little of the first waiting home's reach, every tick, from the radio's game component (Radio 0.580.0): at most
    /// <see cref="RadioRulesDef.factionReachBudgetMsPerTick"/> of it, one home at a time, so several homes never add up in a tick. With none
    /// waiting, which is most ticks, it is one comparison.
    /// </summary>
    public static void Step()
    {
        if (spreading.Count == 0) return;
        Spread spread = spreading[0];
        // A home that was left, or a faction that stopped talking, while its reach was worked out: nobody has a use for the answer.
        if (!Find.Maps.Contains(spread.Map) || !Talks(spread.Faction) || spread.Run(RadioRulesDef.Current.factionReachBudgetMsPerTick)) spreading.RemoveAt(0);
    }

    /// <summary>
    /// One home's reach to one faction, by voice and then, with none, by a faint voice, which can stop and go on (Radio 0.580.0). It is the
    /// round's two searches (<see cref="WorkOut"/> for <see cref="ReachBy.Voice"/>, then for <see cref="ReachBy.Faint"/>) cut where they can be:
    /// after the search near home through the repeaters, which is one piece, and between any two towns of the search over the planet by HF
    /// (<see cref="HfReach.Hunt"/>). Each answer is kept as it is found, so the one before stands until then. The home's ends are those of
    /// the tick it began.
    /// </summary>
    private sealed class Spread
    {
        public readonly Map Map;
        public readonly Faction Faction;
        private readonly IReadOnlyList<RelayNode> ends;
        private readonly RadioRulesDef rules;
        private readonly PlanetTile tile;
        // Where it stands: which of the two searches, what that one found near home, and its search over the planet once begun.
        private bool faint;
        private FactionDoctorLink? near;
        private HfReach.Hunt? hunt;

        public Spread(Map map, Faction faction, IReadOnlyList<RelayNode> ends, RadioRulesDef rules)
        {
            Map = map;
            Faction = faction;
            this.ends = ends;
            this.rules = rules;
            tile = map.Tile;
        }

        /// <summary>Goes on for about this long, in milliseconds; true once both searches are done.</summary>
        public bool Run(double budgetMs)
        {
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            while (true)
            {
                if (hunt == null)
                {
                    // With no working station, or a faint voice no longer counted, the answer is "none", as WorkOut's is.
                    if (ends.Count == 0 || faint && !SpeechLines.ByWords)
                    {
                        if (Keep(null)) return true;
                        continue;
                    }
                    near = Search(Map, tile, ends, rules, Faction, AskFor.Talk, faint);
                    if (!Enough(near, Faction, rules)) hunt = new HfReach.Hunt(ends, rules, faction => Asks(faction, Faction, AskFor.Talk), null, faint);
                    else if (Keep(near)) return true;
                }
                else
                {
                    if (!hunt.Run(budgetMs - System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds)) return false;
                    if (Keep(Better(near, hunt.Found, rules))) return true;
                }
                if (System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds >= budgetMs) return false;
            }
        }

        /// <summary>Keeps one search's answer, as <see cref="WorkOut"/> does; true when the whole is over, false when the faint voice is still
        /// to look for.</summary>
        private bool Keep(FactionDoctorLink? found)
        {
            // A town that fell or changed hands while it was weighed: nothing is kept, and whoever asks next works it out afresh.
            if (found is { } link && (link.Settlement.Destroyed || link.Settlement.Faction != Faction)) return true;
            Kept((Map, Faction, AskFor.Talk, faint ? ReachBy.Faint : ReachBy.Voice), found);
            // Radio 0.178.0: and its faint line where it has no better, so that no list of every faction has them all to look for at once.
            if (found != null || faint || !SpeechLines.ByWords) return true;
            faint = true;
            near = null;
            hunt = null;
            return false;
        }
    }

    /// <summary>
    /// The settlement of a faction that would help now that this place reaches by radio, allies first, or null. <paramref name="origin"/> is
    /// the map or convoy searched for, kept a while; <paramref name="froms"/> its radio's ends, tried in turn until one reaches.
    /// </summary>
    public static FactionDoctorLink? Reach(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms) =>
        On ? ReachFor(origin, tile, froms, null, AskFor.Help, ReachBy.Voice) : null;

    /// <summary>
    /// The settlement of a faction that is not hostile and has radio, that this place reaches, to talk with (Radio 0.29.0: a radio friend),
    /// allies first; or of <paramref name="only"/> that faction. Kept a while, as the doctors' search is.
    /// </summary>
    /// <para>Radio 0.89.0: with <see cref="ReachBy.Digital"/>, a settlement no voice reaches may still be reached directly by weak-signal digital
    /// (short requests and the logbook only, never talk); the link's mode then says so. Radio 0.137.0: or by Morse before it.</para>
    public static FactionDoctorLink? ReachToTalk(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only = null,
        ReachBy by = ReachBy.Voice) =>
        ReachFor(origin, tile, froms, only, AskFor.Talk, by);

    /// <summary>A hostile faction's settlement this map's stations reach, to parley (Radio 0.138.0, HP4): by voice, or by Morse.</summary>
    public static FactionDoctorLink? ReachToParley(Map map, Faction faction, ReachBy by) =>
        ReachToParley(map, map.Tile, () => CallEnds(map), faction, by);

    /// <summary>The same from any other radio at home (Radio 0.139.0: a vehicle's).</summary>
    public static FactionDoctorLink? ReachToParley(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction faction, ReachBy by) =>
        ReachFor(origin, tile, froms, faction, AskFor.Parley, by);

    /// <summary>Whether a faction would talk now: not hostile, not hidden or defeated, keeping a radio (its settlements' kit, Radio 0.77.0).</summary>
    public static bool Talks(Faction faction) =>
        !faction.IsPlayer && !faction.Hidden && !faction.defeated && SettlementRadios.HasRadio(faction) && StandingOf(faction) != FactionStanding.Hostile;

    /// <summary>
    /// By voice, over the ground (kept a while), or by satellite (Radio 0.139.0, kept a far shorter one, as a satellite moves on) where the ground has
    /// no clean line; Morse and digital only where no voice reaches.
    /// </summary>
    private static FactionDoctorLink? ReachFor(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only, AskFor ask,
        ReachBy by)
    {
        var rules = RadioRulesDef.Current;
        FactionDoctorLink? voice = OverGround(origin, tile, froms, only, ask, ReachBy.Voice, rules);
        if (!Enough(voice, only, rules))
            voice = Better(voice, SatelliteReach.Best(origin, froms, only, ask, faction => Asks(faction, only, ask)), rules);
        if (voice != null) return voice;
        FactionDoctorLink? found = by != ReachBy.Voice ? OverGround(origin, tile, froms, only, ask, by, rules)
            : SpeechLines.ByWords ? OverGround(origin, tile, froms, only, ask, ReachBy.Faint, rules) : null;
        // Radio 0.178.0: a faint voice by satellite, before digital's few words at a time.
        if (SpeechLines.ByWords && (found == null || found.Mode is { modem: not null }))
            found = SatelliteReach.Best(origin, froms, only, ask, faction => Asks(faction, only, ask), faint: true) ?? found;
        return found;
    }

    private static FactionDoctorLink? OverGround(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only, AskFor ask,
        ReachBy by, RadioRulesDef rules)
    {
        var key = (origin, only, ask, by);
        // Radio 0.177.0: a faint line kept from before the player changed how links run is looked for again.
        if (reach.TryGet(key, out FactionDoctorLink? held, rules.factionReachKeepTicks) && (SpeechLines.ByWords || held == null || held.MarginDb >= rules.workableDb))
            return held != null && Asks(held.Faction, only, ask) ? held : null;
        return WorkOut(key, tile, froms(), rules);
    }

    /// <summary>Whether nothing further off could be better: a clean line, to the faction asked for or to an ally.</summary>
    private static bool Enough(FactionDoctorLink? near, Faction? only, RadioRulesDef rules) =>
        near != null && near.MarginDb >= rules.cleanDb && (only != null || StandingOf(near.Faction) == FactionStanding.Ally);

    /// <summary>The better of a near line and a farther one: an ally before any other, then the near one while it is clean, then the most to spare.</summary>
    private static FactionDoctorLink? Better(FactionDoctorLink? near, FactionDoctorLink? far, RadioRulesDef rules)
    {
        if (near == null || far == null) return near ?? far;
        bool nearAlly = StandingOf(near.Faction) == FactionStanding.Ally, farAlly = StandingOf(far.Faction) == FactionStanding.Ally;
        if (nearAlly != farAlly) return nearAlly ? near : far;
        return near.MarginDb >= rules.cleanDb || near.MarginDb >= far.MarginDb ? near : far;
    }

    /// <summary>The searches round antennas others are on (Radio 0.138.0, HP1), kept a rare tick; the key's last part says which are free.</summary>
    private static readonly Phobos.Framework.Persistence.TickCache<(Map Map, Faction Faction, ReachBy By, int Which), FactionDoctorLink?> around = new(EndsKeepTicks, 128);

    /// <summary>
    /// The best way to a faction through the antennas nobody else is on (Radio 0.138.0, HP1; <see cref="RadioOnAir"/>), for a call whose own best
    /// antenna is taken: by voice, else by what <paramref name="by"/> adds, as <see cref="ReachToTalk"/>. Null when none reaches.
    /// <para>Radio 0.250.1 (MC11): with <paramref name="through"/>, only the antennas of those stations, the ones a call can pass into.</para>
    /// </summary>
    public static FactionDoctorLink? ReachAround(Map map, Faction faction, ReachBy by, Pawn? caller, ICollection<Thing>? through = null)
    {
        List<RelayNode> free = RadioOnAir.Free(map, CallEnds(map), caller);
        if (through != null) free.RemoveAll(end => !through.Contains(end.End.Thing));
        if (free.Count == 0) return null;
        // Which are free, not only how many: one may be let go as another is taken.
        int which = free.Count;
        foreach (RelayNode end in free) which = Gen.HashCombineInt(which, end.End.Cell.GetHashCode());
        var key = (map, faction, by, which);
        if (around.TryGet(key, out FactionDoctorLink? kept)) return kept;
        RadioRulesDef rules = RadioRulesDef.Current;
        AskFor ask = Talks(faction) ? AskFor.Talk : AskFor.Parley;
        FactionDoctorLink? found = SearchVoice(map, map.Tile, free, rules, faction, ask);
        if (!Enough(found, faction, rules)) found = Better(found, SatelliteReach.Best((map, which), () => free, faction, ask, other => Asks(other, faction, ask)), rules);
        if (found == null && by == ReachBy.MorseThenDigital) found = SearchMorse(free, rules, faction, ask);
        found ??= SearchFaint((map, which), map.Tile, free, rules, faction, ask);
        if (found == null && SpeechLines.ByWords)
            found = SatelliteReach.Best((map, which), () => free, faction, ask, other => Asks(other, faction, ask), faint: true);
        if (found == null && by != ReachBy.Voice && ask == AskFor.Talk) found = SearchDigital(free, rules, faction);
        around.Set(key, found);
        return found;
    }

    /// <summary>One search, its answer kept. A voice search looks near home through the relays and over the planet by HF; the others look only for
    /// what they add.</summary>
    private static FactionDoctorLink? WorkOut((object origin, Faction? only, AskFor ask, ReachBy by) key, PlanetTile tile, IReadOnlyList<RelayNode> ends,
        RadioRulesDef rules)
    {
        FactionDoctorLink? found = null;
        if (ends.Count > 0)
        {
            found = key.by switch
            {
                ReachBy.Voice => SearchVoice(key.origin, tile, ends, rules, key.only, key.ask),
                ReachBy.Faint => SearchFaint(key.origin, tile, ends, rules, key.only, key.ask),
                // Radio 0.177.0: Morse, where everything gets through; then a faint voice, where most does; then digital, a few words at a time.
                ReachBy.MorseThenDigital => SearchMorse(ends, rules, key.only, key.ask) ?? SearchFaint(key.origin, tile, ends, rules, key.only, key.ask)
                    ?? (key.ask == AskFor.Parley ? null : SearchDigital(ends, rules, key.only)),
                _ => SearchFaint(key.origin, tile, ends, rules, key.only, key.ask) ?? SearchDigital(ends, rules, key.only),
            };
        }
        Kept(key, found);
        return found;
    }

    /// <summary>Keeps a search's answer for the rules' while, and writes what a home heard of a faction into its history: the one place both a
    /// search done at once and one spread over ticks (<see cref="Spread"/>) end in.</summary>
    private static void Kept((object origin, Faction? only, AskFor ask, ReachBy by) key, FactionDoctorLink? found)
    {
        reach.Set(key, found);
        // Radio 0.215.0 (docs/development/history-views.md, HV4): what a home heard of a faction, as it was looked for anyway. A faint line counts as one.
        if (key is { origin: Map home, only: { } faction, ask: AskFor.Talk, by: ReachBy.Voice or ReachBy.Faint }) SignalBook.Note(SignalBook.Town(home, faction), found?.MarginDb);
    }

    /// <summary>Whether a search may ring this faction: the one asked for or any; one that talks, for help on terms it allows now, or hostile and
    /// open to a parley.</summary>
    private static bool Asks(Faction faction, Faction? only, AskFor ask) => (only == null || faction == only) && ask switch
    {
        AskFor.Help => Talks(faction) && TermsOf(faction) != FactionTerms.Refused,
        AskFor.Parley => RadioParley.Answers(faction),
        _ => Talks(faction),
    };

    /// <summary>
    /// By voice: near home through the relays first, kept when its line is clean, since nothing beyond could be better to the ear and help from
    /// near comes sooner; else the better of it and the best HF reaches anywhere, an ally before any other.
    /// </summary>
    private static FactionDoctorLink? SearchVoice(object origin, PlanetTile tile, IReadOnlyList<RelayNode> ends, RadioRulesDef rules, Faction? only, AskFor ask,
        bool faint = false)
    {
        FactionDoctorLink? near = Search(origin, tile, ends, rules, only, ask, faint);
        return Enough(near, only, rules) ? near : Better(near, HfReach.Best(ends, rules, faction => Asks(faction, only, ask), faint: faint), rules);
    }

    /// <summary>
    /// A voice line too weak to be workable (Radio 0.177.0; docs/development/radio-data-links.md, slice 7 part 3), or null: only while words are counted, as
    /// the call is then as good as the words that get through. Asked only when no better voice was found, so it costs one more search, kept as long.
    /// </summary>
    private static FactionDoctorLink? SearchFaint(object origin, PlanetTile tile, IReadOnlyList<RelayNode> ends, RadioRulesDef rules, Faction? only, AskFor ask) =>
        SpeechLines.ByWords ? SearchVoice(origin, tile, ends, rules, only, ask, faint: true) : null;

    /// <summary>
    /// The settlements a search near a place looks at: those within the rules' <see cref="RadioRulesDef.factionSearchTiles"/>; from an aircraft in
    /// flight (Radio 0.139.0), as far as its own radio horizon, no more than <see cref="RadioRulesDef.factionSearchAirTiles"/>, and of each faction
    /// only the nearest few, since hundreds may lie beneath one.
    /// </summary>
    private static IEnumerable<Settlement> TownsNear(PlanetTile tile, RelayNode from, RadioRulesDef rules, System.Predicate<Faction> asks)
    {
        float reach = rules.factionSearchTiles;
        if (from.Airborne)
            reach = UnityEngine.Mathf.Clamp((float)(Propagation.RadioHorizonMetres(from.End.AntennaHeightMetres + from.SiteMetres, 0) / rules.metresPerWorldTile),
                reach, UnityEngine.Mathf.Max(reach, rules.factionSearchAirTiles));
        var near = new List<(Settlement Town, float Tiles)>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || !asks(faction)) continue;
            float tiles = SpacePath.GroundTilesApart(tile, settlement.Tile, rules);
            if (tiles <= reach && SettlementRadios.Talks(settlement)) near.Add((settlement, tiles));
        }
        return from.Airborne
            ? near.GroupBy(place => place.Town.Faction).SelectMany(towns => towns.OrderBy(place => place.Tiles).Take(rules.factionSearchAirTowns)).Select(place => place.Town)
            : near.Select(place => place.Town);
    }

    private static FactionDoctorLink? Search(object origin, PlanetTile tile, IReadOnlyList<RelayNode> froms, RadioRulesDef rules, Faction? only, AskFor ask,
        bool faint)
    {
        var allies = new List<RelayNode>();
        var others = new List<RelayNode>();
        foreach (Settlement settlement in TownsNear(tile, froms[0], rules, faction => Asks(faction, only, ask)))
        {
            if (EndOf(settlement) is not { } end) continue;
            (StandingOf(settlement.Faction) == FactionStanding.Ally ? allies : others).Add(end);
        }
        if (allies.Count == 0 && others.Count == 0) return null;
        List<RelayNode> relays = RelayNodes.All().ToList();
        object holder = (origin, ask == AskFor.Help ? "PhobosRadioFactionDoctor" : "PhobosRadioTalk");
        foreach (List<RelayNode> targets in new[] { allies, others })
        {
            if (targets.Count == 0) continue;
            // Radio 0.137.0: the best chain over every end at once, where it was the first end that reached at all.
            if (RelayNodes.BestChain(froms, targets, relays, leaseHolder: holder, faint: faint) is not { } chain) continue;
            RelayNode reached = chain.nodes[chain.chain.Path[chain.chain.Path.Count - 1]];
            if (reached.Owner is not Settlement settlement || settlement.Faction is not { } faction) continue;
            // The first hop's band and mode, for the QSL card (Radio 0.62.0): one more look at a hop the search just weighed, once
            // a search, which is kept the rules' while.
            LinkEvaluation? first = chain.chain.Path.Count > 1
                ? RelayNodes.OnAir(chain.nodes[chain.chain.Path[0]], chain.nodes[chain.chain.Path[1]], rules)
                : null;
            // Radio 0.94.0: and where relays carry it, the last hop, for what the settlement hears of the call (its card's report):
            // one more look, once a search.
            int hops = chain.chain.Path.Count;
            LinkEvaluation? last = hops > 2
                ? RelayNodes.OnAir(chain.nodes[chain.chain.Path[hops - 2]], chain.nodes[chain.chain.Path[hops - 1]], rules)
                : null;
            // Radio 0.151.0: a call that leaves by microwave is on the air only where the last relay calls the town.
            return new FactionDoctorLink(faction, settlement, chain.chain.WorstMarginDb, (first ?? last)?.Band, (first ?? last)?.Mode, chain.chain.Relays)
                .WithOurEnd(first).WithTheirEnd(last);
        }
        return null;
    }

    /// <summary>
    /// A settlement of a faction that talks, reached directly by weak-signal digital from an end that can send it (Radio 0.89.0;
    /// docs/development/radio-hf-upgrades.md): allies first, then the best margin, anywhere on the planet since Radio 0.137.0. A settlement's HF set
    /// decodes digital (an agent default: any settlement radio with an HF band). No relays carry it. Asked only when voice found none, for requests.
    /// </summary>
    private static FactionDoctorLink? SearchDigital(IReadOnlyList<RelayNode> froms, RadioRulesDef rules, Faction? only)
    {
        if (RadioDigital.Mode is not { } digital) return null;
        // Radio 0.95.0: asked of the end, so a vehicle's HF set answers for itself and its VHF radio is never taken for a modem.
        FactionDoctorLink? best = HfReach.Best(froms.Where(from => RadioDigital.Can(from.End)).ToList(), rules, faction => Asks(faction, only, AskFor.Talk), digital);
        if (best != null && Seen.Wants("radio.digital-faction", null))
            Seen.Note("radio.digital-faction", null, best.Faction.Name + ", " + best.MarginDb.ToString("0") + " dB by digital");
        return best;
    }

    /// <summary>The same by Morse (Radio 0.137.0), from an end with a key: the whole call goes through, keyed by hand (<see cref="RadioMorse"/>).</summary>
    private static FactionDoctorLink? SearchMorse(IReadOnlyList<RelayNode> froms, RadioRulesDef rules, Faction? only, AskFor ask) =>
        RadioMorse.Mode is { } morse
            ? HfReach.Best(froms.Where(from => RadioMorse.Can(from.End)).ToList(), rules, faction => Asks(faction, only, ask), morse)
            : null;

    /// <summary>The rules' settlement radio as a far end on no settlement (Radio 0.70.0: a rare station's).</summary>
    public static RadioEndpoint? RemoteEnd() => SettlementRadios.EndFor(RadioAdviceDefOf.PhobosRadio_SettlementRadio);

    /// <summary>A settlement's radio as the end of a search: its faction's kit on its tile (Radio 0.77.0), or null when it keeps none.</summary>
    internal static RelayNode? EndOf(Settlement settlement) => SettlementRadios.EndOf(settlement);
}
