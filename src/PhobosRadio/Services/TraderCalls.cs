using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Traders call ahead by radio (Radio 0.339.0; docs/development/npc-radio-uses-and-evidence.md, slice 1a, NR9's first part). A land trader
/// caravan from a town that keeps radios calls a few hours before it comes: a fresh storyteller caravan is held that long, queued as itself
/// (the trade ships heard coming are the model, <see cref="OrbitShips"/>), and a trader asked for by radio calls the same hours before its
/// saved arrival. Heard by someone on watch, a letter asks where they should come in; a colonist at a working station sends the answer the
/// next hour someone sits at one, and the log shows each step as a separate line: heard, sent (by whom), heard back, what they did. A call
/// nobody hears is mentioned by the caravan when it arrives. Never cancelled, swapped or resized: a held caravan comes later, the same one.
/// Behind "Traders call ahead by radio", on (low risk: nothing of the player's is at stake).
/// <para>Cost: one look each time the storyteller fires an incident, past a type test for anything but a trader caravan; for a caravan, one
/// link budget per station of the home against one far end. An asked-for trader: inside the 250-tick look over orders already made. Once a game
/// hour, the open calls (a handful at most) look for someone at a desk. Saved: one small record per caravan on its way, removed on arrival.</para>
/// </summary>
public static class TraderCalls
{
    /// <summary>Way in: the map's four edges by <see cref="Rot4"/> index, then the caravan packing spot, then their own way.</summary>
    public const int WaySpot = 4, WayOwn = 5, WayNone = -1;
    const int RetryTicks = GenDate.TicksPerDay;

    static readonly MethodInfo? resolveGeneral = AccessTools.Method(typeof(IncidentWorker_NeutralGroup), "TryResolveParmsGeneral");

    static GameComponent_PhobosTraderCalls? Store => Current.Game?.GetComponent<GameComponent_PhobosTraderCalls>();

    // ---- The call ----

    /// <summary>Holds a fresh storyteller trader caravan whose call is heard. True when held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.traderCallsAhead || RaidHolds.Releasing || fi?.def?.Worker is not IncidentWorker_TraderCaravanArrival worker) return false;
        if (fi.parms is not { forced: false, quest: null, target: Map { IsPlayerHome: true } map } parms || Store is not { } store) return false;
        if (!worker.CanFireNow(parms)) return false;
        // The game's own choice of faction, made early; the way in it picks is put back, so it picks again when the caravan comes.
        Faction? before = parms.faction;
        IntVec3 centre = parms.spawnCenter;
        if (before == null && resolveGeneral?.Invoke(worker, new object[] { parms }) is not true) return false;
        parms.spawnCenter = centre;
        if (parms.faction is not { } faction || faction.HostileTo(Faction.OfPlayer) || !SettlementRadios.KeepsRadio(faction))
        {
            parms.faction = before;
            return false;
        }
        parms.traderKind ??= faction.def.caravanTraderKinds.TryRandomElementByWeight(kind => kind.CalculatedCommonality, out TraderKindDef picked) ? picked : null;
        if (parms.traderKind == null)
        {
            parms.faction = before;
            return false;
        }
        int hold = Mathf.RoundToInt(RadioRulesDef.Current.traderCallHours * GenDate.TicksPerHour);
        int arrive = Find.TickManager.TicksGame + hold;
        TraderCall call = store.Open(faction, map, parms.traderKind, arrive, storyteller: true);
        if (!Listen(call))
        {
            // Unheard: it comes now as the game sends it, and says so when it arrives (now).
            store.Close(call);
            Missed(call);
            return false;
        }
        Find.Storyteller.incidentQueue.Add(fi.def, arrive, parms, RetryTicks);
        return true;
    }

    /// <summary>A trader asked for by radio calls ahead (from the orders' own look), once, the authored hours before its saved arrival.</summary>
    public static void CallAhead(RadioTraderOrder order)
    {
        order.calledAhead = true;
        if (!RadioMod.Settings.traderCallsAhead || Store is not { } store || order.faction == null || order.map == null || order.kind == null) return;
        TraderCall call = store.Open(order.faction, order.map, order.kind, order.arriveTick, storyteller: false);
        if (!Listen(call)) call.missed = true;
    }

    /// <summary>Ticks before an asked-for trader's arrival that it calls.</summary>
    public static int CallAheadTicks => Mathf.RoundToInt(RadioRulesDef.Current.traderCallHours * GenDate.TicksPerHour);

    /// <summary>Whether the call reaches the colony and someone hears it; sends the letter when so.</summary>
    static bool Listen(TraderCall call)
    {
        Map map = call.map!;
        Faction faction = call.faction!;
        LinkOutcome best = Link(map, faction);
        if (!NetworkRule.Heard(best)) return false;
        string kind = Find.ActiveLanguageWorker.WithIndefiniteArticle(call.kind!.label);
        if (RadioWatch.Hear(map, faction.Name, "PhobosRadioTraderCall_What".Translate(kind.Named("KIND")).Resolve(), "trader-call", matters: true) is not { } listener) return false;
        call.answersHeard = NetworkRule.MadeOut(best);
        call.heardBy = listener.LabelShort;
        string time = (call.arriveTick - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        string text = "PhobosRadioTraderCall_Text".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION"), kind.Named("KIND"),
            time.Named("TIME"), map.Parent.LabelCap.Named("COLONY")).Resolve();
        if (!call.answersHeard) text += "\n\n" + "PhobosRadioTraderCall_Faint".Translate(faction.Name.Named("FACTION")).Resolve();
        var letter = (ChoiceLetter_PhobosTraderCall)LetterMaker.MakeLetter("PhobosRadioTraderCall_Label".Translate(faction.Name.Named("FACTION")), text,
            RadioTraderCallDefOf.PhobosRadio_TraderCall, new LookTargets(map.Parent), faction);
        letter.callId = call.id;
        letter.EndsAt(call.arriveTick);
        Find.LetterStack.ReceiveLetter(letter);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogHeard".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION"),
            kind.Named("KIND"), time.Named("TIME")).Resolve());
        if (Seen.Wants("radio.trader-call-heard", listener, call.storyteller ? "storyteller" : "asked"))
            Seen.Note("radio.trader-call-heard", listener, faction.Name + ", " + kind, call.storyteller ? "storyteller" : "asked");
        return true;
    }

    /// <summary>The best any of a home's stations has to the caravan's set, a few tiles out towards its faction's nearest town.</summary>
    static LinkOutcome Link(Map map, Faction faction)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (rules.fieldSet == null || SettlementRadios.EndFor(rules.fieldSet) is not { } set) return LinkOutcome.NoContact;
        float bearing = RadarWarning.BearingOf(map, faction);
        PlanetTile tile = map.Tile;
        for (int step = 0; step < Mathf.RoundToInt(rules.traderCallTiles); step++)
        {
            PlanetTile next = RadarWarning.StepAlong(map.Tile, tile, bearing);
            if (!next.Valid) break;
            tile = next;
        }
        if (tile == map.Tile) return LinkOutcome.NoContact;
        var caravan = new RelayNode(set, tile, faction.Name, faction, SiteMetres: RelayNode.SiteOf(tile));
        LinkOutcome best = LinkOutcome.NoContact;
        foreach (RelayNode station in FactionDoctors.StationEnds(map))
            if (LinkBudgetService.EvaluateWorld(station, caravan, rules) is { } link && link.Outcome > best) best = link.Outcome;
        return best;
    }

    // ---- The answer ----

    /// <summary>Why a way in cannot be asked for, or null.</summary>
    public static string? WayRefusal(Map map, int way) => way switch
    {
        WayOwn => null,
        WaySpot => PackingSpot(map) == null ? "PhobosRadioTraderCall_NoSpot".Translate().Resolve() : null,
        _ => EdgeCell(map, new Rot4(way)) == null ? "PhobosRadioTraderCall_NoEdge".Translate().Resolve() : null,
    };

    /// <summary>The player's pick in the letter: waits for someone at a station to send it.</summary>
    public static void Choose(int id, int way)
    {
        if (Store?.Find(id) is not { } call || call.sent) return;
        call.way = way;
        NamedArgument faction = call.faction!.Name.Named("FACTION");
        RadioLog.Add(RadioLogKind.Diplomacy, (way == WayOwn
            ? "PhobosRadioTraderCall_LogChosenOwn".Translate(faction)
            : "PhobosRadioTraderCall_LogChosen".Translate(faction, WayLabel(way).Named("WAY"))).Resolve());
    }

    /// <summary>Whether the letter for this call can still be answered.</summary>
    public static bool Open(int id) => Store?.Find(id) is { sent: false } call && call.arriveTick > Find.TickManager.TicksGame;

    public static Map? MapOf(int id) => Store?.Find(id)?.map;

    /// <summary>Once a game hour: answers picked are sent by whoever sits at a working station; calls whose caravan never came are forgotten.</summary>
    public static void Hourly()
    {
        if (Store is not { } store) return;
        int now = Find.TickManager.TicksGame;
        foreach (TraderCall call in store.Calls.ToList())
        {
            if (call.map == null || !Find.Maps.Contains(call.map) || call.faction == null || call.faction.HostileTo(Faction.OfPlayer) || now > call.arriveTick + RetryTicks)
            {
                store.Close(call);
                continue;
            }
            if (call.way == WayNone || call.sent || now >= call.arriveTick) continue;
            if (RadioWatch.Of(call.map, fresh: true).AtDesks.FirstOrDefault() is not { } sender) continue;
            Send(call, sender);
        }
    }

    static void Send(TraderCall call, Pawn sender)
    {
        call.sent = true;
        NamedArgument who = sender.LabelShort.Named("SENDER"), faction = call.faction!.Name.Named("FACTION"), way = WayLabel(call.way).Named("WAY");
        bool own = call.way == TraderCalls.WayOwn;
        RadioLog.Add(RadioLogKind.Diplomacy, (own ? "PhobosRadioTraderCall_LogSentOwn".Translate(who, faction) : "PhobosRadioTraderCall_LogSent".Translate(who, faction, way)).Resolve());
        // Heard back over the same two-way link, looked at again now.
        call.answersHeard = NetworkRule.MadeOut(Link(call.map!, call.faction));
        RadioLog.Add(RadioLogKind.Diplomacy, (call.answersHeard
            ? own ? "PhobosRadioTraderCall_LogAcknowledgedOwn".Translate(faction) : "PhobosRadioTraderCall_LogAcknowledged".Translate(faction, way)
            : "PhobosRadioTraderCall_LogNoReply".Translate(faction)).Resolve());
        if (Seen.Wants("radio.trader-call-answer", sender, call.answersHeard ? "heard back" : "no reply"))
            Seen.Note("radio.trader-call-answer", sender, call.faction.Name + ", " + WayLabel(call.way), call.answersHeard ? "heard back" : "no reply");
    }

    // ---- Arrival ----

    /// <summary>
    /// A caravan that called is coming in now: where the answer was heard, it comes in where asked; the log and a message say what the colony
    /// knows. <paramref name="parms"/> takes the way in. Called for a held storyteller caravan as it fires from the queue, and for an asked-for
    /// trader just before it comes.
    /// </summary>
    public static void Arriving(IncidentParms parms, bool storyteller)
    {
        if (Store is not { } store || parms.target is not Map map || parms.faction is not { } faction) return;
        TraderCall? call = store.Calls.FirstOrDefault(c => c.map == map && c.faction == faction && c.storyteller == storyteller);
        if (call == null) return;
        store.Close(call);
        NamedArgument who = faction.Name.Named("FACTION");
        if (call.missed)
        {
            Missed(call);
            return;
        }
        if (call.way == WayNone) return;
        if (!call.sent)
        {
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogNeverSent".Translate(who).Resolve());
            return;
        }
        if (!call.answersHeard || call.way == WayOwn) return;
        IntVec3? cell = call.way == WaySpot ? SpotEdgeCell(map) : EdgeCell(map, new Rot4(call.way));
        if (cell is not { } at) return;
        parms.spawnCenter = at;
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogCameAsAsked".Translate(who, WayLabel(call.way).Named("WAY")).Resolve());
        if (Seen.Wants("radio.trader-call-came", null, call.way == WaySpot ? "spot" : "edge"))
            Seen.Note("radio.trader-call-came", null, faction.Name + ", " + WayLabel(call.way), call.way == WaySpot ? "spot" : "edge");
    }

    /// <summary>The caravan says, as it comes, that it called ahead and nobody answered: all the colony learns of the call.</summary>
    static void Missed(TraderCall call)
    {
        string text = "PhobosRadioTraderCall_Missed".Translate(call.faction!.Name.Named("FACTION"), call.kind!.label.Named("KIND")).Resolve();
        Messages.Message(text, new LookTargets(call.map!.Parent), MessageTypeDefOf.NeutralEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.trader-call-missed", null)) Seen.Note("radio.trader-call-missed", null, call.faction.Name);
    }

    // ---- Ways in ----

    public static string WayLabel(int way) => (way switch
    {
        0 => "PhobosRadioTraderCall_North",
        1 => "PhobosRadioTraderCall_East",
        2 => "PhobosRadioTraderCall_South",
        3 => "PhobosRadioTraderCall_West",
        WaySpot => "PhobosRadioTraderCall_Spot",
        _ => "PhobosRadioTraderCall_Own",
    }).Translate().Resolve();

    static Thing? PackingSpot(Map map) =>
        DefDatabase<ThingDef>.GetNamedSilentFail("CaravanPackingSpot") is { } def ? map.listerThings.ThingsOfDef(def).FirstOrDefault() : null;

    /// <summary>An edge cell a caravan can walk in from and reach the colony, by the game's own finder, on one edge.</summary>
    static IntVec3? EdgeCell(Map map, Rot4 edge) =>
        CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map) && map.reachability.CanReachColony(c), map, edge, CellFinder.EdgeRoadChance_Neutral, out IntVec3 cell)
            ? cell : null;

    /// <summary>An edge cell on the edge nearest the caravan packing spot.</summary>
    static IntVec3? SpotEdgeCell(Map map)
    {
        if (PackingSpot(map) is not { } spot) return null;
        IntVec3 p = spot.Position;
        int north = map.Size.z - 1 - p.z, east = map.Size.x - 1 - p.x, south = p.z, west = p.x;
        int least = Math.Min(Math.Min(north, east), Math.Min(south, west));
        Rot4 edge = least == north ? Rot4.North : least == east ? Rot4.East : least == south ? Rot4.South : Rot4.West;
        return EdgeCell(map, edge);
    }
}

