using System.Collections.Generic;
using Phobos.Framework.Work;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// A radio call that runs beside the colonist's work (Radio 0.135.0; docs/development/radio-on-the-go.md, the owner's direction of 1 Dec 2026:
/// "interact with their handheld radios simply while they're doing other tasks, just as you would in real life"). It is no job: whatever the
/// colonist was doing goes on. Each kind is a small class that calls the same service functions its desk job calls, so a call at a desk and a
/// call on the go have one outcome. Saved with the game.
/// </summary>
public abstract class RadioCallOnTheGo : IExposable
{
    public Pawn caller = null!;
    /// <summary>The station carrying the call (for a call afar, the one whose channel it takes), or null.</summary>
    public Thing? carrier;
    public int start;
    public int end;
    public int talked;
    public int nextStep;

    /// <summary>The map whose stations the call goes out from: its carrier's, which may be a colony's while the caller is elsewhere (Radio
    /// 0.141.0), else the caller's own.</summary>
    protected internal Map? CallMap => carrier?.MapHeld ?? caller?.MapHeld;

    /// <summary>What the call asks of its route; one static object per kind.</summary>
    public abstract CallNeeds Needs { get; }

    /// <summary>How often <see cref="Step"/> runs, in ticks; 0 for never.</summary>
    public virtual int StepTicks => 0;

    /// <summary>What the call is, for the hand-held's button and messages: "an evening call to Ann".</summary>
    public abstract string Label { get; }

    /// <summary>What the caller waits for now and how long is left, as a job's line, or null (Radio 0.200.2). Built on each read, for the button's tip
    /// and its menu: a call on the go has no job to show it.</summary>
    public virtual string? Waiting => null;

    /// <summary>How long the call lasts when the player orders it from the hand-held's menu, in ticks (as long as at a desk).</summary>
    public virtual int OrderedLength => GenDate.TicksPerHour;

    /// <summary>Which of the stations able to carry the call takes it, given the station serving the caller (Radio 0.250.1, MC11): null for the
    /// first, as before; a faction call names the one its line goes out from.</summary>
    protected internal virtual Thing? Choose(Pawn caller, Thing serving, List<Thing> able) => null;

    /// <summary>Whether a call that ends early is worth a message of its own (a kind that reports its own ending says no).</summary>
    public virtual bool SaysDropped => true;

    /// <summary>The call has begun.</summary>
    protected internal virtual void Began() { }

    /// <summary>The call went on for <paramref name="ticks"/> more.</summary>
    protected internal virtual void Advanced(int ticks) { }

    /// <summary>Every <see cref="StepTicks"/>: a contest try, a call into a pile-up.</summary>
    protected internal virtual void Step() { }

    /// <summary>Whether the call has done what it set out to do before its time was up.</summary>
    protected internal virtual bool Finished => false;

    /// <summary>The kind's own reason to end now (the one called away, the contest over), or null.</summary>
    protected internal virtual string? Holds() => null;

    /// <summary>The player hung it up from the hand-held's button: told just before it ends.</summary>
    protected internal virtual void HungUp() { }

    /// <summary>The call has ended: <paramref name="done"/> when it ran its time or finished, false when its route broke or it was hung up.</summary>
    protected internal abstract void Ended(bool done);

    public virtual void ExposeData()
    {
        Scribe_References.Look(ref caller, "PhobosRadioGo_Caller");
        Scribe_References.Look(ref carrier, "PhobosRadioGo_Carrier");
        Scribe_Values.Look(ref start, "PhobosRadioGo_Start");
        Scribe_Values.Look(ref end, "PhobosRadioGo_End");
        Scribe_Values.Look(ref talked, "PhobosRadioGo_Talked");
        Scribe_Values.Look(ref nextStep, "PhobosRadioGo_NextStep");
    }
}

/// <summary>
/// The calls on the go now (Radio 0.135.0): started by the service that wants a call, looked at every 250 ticks, and ended when their time is up,
/// their work is done, or their route breaks. A close call splits the caller's attention (D'thorga Framework's <see cref="SplitAttention"/>) while
/// it lasts; a call afar takes a channel on its carrier, counted by the net as a call at a desk is.
/// <para>Cost: a handful of calls at most, each looked at every 250 ticks: its route (<see cref="RadioRoutes.StillHolds"/>) and its own step.
/// Nothing per tick.</para>
/// </summary>
public static class RadioCallsOnTheGo
{
    /// <summary>How often the calls are looked at, in ticks: the talk pass's interval.</summary>
    public const int LookTicks = 250;

