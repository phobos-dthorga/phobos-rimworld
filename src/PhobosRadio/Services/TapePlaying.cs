using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Interface;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Tapes;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>A tape playing to somebody with nobody beside them: by something in their room, or over the radio they wear. Saved.</summary>
public sealed class TapeRun : IExposable
{
    public PhobosTape? tape;
    public Pawn? listener;
    /// <summary>What plays it: the thing in their room, or the station that serves their radio.</summary>
    public Thing? player;
    public bool overRadio, ordered;
    public int until;

    public void ExposeData()
    {
        Scribe_References.Look(ref tape, "PhobosRun_Tape");
        Scribe_References.Look(ref listener, "PhobosRun_Listener");
        Scribe_References.Look(ref player, "PhobosRun_Player");
        Scribe_Values.Look(ref overRadio, "PhobosRun_OverRadio");
        Scribe_Values.Look(ref ordered, "PhobosRun_Ordered");
        Scribe_Values.Look(ref until, "PhobosRun_Until");
    }
}

/// <summary>How a tape would reach its listener now, or why it cannot.</summary>
/// <param name="Player">What would play it; null where nothing can.</param>
/// <param name="Carrier">Who would be sent, for a way that sends somebody.</param>
/// <param name="NoWay">There is nothing to play it on, or nobody to bring it: waiting would not help, as it would where they have only just heard another.</param>
public readonly record struct TapePlan(TapeRoute Route, string? Refusal, Thing? Player, Pawn? Carrier, bool NoWay = false);

/// <summary>
/// Playing tapes (Radio 0.221.0; docs/development/radio-care-mail.md, CL18, CL28 and CL29): which way a tape takes to its listener, the ones playing now, and what a hearing does once it
/// is over. The ways are chosen by <see cref="TapeRouteRule"/>, which keeps people away from somebody violent. The tape itself stays where it is kept: whoever fetches it walks there
/// for it, and nothing can be lost by being called away [simplification].
/// <para>
/// Cost: nothing with no tapes in the game. With some, a look every 250 ticks at only those people who have one made for them, and at the tapes playing. The shelves and rooms are
/// searched when a button is pressed, never on a tick.
/// </para>
/// </summary>
public static class TapePlaying
{
    public const int LookTicks = 250;

    static List<TapeRun> runs = new();
    /// <summary>When each person was last played a tape, and when each pair last had one recorded, in game ticks.</summary>
    static Dictionary<string, int> played = new(), recorded = new();
    /// <summary>Who the player has been told of in this breakdown. Not saved: after a load they are told once more.</summary>
    static readonly WatchRule<Pawn> watch = new();
    /// <summary>Those broken down now who are played a tape with nobody ordering it (Radio 0.224.0), and the tapes somebody has to set going for them. Neither is saved: the next look finds them again.</summary>
    static readonly HashSet<Pawn> sought = new();
    static readonly Dictionary<Pawn, TapePlace> toFetch = new();
    static int soughtAt = -99999;

    static int Now => Find.TickManager.TicksGame;
    static int PlayTicks => (int)(CareRulesDef.Current.playHours * GenDate.TicksPerHour);

    public static IReadOnlyList<TapeRun> Runs => runs;