/// <summary>A trader's call ahead, while its caravan is on the way (Radio 0.339.0). Saved; removed when it arrives or gives up.</summary>
public sealed class TraderCall : IExposable
{
    public int id;
    public Faction? faction;
    public Map? map;
    public TraderKindDef? kind;
    public int arriveTick;
    /// <summary>A storyteller caravan held for its call; otherwise a trader asked for by radio.</summary>
    public bool storyteller;
    /// <summary>The way in the player picked, <see cref="TraderCalls.WayNone"/> until then.</summary>
    public int way = TraderCalls.WayNone;
    public bool sent;
    /// <summary>Whether the caravan can make out what the colony says back: on the call, then on the answer sent.</summary>
    public bool answersHeard;
    /// <summary>Nobody heard the call (an asked-for trader); the caravan says so when it arrives.</summary>
    public bool missed;
    public string heardBy = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref map, "map");
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_Values.Look(ref arriveTick, "arriveTick");
        Scribe_Values.Look(ref storyteller, "storyteller");
        Scribe_Values.Look(ref way, "way", TraderCalls.WayNone);
        Scribe_Values.Look(ref sent, "sent");
        Scribe_Values.Look(ref answersHeard, "answersHeard");
        Scribe_Values.Look(ref missed, "missed");
        Scribe_Values.Look(ref heardBy, "heardBy", "");
    }
}