    /// <summary>The key the split attention of a close call is held under.</summary>
    public const string AttentionKey = "PhobosRadio_CloseCall";

    static List<RadioCallOnTheGo> calls = new();
    static readonly List<RadioCallOnTheGo> looking = new();

    public static IReadOnlyList<RadioCallOnTheGo> All => calls;

    public static void Clear() => calls = new List<RadioCallOnTheGo>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref calls, "PhobosRadioCallsOnTheGo", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            calls ??= new List<RadioCallOnTheGo>();
            calls.RemoveAll(call => call?.caller == null);
        }
    }

    /// <summary>The call this colonist is on now, or null.</summary>
    public static RadioCallOnTheGo? Of(Pawn pawn)
    {
        for (int i = 0; i < calls.Count; i++) if (calls[i].caller == pawn) return calls[i];
        return null;
    }


    /// <summary>Starts a call through <paramref name="carrier"/> for <paramref name="length"/> ticks. False when the caller is already on one.</summary>
    public static bool Start(RadioCallOnTheGo call, Pawn caller, Thing? carrier, int length)
    {
        if (Of(caller) != null) return false;
        int now = Find.TickManager.TicksGame;
        call.caller = caller;
        call.carrier = carrier;
        call.start = now;
        call.end = length >= int.MaxValue - now ? int.MaxValue : now + System.Math.Max(60, length);
        call.nextStep = call.StepTicks > 0 ? now + call.StepTicks : int.MaxValue;
        calls.Add(call);
        if (call.Needs.Close) SplitAttention.Begin(caller, AttentionKey);
        // A call afar asks its carrier for a channel at the net's next look, as a call at a desk does.
        if (call.Needs.TakesChannel && call.CallMap is { } map) RadioNet.For(map).MarkDirty();
        call.Began();
        string variant = call.GetType().Name;
        if (Seen.Wants("radio.on-the-go", caller, variant)) Seen.Note("radio.on-the-go", caller, call.Label, variant);
        if (call.Needs.Close && Seen.Wants("radio.split-attention", caller)) Seen.Note("radio.split-attention", caller, call.Label);
        return true;
    }

    /// <summary>
    /// The player ordered a call from a colonist's hand-held menu: its route is checked again (things change while a menu is open), and the
    /// call begins through the carrier the route finds, or the player is told why not.
    /// </summary>
    public static void Order(Pawn pawn, RadioCallOnTheGo call)
    {
        if (RadioRoutes.OnTheGo(pawn, call.Needs, out Thing? carrier, (serving, able) => call.Choose(pawn, serving, able)) is { } refused)
        {
            Messages.Message(refused, new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Thing? serving = RadioRoutes.LocalCarrier(pawn);
        if (!Start(call, pawn, carrier, call.OrderedLength)) return;
        if (Seen.Wants("radio.on-the-go-ordered", pawn, call.GetType().Name))
            Seen.Note("radio.on-the-go-ordered", pawn, call.Label + " through " + (carrier?.LabelShort ?? "?"), call.GetType().Name);
        if (carrier == null) return;
        if (serving == null && carrier.Map != pawn.Map && Seen.Wants("radio.call-through-home", pawn, call.GetType().Name))
            Seen.Note("radio.call-through-home", pawn, call.Label + " through " + carrier.LabelShort, call.GetType().Name);
        if (serving != null && carrier.GetRoom() != serving.GetRoom() && Seen.Wants("radio.cross-band-link", serving))
            Seen.Note("radio.cross-band-link", serving, call.Label + " on to " + carrier.LabelShort);
    }

    /// <summary>The player hung up this colonist's call, from their hand-held's button.</summary>
    public static void HangUp(Pawn pawn)
    {
        if (Of(pawn) is not { } call) return;
        call.HungUp();
        End(call, done: false, why: null);
    }

    /// <summary>Ends this call quietly, as done, if it is still going: the player closed its window (Radio 0.362.1).</summary>
    public static void Finish(RadioCallOnTheGo call)
    {
        if (calls.Contains(call)) End(call, done: true, why: null);
    }

    /// <summary>Ends this colonist's call quietly, as done: its owner ended it (advice the carer finished).</summary>
    public static void Release(Pawn pawn)
    {
        if (Of(pawn) is { } call) End(call, done: true, why: null);
    }

    /// <summary>Every <see cref="LookTicks"/> ticks, from the game component: each call goes on, steps, or ends.</summary>
    public static void Look()
    {
        if (calls.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        looking.Clear();
        looking.AddRange(calls);
        foreach (RadioCallOnTheGo call in looking)
        {
            if (!calls.Contains(call)) continue;
            string? why = call.caller == null || call.caller.Destroyed ? "" : RadioRoutes.StillHolds(call.caller, call.carrier, call.Needs) ?? call.Holds();
            // The net had no channel on the carrier for it at its last look (never in the first look, before the net has counted it).
            if (why == null && call.Needs.TakesChannel && now - call.start > LookTicks && call.CallMap is { } map && RadioNet.For(map).DeskCallBusy(call.caller!))
                why = "PhobosRadioCall_NoChannel".Translate();
            if (why != null)
            {
                End(call, done: false, why);
                continue;
            }
            int ticks = System.Math.Min(LookTicks, System.Math.Max(0, now - call.start - call.talked));
            call.talked += ticks;
            call.Advanced(ticks);
            if (now >= call.nextStep)
            {
                call.nextStep = now + call.StepTicks;
                call.Step();
            }
            if (call.Finished || now >= call.end) End(call, done: true, why: null);
        }
        looking.Clear();
    }

    /// <summary>The calls afar through a map's stations, each with the carrier whose channel it takes, for the net to serve as calls at a desk; the
    /// caller may be on another map (Radio 0.141.0).</summary>
    public static void AddCarrierCalls(Map map, List<(Pawn, Thing)> into)
    {
        foreach (RadioCallOnTheGo call in calls)
            if (call.Needs.TakesChannel && call.carrier is { Spawned: true } carrier && carrier.Map == map && call.caller is { Spawned: true } caller)
                into.Add((caller, carrier));
    }

    private static void End(RadioCallOnTheGo call, bool done, string? why)
    {
        calls.Remove(call);
        if (call.caller == null) return;
        RadioOnAir.Release(call.caller);
        if (call.Needs.Close) SplitAttention.End(call.caller, AttentionKey);
        if (call.Needs.TakesChannel && call.CallMap is { } map) RadioNet.For(map).MarkDirty();
        if (!done && !string.IsNullOrEmpty(why) && call.SaysDropped)
            Messages.Message("PhobosRadioGo_Dropped".Translate(call.caller.LabelShort.Named("PAWN"), call.Label.Named("CALL"), why!.Named("WHY")).Resolve(),
                new LookTargets(call.caller), MessageTypeDefOf.NeutralEvent, historical: false);
        call.Ended(done);
    }
}

/// <summary>The game component that looks at the calls on the go and saves them (Radio 0.135.0).</summary>
public class GameComponent_PhobosRadioOnTheGo : GameComponent
{
    public GameComponent_PhobosRadioOnTheGo(Game game) { }

    public override void StartedNewGame() => RadioCallsOnTheGo.Clear();

    public override void LoadedGame() { }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % RadioCallsOnTheGo.LookTicks == 7) RadioCallsOnTheGo.Look();
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.LoadingVars) RadioCallsOnTheGo.Clear();
        RadioCallsOnTheGo.ExposeData();
    }
}

