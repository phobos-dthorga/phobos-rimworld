using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Skills;
using Phobos.Radio.Physics;
using Phobos.Radio.Work;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

// Advice by radio (Radio 0.23.0; docs/development/radio-advice-and-relays.md, the owner's cards of 26 Nov 2026). A colonist doing a job a
// RadioAdviceDef names is talked through it by a more skilled colonist in radio touch: half the skill gap on a workable or clean link, a
// quarter on a marginal one (AdviceRule). What the lift does to the work is D'thorga Framework's skill lift (Phobos.Framework.Skills); this
// file finds the adviser, keeps the calls and books the adviser's time. Nothing here is saved: a call is worked out again after a load.
// Since Radio 0.26.0 (the owner's cards of 27 Nov 2026) the carer learns the skill half again as fast while a call is live (the Elmer), the
// adviser gains a little Social, and when no colonist can help, another faction's doctor may (FactionDoctors, whose terms are saved).

/// <summary>Where the adviser takes the call: in bed on a hand-held, standing where they are with one, or at a radio station's desk.</summary>
public enum AdvicePlace
{
    InBed,
    InPlace,
    AtDesk,
    /// <summary>At another faction's settlement (Radio 0.26.0): their doctor, never on the player's maps.</summary>
    Afar,
    /// <summary>A visiting healer on the carer's map, asked to stay by (Radio 0.81.0, RN49): no radio on either side.</summary>
    InPerson,
}

/// <summary>A home a person off the map reaches by radio: its map, the link's margin, and what the person reaches it through.</summary>
public readonly record struct RemoteHome(double MarginDb, Map Home, bool Morse = false, bool Digital = false)
{
    /// <summary>Whether speech goes over it: not Morse, not digital (Radio 0.89.0).</summary>
    public bool Speech => !Morse && !Digital;
}

/// <summary>
/// Something that can say which colonies a person off the map reaches by radio: the Vehicle Framework tie-in, for convoys. Since Radio
/// 0.24.1 a lazy list, the colony reached first before the others, so a caller that stops at the first that helps asks no more.
/// </summary>
public interface IRemoteReachSource
{
    IEnumerable<RemoteHome> Homes(Pawn pawn);

    /// <summary>Whether a map with no station of the player's still has a way home for those on it (Radio 0.25.0: a cross-band vehicle).</summary>
    bool Serves(Map map) => false;

    /// <summary>
    /// This person's own end between world tiles, for a call that searches its own chain (Radio 0.26.0: another faction's doctor), and the
    /// margin of any hop before it (a hand-held to a cross-band vehicle); null with none.
    /// </summary>
    (RelayNode End, double HopMarginDb)? WorldEnd(Pawn pawn) => null;

    /// <summary>
    /// Every end this person can call from between world tiles (Radio 0.92.0: a convoy's VHF radio and its vehicles' HF set), the one
    /// <see cref="WorldEnd"/> names first; null when the source knows only that one.
    /// </summary>
    IReadOnlyList<RelayNode>? WorldEnds(Pawn pawn) => null;

    /// <summary>The station at home a person on a map reaches through a vehicle's radio there, or null (Radio 0.141.0): it may carry their call on.</summary>
    Thing? Station(Pawn pawn) => null;

    /// <summary>The world tile a person on no map and in no caravan is over (Radio 0.139.0: aboard an aircraft in flight); invalid when not known.</summary>
    PlanetTile TileOf(Pawn pawn) => PlanetTile.Invalid;
}

/// <summary>Where a person off the map reaches home by radio, when a tie-in can say (Radio 0.23.0): a convoy's reach home.</summary>
public static class RemoteReach
{
    private static IRemoteReachSource? source;

    public static void Register(IRemoteReachSource reachSource) => source = reachSource;

    /// <summary>The colonies this person reaches, the first reached first; asked one by one as the caller goes on.</summary>
    public static IEnumerable<RemoteHome> Of(Pawn pawn) => source?.Homes(pawn) ?? Enumerable.Empty<RemoteHome>();

    /// <summary>Whether people on this map may reach home through a tie-in, with no station of their own (Radio 0.25.0).</summary>
    public static bool Serves(Map map) => source?.Serves(map) == true;

    /// <summary>This person's end between world tiles, when a tie-in can say (Radio 0.26.0).</summary>
    public static (RelayNode End, double HopMarginDb)? WorldEndOf(Pawn pawn) => source?.WorldEnd(pawn);

    /// <summary>Every end this person can call from between tiles, or null when there is only the one <see cref="WorldEndOf"/> gives.</summary>
    public static IReadOnlyList<RelayNode>? WorldEndsOf(Pawn pawn) => source?.WorldEnds(pawn);

    /// <summary>The station at home this person reaches through a vehicle's radio on their map (Radio 0.141.0), while it stands; null with none.</summary>
    public static Thing? StationOf(Pawn pawn) => source?.Station(pawn) is { Spawned: true } station ? station : null;

    /// <summary>The world tile a person is on or over (Radio 0.139.0): the map that holds them, their caravan's, or a tie-in's answer; invalid with none.</summary>
    public static PlanetTile TileOf(Pawn pawn) => pawn.MapHeld?.Tile ?? pawn.GetCaravan()?.Tile ?? source?.TileOf(pawn) ?? PlanetTile.Invalid;
}

/// <summary>One adviser found for one carer, and what the call would lift them to.</summary>
public sealed class AdviceOffer
{
    public AdviceOffer(Pawn carer, Pawn adviser, RadioAdviceDef def, int level, LinkOutcome outcome, AdvicePlace place, Thing? station, string? aid,
        Faction? faction = null, Settlement? settlement = null, double marginDb = 0.0, bool picture = false, double speechDb = double.PositiveInfinity)
    {
        WorkPace = SpeechLines.WorkPace(speechDb, RadioRulesDef.Current);
        SpeechDb = speechDb;
        Picture = picture;
        Faction = faction;
        Settlement = settlement;
        MarginDb = marginDb;
        Carer = carer;
        Adviser = adviser;
        Def = def;
        Level = level;
        Outcome = outcome;
        Place = place;
        Station = station;
        Aid = aid != null;
        // Radio 0.81.0 (RN49): a visiting healer talks the carer through in person, not by radio.
        Reason = faction != null
            ? (place == AdvicePlace.InPerson
                ? (aid != null ? "PhobosRadioWoM_ReasonInPersonAid" : "PhobosRadioWoM_ReasonInPerson")
                : (aid != null ? "PhobosRadioAdvice_ReasonFactionAid" : "PhobosRadioAdvice_ReasonFaction")).Translate(adviser.LabelShort.Named("ADVISER"),
                faction.Name.Named("FACTION"), def.skill.label.Named("SKILL"),
                (place == AdvicePlace.InPerson ? SkillLifts.OwnLevel(adviser, def.skill) : FactionDoctors.Counted(faction, SkillLifts.OwnLevel(adviser, def.skill), def.skill)).Named("LEVEL"),
                (aid ?? "").Named("AID")).Resolve()
            : (aid != null ? "PhobosRadioAdvice_ReasonAid" : "PhobosRadioAdvice_Reason").Translate(adviser.LabelShort.Named("ADVISER"),
                def.skill.label.Named("SKILL"), SkillLifts.OwnLevel(adviser, def.skill).Named("LEVEL"), (aid ?? "").Named("AID"))
                .Resolve();
    }

