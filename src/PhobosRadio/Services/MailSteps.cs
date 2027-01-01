using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One step of a piece of mail's way: from a place to the next, by what, and when. Saved while it crosses.</summary>
public sealed class MailStep : IExposable
{
    public WorldObject? from, to;
    public string fromName = "", toName = "";
    public PhobosMailWayDef? way;
    public WorldObject_PhobosSatellite? satellite;
    public BandDef? band;
    /// <summary>What the weaker end hears by HF, in dB, and how fast it runs, in bits a second; nought by a satellite, whose speed changes as it passes.</summary>
    public float snrDb, bps;
    /// <summary>The ticks (since the year nought) at which its first bit leaves, it is aboard its satellite whole, and it is there.</summary>
    public double begins, aboard, ends;

    public bool ByHf => way == RadioMailDefOf.PhobosRadio_ByHF;

    public void ExposeData()
    {
        Scribe_References.Look(ref from, "PhobosStepFrom");
        Scribe_References.Look(ref to, "PhobosStepTo");
        Scribe_Values.Look(ref fromName, "PhobosStepFromName", "");
        Scribe_Values.Look(ref toName, "PhobosStepToName", "");
        Scribe_Defs.Look(ref way, "PhobosStepWay");
        Scribe_References.Look(ref satellite, "PhobosStepSatellite");
        Scribe_Defs.Look(ref band, "PhobosStepBand");
        Scribe_Values.Look(ref snrDb, "PhobosStepSnr");
        Scribe_Values.Look(ref bps, "PhobosStepBps");
        Scribe_Values.Look(ref begins, "PhobosStepBegins");
        Scribe_Values.Look(ref aboard, "PhobosStepAboard");
        Scribe_Values.Look(ref ends, "PhobosStepEnds");
    }
}

/// <summary>One time a home's station passed mail by HF: what the radio strip shows, and what the operator had to say. Saved.</summary>
public sealed class MailSession : IExposable
{
    public int homeId;
    public long at;
    public string place = "", subject = "", operatorName = "", remark = "";
    public bool incoming;
    public BandDef? band;
    public float snrDb, bps, bits;

    public void ExposeData()
    {
        Scribe_Values.Look(ref homeId, "PhobosSessionHome");
        Scribe_Values.Look(ref at, "PhobosSessionAt");
        Scribe_Values.Look(ref place, "PhobosSessionPlace", "");
        Scribe_Values.Look(ref subject, "PhobosSessionSubject", "");
        Scribe_Values.Look(ref operatorName, "PhobosSessionOperator", "");
        Scribe_Values.Look(ref remark, "PhobosSessionRemark", "");
        Scribe_Values.Look(ref incoming, "PhobosSessionIncoming");
        Scribe_Defs.Look(ref band, "PhobosSessionBand");
        Scribe_Values.Look(ref snrDb, "PhobosSessionSnr");
        Scribe_Values.Look(ref bps, "PhobosSessionBps");
        Scribe_Values.Look(ref bits, "PhobosSessionBits");
    }
}

/// <summary>
/// Mail that goes step by step across the planet (Radio 0.188.0; docs/development/radio-mail.md, ML7 to ML11; the owner's "Go with Slice 2" of 4 Dec 2026). Each place on its
/// way holds it until the next can be reached, by HF, a satellite, microwave or data radio, and thinks afresh there: <see cref="MailStepRule.Soonest"/> over the places the
/// player chose (<see cref="MailPlaces"/>). A piece goes this way only where that is an hour sooner than the ways mail had before, or where none of them would take it.
/// <para>A step is settled when it starts and when it ends, never by the tick. The stations' channels are not counted for HF [simplification]: a home's pieces cross one after
/// another, and take a few game minutes at most.</para>
/// <para>Cost: nothing while no piece waits. A piece that waits is thought about once a game hour and when its next step is due, over at most five places and four steps. Pieces on
/// their way are a comparison every 250 ticks.</para>
/// </summary>
public static class MailSteps
{
    /// <summary>How many of the last sessions are kept for the radio strip.</summary>
    const int SessionsKept = 12;
    const int ThinkTicks = GenDate.TicksPerHour;
    /// <summary>How long a line along an HF hop is drawn at least, in ticks, so that it can be seen at all.</summary>
    const int DrawnTicks = 1250;