/// <summary>What each kind of call asks of its route (Radio 0.135.0), stated once for the desk and the hand-held.</summary>
public static class RadioCallNeeds
{
    /// <summary>A call on the map or to someone already in touch: the hand-held's own channel carries it.</summary>
    public static readonly CallNeeds Local = new();

    /// <summary>Advice and lessons: on the map, needing close attention.</summary>
    public static readonly CallNeeds LocalClose = new() { Close = true };

    /// <summary>Calling another faction, as the comms console does: a colonist who can be social.</summary>
    public static readonly CallNeeds FactionCall = new()
    {
        Afar = true,
        ThroughHome = true,
        TakesChannel = true,
        Caller = pawn => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: true }
            ? "CannotPrioritizeWorkTypeDisabled".Translate(SkillDefOf.Social.LabelCap).Resolve() : null,
    };

    /// <summary>A call to a ship overhead (Radio 0.182.0, SG14 and SG15): a station whose antennas reach her.</summary>
    public static readonly CallNeeds Ship = new() { Afar = true, TakesChannel = true, Carrier = OrbitShips.Refusal };

    /// <summary>Going on the air for the colony (RN12).</summary>
    public static readonly CallNeeds Broadcast = new() { Afar = true, ThroughHome = true, TakesChannel = true };

    /// <summary>Working the contest: a station on a contest band, and close attention.</summary>
    public static readonly CallNeeds Contest = new()
    {
        Afar = true,
        Close = true,
        Carrier = station => station.TryGetComp<CompRadio>() is { } radio ? RadioContests.Refusal(radio) : "PhobosRadioContest_NoBand".Translate().Resolve(),
    };

    /// <summary>Calling the expedition: an HF station.</summary>
    public static readonly CallNeeds Expedition = new()
    {
        Afar = true,
        Carrier = station => station.TryGetComp<CompRadio>() is { } radio ? RadioExpeditions.Refusal(radio) : "PhobosRadioDx_NoHf".Translate().Resolve(),
    };

    /// <summary>Calling a rare station (Radio 0.230.0): an HF station.</summary>
    public static readonly CallNeeds Rare = new()
    {
        Afar = true,
        Carrier = station => station.TryGetComp<CompRadio>() is { } radio ? RareStations.Refusal(radio) : "PhobosRadioDx_NoHf".Translate().Resolve(),
    };

    /// <summary>Working an orbit bounce, at a desk only: weak-signal digital, typed rather than spoken.</summary>
    public static readonly CallNeeds Bounce = new() { Afar = true, Voice = false };

    /// <summary>Sending a picture: a station with the digital interface, and on the go the slow-scan camera kit at hand.</summary>
    public static readonly CallNeeds Sstv = new()
    {
        Afar = true,
        Picture = true,
        Voice = false,
        Carrier = station => RadioSstv.CanSend(station) ? null : "PhobosRadioSstv_NeedsInterface".Translate().Resolve(),
    };
}