    /// <summary>Whether the slow-scan camera kit's picture helps this call (Radio 0.39.0).</summary>
    public bool Picture { get; }
    /// <summary>Another faction whose doctor this is (Radio 0.26.0), or null for a colonist.</summary>
    public Faction? Faction { get; }
    /// <summary>The settlement that faction's doctor answers from, and the link's margin (Radio 0.38.0: its QSL card).</summary>
    public Settlement? Settlement { get; }
    public double MarginDb { get; }
    /// <summary>What the worse of the call's two links has to spare as speech (Radio 0.177.0): endless in person, and no number by Morse.</summary>
    public double SpeechDb { get; }
    /// <summary>The pace of the carer's work while talked through: every step is spoken, and on a weak line said again (Radio 0.177.0).</summary>
    public float WorkPace { get; }
    /// <summary>The whole link to that settlement (Radio 0.62.0): its band, mode and relays, for the QSL card.</summary>
    public FactionDoctorLink? Link { get; init; }

    public Pawn Carer { get; }
    public Pawn Adviser { get; }
    public RadioAdviceDef Def { get; }
    public int Level { get; }
    public LinkOutcome Outcome { get; }
    public AdvicePlace Place { get; }
    public Thing? Station { get; }
    public bool Aid { get; }
    /// <summary>One line naming who helps, for stat explanations and buttons.</summary>
    public string Reason { get; }
}

/// <summary>A call in progress for a job on a map: live once the adviser is on the radio.</summary>
public sealed class AdviceCall
{
    public AdviceCall(AdviceOffer offer) => Offer = offer;

    public AdviceOffer Offer { get; }
    public bool Live { get; set; }
}

/// <summary>
/// Advice by radio: who can talk whom through what, the calls in progress, and D'thorga Framework's skill-lift source.
/// <para>Cost: nothing each tick. Every <see cref="RadioRulesDef.adviceLookTicks"/> (60) the colonists on maps with a station are looked at: a
/// set lookup on each one's job, and a search of the colony for an adviser only for one doing a job a Def names, at most once every
/// <see cref="RadioRulesDef.adviceRetryTicks"/> (250) each. A search reads the radio net's last pass; it never works a link out. A stat read
/// of a lifted stat costs two dictionary lookups, and for a person off the map an offer kept for 250 ticks.</para>
/// </summary>
public static class RadioAdvice
{
    private static readonly List<RadioAdviceDef> defs = new();
    private static readonly Dictionary<JobDef, List<RadioAdviceDef>> byJob = new();
    private static readonly Dictionary<string, List<RadioAdviceDef>> byAct = new();
    private static readonly Dictionary<Pawn, AdviceCall> calls = new();
    /// <summary>A copy of one map's free colonists for <see cref="Look"/> to walk (Radio 0.97.2): ending or starting a job there can change
    /// the game's own list mid-walk. Reused, so the look allocates nothing.</summary>
    private static readonly List<Pawn> colonistsScratch = new();
    private static readonly Dictionary<Pawn, AdviceCall> byAdviser = new();
    private static readonly Dictionary<Pawn, int> nextTry = new();
    /// <summary>Each carer's offer for an act, kept the rules' adviceOfferKeepTicks (passed at each ask).</summary>
    private static readonly Phobos.Framework.Persistence.TickCache<(Pawn, RadioAdviceDef), AdviceOffer?> offers = new(GenDate.TicksPerHour, 256);
    private static readonly Dictionary<(Pawn, RadioAdviceDef), int> lastSaid = new();
    private static AdviceOffer? tradeShown;
    private static bool ready;

    /// <summary>A day between two messages about the same carer and act on the road (agent default), so a convoy's tends do not flood.</summary>
    private const int SayAgainTicks = GenDate.TicksPerDay;

    public static readonly ISkillLiftSource Source = new AdviceLiftSource();

    /// <summary>Indexes the Defs, registers with D'thorga Framework and lifts the Defs' stats. Once, at start-up.</summary>
    public static void Init()
    {
        if (ready) return;
        ready = true;
        foreach (RadioAdviceDef def in DefDatabase<RadioAdviceDef>.AllDefsListForReading)
        {
            defs.Add(def);
            foreach (JobDef job in def.jobs)
            {
                if (!byJob.TryGetValue(job, out var list)) byJob[job] = list = new List<RadioAdviceDef>();
                list.Add(def);
            }
            if (!byAct.TryGetValue(def.act, out var acts)) byAct[def.act] = acts = new List<RadioAdviceDef>();
            acts.Add(def);
            foreach (StatDef stat in def.liftedStats) SkillLifts.LiftStat(stat, def.skill, def.act, slows: false);
            foreach (StatDef stat in def.slowedStats) SkillLifts.LiftStat(stat, def.skill, def.act, slows: true);
        }
        if (defs.Count > 0) SkillLifts.Register(Source);
    }

    public static IReadOnlyList<RadioAdviceDef> Defs => defs;

    /// <summary>Whether a kind of advice is on: always, unless it has its own switch and the player has turned it off.</summary>
    public static bool Enabled(RadioAdviceDef def) => !def.ownSetting || !RadioMod.Settings.adviceOff.Contains(def.defName);

    /// <summary>The call a carer is on, or null.</summary>
    public static AdviceCall? CallOf(Pawn carer) => calls.TryGetValue(carer, out var call) ? call : null;

    /// <summary>The call an adviser is giving, or null.</summary>
    public static AdviceCall? CallBy(Pawn adviser) => byAdviser.TryGetValue(adviser, out var call) ? call : null;

    public static void Clear()
    {
        calls.Clear();
        byAdviser.Clear();
        nextTry.Clear();
        offers.Empty();
        lastSaid.Clear();
        tradeShown = null;
        SkillLifts.ClearTeaching();
        FactionDoctors.Clear();
    }

    // ---- Finding an adviser ----

    /// <summary>
    /// The best adviser for a carer now, or null: free, more skilled, with the work switched on, and in radio touch with the carer: both
    /// served by the same map's stations (the adviser's hand-held, or the adviser at a station's desk), or, for a carer off the map, the
    /// convoy's reach home and the adviser's radio there. The worse of the two links decides the share. Changes nothing.
    /// </summary>
    public static AdviceOffer? Seek(Pawn carer, RadioAdviceDef def)
    {
        if (!Enabled(def) || carer.skills == null) return null;
        // Radio 0.81.0 (RN49): when nobody by radio can help, a visiting healer asked to stay by, in person.
        return SeekByRadio(carer, def) ?? (carer.Spawned ? SeekInPerson(carer, def) : null);
    }

    /// <summary>
    /// A visiting healer on the carer's map, asked to stay by (Radio 0.81.0, RN49), for medicine another faction's doctor could give: awake and
    /// well, on no other call, on their faction's terms, more skilled than the carer; in person, so on a clean line. Or null.
    /// </summary>
    private static AdviceOffer? SeekInPerson(Pawn carer, RadioAdviceDef def)
    {
        if (!def.fromFactions || def.trade || def.skill != SkillDefOf.Medicine) return null;
        if (RadioHealers.On(carer.Map) is not { } healer || healer == carer || byAdviser.ContainsKey(healer) || healer.Faction is not { } faction) return null;
        if (healer.Downed || !healer.Awake() || healer.InMentalState || FactionDoctors.TermsOf(faction) == FactionTerms.Refused) return null;
        var rules = RadioRulesDef.Current;
        int own = SkillLifts.OwnLevel(carer, def.skill);
        double aidShare = AidShare(carer, def, LinkOutcome.Clean, out string? aid, out bool picture);
        int level = AdviceRule.EffectiveLevel(own, SkillLifts.OwnLevel(healer, def.skill),
            SpeechLines.AdviceShare(LinkOutcome.Clean, double.PositiveInfinity, aidShare, rules));
        return level <= own ? null : new AdviceOffer(carer, healer, def, level, LinkOutcome.Clean, AdvicePlace.InPerson, null, aid, faction, picture: picture);
    }

