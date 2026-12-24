using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Work;
using Phobos.Radio.Physics;
using Phobos.Radio.Work;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>What trouble a colonist calling for help is in (Radio 0.76.0, RN16): worse troubles are higher, and may call again.</summary>
public enum HelpTrouble
{
    None = 0,
    /// <summary>Hurt within the rules' few ticks: under attack.</summary>
    Attacked = 1,
    /// <summary>Bleeding at or over the rules' rate.</summary>
    Bleeding = 2,
    /// <summary>Downed, and not in a bed.</summary>
    Downed = 3,
}

/// <summary>
/// Acting on what is heard (Radio 0.76.0; docs/development/radio-life-on-the-air.md, slice 3). A colonist alone and in trouble calls for help on
/// their hand-held (RN16), heard by whoever is listening, who sends the nearest colonist who can doctor; a colonist who sees a threat arrive
/// calls it in (RN17), and those in touch who do not fight take cover. Both are urgent overs, served before chatter (RN6).
/// <para>Cost (the record's, stated before building): every 250 ticks, for each map with a working station, one walk over the free colonists
/// reading flags the game keeps (downed, its cached bleed rate, when last hurt); a call's searches (who is near, the nearest helper, a bed)
/// only for a colonist in trouble. Sightings only while the game's list of things hostile to the colony holds a group not yet reported: the
/// colonists in touch against at most 30 of its members, a distance before any line of sight. Each colonist taking cover searches at most the
/// rules' regions once. Nothing is saved: after a load, a group still on the map may be reported once more.</para>
/// </summary>
public static class RadioUrgent
{
    /// <summary>A call for help on the air, waiting for a channel or a listener.</summary>
    private sealed class HelpCall
    {
        public HelpCall(HelpTrouble trouble) => Trouble = trouble;
        public HelpTrouble Trouble { get; }
        public bool Waiting { get; set; }
        /// <summary>Radio 0.120.0 (RN19): the colonist passing the call on, when no kit carries the caller's own; null otherwise.</summary>
        public Pawn? Relay { get; set; }
        /// <summary>The relay's hop was faint and the call lost its detail on the way: who called comes through, not what about.</summary>
        public bool Garbled { get; set; }
        /// <summary>When the relay passes it on (a look later), and whether they have.</summary>
        public int PassOnAt { get; set; }
        public bool PassedOn { get; set; }
    }

    private static readonly Dictionary<Pawn, HelpCall> calling = new();
    /// <summary>For a colonist who has called: when they may call again, and the trouble they called about (a worse one calls at once).</summary>
    private static readonly Dictionary<Pawn, (int At, HelpTrouble Trouble)> nextCall = new();
    /// <summary>The threat groups each map has had reported, by key; a key is dropped once its group is gone.</summary>
    private static readonly Dictionary<int, HashSet<string>> reported = new();
    private static readonly Dictionary<string, List<Pawn>> groups = new();
    private static readonly List<Pawn> reporters = new();
    /// <summary>Radio 0.120.0 (RN19): colonists with a hand-held no kit carries, who may report through a colonist who hears them.</summary>
    private static readonly List<Pawn> outOfTouch = new();
    /// <summary>Radio 0.120.0 (RN19): for a group seen only by someone out of touch with nobody to relay, when to look for a relay again.</summary>
    private static readonly Dictionary<string, int> relayRetry = new();
    /// <summary>Radio 0.129.0 (RE12): the side each reported group was last called on, and when, by map and group.</summary>
    private static readonly Dictionary<(int Map, string Group), (string Side, int Tick)> lastSide = new();
    /// <summary>A copy of one map's free colonists for the loops that start jobs as they go (Radio 0.97.2): a job started there can change
    /// the game's own list mid-walk. Reused, so they allocate nothing.</summary>
    private static readonly List<Pawn> colonistsScratch = new();

    public static void Clear()
    {
        calling.Clear();
        nextCall.Clear();
        reported.Clear();
        groups.Clear();
        reporters.Clear();
        outOfTouch.Clear();
        relayRetry.Clear();
        lastSide.Clear();
    }

    /// <summary>The urgent look, from the game component at the rules' interval.</summary>
    public static void Look()
    {
        var rules = RadioRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        foreach (Map map in Find.Maps)
        {
            var net = RadioNet.For(map);
            if (net == null || net.Stations.Count == 0) continue;
            LookForHelp(map, net, rules, now);
            LookForThreats(map, net, rules, now);
        }
        if (nextCall.Count > 0) nextCall.RemoveAll(pair => pair.Key.Dead || pair.Key.Destroyed || pair.Value.At < now - rules.helpRetryTicks);
    }