// ---- The kinds ----

/// <summary>An evening call to someone close who is away (RN8), on the go.</summary>
public sealed class EveningCallOnTheGo : RadioCallOnTheGo
{
    public Pawn? away;
    public int tie = (int)TalkRule.Tie.Friend;
    public bool faint;

    public override CallNeeds Needs => RadioCallNeeds.Local;
    public override string Label => "PhobosRadioGo_LabelEvening".Translate((away?.LabelShort ?? "?").Named("AWAY")).Resolve();
    public override bool SaysDropped => false;

    protected internal override void Began()
    {
        if (away != null) RadioTalk.CallBegan(caller, away, faint, null);
    }

    protected internal override string? Holds() => away == null || away.Dead || away.Destroyed ? "" : null;

    protected internal override void Ended(bool done) =>
        RadioTalk.CallEnded(caller, away, (TalkRule.Tie)tie, talked, System.Math.Max(60, end - start), faint);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref away, "PhobosRadio_Away");
        Scribe_Values.Look(ref tie, "PhobosRadio_Tie", (int)TalkRule.Tie.Friend);
        Scribe_Values.Look(ref faint, "PhobosRadio_Faint");
    }
}

/// <summary>A neighbour's call (an hour, or half an hour passing traffic on), on the go.</summary>
public sealed class NeighbourCallOnTheGo : RadioCallOnTheGo
{
    public override CallNeeds Needs => RadioCallNeeds.Local;
    public override string Label => "PhobosRadioGo_LabelNeighbour".Translate().Resolve();
    public override bool SaysDropped => false;

    protected internal override void Advanced(int ticks) => RadioNeighbours.Talking(caller, ticks);

    protected internal override void Ended(bool done) => RadioNeighbours.Ended(caller, done);
}

/// <summary>A teacher's lesson by radio, on the go: it lasts while the child is at radio school with them as teacher.</summary>
public sealed class LessonOnTheGo : RadioCallOnTheGo
{
    public Pawn? child;