    public static void Clear()
    {
        runs = new List<TapeRun>();
        played = new Dictionary<string, int>();
        recorded = new Dictionary<string, int>();
        watch.Clear();
        sought.Clear();
        toFetch.Clear();
        soughtAt = -99999;
    }

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) runs.RemoveAll(static run => run.tape is not { Destroyed: false } || run.listener is not { Dead: false });
        Scribe_Collections.Look(ref runs, "PhobosTapeRuns", LookMode.Deep);
        Scribe_Collections.Look(ref played, "PhobosTapesPlayed", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref recorded, "PhobosTapesRecorded", LookMode.Value, LookMode.Value);
        runs ??= new List<TapeRun>();
        played ??= new Dictionary<string, int>();
        recorded ??= new Dictionary<string, int>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) runs.RemoveAll(static run => run?.tape == null || run.listener == null);
    }

    // ---- Recording ----

    static string Pair(Pawn speaker, Pawn listener) => Persons.TextOf(speaker) + "|" + Persons.TextOf(listener);

    /// <summary>Ticks until this person may record another tape for that one; 0 for now.</summary>
    public static int RecordWait(Pawn speaker, Pawn listener) => recorded.TryGetValue(Pair(speaker, listener), out int at)
        ? Math.Max(0, at + (int)(CareRulesDef.Current.daysBetweenTapes * GenDate.TicksPerDay) - Now) : 0;

    public static void Recorded(Pawn speaker, Pawn listener) => recorded[Pair(speaker, listener)] = Now;

    // ---- Which way ----

    static bool PlaysTapes(Thing? thing) => thing.TryGetComp<CompPhobosTapePlayer>() is { Props.plays: true } && Goes(thing!);

    /// <summary>Whether something that plays or records tapes could now: it has power if it takes any, is not broken, and is no radio that a flare has silenced.</summary>
    internal static bool Goes(Thing thing) => thing.TryGetComp<CompPhobosTapePlayer>() is { Works: true } && (thing.TryGetComp<CompRadio>() == null || RadioFlare.Works(thing));

    static IEnumerable<Thing> Players(Map map) => TapePlayers.On(map).Where(static player => player.parent.Faction is { IsPlayer: true } && PlaysTapes(player.parent)).Select(static player => player.parent);

    /// <summary>Well enough to be sent to hear a tape, or to fetch one for somebody else.</summary>
    internal static bool Able(Pawn pawn) => RadioUsers.Able(pawn, talk: false) && pawn.IsColonistPlayerControlled && !pawn.InBed();

    /// <summary>Whether they could hear it at all. Somebody unconscious is given the benefit of the doubt: their hearing as the game counts it is gone with their consciousness.</summary>
    static bool Deaf(Pawn pawn) => !RadioUsers.Hears(pawn) && !pawn.Downed;

    static bool Carries(Pawn pawn) => Able(pawn) && !pawn.Drafted && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    internal static bool InRoom(Thing? thing, Room? room) => thing != null && room is { ProperRoom: true } && thing.GetRoom() == room;

    /// <summary>How this tape would reach this listener now.</summary>
    /// <param name="by">Who would bring it, for one who has offered (Radio 0.222.0: somebody looking for work); with none given, whoever is nearest.</param>
    public static TapePlan Plan(TapePlace place, Pawn listener, bool ordered, Pawn? by = null)
    {
        TapePlan No(string why) => new(TapeRoute.None, why, null, null);
        NamedArgument who = listener.LabelShortCap.Named("LISTENER");
        if (!listener.Spawned || place.At is not { Spawned: true } at || at.Map != listener.Map) return No("PhobosRadioTapes_NotHere".Translate(who).Resolve());
        if (place.Tape.Kind?.Worker.Refusal(place.Tape, listener) is { } own) return No(own);
        if (runs.Any(run => run.listener == listener)) return No("PhobosRadioTapes_PlayingNow".Translate(who).Resolve());
        if (Wait(listener) is > 0 and var wait) return No("PhobosRadioTapes_TooSoon".Translate(who, wait.ToStringTicksToPeriod().Named("TIME")).Resolve());
        if (Deaf(listener)) return No("PhobosRadioTapes_Deaf".Translate(who).Resolve());

        Map map = listener.Map;
        Room? room = listener.GetRoom();
        List<Thing> players = Players(map).ToList();
        Thing? near = players.FirstOrDefault(player => InRoom(player, room));
        Thing? station = RadioUsers.InTouch(listener) ? RadioNet.For(map).ServedBy(listener) : null;
        if (station != null && !PlaysTapes(station)) station = null;
        bool able = Able(listener);
        Pawn? carrier = able ? null : by == null ? SendNearest.Find(at, pawn => pawn != listener && Carries(pawn), PathEndMode.Touch) : Carries(by) && by.CanReach(at, PathEndMode.Touch, Danger.Some) ? by : null;
        var scene = new TapeScene(able, MindCare.Violent(listener), near != null && InRoom(at, room), station != null, station != null && InRoom(at, station.GetRoom()), carrier != null, near != null,
            players.Count > 0, ordered);
        (TapeRoute route, TapeWhyNot why) = TapeRouteRule.Choose(scene);
        switch (route)
        {
            case TapeRoute.GoesThemself:
                Thing? best = players.Where(player => listener.CanReach(player, PathEndMode.Touch, Danger.Some) && RadioSeats.CanSit(listener, player)).OrderBy(player => player.Position.DistanceToSquared(at.Position)).FirstOrDefault();
                return best == null || !listener.CanReach(at, PathEndMode.Touch, Danger.Some) ? No("PhobosRadioTapes_NoWayThere".Translate(who).Resolve()) : new TapePlan(route, null, best, null);
            case TapeRoute.PlayerInRoom: return new TapePlan(route, null, near, null);
            case TapeRoute.OwnRadio: return new TapePlan(route, null, station, null);
            case TapeRoute.FetchedThenRadio: return new TapePlan(route, null, station, carrier);
            case TapeRoute.Brought: return new TapePlan(route, null, near, carrier);
            default:
                return No((why switch
                {
                    TapeWhyNot.NobodyToBringIt => "PhobosRadioTapes_NobodyToBringIt",
                    TapeWhyNot.WouldMeanGoingNear => "PhobosRadioTapes_WouldMeanGoingNear",
                    _ => "PhobosRadioTapes_NothingToPlayItOn",
                }).Translate(who).Resolve()) with { NoWay = why != TapeWhyNot.WouldMeanGoingNear };
        }
    }

    /// <summary>Ticks until somebody may be played another tape; 0 for now.</summary>
    static int Wait(Pawn listener) => played.TryGetValue(Persons.TextOf(listener), out int at) ? Math.Max(0, at + (int)(CareRulesDef.Current.hoursBetweenPlays * GenDate.TicksPerHour) - Now) : 0;

    /// <summary>What a way is, in a few words.</summary>
    public static string RouteText(TapePlan plan, Pawn listener) => plan.Refusal ?? ("PhobosRadioTapes_Way" + plan.Route).Translate(listener.LabelShortCap.Named("LISTENER"), (plan.Carrier?.LabelShortCap ?? "").Named("CARRIER"),
        (plan.Player?.LabelNoCount ?? "").Named("PLAYER")).Resolve();

    // ---- Playing ----

    /// <summary>Sets a tape going, by whichever way there is now. Whether it was.</summary>
    public static bool Start(TapePlace place, Pawn listener, bool ordered)
    {
        TapePlan plan = Plan(place, listener, ordered);
        if (plan.Refusal is { } why)
        {
            if (ordered) Messages.Message(why, listener, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        if (plan.Route is TapeRoute.PlayerInRoom or TapeRoute.OwnRadio)
        {
            Begin(place.Tape, listener, plan.Player!, plan.Route == TapeRoute.OwnRadio, ordered);
            return true;
        }
        Job job = JobFor(place, listener, plan);
        Pawn goes = plan.Carrier ?? listener;
        return ordered ? SendNearest.Order(goes, job) : goes.jobs.TryTakeOrderedJob(job, JobTag.Misc, requestQueueing: true);
    }

    /// <summary>The job of whoever goes for a tape, by a way that sends somebody.</summary>
    internal static Job JobFor(TapePlace place, Pawn listener, TapePlan plan)
    {
        Job job = JobMaker.MakeJob(CareDefOf.PhobosRadio_PlayTape, place.At, plan.Player, listener);
        job.targetQueueA = new List<LocalTargetInfo> { place.Tape };
        return job;
    }

    /// <summary>A tape starts to play to somebody with nobody beside them.</summary>
    internal static void Begin(PhobosTape tape, Pawn listener, Thing player, bool overRadio, bool ordered)
    {
        if (runs.Any(run => run.listener == listener)) return;
        if (toFetch.Remove(listener) && !ordered) NoteByItself(listener, tape, "set going");
        runs.Add(new TapeRun { tape = tape, listener = listener, player = player, overRadio = overRadio, ordered = ordered, until = Now + PlayTicks });
        Messages.Message((overRadio ? "PhobosRadioTapes_StartedRadio" : "PhobosRadioTapes_StartedRoom").Translate(listener.LabelShortCap.Named("LISTENER"), tape.SpeakerName.Named("SPEAKER")).Resolve(), listener,
            MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Somebody has heard a tape through: what it does is its kind's, and the recording is a little staler.</summary>
    /// <param name="where">The room it was heard in, for a screen; null where it came over the radio, which carries no pictures.</param>
    internal static void Heard(PhobosTape tape, Pawn listener, Room? where, bool ordered)
    {
        var hearing = new TapeHearing(KinTapeRule.Kind(tape.Pictures, tape.Pictures && PhobosScreens.In(where) != null), TapeWear.Worth(tape.Key), TapeWear.HeardBy(tape.Key, listener), MindCare.Violent(listener), ordered);
        TapeWear.Played(tape.Key, listener);
        played[Persons.TextOf(listener)] = Now;
        tape.Kind?.Worker.Played(tape, listener, hearing);
        if (Seen.Wants("radio.tape-heard", listener, where == null ? "radio" : "room"))
            Seen.Note("radio.tape-heard", listener, tape.Title, where == null ? "radio" : "room", new[] { new KeyValuePair<string, double>("worth", hearing.Worth) });
    }

    // ---- By themselves (Radio 0.224.0; CL33) ----

    /// <summary>Those a tape has been chosen for that somebody has to set going, for whoever looks for work.</summary>
    internal static IReadOnlyCollection<Pawn> ToFetch => toFetch.Keys;

    /// <summary>
    /// Plays somebody who has broken down the best tape they have here, with nobody ordering it: at once where it can reach them, else it waits for somebody to set it going, in the same
    /// way. A dead person's voice, one they do not care for, and a tape that should rest are never chosen; and nobody is sent near somebody violent.
    /// </summary>
    /// <returns>Whether it plays now.</returns>
    static bool SeekFor(Pawn listener)
    {
        toFetch.Remove(listener);
        foreach (TapePlace place in TapeArchive.For(listener, listener.Map).Where(place => place.Tape.Kind?.Worker.PlaysByItself(place.Tape, listener) == true)
            .Select(place => (Place: place, Value: KinTapeRule.ChosenByItself(TapeWear.Worth(place.Tape.Key), TapeWear.HeardBy(place.Tape.Key, listener)))).Where(static each => each.Value > 0f)
            .OrderByDescending(static each => each.Value).Take(MostTried).Select(static each => each.Place).ToList())
        {
            TapePlan plan = Plan(place, listener, ordered: false);
            if (plan.Route is TapeRoute.PlayerInRoom or TapeRoute.OwnRadio)
            {
                Begin(place.Tape, listener, plan.Player!, plan.Route == TapeRoute.OwnRadio, ordered: false);
                NoteByItself(listener, place.Tape, "nobody sent");
                return true;
            }
            if (plan.Route is TapeRoute.FetchedThenRadio or TapeRoute.Brought)
            {
                toFetch[listener] = place;
                return false;
            }
        }
        return false;
    }

    /// <summary>Everybody with a tape that is fresh and would be played to them by itself, whoever it is from: nobody records another for them unasked.</summary>
    internal static HashSet<Pawn> Provided()
    {
        var provided = new HashSet<Pawn>();
        foreach (PhobosTape tape in TapeRegistry.All)
            if (tape.Listener is { } listener && !provided.Contains(listener) && KinTapeRule.Fresh(TapeWear.Worth(tape.Key)) && tape.Kind?.Worker.PlaysByItself(tape, listener) == true) provided.Add(listener);
        return provided;
    }

    /// <summary>The most tapes asked about for one person in one look.</summary>
    const int MostTried = 3;

    static void NoteByItself(Pawn listener, PhobosTape tape, string how)
    {
        if (Seen.Wants("radio.tape-by-itself", listener, how)) Seen.Note("radio.tape-by-itself", listener, tape.Title, how);
    }

    /// <summary>Once an hour while somebody who may be played one is broken down: another tape, as soon as they may hear one.</summary>
    static void SeekAgain()
    {
        if (sought.Count == 0 || Now - soughtAt < GenDate.TicksPerHour) return;
        soughtAt = Now;
        sought.RemoveWhere(static listener =>
        {
            if (listener is { Dead: false, Spawned: true } && MindCare.BrokenDown(listener)) return false;
            toFetch.Remove(listener);
            return true;
        });
        foreach (Pawn listener in sought) SeekFor(listener);
    }

    /// <summary>What somebody looking for work would do to set such a tape going: any doctor, and friends who haul.</summary>
    internal static Job? FetchJob(Pawn pawn, Pawn listener, bool friendsOnly, bool forced)
    {
        if (pawn == listener || !toFetch.TryGetValue(listener, out TapePlace? chosen) || !listener.Spawned || listener.Map != pawn.Map || !MindCare.BrokenDown(listener)) return null;
        if (friendsOnly && !forced && !Frenemies.CaresFor(pawn, listener) || MailedTherapy.BeingBrought(listener, pawn) || TapeArchive.PlaceOf(chosen.Tape) is not { } place) return null;
        TapePlan plan = Plan(place, listener, ordered: forced, by: pawn);
        return plan.Route is TapeRoute.FetchedThenRadio or TapeRoute.Brought ? JobFor(place, listener, plan) : null;
    }

    /// <summary>The look every 250 ticks: at the tapes playing, and at only those who have a tape made for them. With neither, two counts are read.</summary>
    internal static void Look()
    {
        for (int i = runs.Count - 1; i >= 0; i--)
        {
            TapeRun run = runs[i];
            bool goes = run is { tape.Destroyed: false, listener: { Dead: false, Spawned: true } ear } && PlaysTapes(run.player)
                && (run.overRadio ? RadioNet.For(ear.Map).ServedBy(ear) != null : InRoom(run.player, ear.GetRoom()));
            if (goes && Now < run.until) continue;
            runs.RemoveAt(i);
            if (goes) Heard(run.tape!, run.listener!, run.overRadio ? null : run.listener!.GetRoom(), run.ordered);
            else if (run.listener is { Dead: false } cut) Messages.Message("PhobosRadioTapes_CutOff".Translate(cut.LabelShortCap.Named("LISTENER")).Resolve(), cut, MessageTypeDefOf.CautionInput, historical: false);
        }
        if (TapeRegistry.Listeners.Count == 0) return;
        watch.Look(TapeRegistry.Listeners.Keys, static listener => listener.Spawned && MindCare.BrokenDown(listener), Tell);
        SeekAgain();
    }

    /// <summary>Somebody with a tape here has broken down: one is played to them by itself where that may be, and the player is told.</summary>
    static void Tell(Pawn listener)
    {
        if (!listener.Map.IsPlayerHome || !listener.IsColonist) return;
        int here = TapeArchive.For(listener, listener.Map).Count;
        if (here == 0) return;
        if (CareWriters.May(listener))
        {
            sought.Add(listener);
            // That it plays is told as it begins.
            if (SeekFor(listener)) return;
        }
        Messages.Message((toFetch.ContainsKey(listener) ? "PhobosRadioTapes_BrokenDownWaits" : "PhobosRadioTapes_BrokenDown").Translate(listener.LabelShortCap.Named("LISTENER"), here.Named("COUNT")).Resolve(), listener, MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("radio.tape-breakdown-told", listener)) Seen.Note("radio.tape-breakdown-told", listener, here + " tapes");
    }

    // ---- Buttons ----

    /// <summary>The tapes somebody has here, as lines to choose from: the best first, each with how it would reach them.</summary>
    static List<FloatMenuOption> Options(Pawn listener) => TapeArchive.For(listener, listener.Map).GroupBy(static place => place.Tape.Key).Select(static same => same.First())
        .Select(place => (Place: place, Plan: Plan(place, listener, ordered: true))).OrderBy(static each => each.Plan.Refusal != null).ThenBy(static each => each.Place.Tape.SpeakerDied)
        .ThenByDescending(static each => TapeWear.Worth(each.Place.Tape.Key)).Select(each =>
        {
            string label = each.Place.Tape.Title + " (" + TapeWear.Worth(each.Place.Tape.Key).ToStringPercent() + "): " + RouteText(each.Plan, listener);
            return new FloatMenuOption(label, each.Plan.Refusal != null ? null : () => Ask(each.Place, listener));
        }).ToList();

    /// <summary>The voice of somebody who has died is asked about first, with what is likely to come of it.</summary>
    static void Ask(TapePlace place, Pawn listener)
    {
        if (!place.Tape.SpeakerDied)
        {
            Start(place, listener, ordered: true);
            return;
        }
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioTapes_AskDead".Translate(place.Tape.SpeakerName.Named("SPEAKER"), listener.LabelShortCap.Named("LISTENER"),
            ("PhobosRadioTapes_Dead" + HomeTape.DeadVoiceOf(place.Tape, listener)).Translate(listener.LabelShortCap.Named("LISTENER")).Named("EXPECTED")), () => Start(place, listener, ordered: true)));
    }

    /// <summary>The button on somebody who has a tape made for them.</summary>
    internal static IEnumerable<Gizmo> ButtonsOn(Pawn pawn)
    {
        if (!TapeRegistry.Listeners.ContainsKey(pawn) || !pawn.Spawned || !pawn.IsColonist || !pawn.Map.IsPlayerHome) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioTapes_PlayGizmo".Translate(),
            defaultDesc = "PhobosRadioTapes_PlayGizmoDesc".Translate(pawn.LabelShortCap.Named("LISTENER")),
            icon = TapeDefOf.Phobos_Tape.uiIcon,
            action = () =>
            {
                List<FloatMenuOption> options = Options(pawn);
                if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioTapes_NoneHere".Translate(pawn.LabelShortCap.Named("LISTENER")), null));
                Find.WindowStack.Add(new FloatMenu(options));
            },
        };
    }

    /// <summary>The tapes window's own button: the one tape ticked, to whoever it is for.</summary>
    internal static IEnumerable<TapeAction> InWindow(Map home, IReadOnlyList<TapePlace> ticked)
    {
        TapePlace? one = ticked.Count == 1 ? ticked[0] : null;
        Pawn? listener = one?.Tape.Listener;
        TapePlan? plan = one != null && listener != null ? Plan(one, listener, ordered: true) : null;
        yield return new TapeAction("PhobosRadioTapes_Play".Translate(), one == null ? "PhobosRadioTapes_TickOne".Translate().Resolve() : listener == null ? "PhobosRadioTapes_ListenerGone".Translate(one.Tape.ListenerName.Named("LISTENER")).Resolve()
            : plan!.Value.Refusal, () => Ask(one!, listener!), plan is { Refusal: null } way ? RouteText(way, listener!) : null);
    }

    // ---- Testing ----

    /// <summary>For testing: every tape playing now is over at the next look.</summary>
    internal static int FinishAll()
    {
        foreach (TapeRun run in runs) run.until = Now;
        return runs.Count;
    }

    /// <summary>For testing: nobody has to wait before the next tape, to record one or to hear one.</summary>
    internal static void ForgetWaits()
    {
        played.Clear();
        recorded.Clear();
    }
}