    /// <summary>The best adviser by radio for a carer now (before Radio 0.81.0, the whole of <see cref="Seek"/>), or null.</summary>
    private static AdviceOffer? SeekByRadio(Pawn carer, RadioAdviceDef def)
    {
        var rules = RadioRulesDef.Current;
        if (carer.Spawned)
        {
            var net = RadioNet.For(carer.Map);
            if (net.ServedBy(carer) != null && net.TryGetBest(carer, out var link) && link != null)
            {
                Map map = carer.Map;
                LinkOutcome own = link.Budget.Outcome;
                double spare = link.MarginDb;
                return SeekAt(carer, def, map, own, spare) ?? SeekFaction(carer, def, map, map.Tile, () => FactionDoctors.CallEnds(map), own, spare);
            }
            // Radio 0.25.0: no station of theirs serves them (a camp, a site): through a cross-band vehicle on the map, as from a convoy.
        }
        // Off the map: the colony the convoy reaches first, then (Radio 0.24.1) each other colony it reaches, through a repeater station
        // among the relays, until one has someone who can help. The others are asked only when the first could not help.
        foreach (RemoteHome remote in RemoteReach.Of(carer))
        {
            // Radio 0.40.0: by Morse, advice is held to a marginal link's share (the owner's card: a quarter).
            // Radio 0.89.0: digital carries no advice at all (the owner's card: in touch, the logbook and requests only).
            if (remote.Digital) continue;
            LinkOutcome outcome = rules.MarginBands.Classify(remote.MarginDb);
            if (remote.Morse) outcome = AdviceRule.Worse(outcome, LinkOutcome.Marginal);
            if (SeekAt(carer, def, remote.Home, outcome, remote.Morse ? double.NaN : remote.MarginDb) is { } offer) return offer;
        }
        // Radio 0.26.0: nobody at any colony in reach can help: another faction's doctor, from the convoy's radio or the cross-band vehicle.
        if (def.fromFactions && FactionDoctors.On && RemoteReach.WorldEndOf(carer) is { } end)
        {
            LinkOutcome hop = double.IsPositiveInfinity(end.HopMarginDb) ? LinkOutcome.Clean : rules.MarginBands.Classify(end.HopMarginDb);
            // Radio 0.92.0: from every end the carer has (a convoy's VHF radio, then its HF set), the first that reaches.
            return SeekFaction(carer, def, end.End.Owner, end.End.Tile, () => RemoteReach.WorldEndsOf(carer) ?? new[] { end.End }, hop, end.HopMarginDb);
        }
        return null;
    }

    /// <summary>
    /// Another faction's doctor for a carer no colonist can help (Radio 0.26.0), or null: a settlement in reach of <paramref name="origin"/>'s
    /// radio whose faction would help now, a doctor made for it, free of another call, who knows more than the carer.
    /// </summary>
    private static AdviceOffer? SeekFaction(Pawn carer, RadioAdviceDef def, object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms,
        LinkOutcome carerOutcome, double carerDb)
    {
        if (!def.fromFactions || !FactionDoctors.On || carerOutcome == LinkOutcome.NoContact) return null;
        if (FactionDoctors.Reach(origin, tile, froms) is not { } link || FactionDoctors.HelperOf(link.Faction, def.skill) is not { } doctor) return null;
        if (byAdviser.ContainsKey(doctor)) return null;
        var rules = RadioRulesDef.Current;
        int own = SkillLifts.OwnLevel(carer, def.skill);
        var outcome = AdviceRule.Worse(carerOutcome, rules.MarginBands.Classify(link.MarginDb));
        double speechDb = SpeechRule.Worse(carerDb, SpeechLines.Speech(link.Mode) ? link.MarginDb : double.NaN);
        double aidShare = AidShare(carer, def, outcome, out string? aid, out bool picture);
        int level = AdviceRule.EffectiveLevel(own, FactionDoctors.Counted(link.Faction, SkillLifts.OwnLevel(doctor, def.skill), def.skill),
            SpeechLines.AdviceShare(outcome, speechDb, aidShare, rules));
        return level <= own ? null : new AdviceOffer(carer, doctor, def, level, outcome, AdvicePlace.Afar, null, aid, link.Faction, link.Settlement, link.MarginDb,
            picture, speechDb) { Link = link };
    }

    /// <summary>The best adviser at one colony for a carer whose own link there has this outcome and this much to spare as speech, or null.</summary>
    private static AdviceOffer? SeekAt(Pawn carer, RadioAdviceDef def, Map home, LinkOutcome carerOutcome, double carerDb)
    {
        var rules = RadioRulesDef.Current;
        if (carerOutcome == LinkOutcome.NoContact) return null;
        int own = SkillLifts.OwnLevel(carer, def.skill);
        // At most what every aid at hand could add on a clean link, for the first look over the colony (Radio 0.39.0: the picture too).
        double mostShare = SpeechLines.AdviceShare(LinkOutcome.Clean, double.PositiveInfinity, AidShare(carer, def, LinkOutcome.Clean, out _, out _), rules);
        var homeNet = RadioNet.For(home);
        AdviceOffer? best = null;
        float bestDistance = float.MaxValue;
        foreach (Pawn adviser in home.mapPawns.FreeColonistsSpawned)
        {
            if (adviser == carer || !Eligible(adviser, def)) continue;
            int theirs = SkillLifts.OwnLevel(adviser, def.skill);
            if (AdviceRule.EffectiveLevel(own, theirs, mostShare) <= own) continue;
            AdvicePlace place;
            Thing? station = null;
            LinkOutcome theirOutcome;
            double theirDb = double.PositiveInfinity;
            float distance = 0f;
            if (homeNet.ServedBy(adviser) != null && homeNet.TryGetBest(adviser, out var theirLink) && theirLink != null)
            {
                theirOutcome = theirLink.Budget.Outcome;
                theirDb = theirLink.MarginDb;
                place = adviser.InBed() ? AdvicePlace.InBed : AdvicePlace.InPlace;
            }
            else if (!def.trade && !adviser.InBed() && Interruptible(adviser) && NearestDesk(adviser, homeNet) is { } desk)
            {
                // At the desk, the station itself carries the call: the adviser's end is as good as the station's.
                station = desk;
                theirOutcome = LinkOutcome.Clean;
                place = AdvicePlace.AtDesk;
                distance = adviser.Position.DistanceTo(desk.Position);
            }
            else continue;
            var outcome = AdviceRule.Worse(carerOutcome, theirOutcome);
            double aidShare = AidShare(carer, def, outcome, out string? aid, out bool picture);
            double speechDb = SpeechRule.Worse(carerDb, theirDb);
            int level = AdviceRule.EffectiveLevel(own, theirs, SpeechLines.AdviceShare(outcome, speechDb, aidShare, rules));
            if (level <= own) continue;
            if (best != null && (level < best.Level || level == best.Level && distance >= bestDistance)) continue;
            best = new AdviceOffer(carer, adviser, def, level, outcome, place, station, aid, picture: picture, speechDb: speechDb);
            bestDistance = distance;
        }
        return best;
    }