    public override CallNeeds Needs => RadioCallNeeds.LocalClose;
    public override string Label => "PhobosRadioGo_LabelLesson".Translate((child?.LabelShort ?? "?").Named("CHILD")).Resolve();
    public override bool SaysDropped => false;

    protected internal override string? Holds() =>
        child == null || child.Dead || RadioSchool.TeacherOf(child) != caller || child.CurJob?.def.driverClass != typeof(Work.JobDriver_PhobosRadioSchool) ? "" : null;

    protected internal override void Ended(bool done) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref child, "PhobosRadio_Child");
    }
}

/// <summary>
/// Advice by radio from a hand-held, on the go: a live call, which lasts while advice's own call does (<see cref="RadioAdvice"/> ends it), or
/// booked time after help with an act that has no job. Either way the adviser's attention is split, and nobody is advised by someone busy
/// with advisable work of their own.
/// </summary>
public sealed class AdviceOnTheGo : RadioCallOnTheGo
{
    public Pawn? carer;
    public bool booked;

    public override CallNeeds Needs => RadioCallNeeds.LocalClose;
    public override string Label => "PhobosRadioGo_LabelAdvice".Translate((carer?.LabelShort ?? "?").Named("CARER")).Resolve();
    public override bool SaysDropped => false;

    // A live call whose advice has gone (ended by the carer, or not kept by a load: advice's calls are never saved) ends with it.
    protected internal override string? Holds() =>
        RadioAdvice.DoingAdvisableWork(caller) || caller.GetLord() != null || (!booked && RadioAdvice.CallBy(caller) == null) ? "" : null;

    // The route broke or the player hung up: advice's own call ends too, and the carer goes on alone.
    protected internal override void Ended(bool done)
    {
        if (!booked) RadioAdvice.Stopped(caller);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref carer, "PhobosRadio_Carer");
        Scribe_Values.Look(ref booked, "PhobosRadio_Booked");
    }
}

/// <summary>A call to another faction from a hand-held, carried on by a station: the call window opens at once, or once the beam has turned and the
/// Morse is keyed (Radio 0.137.0, <see cref="RadioCallSetup"/>), and the line holds a while.</summary>
public sealed class FactionCallOnTheGo : RadioCallOnTheGo
{
    /// <summary>How long the colonist stays on the line once the call opens, holding the carrier's channel (as at a desk).</summary>
    public const int OnTheLineTicks = 120;

    public Faction? faction;
    /// <summary>Whether the call window has opened; a call saved before Radio 0.137.0 had opened its own at once.</summary>
    public bool opened = true;

    public override CallNeeds Needs => RadioCallNeeds.FactionCall;
    public override int StepTicks => opened ? 0 : RadioCallsOnTheGo.LookTicks;
    public override int OrderedLength => OnTheLineTicks;
    public override string Label => "PhobosRadioGo_LabelFaction".Translate((faction?.Name ?? "?").Named("FACTION")).Resolve();

    public override string? Waiting => !opened && Link() is { } link && RadioCallSetup.Now(link, start) is { Left: > 0 } now ? RadioCallSetup.Line(now) : null;

    /// <summary>Radio 0.250.1 (MC11): the line goes out from the station carrying the call, as the menu said it would.</summary>
    FactionDoctorLink? Link()
    {
        if (faction == null || CallMap is not { } map) return null;
        if (carrier == null) return RadioDiplomacy.RequestReach(map, faction, caller);
        if (through == null || through[0] != carrier) through = new[] { carrier };
        return RadioDiplomacy.RequestReachThrough(map, faction, caller, through);
    }

    /// <summary>The carrier alone, as the stations the line may go out from; not saved.</summary>
    Thing[]? through;

    /// <summary>The station the line goes out from, among those able to take the call (MC11).</summary>
    protected internal override Thing? Choose(Pawn caller, Thing serving, List<Thing> able) =>
        faction != null && serving.MapHeld is { } map ? RadioDiplomacy.RequestReachThrough(map, faction, caller, able)?.Our?.Thing : null;

    protected internal override void Began()
    {
        if (Link() is not { } link) return;
        RadioCallSetup.Begin(caller, link);
        if (RadioCallSetup.WaitTicks(link, start) <= 0)
        {
            UI.RadioCallDialog.Open(caller, link.Faction, link, () => RadioCallsOnTheGo.Finish(this));
            return;
        }
        opened = false;
        end = start + RadioCallSetup.MostTicks + OnTheLineTicks;
        nextStep = start + StepTicks;
    }