/// <summary>One colonist's voice for another (docs/development/radio-care-mail.md, CL18 and CL29): what it is worth goes by what the listener thinks of the speaker, and then by how well they talk.</summary>
public sealed class HomeTape : PhobosTapeWorker
{
    /// <summary>What the listener thinks of the speaker now; what they thought when it was made, once the game has let the speaker go.</summary>
    static int Opinion(PhobosTape tape, Pawn listener) => tape.Speaker is { } speaker && listener.relations != null ? listener.relations.OpinionOf(speaker) : tape.OpinionThen;

    internal static DeadVoice DeadVoiceOf(PhobosTape tape, Pawn listener) => KinTapeRule.Dead(Opinion(tape, listener), tape.DaysSinceDeath);

    public override string? Refusal(PhobosTape tape, Pawn listener) => tape.IsFor(listener) ? null : "PhobosRadioTapes_NotForThem".Translate(tape.ListenerName.Named("LISTENER")).Resolve();

    /// <summary>Never the voice of somebody they do not care for, as it would say nothing to them.</summary>
    public override bool PlaysByItself(PhobosTape tape, Pawn listener) => base.PlaysByItself(tape, listener) && Opinion(tape, listener) > 0;

    /// <summary>What the voice of somebody who has died does, whatever the tape was made for: a comfort or a hurt, and nothing else. Whether the speaker had died.</summary>
    internal static bool PlayedDead(PhobosTape tape, Pawn listener)
    {
        if (!tape.SpeakerDied) return false;
        DeadVoice lands = DeadVoiceOf(tape, listener);
        if (lands != DeadVoice.Nothing && listener.needs?.mood?.thoughts?.memories is { } memories)
            memories.TryGainMemory(ThoughtMaker.MakeThought(CareDefOf.PhobosRadio_HeardTheDeadOnTape, (int)lands - 1));
        Messages.Message(("PhobosRadioTapes_HeardDead" + lands).Translate(listener.LabelShortCap.Named("LISTENER"), tape.SpeakerName.Named("SPEAKER")).Resolve(), listener,
            lands == DeadVoice.Comfort ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.tape-dead-voice", listener, lands.ToString())) Seen.Note("radio.tape-dead-voice", listener, tape.Title, lands.ToString());
        return true;
    }

    public override void Played(PhobosTape tape, Pawn listener, TapeHearing hearing)
    {
        NamedArgument who = listener.LabelShortCap.Named("LISTENER"), voice = tape.SpeakerName.Named("SPEAKER");
        if (PlayedDead(tape, listener)) return;
        // What was kept with the tape is how well they spoke; what the listener thinks of them is asked now.
        float strength = KinTapeRule.Strength(Opinion(tape, listener), Mathf.RoundToInt(tape.Strength * 20f));
        MindCare.Lift(listener, CareDefOf.PhobosRadio_HeardTape, tape.Speaker, KinTapeRule.Mood(strength, hearing.Kind, hearing.Worth));
        float hours = MindCare.Shorten(listener, KinTapeRule.Coma(strength, hearing.Kind, hearing.Worth));
        if (MindCare.BrokenDown(listener) && Rand.Chance(KinTapeRule.Breakthrough(strength, hearing.Kind, hearing.Worth, hearing.HeardBefore || hearing.Violent)) && MindCare.End(listener))
        {
            Messages.Message("PhobosRadioTapes_Ended".Translate(who, voice).Resolve(), listener, MessageTypeDefOf.PositiveEvent);
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioTapes_Ended".Translate(who, voice).Resolve());
            if (Seen.Wants("radio.tape-ended-breakdown", listener)) Seen.Note("radio.tape-ended-breakdown", listener, tape.Title);
            return;
        }
        Messages.Message((hours > 0.1f ? "PhobosRadioTapes_HeardComa".Translate(who, voice, hours.ToString("0.#").Named("HOURS")) : strength <= 0f ? "PhobosRadioTapes_HeardNothing".Translate(who, voice)
            : "PhobosRadioTapes_Heard".Translate(who, voice)).Resolve(), listener, strength > 0f ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

/// <summary>Adds our buttons to tapes and to people, and saves and moves on what plays (Radio 0.221.0): a modulo a tick.</summary>
[StaticConstructorOnStartup]
public static class CareStartup
{
    static CareStartup()
    {
        PawnCommands.Register(TapePlaying.ButtonsOn);
        PhobosTapes.AddActions(TapePlaying.InWindow);
    }
}

public class GameComponent_PhobosCare : GameComponent
{
    // Made once for each game, new or loaded: nothing of another game's stays.
    public GameComponent_PhobosCare(Game game)
    {
        TapePlaying.Clear();
        MailedTherapy.Clear();
        CareWriters.Clear();
        // Radio 0.225.0: friends by letter.
        PenPals.Clear();
    }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % TapePlaying.LookTicks == 173) TapePlaying.Look();
        if (now % MailedTherapy.LookTicks == 797) MailedTherapy.Look();
    }

    public override void ExposeData()
    {
        TapePlaying.ExposeData();
        MailedTherapy.ExposeData();
        CareWriters.ExposeData();
        PenPals.ExposeData();
    }
}