    /// <summary>An offer for a carer and act, kept a short while (an act with no job asks many times in a moment).</summary>
    private static AdviceOffer? Offer(Pawn carer, RadioAdviceDef def)
    {
        if (offers.TryGet((carer, def), out AdviceOffer? held, RadioRulesDef.Current.adviceOfferKeepTicks)) return held;
        AdviceOffer? offer = Seek(carer, def);
        offers.Set((carer, def), offer);
        return offer;
    }

    /// <summary>Whether a colonist can take a call now: awake, able to talk and hear, not drafted or in a lord's duty, with the work switched
    /// on, on no other call, and doing nothing more urgent (in bed counts as free: the call needs no job there).</summary>
    public static bool Eligible(Pawn adviser, RadioAdviceDef def)
    {
        if (!RadioUsers.FreeForCall(adviser)) return false;
        if (def.workType != null)
        {
            if (adviser.WorkTypeIsDisabled(def.workType) || adviser.workSettings == null || !adviser.workSettings.WorkIsActive(def.workType)) return false;
        }
        else if (adviser.WorkTagIsDisabled(WorkTags.Social)) return false;
        // Radio 0.135.0 (OG3): on a hand-held in touch, advice runs beside the adviser's own work, unless that work is advisable itself.
        return adviser.InBed() || Interruptible(adviser)
            || (RadioRoutes.OnTheGo(adviser, RadioCallNeeds.LocalClose, out _) == null && !DoingAdvisableWork(adviser));
    }

    /// <summary>Whether a colonist is doing work that advice could be given on themselves (surgery, a repair): hands and mind already busy
    /// with it, so they advise no one else beside it (Radio 0.135.0).</summary>
    public static bool DoingAdvisableWork(Pawn pawn) => pawn.CurJob is { } job && byJob.ContainsKey(job.def);

    /// <summary>Whether a colonist's job may give way to a call: nothing ordered by the player, no emergency, no advice or advisable work of
    /// their own, and a job the game lets be interrupted.</summary>
    public static bool Interruptible(Pawn pawn)
    {
        Job? job = pawn.CurJob;
        if (job == null) return true;
        if (job.playerForced || job.def == RadioAdviceDefOf.PhobosRadio_AdviseByRadio || job.def == RadioAdviceDefOf.PhobosRadio_AdviseByRadioBooked) return false;
        if (byJob.ContainsKey(job.def) || job.workGiverDef is { emergency: true }) return false;
        if (job.def == JobDefOf.Ingest || job.def == JobDefOf.LayDown) return false;
        return job.def.casualInterruptible;
    }

    /// <summary>
    /// The nearest powered station's desk the adviser can walk to, or null. Since Radio 0.51.0 only one with a seat free for them and a
    /// channel free for one more call.
    /// </summary>
    /// <param name="forCall">False for work at the desk that needs no channel (Radio 0.222.0: a letter read there).</param>
    public static Thing? NearestDesk(Pawn adviser, RadioNet net, bool forCall = true)
    {
        Thing? nearest = null;
        float best = float.MaxValue;
        foreach (CompRadio station in net.Stations)
        {
            Thing desk = station.parent;
            if (!desk.Spawned || desk.Map != adviser.Map || !Phobos.Radio.Services.RadioFlare.Works(desk)) continue;
            float distance = adviser.Position.DistanceToSquared(desk.Position);
            if (distance >= best || desk.IsForbidden(adviser) || !adviser.CanReach(desk, PathEndMode.Touch, Danger.Some)) continue;
            if (!RadioSeats.CanSit(adviser, desk) || forCall && !net.DeskHasRoom(desk)) continue;
            best = distance;
            nearest = desk;
        }
        return nearest;
    }

    /// <summary>
    /// What the aids at hand add to the share on this link, and what they are called: the numbered medical chest whatever the link, and
    /// (Radio 0.39.0; the owner's card of 27 Nov 2026, "A sixth, on a clean link") the slow-scan camera kit only on a clean link, as noise
    /// ruins a picture long before it ruins speech.
    /// </summary>
    public static double AidShare(Pawn carer, RadioAdviceDef def, LinkOutcome outcome, out string? label, out bool picture)
    {
        double share = 0.0;
        var labels = new List<string>();
        picture = false;
        if (def.aid != null && HasAid(carer, def.aid))
        {
            share += def.aidShare;
            labels.Add(def.aid.label);
        }
        if (def.pictureAid != null && outcome == LinkOutcome.Clean && HasAid(carer, def.pictureAid))
        {
            share += def.pictureShare;
            labels.Add(def.pictureAid.label);
            picture = true;
        }
        label = labels.Count > 0 ? labels.ToCommaList(useAnd: true) : null;
        return share;
    }

    /// <summary>Whether a vehicle's fitting serves as this aid for someone (Radio 0.149.0): the vehicles tie-in's, or null without it.</summary>
    public static System.Func<Pawn, ThingDef, bool>? FittedAid;

    /// <summary>Whether an aid (the numbered medical chest, the camera kit) is at hand: carried, in the convoy, near the carer or in their room, or
    /// fitted to a vehicle of theirs.</summary>
    public static bool HasAid(Pawn carer, ThingDef aid) => Lies(carer, aid) || (FittedAid?.Invoke(carer, aid) ?? false);