    // They went out of reach while the beam turned or the Morse was keyed.
    protected internal override string? Holds() => opened || Link() != null ? null
        : "PhobosRadioCall_OutOfReach".Translate().Resolve();

    protected internal override void Step()
    {
        if (opened || Link() is not { } link || RadioCallSetup.WaitTicks(link, start) > 0) return;
        opened = true;
        end = Find.TickManager.TicksGame + OnTheLineTicks;
        UI.RadioCallDialog.Open(caller, link.Faction, link, () => RadioCallsOnTheGo.Finish(this));
    }

    protected internal override void Ended(bool done) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosRadio_Faction");
        Scribe_Values.Look(ref opened, "PhobosRadio_Opened", true);
    }
}

/// <summary>Hailing a ship overhead from a hand-held (Radio 0.182.0, SG14), through a station that reaches her: the trade opens once she has answered, as at the desk.</summary>
public sealed class HailShipOnTheGo : RadioCallOnTheGo
{
    public PassingShip? ship;
    public bool opened;

    public override CallNeeds Needs => RadioCallNeeds.Ship;
    public override int StepTicks => RadioCallsOnTheGo.LookTicks;
    public override int OrderedLength => RadioCallSetup.MostTicks;
    public override string Label => "PhobosRadioShips_LabelGo".Translate((ship?.name ?? "?").Named("SHIP")).Resolve();

    public override string? Waiting => !opened && ship != null && carrier != null && Work.JobDriver_PhobosHailShip.WaitTicks(carrier, start) is > 0 and var left
        ? Work.JobDriver_PhobosHailShip.Line(ship, left) : null;

    protected internal override string? Holds() => opened ? null
        : ship == null ? "PhobosRadioShips_Gone".Translate().Resolve() : OrbitShips.TradeRefusal(ship, caller);

    protected internal override void Step()
    {
        if (opened || ship == null || carrier == null || Work.JobDriver_PhobosHailShip.WaitTicks(carrier, start) > 0) return;
        opened = true;
        end = Find.TickManager.TicksGame + FactionCallOnTheGo.OnTheLineTicks;
        OrbitShips.Open(ship, caller, carrier, handheld: true);
    }

    protected internal override void Ended(bool done) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref ship, "PhobosRadio_Ship");
        Scribe_Values.Look(ref opened, "PhobosRadio_Opened");
    }
}

/// <summary>Going on the air for the colony (RN12) from a hand-held, carried on by a station: live for the map while it lasts.</summary>
public sealed class BroadcastOnTheGo : RadioCallOnTheGo
{
    public override CallNeeds Needs => RadioCallNeeds.Broadcast;
    public override int OrderedLength => DefDatabase<JobDef>.GetNamedSilentFail("PhobosRadio_Broadcast")?.joyDuration ?? 5000;

    protected internal override string? Holds() => CallMap is { } map && RadioBroadcast.Live(map) is { } other && other != caller ? "" : null;
    public override string Label => "PhobosRadioGo_LabelBroadcast".Translate().Resolve();

    protected internal override void Began() => RadioBroadcast.Begin(caller, CallMap);

    // After a load the live broadcast is not remembered (never saved): the broadcaster takes the air again.
    protected internal override void Advanced(int ticks) => RadioBroadcast.Resume(caller, CallMap);

    protected internal override void Ended(bool done) => RadioBroadcast.End(caller, CallMap, talked);
}

/// <summary>Working the contest from a hand-held, through an HF station in reach: a try each half hour, for the same four hours as at the desk.</summary>
public sealed class ContestOnTheGo : RadioCallOnTheGo
{
    public int made;

    public override CallNeeds Needs => RadioCallNeeds.Contest;
    public override int OrderedLength => RadioContests.SittingTicks;
    public override int StepTicks => RadioContests.TryTicks;
    public override string Label => "PhobosRadioGo_LabelContest".Translate().Resolve();

    protected internal override string? Holds() => RadioContests.Running ? null : "PhobosRadioContest_None".Translate().Resolve();