    // ---- RN16: a call for help ----

    private static void LookForHelp(Map map, RadioNet net, RadioRulesDef rules, int now)
    {
        colonistsScratch.Clear();
        colonistsScratch.AddRange(map.mapPawns.FreeColonistsSpawned);
        foreach (Pawn pawn in colonistsScratch)
        {
            if (!pawn.Spawned) continue;
            HelpTrouble trouble = TroubleOf(pawn, rules, now);
            if (calling.TryGetValue(pawn, out var call))
            {
                if (trouble == HelpTrouble.None)
                {
                    calling.Remove(pawn);
                    RadioAir.End(pawn);
                    if (call.Relay != null) RadioAir.End(call.Relay);
                    continue;
                }
                Advance(pawn, call, map, net, rules, now);
                continue;
            }
            if (trouble == HelpTrouble.None) continue;
            if (nextCall.TryGetValue(pawn, out var last) && now < last.At && trouble <= last.Trouble) continue;
            if (!AbleToCall(pawn) || !Alone(pawn, map, rules.talkLoneCells)) continue;
            // Radio 0.120.0 (RN19): kit first (a station, then a cross-band vehicle); only when neither carries the call, a colonist who hears it.
            MapWayHome way = MapRelays.ForUrgent(pawn, net, rules);
            if (!way.Found)
            {
                // Nobody to relay: look again only after the rules' wait, unless the trouble worsens. With no hand-held, nothing was searched.
                if (MapRelays.CouldAsk(pawn)) nextCall[pawn] = (now + rules.personRelayRetryTicks, trouble);
                continue;
            }
            StartCall(pawn, trouble, map, net, rules, now, way);
        }
    }

    /// <summary>The trouble a colonist is in now: downed outside a bed, bleeding badly, or hurt a moment ago; none otherwise.</summary>
    public static HelpTrouble TroubleOf(Pawn pawn, RadioRulesDef rules, int now)
    {
        if (pawn.Dead || pawn.InBed()) return HelpTrouble.None;
        if (pawn.Downed) return HelpTrouble.Downed;
        if (pawn.health.hediffSet.BleedRateTotal >= rules.helpBleedRate) return HelpTrouble.Bleeding;
        if (!pawn.Drafted && pawn.mindState != null && now - pawn.mindState.lastHarmTick <= rules.helpHurtTicks) return HelpTrouble.Attacked;
        return HelpTrouble.None;
    }

    /// <summary>Awake, able to talk, with a hand-held in touch with the colony's stations (served, waiting for a channel, or through a vehicle).</summary>
    private static bool CanCall(Pawn pawn, RadioNet net) => AbleToCall(pawn) && MapRelays.ByKit(pawn, net) != RelayClass.None;

    /// <summary>Awake and able to talk: whether a colonist can make a call at all, whatever carries it.</summary>
    private static bool AbleToCall(Pawn pawn) => pawn.Awake() && RadioUsers.Talks(pawn);

    /// <summary>No other colonist able to help within the rules' cells.</summary>
    private static bool Alone(Pawn pawn, Map map, int cells)
    {
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
            if (other != pawn && !other.Downed && other.Awake() && other.Position.InHorDistOf(pawn.Position, cells)) return false;
        return true;
    }