    static bool Lies(Pawn carer, ThingDef aid)
    {
        if (carer.inventory?.innerContainer is { } carried)
        {
            foreach (Thing thing in carried) if (thing.def == aid) return true;
        }
        if (carer.GetCaravan() is { } convoy)
        {
            foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(convoy)) if (thing.def == aid) return true;
            return false;
        }
        if (!carer.Spawned) return false;
        Room? room = carer.GetRoom();
        foreach (Thing thing in carer.Map.listerThings.ThingsOfDef(aid))
        {
            if (thing.Position.InHorDistOf(carer.Position, 8f)) return true;
            if (room != null && !room.PsychologicallyOutdoors && thing.GetRoom() == room) return true;
        }
        return false;
    }

    /// <summary>Whether a job is one this Def advises on.</summary>
    public static bool Matches(Job? job, RadioAdviceDef def) =>
        job != null && def.jobs.Contains(job.def) && (!def.medicalBillsOnly || job.bill is Bill_Medical);

    // ---- Calls for jobs on a map ----

    /// <summary>Looks at the colony: ends calls no longer wanted, and opens calls for colonists newly at work a Def names.</summary>
    public static void Look()
    {
        if (!ready || defs.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        FactionDoctors.MakeWanted();
        var teach = RadioRulesDef.Current;
        foreach (AdviceCall call in calls.Values.ToList())
        {
            if (Ends(call) is { } dropped)
            {
                End(call, dropped);
                continue;
            }
            if (!call.Live) continue;
            Pawn adviser = call.Offer.Adviser;
            // Radio 0.26.0: the adviser gains a little Social for the call (the owner's card); another faction's call stays open while used.
            if (call.Offer.Faction is { } faction) FactionDoctors.Using(faction);
            else if (adviser.Spawned && adviser.skills != null && teach.adviceTeachSocialPerTick > 0f)
            {
                adviser.skills.Learn(SkillDefOf.Social, teach.adviceTeachSocialPerTick * teach.adviceLookTicks);
                if (Seen.Wants("radio.elmer-teacher", adviser)) Seen.Note("radio.elmer-teacher", adviser, call.Offer.Carer.LabelShort);
            }
        }
        if (byJob.Count == 0) return;
        var rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            // Radio 0.25.0: a map with no station is looked at too when a cross-band vehicle there gives its people a way home; and (Radio
            // 0.81.0, RN49) when a visiting healer has been asked to stay by.
            if (RadioNet.For(map).Stations.Count == 0 && !RemoteReach.Serves(map) && RadioHealers.On(map) == null) continue;
            colonistsScratch.Clear();
            colonistsScratch.AddRange(map.mapPawns.FreeColonistsSpawned);
            foreach (Pawn pawn in colonistsScratch)
            {
                if (!pawn.Spawned) continue;
                // After a load: an adviser still on a call nothing keeps steps away from the radio; the call is opened again below.
                if (pawn.jobs?.curDriver is JobDriver_AdviseByRadio { Booked: false } driver && !byAdviser.ContainsKey(pawn))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    continue;
                }
                Job? job = pawn.CurJob;
                if (job == null || !byJob.TryGetValue(job.def, out var forJob) || calls.ContainsKey(pawn)) continue;
                if (nextTry.TryGetValue(pawn, out var at) && at > now) continue;
                nextTry[pawn] = now + rules.adviceRetryTicks;
                foreach (RadioAdviceDef def in forJob)
                {
                    if (!Matches(job, def) || Seek(pawn, def) is not { } offer) continue;
                    Open(offer);
                    break;
                }
            }
        }
        if (nextTry.Count > 512) nextTry.Clear();
    }

    /// <summary>Opens a call: an adviser in bed is on it at once; one on their feet is given the call as a job, and is on it once at the radio.</summary>
    public static void Open(AdviceOffer offer)
    {
        var call = new AdviceCall(offer);
        calls[offer.Carer] = call;
        byAdviser[offer.Adviser] = call;
        // Radio 0.135.0 (OG3): on a hand-held where they are, no job either: the call runs beside their work, their attention split.
        if (offer.Place is AdvicePlace.InBed or AdvicePlace.Afar or AdvicePlace.InPerson or AdvicePlace.InPlace)
        {
            GoLive(call);
            return;
        }
        Job job = JobMaker.MakeJob(RadioAdviceDefOf.PhobosRadio_AdviseByRadio, offer.Carer, offer.Station == null ? LocalTargetInfo.Invalid : offer.Station);
        offer.Adviser.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: true);
    }

    /// <summary>The adviser has reached the radio: the call is live. From the call's job.</summary>
    public static void Arrived(Pawn adviser, Pawn carer)
    {
        if (calls.TryGetValue(carer, out var call) && call.Offer.Adviser == adviser) GoLive(call);
    }

    /// <summary>The adviser's call job has ended, for whatever reason: the call ends with it.</summary>
    public static void Stopped(Pawn adviser)
    {
        if (byAdviser.TryGetValue(adviser, out var call)) End(call, dropped: Matches(call.Offer.Carer.CurJob, call.Offer.Def));
    }

    private static void GoLive(AdviceCall call)
    {
        if (call.Live) return;
        AdviceOffer offer = call.Offer;
        // Radio 0.26.0: another faction's doctor comes on their terms (an ally's day, a neutral faction's goodwill), or not at all.
        if (offer.Faction is { } faction && !FactionDoctors.Charge(faction, offer.Adviser, offer.Carer, offer.Def.skill, offer.Place == AdvicePlace.InPerson))
        {
            End(call, dropped: false);
            return;
        }
        // Radio 0.135.0 (OG3): on a hand-held, the call runs beside the adviser's work as every call on the go does, their attention split.
        if (offer.Place == AdvicePlace.InPlace
            && !RadioCallsOnTheGo.Start(new AdviceOnTheGo { carer = offer.Carer }, offer.Adviser, RadioRoutes.LocalCarrier(offer.Adviser), int.MaxValue))
        {
            End(call, dropped: false);
            return;
        }
        call.Live = true;
        RadioLog.Add(RadioLogKind.Advice, Say(offer, "PhobosRadioAdvice_CallOpened", MessageTypeDefOf.SilentInput), ContactOf(offer));
        Worked(offer);
        Thank(offer);
        // Radio 0.26.0, the Elmer: the carer learns the skill half again as fast while talked through (the owner's card).
        SkillLifts.Teach(offer.Carer, offer.Def.skill, RadioRulesDef.Current.adviceLearnFactor);
        if (Seen.Wants("radio.elmer", offer.Carer, offer.Def.act)) Seen.Note("radio.elmer", offer.Carer, offer.Def.skill.label, offer.Def.act);
        string variant = offer.Def.act + (offer.Place == AdvicePlace.InPerson ? "-in-person" : offer.Faction != null ? "-faction" : "");
        NoteWords(offer);
        if (offer.Picture && Seen.Wants("radio.advice-picture", offer.Carer, offer.Def.act)) Seen.Note("radio.advice-picture", offer.Carer, offer.Def.skill.label, offer.Def.act);
        if (Seen.Wants("radio.advice", offer.Adviser, variant))
            Seen.Note("radio.advice", offer.Adviser, offer.Carer.LabelShort + " at " + offer.Def.skill.label + " " + offer.Level + ", " + offer.Place, variant);
    }

    /// <summary>Why a call should end now (true: dropped while the carer still works; false: the work is done), or null to go on.</summary>
    private static bool? Ends(AdviceCall call)
    {
        AdviceOffer offer = call.Offer;
        Pawn carer = offer.Carer, adviser = offer.Adviser;
        if (carer.Destroyed || carer.Dead || !carer.Spawned || !Matches(carer.CurJob, offer.Def) || !Enabled(offer.Def)) return false;
        if (offer.Place == AdvicePlace.InPerson)
        {
            // A visiting healer (Radio 0.81.0, RN49): the call holds while they stay on the carer's map, awake and well, still asked, and friendly.
            if (RadioHealers.On(carer.Map) != adviser || adviser.Downed || !adviser.Awake() || adviser.InMentalState) return true;
            return offer.Faction == null || FactionDoctors.StandingOf(offer.Faction) == FactionStanding.Hostile ? true : null;
        }
        if (offer.Place == AdvicePlace.Afar)
        {
            // Another faction's doctor: the call holds while the faction will still help and the carer is in touch.
            if (!FactionDoctors.On || offer.Faction == null || FactionDoctors.StandingOf(offer.Faction) == FactionStanding.Hostile) return true;
            return InTouch(carer) ? null : true;
        }
        if (adviser.Destroyed || adviser.Dead || !adviser.Spawned || adviser.Downed || !adviser.Awake() || adviser.InMentalState || adviser.Drafted) return true;
        // Radio 0.135.0 (OG3): on a hand-held, the call holds while the adviser's call on the go does (the runner checks its route).
        if (offer.Place == AdvicePlace.InPlace)
        {
            if (RadioCallsOnTheGo.Of(adviser) is not AdviceOnTheGo { booked: false } onTheGo || onTheGo.carer != carer) return true;
        }
        else if (offer.Place == AdvicePlace.InBed ? !adviser.InBed() : adviser.CurJob?.def != RadioAdviceDefOf.PhobosRadio_AdviseByRadio) return true;
        if (!InTouch(carer)) return true;
        if (offer.Place != AdvicePlace.AtDesk && !InTouch(adviser)) return true;
        return null;
    }

    public static bool InTouch(Pawn pawn)
    {
        var net = RadioNet.For(pawn.Map);
        if (net.ServedBy(pawn) != null) return net.TryGetBest(pawn, out var link) && link != null && link.Budget.Outcome != LinkOutcome.NoContact;
        // Radio 0.25.0: through a cross-band vehicle, kept a short while by the tie-in, so a live call's look costs no new search.
        return RemoteReach.Of(pawn).Any(home => RadioRulesDef.Current.MarginBands.Classify(home.MarginDb) != LinkOutcome.NoContact);
    }

    /// <summary>Ends a call. <paramref name="dropped"/>: the carer still works and goes on alone, and is told so.</summary>
    public static void End(AdviceCall call, bool dropped)
    {
        AdviceOffer offer = call.Offer;
        if (!calls.TryGetValue(offer.Carer, out var held) || held != call) return;
        calls.Remove(offer.Carer);
        byAdviser.Remove(offer.Adviser);
        if (offer.Place == AdvicePlace.InPlace) RadioCallsOnTheGo.Release(offer.Adviser);
        SkillLifts.StopTeaching(offer.Carer);
        nextTry[offer.Carer] = Find.TickManager.TicksGame + RadioRulesDef.Current.adviceRetryTicks;
        if (offer.Adviser.CurJob is { } job && job.def == RadioAdviceDefOf.PhobosRadio_AdviseByRadio && job.targetA.Thing == offer.Carer)
            offer.Adviser.jobs.EndCurrentJob(JobCondition.Succeeded);
        if (dropped && call.Live)
        {
            Say(offer, "PhobosRadioAdvice_CallDropped", MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("radio.advice-dropped", offer.Carer)) Seen.Note("radio.advice-dropped", offer.Carer, offer.Def.act);
        }
    }

    // ---- Acts with no job: on the road, and the trade talks ----

    /// <summary>The adviser helped with an act that has no job: they stay on the radio a while (booked), and the carer is told.</summary>
    public static void Book(AdviceOffer offer)
    {
        Pawn adviser = offer.Adviser;
        // Radio 0.26.0: another faction's doctor is paid for on their terms; a colonist adviser gains a little Social for the time booked.
        if (offer.Faction is { } faction) FactionDoctors.Charge(faction, adviser, offer.Carer, offer.Def.skill, offer.Place == AdvicePlace.InPerson);
        else if (adviser.Spawned && adviser.skills != null)
        {
            var rules = RadioRulesDef.Current;
            adviser.skills.Learn(SkillDefOf.Social, rules.adviceTeachSocialPerTick * offer.Def.bookedTicks);
            if (Seen.Wants("radio.elmer-teacher", adviser)) Seen.Note("radio.elmer-teacher", adviser, offer.Carer.LabelShort + ", booked");
        }
        // A visiting healer (RN49) is another faction's person: never given a job of ours. Radio 0.135.0 (OG3): on a hand-held, the booked
        // time runs beside the adviser's work; only at a desk is it a job.
        if (offer.Place == AdvicePlace.InPlace && !byAdviser.ContainsKey(adviser)
            && RadioRoutes.OnTheGo(adviser, RadioCallNeeds.LocalClose, out Thing? carrier) == null)
            RadioCallsOnTheGo.Start(new AdviceOnTheGo { carer = offer.Carer, booked = true }, adviser, carrier, offer.Def.bookedTicks);
        else if (adviser.Spawned && offer.Place == AdvicePlace.AtDesk && !byAdviser.ContainsKey(adviser) && Interruptible(adviser) && !adviser.Drafted)
        {
            Job job = JobMaker.MakeJob(RadioAdviceDefOf.PhobosRadio_AdviseByRadioBooked, offer.Carer, offer.Station == null ? LocalTargetInfo.Invalid : offer.Station);
            // The booked time rides on the job's count: this job hauls nothing.
            job.count = offer.Def.bookedTicks;
            adviser.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: true);
        }
        int now = Find.TickManager.TicksGame;
        if (!lastSaid.TryGetValue((offer.Carer, offer.Def), out var said) || now - said >= SayAgainTicks)
        {
            lastSaid[(offer.Carer, offer.Def)] = now;
            RadioLog.Add(RadioLogKind.Advice, Say(offer, "PhobosRadioAdvice_Helped", MessageTypeDefOf.PositiveEvent), ContactOf(offer));
            Thank(offer);
            Worked(offer);
        }
        if (lastSaid.Count > 256) lastSaid.Clear();
        NoteWords(offer);
        string variant = offer.Def.act + (offer.Place == AdvicePlace.InPerson ? "-in-person" : offer.Faction != null ? "-faction" : "") + (offer.Carer.Spawned ? "" : "-road");
        if (Seen.Wants("radio.advice", offer.Adviser, variant))
            Seen.Note("radio.advice", offer.Adviser, offer.Carer.LabelShort + " at " + offer.Def.skill.label + " " + offer.Level + (offer.Aid ? ", with the aid" : ""), variant);
    }

    /// <summary>Each frame: when trade talks a lift was shown in close, the adviser's time is booked.</summary>
    public static void WatchTrade()
    {
        if (tradeShown == null || TradeSession.Active) return;
        AdviceOffer offer = tradeShown;
        tradeShown = null;
        SkillLifts.StopTeaching(offer.Carer);
        Book(offer);
    }

    /// <summary>Radio 0.38.0: a call with another faction's settlement earns its QSL card, the first time.</summary>
    private static void Worked(AdviceOffer offer)
    {
        if (FarLink(offer) is not { } link) return;
        RadioQsl.Worked(link, offer.Carer, RemoteReach.TileOf(offer.Carer), QslContact.Advice);
        // Test row 873: the way another faction's helper is talked to, and whether the carer is out with a convoy.
        string way = link.Way != null ? "satellite" : link.Band is { path: BandPath.Hf } ? "hf" : "other";
        if (Seen.Wants("radio.faction-doctor-way", offer.Carer, way))
            Seen.Note("radio.faction-doctor-way", offer.Carer, link.Settlement.LabelCap + ", " + offer.Def.skill.label + (link.Band is { } band ? ", " + band.label : ""), way, new[]
            {
                new KeyValuePair<string, double>("inConvoy", offer.Carer.GetCaravan() != null ? 1 : 0), new KeyValuePair<string, double>("level", offer.Level),
            });
    }

    /// <summary>The link to another faction's settlement an offer's call goes over, or null for advice from one of our own.</summary>
    private static FactionDoctorLink? FarLink(AdviceOffer offer) =>
        offer.Settlement == null || offer.Faction == null ? null : offer.Link ?? new FactionDoctorLink(offer.Faction, offer.Settlement, offer.MarginDb);

    /// <summary>A call's details for its log entry (Radio 0.94.0), where another faction's settlement is at the far end; none otherwise.</summary>
    private static RadioLogContact ContactOf(AdviceOffer offer) => FarLink(offer) is { } link ? RadioQsl.ContactOf(link) : default;

    private static string Say(AdviceOffer offer, string key, MessageTypeDef type)
    {
        string text = key.Translate(offer.Adviser.LabelShort.Named("ADVISER"), offer.Carer.LabelShort.Named("CARER"), offer.Def.actLabel.Named("ACT"),
            offer.Def.skill.label.Named("SKILL"), offer.Level.Named("LEVEL"), SkillLifts.OwnLevel(offer.Carer, offer.Def.skill).Named("OWN")).Resolve();
        Messages.Message(text, new LookTargets(offer.Adviser.Spawned ? offer.Adviser : offer.Carer), type, historical: false);
        return text;
    }

    /// <summary>Seen in play (Radio 0.177.0): advice over a line that loses some of its words, with what that does to it.</summary>
    private static void NoteWords(AdviceOffer offer)
    {
        if (!SpeechLines.ByWords || double.IsNaN(offer.SpeechDb) || SpeechRule.Through(offer.SpeechDb) >= 1.0 || !Seen.Wants("radio.advice-words", offer.Carer)) return;
        Seen.Note("radio.advice-words", offer.Carer, offer.Def.skill.label + " " + offer.Level, null, new[]
        {
            // Test row 1181: how much of the gap between the two the lift closes.
            new KeyValuePair<string, double>("shareOfGap", ShareOfGap(offer)),
            new KeyValuePair<string, double>("marginDb", offer.SpeechDb), new KeyValuePair<string, double>("words", SpeechRule.Words(offer.SpeechDb)),
            new KeyValuePair<string, double>("pace", offer.WorkPace),
        });
    }

    /// <summary>How much of the gap between a carer's own skill and their adviser's the call closes.</summary>
    private static double ShareOfGap(AdviceOffer offer)
    {
        int own = SkillLifts.OwnLevel(offer.Carer, offer.Def.skill), theirs = SkillLifts.OwnLevel(offer.Adviser, offer.Def.skill);
        if (offer.Faction is { } people && offer.Place != AdvicePlace.InPerson) theirs = FactionDoctors.Counted(people, theirs, offer.Def.skill);
        return theirs > own ? (offer.Level - own) / (double)(theirs - own) : 0.0;
    }

    /// <summary>The carer thinks the better of the adviser for it.</summary>
    private static void Thank(AdviceOffer offer) =>
        offer.Carer.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioAdviceDefOf.PhobosRadio_TalkedThrough, offer.Adviser);

    // ---- D'thorga Framework's skill lift ----

    private sealed class AdviceLiftSource : ISkillLiftSource
    {
        public SkillLift? Lift(Pawn pawn, SkillDef skill, string act)
        {
            if (!byAct.TryGetValue(act, out var forAct)) return null;
            if (calls.TryGetValue(pawn, out var call) && call.Live && call.Offer.Def.skill == skill && call.Offer.Def.act == act)
                return LiftOf(call.Offer, live: true);
            foreach (RadioAdviceDef def in forAct)
            {
                if (def.skill != skill || !Enabled(def)) continue;
                if (def.trade)
                {
                    if (!TradeSession.Active || TradeSession.playerNegotiator != pawn || Offer(pawn, def) is not { } talks) continue;
                    tradeShown = talks;
                    // Radio 0.26.0, the Elmer: what the talks teach the negotiator, they learn half again as fast.
                    SkillLifts.Teach(pawn, skill, RadioRulesDef.Current.adviceLearnFactor);
                    return LiftOf(talks, live: false);
                }
                // On the road an act has no job, so help on offer is what counts; on a map only a gate (a repair's minimum skill) asks ahead.
                if ((!pawn.Spawned || def.gate) && Offer(pawn, def) is { } offer) return LiftOf(offer, live: false);
            }
            return null;
        }

        public void Used(Pawn pawn, SkillDef skill, string act, SkillLift lift)
        {
            if (lift.Token is AdviceOffer offer && !lift.Live) Book(offer);
        }

        private static SkillLift LiftOf(AdviceOffer offer, bool live) =>
            new(offer.Level, System.Math.Min(1f, offer.WorkPace * HamShack.Factor(offer.Station)), offer.Reason, Source,
                live, offer);
    }
}