    protected internal override void Step()
    {
        if (carrier?.TryGetComp<CompRadio>() is { } station) made += RadioContests.Try(station, caller);
    }

    protected internal override void Ended(bool done) => RadioContests.SittingEnded(caller, made);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref made, "PhobosRadio_ContestMade");
    }
}

/// <summary>Calling the expedition from a hand-held, through an HF station in reach: a try each half hour until it is through.</summary>
public sealed class ExpeditionOnTheGo : RadioCallOnTheGo
{
    public bool through;

    public override CallNeeds Needs => RadioCallNeeds.Expedition;
    public override int OrderedLength => RadioExpeditions.SittingTicks;
    public override int StepTicks => RadioExpeditions.TryTicks;
    public override string Label => "PhobosRadioGo_LabelExpedition".Translate().Resolve();

    protected internal override string? Holds() => RadioExpeditions.Current is { OnAir: true } ? null : "PhobosRadioDx_NoneOnAir".Translate().Resolve();

    protected internal override void Step()
    {
        if (carrier?.TryGetComp<CompRadio>() is { } station && RadioExpeditions.Try(station, caller)) through = true;
    }

    protected internal override bool Finished => through;

    protected internal override void Ended(bool done)
    {
        if (!through) RadioExpeditions.NoLuck(caller);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref through, "PhobosRadio_DxThrough");
    }
}

/// <summary>Calling a rare station from a hand-held, through an HF station in reach (Radio 0.230.0): a try each half hour until a band opens and
/// it answers, or it goes off the air.</summary>
public sealed class RareStationOnTheGo : RadioCallOnTheGo
{
    public bool through;

    public override CallNeeds Needs => RadioCallNeeds.Rare;
    public override int OrderedLength => System.Math.Min(RareStations.SittingTicks, RareStations.OnAir?.TicksLeft ?? 0);
    public override int StepTicks => RareStations.TryTicks;
    public override string Label => "PhobosRadioGo_LabelRare".Translate().Resolve();

    protected internal override string? Holds() => RareStations.OnAir == null ? "PhobosRadioRare_NoneOnAir".Translate().Resolve() : null;

    // The first try at once: a band may be open now.
    protected internal override void Began() => Step();

    protected internal override void Step()
    {
        if (!through && carrier?.TryGetComp<CompRadio>() is { } station && RareStations.Try(station, caller, "OnTheGo")) through = true;
    }

    protected internal override bool Finished => through;

    protected internal override void Ended(bool done)
    {
        if (!through) RareStations.NoLuck(caller);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref through, "PhobosRadio_RareThrough");
    }
}

/// <summary>Sending a picture from a hand-held with the slow-scan camera kit, through a station with the digital interface.</summary>
public sealed class SstvOnTheGo : RadioCallOnTheGo
{
    public Settlement? settlement;
    public Pawn? friend;

    int sendTicks;
    bool asData;

    /// <summary>A picture to this settlement through a map's stations (Radio 0.173.0): as long as its way takes, as at the desk.</summary>
    public static SstvOnTheGo To(Map map, Settlement settlement, Pawn? friend)
    {
        SstvWay way = RadioSstv.WayTo(map, settlement);
        return new SstvOnTheGo { settlement = settlement, friend = friend, sendTicks = way.Ticks, asData = way.Data, way = way };
    }

    SstvWay way;

    public override CallNeeds Needs => RadioCallNeeds.Sstv;
    public override int OrderedLength => sendTicks > 0 ? sendTicks : RadioRulesDef.Current.sstvSendTicks;

    protected internal override void Began() => RadioSstv.NoteWay(caller, way);

    public override string Label =>
        "PhobosRadioGo_LabelSstv".Translate((friend?.LabelShort ?? settlement?.LabelCap.ToString() ?? "?").Named("OTHER")).Resolve();

    protected internal override string? Holds() => settlement == null || settlement.Destroyed ? "" : null;

    protected internal override void Ended(bool done)
    {
        if (done && settlement != null && carrier != null) RadioSstv.SendDone(caller, carrier, settlement, friend, asData);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref settlement, "PhobosRadio_SstvSettlement");
        Scribe_References.Look(ref friend, "PhobosRadio_SstvFriend");
        Scribe_Values.Look(ref asData, "PhobosRadio_SstvData");
    }
}