    private static void StartCall(Pawn pawn, HelpTrouble trouble, Map map, RadioNet net, RadioRulesDef rules, int now, MapWayHome way)
    {
        var call = new HelpCall(trouble);
        calling[pawn] = call;
        // Radio 0.178.0: over the caller's own line too, where words are counted and it is a weak one.
        call.Garbled = Rand.Chance((float)SpeechLines.UrgentLossChance(way, rules));
        if (way.Via is { } relay)
        {
            // Radio 0.120.0 (RN19): set to set to the relay, on no station's channel; the relay takes it down and passes it on a look later.
            call.Relay = relay;
            // Radio 0.129.0 (RE12): with net control at a desk, passed on at once.
            call.PassOnAt = now + (NetControl(map) != null && Hostiles(map) ? 0 : rules.personRelayDelayTicks);
            RadioAir.Begin(new Over(pawn, relay, null, OverKind.Help, now, call.PassOnAt + rules.urgentOverTicks, way.Faint, System.Array.Empty<Thing>()));
            MapRelays.Pause(relay, rules.personRelayPauseTicks);
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioRelay_HelpTakenDown".Translate(RadioOperators.Name(pawn).Named("CALLER"),
                RadioOperators.Name(relay).Named("RELAY")).Resolve());
            if (Seen.Wants("radio.person-relay", relay, "help"))
                Seen.Note("radio.person-relay", relay, pawn.LabelShort + (call.Garbled ? ", garbled" : ""), "help",
                    new[] { new KeyValuePair<string, double>("hopMarginDb", way.HopMarginDb) });
            Advance(pawn, call, map, net, rules, now);
            return;
        }
        NoteLost(pawn, call.Garbled, way, "help");
        BeginUrgent(pawn, OverKind.Help, net, rules, now);
        Advance(pawn, call, map, net, rules, now);
    }

    /// <summary>For the seen-in-play notes: a caller's own faint line lost the detail (Radio 0.178.0).</summary>
    private static void NoteLost(Pawn speaker, bool garbled, MapWayHome way, string what)
    {
        if (garbled && Seen.Wants("radio.urgent-lost", speaker, what))
            Seen.Note("radio.urgent-lost", speaker, speaker.LabelShort, what, new[] { new KeyValuePair<string, double>("marginDb", way.HopMarginDb) });
    }

    /// <summary>Test row 1195: the line a garbled call was shown as says who called, and not what was lost.</summary>
    private static void NoteWords(Pawn speaker, string line, string who, string lost, string what)
    {
        if (!Seen.On) return;
        bool held = line.Contains(who) && !line.Contains(lost);
        if (Seen.WantsResult("radio.urgent-words", held, speaker, what)) Seen.Result("radio.urgent-words", held, speaker, line, what);
    }

    /// <summary>An urgent over from a colonist in touch by kit, carried by the station that serves them (if one does yet).</summary>
    private static void BeginUrgent(Pawn speaker, OverKind kind, RadioNet net, RadioRulesDef rules, int now)
    {
        var stations = new List<Thing>(1);
        if (net.ServedBy(speaker) is { } station) stations.Add(station);
        bool faint = net.TryGetBest(speaker, out var link) && link?.Outcome == LinkOutcome.Marginal;
        RadioAir.Begin(new Over(speaker, null, null, kind, now, now + rules.urgentOverTicks, faint, stations));
    }

    /// <summary>
    /// A call on the air: heard once the hand-held has a channel (the urgent kind takes one from chatter at the net's next pass); with every
    /// channel held by kinds it cannot take from, it waits, and the Log says so; given up when its over ends unserved. Since Radio 0.120.0 a
    /// call a colonist relays goes through the relay's own hand-held, once they pass it on.
    /// </summary>
    private static void Advance(Pawn pawn, HelpCall call, Map map, RadioNet net, RadioRulesDef rules, int now)
    {
        string name = RadioOperators.Name(pawn);
        Pawn speaker = pawn;
        if (call.Relay is { } relay)
        {
            if (!call.PassedOn)
            {
                if (now < call.PassOnAt) return;
                if (relay.Destroyed || !relay.Spawned || relay.Map != map || !AbleToCall(relay) || MapRelays.ByKit(relay, net) == RelayClass.None)
                {
                    calling.Remove(pawn);
                    RadioAir.End(pawn);
                    nextCall[pawn] = (now + rules.personRelayRetryTicks, call.Trouble);
                    RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioRelay_Lost".Translate(name.Named("CALLER"), RadioOperators.Name(relay).Named("RELAY")).Resolve());
                    return;
                }
                call.PassedOn = true;
                BeginUrgent(relay, OverKind.Help, net, rules, now);
            }
            speaker = relay;
        }
        if (!RadioAir.Urgent(speaker))
        {
            calling.Remove(pawn);
            nextCall[pawn] = (now + rules.helpRetryTicks, call.Trouble);
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioUrgent_NoChannelGaveUp".Translate(name.Named("CALLER")).Resolve());
            return;
        }
        bool served = net.ServedBy(speaker) != null || (!net.IsBusy(speaker) && RadioAdvice.InTouch(speaker));
        if (!served)
        {
            if (call.Waiting) return;
            call.Waiting = true;
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioUrgent_Waiting".Translate(name.Named("CALLER")).Resolve());
            if (Seen.Wants("radio.urgent-waiting", pawn)) Seen.Note("radio.urgent-waiting", pawn);
            return;
        }
        calling.Remove(pawn);
        nextCall[pawn] = (now + rules.helpRetryTicks, call.Trouble);
        string what = call.Garbled ? "PhobosRadioRelay_TroubleGarbled".Translate().Resolve() : TroubleText(call.Trouble);
        Pawn? listener = RadioWatch.Hear(map, name, what, "help", notThis: speaker, matters: true);
        if (listener == null) return;
        string heard = call.Relay is { } passer
            ? "PhobosRadioRelay_HelpHeard".Translate(name.Named("CALLER"), what.Named("WHAT"), RadioOperators.Name(passer).Named("RELAY"),
                listener.LabelShort.Named("LISTENER")).Resolve()
            : "PhobosRadioUrgent_HelpHeard".Translate(name.Named("CALLER"), what.Named("WHAT"), listener.LabelShort.Named("LISTENER")).Resolve();
        Messages.Message(heard, new LookTargets(pawn), MessageTypeDefOf.NegativeHealthEvent, historical: false);
        if (call.Garbled) NoteWords(pawn, heard, name, TroubleText(call.Trouble), "help");
        RadioLog.Add(RadioLogKind.Urgent, heard);
        string variant = call.Trouble.ToString().ToLowerInvariant();
        if (Seen.Wants("radio.help-call", pawn, variant)) Seen.Note("radio.help-call", pawn, "heard by " + listener.LabelShort, variant);
        // A garbled call says who, not what: nobody is sent to an unknown trouble (the Log and the message point at the caller).
        if (!call.Garbled && call.Trouble >= HelpTrouble.Bleeding && RadioMod.Settings.helpCallsSendHelp && RadioStandingOrders.SendsHelp(map)) SendHelp(pawn, map);
    }

    private static string TroubleText(HelpTrouble trouble) => trouble switch
    {
        HelpTrouble.Downed => "PhobosRadioUrgent_TroubleDowned".Translate(),
        HelpTrouble.Bleeding => "PhobosRadioUrgent_TroubleBleeding".Translate(),
        _ => "PhobosRadioUrgent_TroubleAttacked".Translate(),
    };

    /// <summary>
    /// The standing order "send help" (RN16): the nearest colonist who can doctor, not drafted and free to be ordered, carries a downed caller to
    /// a bed (the game's own rescue) or tends a bleeding one with the best medicine to hand (the game's own tending). Nobody is sent to someone
    /// already being helped.
    /// </summary>
    private static void SendHelp(Pawn caller, Map map)
    {
        if (caller.InBed() || map.reservationManager.IsReservedByAnyoneOf(caller, Faction.OfPlayer)) return;
        Pawn? rescuer = SendNearest.Find(caller, p => p != caller && !p.InBed() && !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)
            && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && FreeToSend(p));
        string name = RadioOperators.Name(caller);
        if (rescuer == null)
        {
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioUrgent_NobodyToSend".Translate(name.Named("CALLER")).Resolve());
            return;
        }
        Job? job = null;
        string how = "tend";
        if (caller.Downed && RestUtility.FindBedFor(caller, rescuer, checkSocialProperness: false, ignoreOtherReservations: false, caller.GuestStatus) is { } bed
            && rescuer.CanReserve(bed))
        {
            job = JobMaker.MakeJob(JobDefOf.Rescue, caller, bed);
            job.count = 1;
            how = "rescue";
        }
        else if (caller.health.HasHediffsNeedingTend())
        {
            Thing? medicine = HealthAIUtility.FindBestMedicine(rescuer, caller);
            job = medicine == null ? JobMaker.MakeJob(JobDefOf.TendPatient, caller)
                : medicine.SpawnedParentOrMe != medicine ? JobMaker.MakeJob(JobDefOf.TendPatient, caller, medicine, medicine.SpawnedParentOrMe)
                : JobMaker.MakeJob(JobDefOf.TendPatient, caller, medicine);
        }
        if (job == null || !SendNearest.Order(rescuer, job))
        {
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioUrgent_NobodyToSend".Translate(name.Named("CALLER")).Resolve());
            return;
        }
        string text = (how == "rescue" ? "PhobosRadioUrgent_SentRescue" : "PhobosRadioUrgent_SentTend")
            .Translate(rescuer.LabelShort.Named("RESCUER"), name.Named("CALLER")).Resolve();
        Messages.Message(text, new LookTargets(rescuer, caller), MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Urgent, text);
        if (Seen.Wants("radio.help-sent", rescuer, how)) Seen.Note("radio.help-sent", rescuer, caller.LabelShort, how);
    }

    /// <summary>Not doing something the player ordered or an emergency (a fire, another rescue): those are not put aside.</summary>
    private static bool FreeToSend(Pawn pawn) =>
        pawn.CurJob is not { } job || !job.playerForced && job.workGiverDef is not { emergency: true } && job.def != JobDefOf.Rescue
            && job.def != JobDefOf.TendPatient;

    // ---- RN17: sighting reports ----

    private static void LookForThreats(Map map, RadioNet net, RadioRulesDef rules, int now)
    {
        if (!reported.TryGetValue(map.uniqueID, out var done)) reported[map.uniqueID] = done = new HashSet<string>();
        var hostile = map.attackTargetsCache.TargetsHostileToColony;
        if (hostile.Count == 0)
        {
            done.Clear();
            return;
        }
        groups.Clear();
        foreach (IAttackTarget target in hostile)
        {
            if (target.Thing is not Pawn pawn || !pawn.Spawned || pawn.Downed || !GenHostility.IsActiveThreatToPlayer(target)) continue;
            string key = GroupKey(pawn);
            if (!groups.TryGetValue(key, out var members)) groups[key] = members = new List<Pawn>();
            members.Add(pawn);
        }
        done.RemoveWhere(key => !groups.ContainsKey(key));
        lastSide.RemoveAll(pair => pair.Key.Map == map.uniqueID && !groups.ContainsKey(pair.Key.Group));
        // Radio 0.129.0 (RE12): with net control at a desk, a group already reported is called again when it moves to another side.
        if (NetControl(map) is { } control) Update(control, map, rules, now);
        bool looked = false;
        relayRetry.RemoveAll(pair => !groups.ContainsKey(pair.Key));
        foreach (var group in groups)
        {
            if (done.Contains(group.Key)) continue;
            if (!looked)
            {
                Reporters(map, net);
                looked = true;
            }
            if (reporters.Count == 0 && outOfTouch.Count == 0) return;
            if (FirstToSee(group.Value, map, rules, reporters) is { } reporter)
            {
                done.Add(group.Key);
                Report(reporter, group.Value, map, net, rules, now, default);
                continue;
            }
            // Radio 0.120.0 (RN19): seen only by someone no kit carries: a colonist who hears them passes it on, looked for at the rules' wait.
            if (outOfTouch.Count == 0 || (relayRetry.TryGetValue(group.Key, out int at) && now < at)) continue;
            if (FirstToSee(group.Value, map, rules, outOfTouch) is not { } seer) continue;
            MapWayHome way = MapRelays.PersonFor(seer, net, rules);
            if (!way.Found)
            {
                relayRetry[group.Key] = now + rules.personRelayRetryTicks;
                continue;
            }
            done.Add(group.Key);
            Report(seer, group.Value, map, net, rules, now, way);
        }
    }

    /// <summary>One group per raid (the game's own grouping of raiders), one for every animal gone manhunting, else one for each threat.</summary>
    private static string GroupKey(Pawn pawn)
    {
        if (pawn.GetLord() is { } lord) return "lord " + lord.loadID;
        if (pawn.MentalStateDef == MentalStateDefOf.Manhunter || pawn.MentalStateDef == MentalStateDefOf.ManhunterPermanent) return "manhunters";
        return "pawn " + pawn.thingIDNumber;
    }

    /// <summary>The colonists who could report a sighting now: awake, able to talk, in touch on a hand-held.</summary>
    private static void Reporters(Map map, RadioNet net)
    {
        reporters.Clear();
        outOfTouch.Clear();
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (!RadioUsers.Able(pawn, hear: false) || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight)) continue;
            if (MapRelays.ByKit(pawn, net) != RelayClass.None) reporters.Add(pawn);
            // Radio 0.120.0 (RN19): a hand-held no kit carries, which a colonist in touch may still hear.
            else if (MapRelays.CouldAsk(pawn)) outOfTouch.Add(pawn);
        }
    }

    /// <summary>The first of these colonists who has a member of the group in sight within the rules' cells: a distance first, a line of sight
    /// only then.</summary>
    private static Pawn? FirstToSee(List<Pawn> members, Map map, RadioRulesDef rules, List<Pawn> seers)
    {
        int range = rules.sightCells * rules.sightCells;
        // Radio 0.129.0 (RR9): with no working radar, a spotter (drafted, still, outdoors) sees further.
        bool blind = map.GetComponent<MapComponent_PhobosRadar>() is not { WorkingRadarCount: > 0 };
        int spotterRange = (int)(range * rules.spotterRangeFactor * rules.spotterRangeFactor);
        int looked = 0;
        foreach (Pawn member in members)
        {
            if (++looked > rules.sightMembersLooked) break;
            foreach (Pawn reporter in seers)
            {
                int reach = blind && Spotter(reporter) ? spotterRange : range;
                if ((reporter.Position - member.Position).LengthHorizontalSquared > reach) continue;
                if (GenSight.LineOfSight(reporter.Position, member.Position, map, skipFirstCell: true)) return reporter;
            }
        }
        return null;
    }

    /// <summary>Radio 0.129.0 (RR9): a spotter, drafted and standing still outdoors.</summary>
    private static bool Spotter(Pawn pawn) => pawn.Drafted && pawn.pather?.MovingNow != true && pawn.GetRoom() is { PsychologicallyOutdoors: true };

    /// <summary>Radio 0.129.0 (RE12): the colonist at a station's desk while hostiles are on the map, or null.</summary>
    public static Pawn? NetControl(Map map)
    {
        RadioWatchState state = RadioWatch.Of(map);
        return state.AtDesks.Count > 0 ? state.AtDesks[0] : null;
    }

    /// <summary>Whether hostiles that threaten the colony are on the map now (net control's reason to sit).</summary>
    public static bool Hostiles(Map map)
    {
        foreach (IAttackTarget target in map.attackTargetsCache.TargetsHostileToColony)
            if (target.Thing is Pawn { Spawned: true, Downed: false } && GenHostility.IsActiveThreatToPlayer(target)) return true;
        return false;
    }

    /// <summary>RE12: each reported group whose side has changed is called again by net control, at most once a rules' wait each.</summary>
    private static void Update(Pawn control, Map map, RadioRulesDef rules, int now)
    {
        foreach (var group in groups)
        {
            if (!reported[map.uniqueID].Contains(group.Key)) continue;
            string side = SideOf(group.Value, map);
            var key = (map.uniqueID, group.Key);
            if (!lastSide.TryGetValue(key, out var last))
            {
                lastSide[key] = (side, now);
                continue;
            }
            if (last.Side == side || now - last.Tick < rules.netControlUpdateTicks) continue;
            lastSide[key] = (side, now);
            Pawn first = group.Value[0];
            string who = first.Faction?.Name ?? GenLabel.BestKindLabel(first, plural: group.Value.Count > 1, pluralCount: group.Value.Count);
            string text = "PhobosRadioUrgent_NetControlUpdate".Translate(RadioOperators.Name(control).Named("CONTROL"), who.Named("WHO"), side.Named("SIDE")).Resolve();
            Messages.Message(text, new LookTargets(first), MessageTypeDefOf.ThreatSmall, historical: false);
            RadioLog.Add(RadioLogKind.Urgent, text);
            if (Seen.Wants("radio.net-control", control)) Seen.Note("radio.net-control", control, who + ", " + side);
        }
    }

    private static string SideOf(List<Pawn> members, Map map)
    {
        float x = 0f, z = 0f;
        foreach (Pawn member in members)
        {
            x += member.Position.x;
            z += member.Position.z;
        }
        return RadarWarning.CompassOf((float)SightingRule.Bearing(x / members.Count - map.Center.x, z / members.Count - map.Center.z));
    }

    private static void Report(Pawn reporter, List<Pawn> members, Map map, RadioNet net, RadioRulesDef rules, int now, MapWayHome way)
    {
        Pawn first = members[0];
        int count = members.Count;
        bool animals = first.RaceProps.Animal;
        string what = animals
            ? "PhobosRadioUrgent_SightAnimals".Translate(count.Named("COUNT"), GenLabel.BestKindLabel(first, plural: count > 1, pluralCount: count).Named("KIND")).Resolve()
            : first.Faction != null
                ? "PhobosRadioUrgent_SightRaiders".Translate(count.Named("COUNT"), first.Faction.Name.Named("FACTION")).Resolve()
                : "PhobosRadioUrgent_SightOthers".Translate(count.Named("COUNT"), GenLabel.BestKindLabel(first, plural: count > 1, pluralCount: count).Named("KIND")).Resolve();
        float x = 0f, z = 0f;
        foreach (Pawn member in members)
        {
            x += member.Position.x;
            z += member.Position.z;
        }
        IntVec3 middle = map.Center;
        string side = RadarWarning.CompassOf((float)SightingRule.Bearing(x / count - middle.x, z / count - middle.z));
        lastSide[(map.uniqueID, GroupKey(first))] = (side, now);
        string text;
        // A faint hop may lose which side; since Radio 0.178.0 the reporter's own line may, where words are counted.
        bool garbled = Rand.Chance((float)SpeechLines.UrgentLossChance(way, rules));
        if (way.Via is { } relay)
        {
            // Radio 0.120.0 (RN19): set to set to the relay, who passes it on at once over their own kit.
            RadioAir.Begin(new Over(reporter, relay, null, OverKind.Sighting, now, now + rules.urgentOverTicks, way.Faint, System.Array.Empty<Thing>()));
            BeginUrgent(relay, OverKind.Sighting, net, rules, now);
            MapRelays.Pause(relay, rules.personRelayPauseTicks);
            text = (garbled ? "PhobosRadioRelay_SightingGarbled" : "PhobosRadioRelay_Sighting").Translate(RadioOperators.Name(relay).Named("RELAY"),
                RadioOperators.Name(reporter).Named("REPORTER"), what.Named("WHAT"), side.Named("SIDE")).Resolve();
            if (Seen.Wants("radio.person-relay", relay, "sighting"))
                Seen.Note("radio.person-relay", relay, reporter.LabelShort + (garbled ? ", garbled" : ""), "sighting",
                    new[] { new KeyValuePair<string, double>("hopMarginDb", way.HopMarginDb) });
        }
        else
        {
            NoteLost(reporter, garbled, way, "sighting");
            BeginUrgent(reporter, OverKind.Sighting, net, rules, now);
            text = (garbled ? "PhobosRadioUrgent_SightingGarbled" : "PhobosRadioUrgent_Sighting").Translate(RadioOperators.Name(reporter).Named("REPORTER"),
                what.Named("WHAT"), side.Named("SIDE")).Resolve();
        }
        Messages.Message(text, new LookTargets(reporter, first), MessageTypeDefOf.ThreatSmall, historical: false);
        if (garbled) NoteWords(reporter, text, RadioOperators.Name(reporter), side, "sighting");
        RadioLog.Add(RadioLogKind.Urgent, text);
        string variant = animals ? "animals" : first.Faction != null ? "raiders" : "others";
        if (Seen.Wants("radio.sighting", reporter, variant))
            Seen.Note("radio.sighting", reporter, what, variant, new[] { new KeyValuePair<string, double>("count", count) });
        if (RadioMod.Settings.sightingsTakeCover && RadioStandingOrders.PassesSightings(map)) TakeCover(map, net, rules);
    }

    /// <summary>
    /// The standing order "pass sightings to everyone" (RN17): each colonist in touch who does not fight, outdoors, not drafted and free to be
    /// interrupted, goes to the nearest room indoors and stays a while (the take-cover job).
    /// </summary>
    internal static void TakeCover(Map map, RadioNet net, RadioRulesDef rules)
    {
        int sent = 0;
        colonistsScratch.Clear();
        colonistsScratch.AddRange(map.mapPawns.FreeColonistsSpawned);
        foreach (Pawn pawn in colonistsScratch)
        {
            if (!pawn.Spawned || pawn.Drafted || pawn.Downed || pawn.InMentalState || !NonFighter(pawn) || !RadioUsers.OnNet(pawn)) continue;
            if (pawn.CurJobDef == RadioUrgentDefOf.PhobosRadio_TakeCover || !RadioAdvice.Interruptible(pawn)) continue;
            if (pawn.GetRoom() is { PsychologicallyOutdoors: false }) continue;
            if (Shelter(pawn, map, rules.coverRegions) is not { } cell) continue;
            Job job = JobMaker.MakeJob(RadioUrgentDefOf.PhobosRadio_TakeCover, cell);
            pawn.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false);
            sent++;
        }
        if (sent == 0) return;
        RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioUrgent_TookCover".Translate(sent.Named("COUNT")).Resolve());
        if (Seen.Wants("radio.take-cover", null)) Seen.Note("radio.take-cover", null, sent + " colonists", null, new[] { new KeyValuePair<string, double>("count", sent) });
    }

    /// <summary>
    /// Radio 0.129.0 (RR8): everyone in touch who is outdoors, not drafted and free to be interrupted goes in (the take-cover job), as for
    /// weather. How many went.
    /// </summary>
    internal static int GoIndoors(Map map, RadioNet net, RadioRulesDef rules)
    {
        int sent = 0;
        colonistsScratch.Clear();
        colonistsScratch.AddRange(map.mapPawns.FreeColonistsSpawned);
        foreach (Pawn pawn in colonistsScratch)
        {
            if (!pawn.Spawned || pawn.Drafted || pawn.Downed || pawn.InMentalState || !RadioUsers.OnNet(pawn)) continue;
            if (pawn.CurJobDef == RadioUrgentDefOf.PhobosRadio_TakeCover || !RadioAdvice.Interruptible(pawn)) continue;
            if (pawn.GetRoom() is { PsychologicallyOutdoors: false }) continue;
            if (Shelter(pawn, map, rules.coverRegions) is not { } cell) continue;
            pawn.jobs.StartJob(JobMaker.MakeJob(RadioUrgentDefOf.PhobosRadio_TakeCover, cell), JobCondition.InterruptForced, null, resumeCurJobAfterwards: false);
            sent++;
        }
        return sent;
    }

    /// <summary>Who does not fight [A]: one who cannot do violence, or carries no weapon.</summary>
    public static bool NonFighter(Pawn pawn) => pawn.WorkTagIsDisabled(WorkTags.Violent) || pawn.equipment?.Primary == null;

    /// <summary>The nearest room indoors the colonist can reach, searched over at most <paramref name="maxRegions"/> regions: a cell in it, or null.</summary>
    private static IntVec3? Shelter(Pawn pawn, Map map, int maxRegions)
    {
        Region? start = pawn.GetRegion();
        if (start == null) return null;
        IntVec3? found = null;
        TraverseParms parms = TraverseParms.For(pawn);
        RegionTraverser.BreadthFirstTraverse(start, (from, to) => to.Allows(parms, isDestination: false), region =>
        {
            if (region.IsDoorway || region.Room is not { PsychologicallyOutdoors: false, IsPrisonCell: false } room || room.Fogged) return false;
            if (!region.TryFindRandomCellInRegion(c => c.Standable(map) && !c.IsForbidden(pawn), out IntVec3 cell)) return false;
            found = cell;
            return true;
        }, maxRegions);
        return found is { } at && pawn.CanReach(at, PathEndMode.OnCell, Danger.Deadly) ? at : null;
    }

    // ---- Dev actions ----

    /// <summary>
    /// Dev action: this colonist calls for help now, alone or not, about the trouble they are in (down them or cut them first to see help
    /// sent); in no trouble, as under attack, which sends nobody. Why not, or null.
    /// </summary>
    public static string? CallNow(Pawn pawn)
    {
        if (!pawn.Spawned || RadioNet.For(pawn.Map) is not { } net) return "not on a map";
        if (!AbleToCall(pawn)) return "asleep or unable to talk";
        // Radio 0.120.0: as a real call goes, kit first and then a colonist who hears them (RN19).
        MapWayHome way = MapRelays.ForUrgent(pawn, net, RadioRulesDef.Current);
        if (!way.Found) return "no hand-held in touch, and nobody in touch hears theirs";
        calling.Remove(pawn);
        nextCall.Remove(pawn);
        HelpTrouble trouble = TroubleOf(pawn, RadioRulesDef.Current, Find.TickManager.TicksGame);
        StartCall(pawn, trouble == HelpTrouble.None ? HelpTrouble.Attacked : trouble, pawn.Map, net, RadioRulesDef.Current, Find.TickManager.TicksGame, way);
        return null;
    }

    /// <summary>Dev action: forget the sightings already reported on this map, and look again now.</summary>
    public static void SightingsAgain(Map map)
    {
        reported.Remove(map.uniqueID);
        if (RadioNet.For(map) is { } net) LookForThreats(map, net, RadioRulesDef.Current, Find.TickManager.TicksGame);
    }
}

[DefOf]
public static class RadioUrgentDefOf
{
    public static JobDef PhobosRadio_TakeCover = null!;

    static RadioUrgentDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioUrgentDefOf));
}