/// <summary>
/// Looks at the colony for calls to open and end, at the rules' interval, and watches the trade talks each frame. Saves only other factions'
/// doctors and their calls' times (Radio 0.26.0) and radio friendships (Radio 0.29.0); a save without them loads with none.
/// </summary>
public class GameComponent_RadioAdvice : GameComponent
{
    /// <summary>Where in its interval the talk pass falls, apart from the advice look and the hour (authored).</summary>
    private const int TalkOffset = 37;
    /// <summary>Where in its interval the urgent look falls (Radio 0.76.0), apart from the talk pass (authored).</summary>
    private const int UrgentOffset = 113;
    /// <summary>Where in its interval a faction's reach is worked out afresh (Radio 0.137.0), apart from the others (authored).</summary>
    private const int ReachOffset = 71;

    public GameComponent_RadioAdvice(Game game)
    {
        RadioAdvice.Clear();
        RadioFriends.Clear();
        RadioSchool.Clear();
        RadioNeighbours.Clear();
        RadioLog.Clear();
        RadioQsl.Clear();
        RadioFlare.Clear();
        RadioTalk.Clear();
        RadioAir.Clear();
        RadioWatch.Clear();
        RadioUrgent.Clear();
        // Radio 0.80.0: life on the air, slice 4.
        RadioWorldNews.Clear();
        RadioGossipHour.Clear();
        RadioBroadcast.Clear();
        RadioSilentKey.Clear();
        RadioWordOfMouth.Clear();
        // Radio 0.81.0: word of mouth, the rest of group G.
        RadioRunners.Clear();
        // Radio 0.159.0: what other factions remember of our help.
        RadioFavours.Clear();
        RadioPenFriends.Clear();
        RadioHealers.Clear();
        InPersonTalks.Clear();
        // Radio 0.82.0: the network's roll call.
        RadioRollCall.Clear();
        // Radio 0.122.0 (RN26): who was heard on the trade net.
        RadioTradeNet.Clear();
        // Radio 0.123.0 (RN31): guests' calls and the prisoners who have called.
        RadioGuests.Clear();
        // Radio 0.126.0 (RE7): who has had their watch work ticked.
        WatchRoster.Clear();
        RadioCampfire.Clear();
        RadarLastTrack.Clear();
        RadarTurkey.Clear();
        RadioWeatherNet.Clear();
        RadioFoundRadios.Clear();
        RadioEme.Clear();
        RadioMeteorScatter.Clear();
        RadioSstv.Clear();
        RadioPropaganda.Clear();
        ShipTalk.Clear();
        // Radio 0.189.0: our own people write home.
        LastHeard.Clear();
        HomeReports.Clear();
        FarPlaces.Clear();
        MailedAdvice.Clear();
    }