    static List<MailSession> sessions = new();
    static readonly Dictionary<Map, (Pawn Pawn, int Until)> operators = new();
    static readonly TickCache<Map, bool> wanted = new(GenDate.TicksPerHour, 16);
    static readonly List<(PlanetTile A, PlanetTile B, int Until)> carrying = new();

    /// <summary>The last sessions by HF of every home, the newest last.</summary>
    public static IReadOnlyList<MailSession> Sessions => sessions;

    public static void Clear()
    {
        sessions = new List<MailSession>();
        operators.Clear();
        carrying.Clear();
        MailPlaces.Clear();
        HfMail.Clear();
    }

    public static void ExposeData()
    {
        MailPlaces.ExposeData();
        Scribe_Collections.Look(ref sessions, "PhobosRadioMailSessions", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        sessions ??= new List<MailSession>();
        sessions.RemoveAll(static session => session == null);
    }

    // ---- Where a piece is ----

    static WorldObject? StartOf(SatelliteMailItem item) => item.Stage == MailStage.UpFromHome ? item.HomeMap?.Parent : item.Far;
    static WorldObject? EndOf(SatelliteMailItem item) => item.Stage == MailStage.UpFromHome ? item.Far : item.HomeMap?.Parent;

    /// <summary>The place a piece waits at or leaves from now, on a leg up.</summary>
    public static WorldObject? PlaceOf(SatelliteMailItem item) => item.held ?? StartOf(item);

    /// <summary>Whether a piece has left where its leg began: held on the way, or crossing to somewhere. Nobody there can call it back.</summary>
    public static bool Left(SatelliteMailItem item) => item.heldName.Length > 0 || item.step != null;

    /// <summary>How many pieces a place holds.</summary>
    public static int HeldAt(WorldObject place) => SatelliteMail.Items.Count(item => item.held == place);

    /// <summary>Whether mail may go by steps at all: a home has the HF modem or a power line (Radio 0.210.0), or the player has chosen somewhere to hold it.</summary>
    public static bool Possible => MailPlaces.Holders.Count > 0 || WireWays.AnyHomeSends || HfMail.AnyHomeSends;

    /// <summary>What a piece waiting does is thought about afresh at the next look.</summary>
    public static void LookAgain()
    {
        foreach (SatelliteMailItem item in SatelliteMail.Items) item.nextLook = 0;
        wanted.Empty();
    }

    // ---- Thinking ----

    /// <summary>Set while a plan is made, when a day of HF it would need is still being worked out.</summary>
    static bool thinking;
    /// <summary>A home whose desk is taken to have somebody at it, to see what they could do there.</summary>
    static Map? supposed;

    static double TicksAbs => Find.TickManager.TicksAbs;

    /// <summary>Whether somebody works the mail at a place's desk now.</summary>
    static bool AtDesk(WorldObject place) => place is MapParent { HasMap: true } home && (home.Map == supposed || OperatorOf(home.Map) != null);

    static bool OurHome(WorldObject place) => place is MapParent home && SatelliteMail.OwnHome(home);

    /// <summary>A crossing from one place to another, ready at a tick, by whatever has it there first; null when nothing does. <paramref name="hfOnly"/>: the ways mail always had are left to it.</summary>
    static MailStep? Cross(WorldObject from, WorldObject to, double at, double bits, bool hfOnly)
    {
        MailStep? best = null;
        MailStep? Offer(PhobosMailWayDef way, double begins, double ends)
        {
            if (best != null && ends >= best.ends) return null;
            return best = new MailStep { from = from, to = to, fromName = from.LabelCap, toName = to.LabelCap, way = way, begins = begins, aboard = begins, ends = ends };
        }
        if (!hfOnly)
        {
            if (Backbone.Fastest(from, to) is { Worth: > 0 } beam)
            {
                if (Offer(RadioMailDefOf.PhobosRadio_ByMicrowave, at, at + bits / (beam.Worth * SkyFigures.SecondsPerTick)) is { } step) step.bps = (float)beam.Worth;
            }
            else if (DataWays.SpeedBetween(from, to) is > 0 and var data && Offer(RadioMailDefOf.PhobosRadio_ByDataRadio, at, at + bits / (data * SkyFigures.SecondsPerTick)) is { } step) step.bps = (float)data;
        }
        if (WireWays.SpeedBetween(from, to) is > 0 and var wire && Offer(RadioMailDefOf.PhobosRadio_ByWire, at, at + bits / (wire * SkyFigures.SecondsPerTick)) is { } along) along.bps = (float)wire;
        if (ByHf(from, to, at, bits) is { } hf && Offer(RadioMailDefOf.PhobosRadio_ByHF, hf.Carry.Begins, hf.Carry.Ends) is { } crossing)
            (crossing.band, crossing.snrDb, crossing.bps) = (hf.Look.Band, (float)hf.Look.SnrDb, (float)hf.Look.ThereBps);
        if (hfOnly) return best;
        foreach (WorldObject_PhobosSatellite satellite in SatelliteMail.Carriers())
        {
            if (satellite.Dead || satellite.Silent || satellite.Payload.MemoryBits < bits) continue;
            if (Across(satellite, from, at, bits, down: false) is not { } up || Across(satellite, to, up, bits, down: true) is not { } down) continue;
            // It sets out when the satellite is there to take it; until then it may still go another way.
            if (Offer(RadioMailDefOf.PhobosRadio_BySatellite, Math.Max(at, up - ThinkTicks), down) is { } step) (step.satellite, step.aboard) = (satellite, up);
        }
        return best;
    }

    static double? Across(WorldObject_PhobosSatellite satellite, WorldObject place, double at, double bits, bool down)
    {
        double? soonest = null;
        foreach (SkyFigures sky in SatelliteMail.Skies(satellite, place))
            if (sky.FinishAfter(at - satellite.LaunchedTick, bits, down) is { } finish && (soonest == null || finish + satellite.LaunchedTick < soonest)) soonest = finish + satellite.LaunchedTick;
        return soonest;
    }

    static (StepCarry Carry, HfHour Look)? ByHf(WorldObject from, WorldObject to, double at, double bits)
    {
        if (!HfMail.Fits(bits) || HfMail.Day(from, to) is not { } day) return null;
        if (!day.Ready)
        {
            thinking = true;
            return null;
        }
        long now = MailStepRule.HourOf(TicksAbs);
        bool desk = AtDesk(from) || AtDesk(to);
        HfHour Look(long hour) => hour == now ? HfMail.Now(from, to, desk) : day.At(from, hour);
        StepCarry? carry = MailStepRule.Carry(Math.Max(at, Math.Max(BusyUntil(from), BusyUntil(to))), bits, hour =>
            (hour == now && desk || MailPlaces.Connect(from, to, hour)) && Look(hour) is { Open: true } look ? look.ThereBps * SkyFigures.SecondsPerTick : 0);
        return carry is { } crossing ? (crossing, Look(MailStepRule.HourOf(crossing.Begins))) : null;
    }

    /// <summary>The tick up to which a home's HF station is busy with a piece: its mail crosses one after another.</summary>
    static double BusyUntil(WorldObject place)
    {
        if (!OurHome(place)) return 0;
        double until = 0;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (item.step is { ByHf: true } step && (step.from == place || step.to == place)) until = Math.Max(until, step.ends);
        return until;
    }

    /// <summary>The way from one place to another that has so many bits there soonest, over the places that hold mail now; null with none.</summary>
    static List<MailStep>? Plan(WorldObject from, WorldObject end, double at, double bits, int stops, bool underWay)
    {
        // A home with no power at its station sends nothing and takes nothing in; a place held at keeps what it has while it will not pass it on.
        if (!MailPlaces.Passes(from) || !MailPlaces.Passes(end)) return null;
        var places = new List<WorldObject> { from };
        if (stops < RadioRulesDef.Current.mailMostStops)
            foreach (WorldObject holder in MailPlaces.Holders)
                if (holder != from && holder != end && MailPlaces.Passes(holder)) places.Add(holder);
        places.Add(end);
        int last = places.Count - 1, most = Math.Max(1, Math.Min(last, RadioRulesDef.Current.mailMostStops - stops + 1));
        MailStep? Step(int a, int b, double ready) => Cross(places[a], places[b], ready, bits, hfOnly: !underWay && a == 0 && b == last);
        List<MailStepOf>? way = MailStepRule.Soonest(places.Count, 0, last, at, most, (a, b, ready) => Step(a, b, ready) is { } step ? new StepCarry(step.begins, step.ends) : null);
        if (way == null) return null;
        var plan = new List<MailStep>();
        int place = 0;
        foreach (MailStepOf each in way)
        {
            if (Step(place, each.To, at) is not { } step) return null;
            plan.Add(step);
            (place, at) = (each.To, step.ends);
        }
        return plan;
    }

    /// <summary>The tick something of a size left at one place now would be at another, by whatever there is (Radio 0.189.0); and whether a day of HF it might need is still being worked out.</summary>
    internal static (double? At, bool Thinking) Due(WorldObject from, WorldObject to, double bits)
    {
        thinking = false;
        List<MailStep>? plan = Plan(from, to, TicksAbs, bits, 0, underWay: true);
        return (plan is { Count: > 0 } way ? way[way.Count - 1].ends : null, thinking);
    }

    static List<MailStep>? PlanFor(SatelliteMailItem item) => PlaceOf(item) is { } place && EndOf(item) is { } end
        ? Plan(place, end, TicksAbs, MailRule.Bits(item, item.Stage), item.stops, item.held != null) : null;

    /// <summary>The tick it would be done by, were it to go by steps all the way; null when that cannot be said. Its answer comes by steps too.</summary>
    public static double? Finish(SatelliteMailItem item) => !MailRule.GoesUp(item.Stage) || !item.bySteps && (item.Done > 0 || !Possible) ? null : Finish(item, item.step == null && item.plan == null ? PlanFor(item) : item.plan);

    static double? Finish(SatelliteMailItem item, List<MailStep>? plan)
    {
        double at;
        if (plan is { Count: > 0 }) at = plan[plan.Count - 1].ends;
        else if (item.step is { } step && step.to == EndOf(item)) at = step.ends;
        else return null;
        for (MailStage stage = MailRule.After(item, item.Stage + 1); stage != MailStage.Home; stage = MailRule.After(item, stage))
        {
            if (stage == MailStage.Answering) at += item.AnswerTicks;
            else if (stage == MailStage.UpFromTown)
            {
                if (item.Far is not { } far || item.HomeMap is not { } home || Plan(far, home.Parent, at, item.ReplyBits, 0, underWay: false) is not { } back) return null;
                at = back[back.Count - 1].ends;
            }
        }
        return at;
    }

    /// <summary>Whether what was last asked had to wait for a day of HF to be worked out: asked again in a moment, it may have an answer.</summary>
    public static bool StillThinking => HfMail.Working;

    // ---- Going ----

    /// <summary>
    /// Moves a piece on by steps, if that is how it goes; false where the ways mail had before have it. Called at each look, the more urgent pieces first.
    /// </summary>
    internal static bool Goes(SatelliteMailItem item, Map? home)
    {
        double now = TicksAbs;
        int tick = Find.TickManager.TicksGame;
        // Several short steps may end between two looks.
        for (int guard = 0; guard < 8; guard++)
        {
            if (item.step is { } step)
            {
                if (step.satellite is { Silent: true } && now < step.aboard) (item.step, item.nextLook) = (null, 0);
                else if (now < step.ends) return true;
                else Arrive(item, step);
                continue;
            }
            if (!MailRule.GoesUp(item.Stage)) return false;
            if (item.held == null)
            {
                if (item.byMicrowave || !item.bySteps && item.Done > 0 || home == null || item.Far == null) return false;
                if (!item.bySteps && !Possible || SatelliteMail.Way(home, item.otherHome) != null)
                {
                    if (item.bySteps) item.route = null;
                    return false;
                }
            }
            if (tick >= item.nextLook) Think(item, home);
            if (!item.bySteps) return false;
            item.At = Math.Max(item.At, now);
            if (item.plan is not { Count: > 0 } plan || plan[0].begins > now + 1 || !Start(item, plan[0])) return true;
        }
        return true;
    }

    static void Think(SatelliteMailItem item, Map? home)
    {
        int tick = Find.TickManager.TicksGame;
        thinking = false;
        item.plan = PlanFor(item);
        item.thinking = thinking;
        // One whose hours are still being worked out looks again at once; they take a tick each.
        item.nextLook = tick + (thinking ? SatelliteMail.LookTicks : ThinkTicks);
        if (item.plan is { Count: > 0 } plan) item.nextLook = Math.Min(item.nextLook, tick + (int)Math.Max(1, Math.Ceiling(plan[0].begins - TicksAbs)));
        if (item.held != null || home == null || item.Far is not { } far) return;
        bool by = MailStepRule.BySteps(item.bySteps, Finish(item, item.plan), SatelliteMail.OtherFinish(item, home, far));
        if (by == item.bySteps) return;
        item.route = by ? MailRouteDefOf.PhobosRadio_RouteSteps : null;
        item.Done = 0;
        item.satellite = null;
        item.chosenTick = -99999;
        SatelliteMail.Changed();
    }

    /// <summary>A piece sets out on a step; false when it cannot after all, and it waits.</summary>
    static bool Start(SatelliteMailItem item, MailStep step)
    {
        double bits = MailRule.Bits(item, item.Stage);
        int tick = Find.TickManager.TicksGame, until = tick + (int)Math.Max(DrawnTicks, step.ends - TicksAbs);
        if (step.satellite is { } satellite)
        {
            if (SatelliteMail.Held(satellite, item) + bits > satellite.Payload.MemoryBits)
            {
                item.nextLook = tick + SatelliteMail.LookTicks;
                item.plan = null;
                return false;
            }
        }
        else if (step.ByHf)
        {
            carrying.RemoveAll(line => line.Until < tick);
            carrying.Add((step.from!.Tile, step.to!.Tile, until));
            Session(item, step, bits);
        }
        else if (step.way == RadioMailDefOf.PhobosRadio_ByMicrowave && Backbone.Fastest(step.from!, step.to!) is { } beam) Backbone.Carry(beam, until);
        item.step = step;
        item.plan!.RemoveAt(0);
        SatelliteMail.Changed();
        if (Seen.Wants("radio.mail-step", null, step.way!.defName))
            Seen.Note("radio.mail-step", null, item.def?.label + ", " + step.fromName + " to " + step.toName + (step.band is { } band ? " on " + band.label : ""), step.way.defName, new[]
            {
                new KeyValuePair<string, double>("bps", step.bps), new KeyValuePair<string, double>("snrDb", step.snrDb), new KeyValuePair<string, double>("ticks", step.ends - step.begins),
            });
        return true;
    }

    static string KindOf(WorldObject place) => place is IMailboxSite ? "mailbox" : OurHome(place) ? (SpacePath.InSpace(place.Tile) ? "orbit" : "home") : "town";

    static void Arrive(SatelliteMailItem item, MailStep step)
    {
        item.step = null;
        // Where it went is no more, or a home has flown on: it never left the place before, which thinks again.
        if (step.to is not { Destroyed: false } to || PlaceOf(item) is not { } from)
        {
            item.nextLook = 0;
            return;
        }
        MailStage before = item.Stage;
        MailRoutes.Stepped(item, step, from);
        item.At = step.ends;
        item.nextLook = 0;
        if (to == EndOf(item))
        {
            item.held = null;
            item.heldName = "";
            item.stops = 0;
            item.plan = null;
            MailRule.Next(item);
            MailRule.Next(item);
            SatelliteMail.Came(item, before);
            return;
        }
        item.held = to;
        item.heldName = to.LabelCap;
        item.stops++;
        SatelliteMail.Changed();
        if (Seen.Wants("radio.mail-held", null, KindOf(to)))
            Seen.Note("radio.mail-held", null, item.def?.label + " at " + to.LabelCap, KindOf(to), new[] { new KeyValuePair<string, double>("stops", item.stops) });
    }

    /// <summary>For testing: a piece's next step, done at once. Whether there was one.</summary>
    internal static bool FinishStep(SatelliteMailItem item)
    {
        if (item.step == null && item.plan is { Count: > 0 } plan) Start(item, plan[0]);
        if (item.step is not { } step) return false;
        step.ends = step.aboard = TicksAbs;
        Arrive(item, step);
        return true;
    }

    // ---- What is lost ----

    /// <summary>The satellite a piece was lost with, or null. One not aboard yet only looks for another way.</summary>
    internal static WorldObject_PhobosSatellite? LostAboard(SatelliteMailItem item)
    {
        if (item.step is not { satellite: { } satellite } step || !satellite.Dead && !satellite.Destroyed) return null;
        if (TicksAbs >= step.aboard) return satellite;
        (item.step, item.nextLook) = (null, 0);
        return null;
    }

    /// <summary>Whether the place that held a piece is no more, and the piece with it.</summary>
    internal static bool LostWhereHeld(SatelliteMailItem item) =>
        item.heldName.Length > 0 && item.held is not { Destroyed: false } && (item.step is not { } step || step.satellite != null && TicksAbs < step.aboard);

    // ---- The operator ----

    /// <summary>Whoever works the mail at a home's desk now, or null.</summary>
    public static Pawn? OperatorOf(Map home) =>
        operators.TryGetValue(home, out var at) && Find.TickManager.TicksGame <= at.Until && at.Until - Find.TickManager.TicksGame <= SatelliteMail.LookTicks * 2 ? at.Pawn : null;

    /// <summary>Somebody is at the desk: every piece that waits here, or wants to come here, is tried again, on every band and with a better ear than the machine's.</summary>
    internal static void Sits(Map home, Pawn pawn)
    {
        bool begins = OperatorOf(home) != pawn;
        operators[home] = (pawn, Find.TickManager.TicksGame + SatelliteMail.LookTicks);
        if (!begins) return;
        wanted.Empty();
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (Touches(item, home)) item.nextLook = 0;
    }

    static bool Touches(SatelliteMailItem item, Map home) => item.step == null && MailRule.GoesUp(item.Stage) && (PlaceOf(item) == home.Parent || EndOf(item) == home.Parent);

    /// <summary>Whether somebody at a home's desk could send or fetch a piece now, at least an hour sooner than it would go by itself. Kept a game hour.</summary>
    public static bool Wanted(Map home) => SatelliteMail.Items.Count > 0 && wanted.Get(home, static map => WantedNow(map));

    /// <summary>The same, asked afresh.</summary>
    internal static bool WantedNow(Map home)
    {
        if (!HfMail.Has(home.Parent)) return false;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
        {
            if (!Touches(item, home) || item.byMicrowave || item.Done > 0 && item.held == null) continue;
            double otherwise = SatelliteMail.LeftTicks(item) is { } left ? TicksAbs + left : double.PositiveInfinity;
            supposed = home;
            try
            {
                if (PlanFor(item) is { Count: > 0 } plan && plan[0] is { ByHf: true } first && (first.from == home.Parent || first.to == home.Parent) && first.begins <= TicksAbs + SatelliteMail.LookTicks
                    && Finish(item, plan) is { } finish && finish + MailStepRule.WorthwhileTicks <= otherwise) return true;
            }
            finally
            {
                supposed = null;
            }
        }
        return false;
    }

    // ---- Sessions ----

    static void Session(SatelliteMailItem item, MailStep step, double bits)
    {
        bool sends = OurHome(step.from!);
        if ((sends ? step.from : step.to) is not MapParent home || !SatelliteMail.OwnHome(home)) return;
        Pawn? pawn = OperatorOf(home.Map);
        string place = sends ? step.toName : step.fromName;
        var session = new MailSession
        {
            homeId = home.ID, at = Find.TickManager.TicksAbs, place = place, subject = item.def?.LabelCap.Resolve() ?? "?", incoming = !sends, band = step.band, snrDb = step.snrDb, bps = step.bps,
            bits = (float)bits, operatorName = pawn?.LabelShort ?? "", remark = pawn == null ? "" : Remark(pawn, place, !sends),
        };
        sessions.Add(session);
        if (sessions.Count > SessionsKept) sessions.RemoveAt(0);
        RadioLog.Add(SatelliteMail.LogKind(item), session.remark.Length > 0 ? session.remark : LineOf(session));
        // A small pleasure, and the same one however many went through at a sitting.
        pawn?.needs?.mood?.thoughts?.memories?.TryGainMemory(Work.MailDeskDefOf.PhobosRadio_WorkedMail);
        if (pawn != null && Seen.Wants("radio.mail-operator", pawn)) Seen.Note("radio.mail-operator", pawn, session.remark, null, new[] { new KeyValuePair<string, double>("snrDb", step.snrDb) });
    }

    /// <summary>A session in one line: which way, with whom, on what and how fast.</summary>
    public static string LineOf(MailSession session) => (session.incoming ? "PhobosRadioSteps_SessionIn" : "PhobosRadioSteps_SessionOut").Translate(session.subject.Named("KIND"), session.place.Named("PLACE"),
        (session.band?.label ?? "?").Named("BAND"), RadioData.Speed(session.bps).Named("SPEED"), session.snrDb.ToString("0").Named("DB")).Resolve();

    static string Remark(Pawn pawn, string place, bool incoming)
    {
        NamedArgument who = pawn.LabelShort.Named("PAWN"), where = place.Named("PLACE");
        return (Rand.Range(0, 3), incoming) switch
        {
            (0, false) => "PhobosRadioSteps_RemarkOut1".Translate(who, where).Resolve(),
            (1, false) => "PhobosRadioSteps_RemarkOut2".Translate(who, where).Resolve(),
            (_, false) => "PhobosRadioSteps_RemarkOut3".Translate(who, where).Resolve(),
            (0, true) => "PhobosRadioSteps_RemarkIn1".Translate(who, where).Resolve(),
            (1, true) => "PhobosRadioSteps_RemarkIn2".Translate(who, where).Resolve(),
            _ => "PhobosRadioSteps_RemarkIn3".Translate(who, where).Resolve(),
        };
    }

    /// <summary>The HF hops that carry mail now, for the world map's picture.</summary>
    public static IEnumerable<(PlanetTile A, PlanetTile B)> Carrying()
    {
        if (carrying.Count == 0) yield break;
        int now = Find.TickManager.TicksGame;
        foreach ((PlanetTile a, PlanetTile b, int until) in carrying)
            if (now <= until && until - now <= GenDate.TicksPerDay) yield return (a, b);
    }

    // ---- Words ----

    /// <summary>What a piece going by steps does or waits for, in one line.</summary>
    public static string Text(SatelliteMailItem item)
    {
        NamedArgument held = (PlaceOf(item)?.LabelCap ?? "?").Named("HELD"), end = (EndOf(item)?.LabelCap ?? "?").Named("END");
        if (item.step is { } step)
        {
            NamedArgument from = step.fromName.Named("FROM"), to = step.toName.Named("TO");
            if (step.satellite is { } satellite)
                return (TicksAbs < step.aboard ? "PhobosRadioSteps_GoingUp" : "PhobosRadioSteps_Aboard").Translate(from, to, satellite.Label.Named("CALL"), Wait(step.ends).Named("TIME")).Resolve();
            return step.ByHf ? "PhobosRadioSteps_CrossingHf".Translate(from, to, (step.band?.label ?? "?").Named("BAND"), RadioData.Speed(step.bps).Named("SPEED")).Resolve()
                : "PhobosRadioSteps_Crossing".Translate(from, to, (step.way?.label ?? "?").Named("WAY"), RadioData.Speed(step.bps).Named("SPEED")).Resolve();
        }
        if (item.held is { } keeper && !MailPlaces.Passes(keeper))
            return (keeper is IMailboxSite ? "PhobosRadioSteps_HeldBroken" : OurHome(keeper) ? "PhobosRadioSteps_HeldNoStation" : "PhobosRadioSteps_HeldUnfriendly").Translate(held).Resolve();
        if (item.thinking) return "PhobosRadioSteps_Thinking".Translate(held).Resolve();
        if (item.plan is not { Count: > 0 } plan) return "PhobosRadioSteps_NoWayOn".Translate(held, end).Resolve();
        MailStep next = plan[0];
        NamedArgument on = next.toName.Named("TO"), time = Wait(next.begins).Named("TIME");
        if (next.satellite is { } passes) return "PhobosRadioSteps_WaitPass".Translate(held, on, passes.Label.Named("CALL"), time).Resolve();
        if (!next.ByHf) return "PhobosRadioSteps_WaitOther".Translate(held, on, (next.way?.label ?? "?").Named("WAY")).Resolve();
        // Open already, and only the hour is waited for: then somebody at the desk need not wait.
        bool open = next.from != null && next.to != null && HfMail.Now(next.from, next.to, desk: false).Open;
        // Radio 0.276.0 (PU15): held because a nuclear burst darkened the sky between; it goes on when the sky clears.
        if (!open && next.from != null && next.to != null && next.band != null && NuclearSky.Darkens(next.from.Tile, next.to.Tile, next.band.centreMHz))
            return "PhobosRadioSteps_WaitSky".Translate(held, on, next.band.label.Named("BAND"), time).Resolve();
        return (open ? "PhobosRadioSteps_WaitHour" : "PhobosRadioSteps_WaitBand").Translate(held, on, (next.band?.label ?? "?").Named("BAND"), time).Resolve();
    }

    /// <summary>By what a piece goes, as a phrase: "by HF" for the way of its one step, or "in steps".</summary>
    public static string ByText(SatelliteMailItem item) =>
        item.held != null || item.stops > 0 || (item.plan?.Count ?? 0) + (item.step != null ? 1 : 0) > 1 ? "PhobosRadioSteps_ByStep".Translate().Resolve() : MailRoutes.WayOf(item).By;

    /// <summary>
    /// How much of a piece is across on the step it is on, in bits (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF2). By a satellite, what has gone up to it;
    /// nought while it waits, and once it is aboard.
    /// </summary>
    public static double Across(SatelliteMailItem item)
    {
        if (item.step is not { } step) return 0;
        double now = TicksAbs, ends = step.satellite != null ? step.aboard : step.ends;
        return now >= ends || ends <= step.begins ? 0 : MailRule.Bits(item, item.Stage) * Math.Clamp((now - step.begins) / (ends - step.begins), 0, 1);
    }

    static string Wait(double until) => ((int)Math.Max(0, until - TicksAbs)).ToStringTicksToPeriod();

    /// <summary>When a step that has not begun opens, in words, for the map's tip.</summary>
    public static string OpensText(MailStep step) => "PhobosRadioSteps_Opens".Translate(step.fromName.Named("FROM"), step.toName.Named("TO"), (step.way?.label ?? "?").Named("WAY"), Wait(step.begins).Named("TIME")).Resolve();

    /// <summary>How far through its leg a piece is, from 0 to 1, by the steps of it.</summary>
    public static float Share(SatelliteMailItem item)
    {
        double done = item.stops, all = item.stops + (item.plan?.Count ?? 0);
        if (item.step is { } step)
        {
            all += 1;
            done += step.ends > step.begins ? Math.Min(1, Math.Max(0, (TicksAbs - step.begins) / (step.ends - step.begins))) : 1;
        }
        return all <= 0 ? 0f : (float)(done / all);
    }
}