/// <summary>The trader calls on their way (Radio 0.339.0). Saved under PhobosRadio_TraderCalls; a gone map, faction or friendship drops a call on load.</summary>
public class GameComponent_PhobosTraderCalls : GameComponent
{
    List<TraderCall> calls = new();
    int nextId = 1;

    public GameComponent_PhobosTraderCalls(Game game) { }

    public IReadOnlyList<TraderCall> Calls => calls;

    public TraderCall Open(Faction faction, Map map, TraderKindDef kind, int arriveTick, bool storyteller)
    {
        var call = new TraderCall { id = nextId++, faction = faction, map = map, kind = kind, arriveTick = arriveTick, storyteller = storyteller };
        calls.Add(call);
        return call;
    }

    public void Close(TraderCall call) => calls.Remove(call);

    public TraderCall? Find(int id) => calls.FirstOrDefault(call => call.id == id);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref calls, "PhobosRadio_TraderCalls", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadio_TraderCallNextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            calls ??= new List<TraderCall>();
            calls.RemoveAll(call => call.faction == null || call.map == null || call.kind == null || call.faction.HostileTo(Faction.OfPlayer));
        }
    }
}

/// <summary>Where should the caravan come in: the letter for a trader's call. Presentation only; each answer is one call to <see cref="TraderCalls"/>.</summary>
public class ChoiceLetter_PhobosTraderCall : ChoiceLetter_PhobosOffer
{
    public int callId;

    protected override bool StillOpen => TraderCalls.Open(callId);

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            Map? map = TraderCalls.MapOf(callId);
            for (int way = 0; way <= TraderCalls.WayOwn; way++)
            {
                int pick = way;
                string? refused = map == null ? null : TraderCalls.WayRefusal(map, pick);
                string label = pick == TraderCalls.WayOwn ? "PhobosRadioTraderCall_AnswerOwn".Translate().Resolve()
                    : "PhobosRadioTraderCall_Answer".Translate(TraderCalls.WayLabel(pick).Named("WAY")).Resolve();
                yield return Answer(label, () => TraderCalls.Choose(callId, pick), refused);
            }
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref callId, "PhobosRadio_TraderCallId");
    }
}

[DefOf]
public static class RadioTraderCallDefOf
{
    public static LetterDef PhobosRadio_TraderCall = null!;

    static RadioTraderCallDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioTraderCallDefOf));
}