    public override void ExposeData()
    {
        FactionDoctors.ExposeData();
        RadioFriends.ExposeData();
        RadioNeighbours.ExposeData();
        RadioLog.ExposeData();
        RadioQsl.ExposeData();
        RadioGossipHour.ExposeData();
        RadioSilentKey.ExposeData();
        RadioRunners.ExposeData();
        // Radio 0.159.0: what other factions remember of our help.
        RadioFavours.ExposeData();
        RadioPenFriends.ExposeData();
        RadioRollCall.ExposeData();
        // Radio 0.123.0 (RN31): the prisoners who have called their people, never twice.
        RadioGuests.ExposeData();
        // Radio 0.126.0 (RE7): who has had their watch work ticked, so an untick stays.
        WatchRoster.ExposeData();
        // Radio 0.131.0 (RE14): the maps looked at for old radios, and those not yet read.
        RadioFoundRadios.ExposeData();
        // Radio 0.133.0 (SS1 to SS6): the SSTV album.
        RadioSstv.ExposeData();
        // Radio 0.134.0 (PP5): the nights logged, the sites found, the stations silenced.
        RadioPropaganda.ExposeData();
        // Radio 0.182.0 (SG15): the ships overhead that children have asked.
        ShipTalk.ExposeData();
        // Radio 0.189.0: where our own were last heard, what they write, and what far doctors have written.
        LastHeard.ExposeData();
        HomeReports.ExposeData();
        FarPlaces.ExposeData();
        MailedAdvice.ExposeData();
    }

    public override void GameComponentTick()
    {
        int interval = RadioRulesDef.Current.adviceLookTicks;
        if (interval > 0 && Find.TickManager.TicksGame % interval == 0) RadioAdvice.Look();
        // Radio 0.63.0: colonists talk on the air by themselves, a look at the rules' interval, offset from the others.
        int talk = RadioRulesDef.Current.talkLookTicks;
        if (talk > 0 && Find.TickManager.TicksGame % talk == TalkOffset % talk) RadioTalk.Look();
        // Radio 0.76.0 (RN16, RN17): calls for help and sightings, a look at the rules' interval.
        int urgent = RadioRulesDef.Current.urgentLookTicks;
        if (urgent > 0 && Find.TickManager.TicksGame % urgent == UrgentOffset % urgent) RadioUrgent.Look();
        // Radio 0.137.0: one more faction's reach worked out afresh, so none is worked out with all the others on the hour.
        int reachStep = RadioRulesDef.Current.factionReachStepTicks;
        if (reachStep > 0 && Find.TickManager.TicksGame % reachStep == ReachOffset % reachStep) FactionDoctors.Refresh();
        // Radio 0.580.0: a little of that faction's reach, where one is under way; otherwise one comparison.
        FactionDoctors.Step();
        // Radio 0.579.0: a little of an hour's search for open bounces, where one is under way; otherwise one comparison.
        RadioEme.Step();
        // Radio 0.29.0: friendships that have ended are mourned, looked over once a game hour.
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 0)
        {
            RadioFriends.LookOver();
            // Radio 0.36.0: by chance, a neighbour asks for a colonist on the radio.
            RadioNeighbours.Hourly();
            // Radio 0.121.0 (RN25): by chance, a neighbour asks the colony's station to pass traffic on to another who cannot hear them.
            RadioRegionalNet.Hourly();
            // Radio 0.122.0 (RN26): the trade net, once a day at the rules' hour.
            RadioTradeNet.Hourly();
            // Radio 0.123.0 (RN31): guests call home in the evening; prisoners with a radio may call their people (a setting, off).
            RadioGuests.Hourly();
            // Radio 0.124.0 (RN43): with Anomaly, a signal that should not be there, once a night by chance (a setting, off).
            RadioStrangeSignals.Hourly();
            // Radio 0.126.0 (RE7, RR1): radio and radar watch ticked once for colonists newly met.
            WatchRoster.Hourly();
            // Radio 0.127.0 (RE8, RE15): the morning band report, and campfire radio on the road.
            RadioBandReport.Hourly();
            RadioCampfire.Hourly();
            // Radio 0.128.0 (RR10): a green radar operator's turkey.
            RadarTurkey.Hourly();
            // Radio 0.129.0 (RR8): weather that has begun, put on the net.
            RadioWeatherNet.Hourly();
            // Radio 0.130.0 (RE11): the bureau posts by drop pod when the logbook is kept and no visitor has come.
            RadioQsl.MailIfKept();
            // Radio 0.131.0 (RE9, RE14): the region overheard, and old radios found in ruins.
            RadioRegion.Hourly();
            RadioFoundRadios.Hourly();
            // Radio 0.133.0 (SS5): a radio friend's picture, now and then.
            RadioSstv.Hourly();
            // Radio 0.134.0 (PP1 to PP5): foreign stations in the evening hours, and their sites.
            RadioPropaganda.Hourly();
            // Radio 0.182.0 (SG14): ships overhead that no comms console announced.
            OrbitShips.Hourly();
            TraderCalls.Hourly();
            // Radio 0.66.0: a friendly group on a home map brings the QSL cards awaited by the bureau.
            RadioQsl.Bureau();
            // Radio 0.70.0: rare stations on the air, and listener cards.
            RareStations.Hourly();
            // Radio 0.112.0: the beacon monitors listen to the planet's beacon chain, and log a beacon heard the first time.
            RadioBeacons.Hourly();
            // Radio 0.215.0 (docs/development/history-views.md, HV4): how the microwave links stand, written down.
            SignalBook.Hourly();
            // Radio 0.117.0: DX expeditions announced, on the air and off again.
            RadioExpeditions.Hourly();
            // Radio 0.119.0: contests announced, running and scored.
            RadioContests.Hourly();
            // Radio 0.138.0 (HP2): regular calls agreed with other factions, at their hour.
            RadioSkeds.Hourly();
            // Radio 0.138.0 (HP3): by chance, a far faction calls by HF.
            RadioFarCalls.Hourly();
            // Radio 0.72.0: a letter when a solar flare begins (the radio's own flare).
            RadioFlare.Hourly();
            // Radio 0.73.0 (RN5): the standing order to ask a trader in, once a day at the rules' hour.
            RadioStandingOrders.Hourly();
            // Radio 0.80.0 (slice 4): silent keys, the gossip hour with its memorial net, and word of mouth from visiting groups.
            RadioSilentKey.Hourly();
            RadioGossipHour.Hourly();
            RadioWordOfMouth.Hourly();
            // Radio 0.81.0 (RN46, RN47): runners' requests and their caravans, and pen friends made among visiting groups.
            RadioRunners.Hourly();
            RadioPenFriends.Hourly();
            // Radio 0.82.0 (RN3): the roll call, at its two hours of each colony's day.
            RadioRollCall.Hourly();
            // Radio 0.189.0 (docs/development/radio-mail.md, slice 3): caravans heard and missed, their post, and reports from homes and far places.
            LastHeard.Hourly();
            RoadLetters.Lent();
            HomeReports.Hourly();
            FarPlaces.Hourly();
            // Radio 0.196.0 (slice 5): towns, people the colony has met, and strangers.
            WorldPost.Hourly();
            // Radio 0.197.0 (slice 6): code books, mailbags, and whoever has read the colony's mail.
            CodeBooks.Hourly();
            Mailbags.Hourly();
            MailEyes.Hourly();
            // Radio 0.202.0 (docs/development/radio-over-the-horizon.md, OH10): whoever the colony's own radar disturbs writes, or sends dots back.
            RadarNoise.Hourly();
            // Radio 0.313.0 (radio-mail-answers.md, MA53): a list goes ahead of a caravan or pods bound for another home.
            Coming.Hourly();
            // Radio 0.314.0 (MA52): the machines keep their figures for their reports.
            MachineMail.Hourly();
        }
    }

    public override void GameComponentUpdate() => RadioAdvice.WatchTrade();
}

/// <summary>Sets advice by radio up once the Defs are loaded.</summary>
[StaticConstructorOnStartup]
public static class RadioAdviceStartup
{
    static RadioAdviceStartup()
    {
        RadioAdvice.Init();
        // Radio 0.189.0: advice that came by mail, and the news any mod posts.
        SkillLifts.Register(MailedAdvice.Source);
        Phobos.Framework.Mail.PhobosReports.Carrier = HomeReports.Carrier;
        // Radio 0.225.0: letters between two people who write to each other, of every kind there is.
        Phobos.Framework.Correspondence.MailCarriers.Register(new RadioCarrier());
        Phobos.Framework.Correspondence.Correspondences.ShareFrom = static () => Physics.PenPalRule.Share(RadioMod.Settings.mailBusy);
    }
}
