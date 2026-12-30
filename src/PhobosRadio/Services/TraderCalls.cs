using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.Work;
using Verse.AI;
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
    /// <summary>Who is hurt on the road (1c): nobody, a guard, a pack animal.</summary>
    public const int HurtNone = 0, HurtGuard = 1, HurtAnimal = 2;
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
        parms.traderKind ??= CaravanKinds.Pick(faction);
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
        // 1b (Radio 0.340.0): goods they want, from the one rule the mail's orders use too; 1c: help on the road, now and then.
        RadioRulesDef rules = RadioRulesDef.Current;
        if (Rand.Chance(rules.traderWantsChance))
            call.wanted = GoodsWanted.Pick(call.kind, faction.def.techLevel, Rand.RangeInclusive(1, rules.traderWantsMost), rules.traderWantsMadeShare);
        if (call.wanted.Count > 0)
            text += "\n\n" + "PhobosRadioTraderCall_Wants".Translate(GoodsWanted.Names(call.wanted).Named("GOODS"),
                Mathf.RoundToInt((rules.traderWantsFactor - 1f) * 100f).Named("PERCENT")).Resolve();
        if (RadioMod.Settings.traderHelpOnRoad && Rand.Chance(rules.traderHelpChance))
        {
            call.hurt = Rand.Bool ? HurtGuard : HurtAnimal;
            text += "\n\n" + (call.hurt == HurtGuard ? "PhobosRadioTraderCall_HurtGuard" : "PhobosRadioTraderCall_HurtAnimal").Translate().Resolve();
        }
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

    /// <summary>The player says someone will meet them with medicine (1c): sent with the answer.</summary>
    public static void Help(int id)
    {
        if (Store?.Find(id) is not { hurt: > HurtNone, help: false, sent: false } call) return;
        call.help = true;
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogHelpChosen".Translate(call.faction!.Name.Named("FACTION")).Resolve());
    }

    /// <summary>Whether the call asks for help on the road, and whether it was already promised.</summary>
    public static (bool Asks, bool Promised) HelpOf(int id) => Store?.Find(id) is { } call ? (call.hurt > HurtNone, call.help) : (false, false);

    /// <summary>Whether the letter for this call can still be answered.</summary>
    public static bool Open(int id) => Store?.Find(id) is { sent: false } call && call.arriveTick > Find.TickManager.TicksGame;

    public static Map? MapOf(int id) => Store?.Find(id)?.map;

    /// <summary>Once a game hour: answers picked are sent by whoever sits at a working station; calls whose caravan never came are forgotten.</summary>
    public static void Hourly()
    {
        if (Store is not { } store) return;
        int now = Verse.Find.TickManager.TicksGame;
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
        if (call.help) RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogSentHelp".Translate(sender.LabelShort.Named("SENDER"), call.faction!.Name.Named("FACTION")).Resolve());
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
        // 1b: what they asked for fetches more while they are here; 1c: who is hurt comes in hurt, and is met where the answer promised it.
        if (call.wanted.Count > 0) store.Visit(new WantedVisit(faction, map, call.wanted, RadioRulesDef.Current.traderWantsFactor));
        if (call.hurt > HurtNone) store.Hurt(parms, call.hurt, call.help && call.sent);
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

    // ---- 1b: a better price for what they want ----

    [ThreadStatic] static bool pricing;

    /// <summary>
    /// The trade window's price for one row, raised where the trader on the other side wants it: only that trader's faction on that map, only
    /// the wanted goods, only when the colony sells, and never above what the trader would sell the same thing for, so nothing can be bought
    /// back and sold again at a profit. Every other mod's factor is already in the price it raises (the owner's lean, 8 Dec 2026;
    /// docs/development/trade-price-mods.md). From Radio 0.528.0 it is also where the trader's town's price by family enters (world industry slice 2,
    /// piece 2): dearer where that town lacks a family, cheaper where it makes it, buying and selling alike, and still before the sale cap, so at one
    /// trader nothing can be bought and sold back at a profit.
    /// </summary>
    internal static float PriceFor(Tradeable row, TradeAction action, float price)
    {
        // Radio 0.528.0 (world industry slice 2, piece 2): the trader's town's price for the row's family, buying and selling alike, before the sale
        // cap. 1 for an order's goods, currency, favour, a trade ship and wherever prices stand down (GoodsPrices.TradeFactor).
        float regional = GoodsPrices.TradeFactor(row);
        // Radio 0.341.0 (MD17): goods ordered from a town sell at the price agreed for them.
        // Radio 0.345.0 (MD17 #4): at a town, the market's memory (dearer where its neighbours are short, less for a regular).
        if (action == TradeAction.PlayerBuys) return MarketMemory.BuyPrice(row, TownGoods.BuyPrice(row, price)) * regional;
        if (pricing || action != TradeAction.PlayerSells || row.ThingDef is not { } def) return price;
        // Radio 0.407.0 (GZ10): a copy of an old issue of the colony's paper sells for a tenth; since 0.617.0 of any town's.
        if (row.AnyThing is IPhobosNewspaper { Old: true }) return price * GazetteRule.OldCopyPrice;
        // Radio 0.407.0 (GZ11): a town that read the paper pays a tenth more for the goods it printed for sale, by the same rule as a trader's wants.
        float factor = GazetteTowns.PlentyFactor(def);
        if (Store is { Visits.Count: > 0 } store && TradeSession.trader is Pawn { Faction: { } faction } trader && VisitFor(store, faction, trader.MapHeld, def) is { } visit)
            factor = Mathf.Max(factor, visit.factor);
        // The town's price first, then the wants on top of it; a sale that ends no higher than the game's needs no cap.
        float sale = price * regional;
        float raised = factor > 1f ? sale * factor : sale;
        if (raised <= price) return raised;
        pricing = true;
        float cap;
        try { cap = row.GetPriceFor(TradeAction.PlayerBuys); }
        finally { pricing = false; }
        if (cap > 0f) raised = Mathf.Min(raised, cap);
        // Never below the town's own price, nor below the game's where we raised it: another mod's sale already above its buying price stays its own.
        return Mathf.Max(Mathf.Min(price, sale), raised);
    }

    static WantedVisit? VisitFor(GameComponent_PhobosTraderCalls store, Faction faction, Map? map, ThingDef def)
    {
        int now = Verse.Find.TickManager.TicksGame;
        foreach (WantedVisit visit in store.Visits)
            if (visit.faction == faction && visit.map == map && now <= visit.until && visit.goods.Contains(def)) return visit;
        return null;
    }

    /// <summary>A row is about to change hands: goods sold to a caravan collecting a town's order count towards it (MD3).</summary>
    internal static void Selling(Tradeable row)
    {
        if (Store is not { Visits.Count: > 0 } store || row.ActionToDo != TradeAction.PlayerSells || TradeSession.trader is not Pawn { Faction: { } faction } trader) return;
        if (row.ThingDef is not { } def || VisitFor(store, faction, trader.MapHeld, def) is not { orderAffair: > 0 } visit) return;
        if (Seen.Wants("radio.trader-wanted-sold", trader)) Seen.Note("radio.trader-wanted-sold", trader, def.defName);
        TownOrders.Collected(visit.orderAffair, def, row.CountToTransferToDestination);
    }

    /// <summary>Notes a sale of wanted goods for a trader's own wants (1b), for the test list.</summary>
    internal static void NoteWanted(Tradeable row)
    {
        if (Store is not { Visits.Count: > 0 } store || row.ActionToDo != TradeAction.PlayerSells || TradeSession.trader is not Pawn { Faction: { } faction } trader) return;
        if (row.ThingDef is { } def && VisitFor(store, faction, trader.MapHeld, def) is { orderAffair: 0 } && Seen.Wants("radio.trader-wanted-sold", trader))
            Seen.Note("radio.trader-wanted-sold", trader, def.defName);
    }

    // ---- 1c: help on the road ----

    /// <summary>Who was hurt on the road comes in hurt; where the player promised, the nearest free doctor goes to them with medicine.</summary>
    internal static HelpOnRoad? HurtOne(List<Pawn> pawns, int hurt, bool met)
    {
        Pawn? victim = (hurt == HurtAnimal ? pawns.Where(static p => p.Spawned && p.RaceProps.Animal) : Enumerable.Empty<Pawn>())
            .Concat(pawns.Where(static p => p.Spawned && p.RaceProps.Humanlike && p.TraderKind == null))
            .Concat(pawns.Where(static p => p.Spawned && p.RaceProps.Humanlike)).FirstOrDefault();
        if (victim?.Faction is not { } faction) return null;
        // Authored: a wound or two that need tending and kill nobody.
        DamageDef damage = victim.RaceProps.Animal ? DamageDefOf.Blunt : DamageDefOf.Cut;
        for (int hit = Rand.RangeInclusive(1, 2); hit > 0; hit--) victim.TakeDamage(new DamageInfo(damage, Rand.Range(4f, 7f)));
        NamedArgument who = victim.LabelShort.Named("PAWN"), from = faction.Name.Named("FACTION");
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogHurtCame".Translate(who, from).Resolve());
        if (met) Meet(victim);
        return new HelpOnRoad { pawn = victim, faction = faction, met = met };
    }

    static void Meet(Pawn victim)
    {
        Pawn? doctor = SendNearest.Find(victim, p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
            && p.CurJob is not { playerForced: true } && p.CurJob?.workGiverDef?.emergency != true);
        Job? job = null;
        if (doctor != null && victim.health.HasHediffsNeedingTend())
        {
            Thing? medicine = HealthAIUtility.FindBestMedicine(doctor, victim);
            job = medicine == null ? JobMaker.MakeJob(JobDefOf.TendPatient, victim)
                : medicine.SpawnedParentOrMe != medicine ? JobMaker.MakeJob(JobDefOf.TendPatient, victim, medicine, medicine.SpawnedParentOrMe)
                : JobMaker.MakeJob(JobDefOf.TendPatient, victim, medicine);
        }
        if (doctor == null || job == null || !SendNearest.Order(doctor, job))
        {
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTraderCall_LogNobodyToMeet".Translate(victim.LabelShort.Named("PAWN")).Resolve());
            return;
        }
        string text = "PhobosRadioTraderCall_Meeting".Translate(doctor.LabelShort.Named("DOCTOR"), victim.LabelShort.Named("PAWN")).Resolve();
        Messages.Message(text, new LookTargets(doctor, victim), MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.trader-help-met", doctor)) Seen.Note("radio.trader-help-met", doctor, victim.LabelShort);
    }

    /// <summary>Once an hour: someone hurt who has been seen to is thanked for, a little goodwill; gone untended, nothing is lost. True when done with.</summary>
    internal static bool LookedAfter(HelpOnRoad help)
    {
        if (help.pawn is not { Spawned: true, Dead: false } pawn || help.faction == null || help.faction.HostileTo(Faction.OfPlayer)) return true;
        if (pawn.health.HasHediffsNeedingTend()) return false;
        int goodwill = RadioRulesDef.Current.traderHelpGoodwill;
        help.faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false);
        string text = "PhobosRadioTraderCall_Thanked".Translate(help.faction.Name.Named("FACTION"), pawn.LabelShort.Named("PAWN"), goodwill.ToStringWithSign().Named("GOODWILL")).Resolve();
        Messages.Message(text, new LookTargets(pawn), MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.trader-help-thanked", pawn, help.met ? "met" : "unasked"))
            Seen.Note("radio.trader-help-thanked", pawn, help.faction.Name, help.met ? "met" : "unasked", new[] { new KeyValuePair<string, double>("goodwill", goodwill) });
        return true;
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

/// <summary>
/// Goods somebody's caravan pays more for while it is on a map (Radio 0.340.0; NR9 1b, and MD3's goods a town collects): its faction, the map,
/// the goods, by how much, and until when. Saved; dropped when its time is up.
/// </summary>
public sealed class WantedVisit : IExposable
{
    public Faction? faction;
    public Map? map;
    public List<ThingDef> goods = new();
    public float factor = 1f;
    public int until;
    /// <summary>The town's order (MD3) whose goods these are, by its letter's affair; 0 for a trader's own wants.</summary>
    public int orderAffair;

    public WantedVisit() { }

    public WantedVisit(Faction faction, Map map, List<ThingDef> goods, float factor, int orderAffair = 0)
    {
        this.faction = faction;
        this.map = map;
        this.goods = goods.ToList();
        this.factor = factor;
        this.orderAffair = orderAffair;
        until = Find.TickManager.TicksGame + Mathf.RoundToInt(RadioRulesDef.Current.traderVisitHours * GenDate.TicksPerHour);
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref map, "map");
        Scribe_Collections.Look(ref goods, "goods", LookMode.Def);
        Scribe_Values.Look(ref factor, "factor", 1f);
        Scribe_Values.Look(ref until, "until");
        Scribe_Values.Look(ref orderAffair, "orderAffair");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) goods ??= new List<ThingDef>();
        goods?.RemoveAll(static def => def == null);
    }
}

/// <summary>Somebody of a caravan who came in hurt (1c), until they are seen to or gone. Saved.</summary>
public sealed class HelpOnRoad : IExposable
{
    public Pawn? pawn;
    public Faction? faction;
    public bool met;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref met, "met");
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
    /// <summary>Goods they said they want (1b), told in the call.</summary>
    public List<ThingDef> wanted = new();
    /// <summary>Who is hurt on the road (1c), and whether the player promised to meet them.</summary>
    public int hurt;
    public bool help;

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
        Scribe_Collections.Look(ref wanted, "wanted", LookMode.Def);
        Scribe_Values.Look(ref hurt, "hurt");
        Scribe_Values.Look(ref help, "help");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) wanted ??= new List<ThingDef>();
        wanted?.RemoveAll(static def => def == null);
    }
}

/// <summary>The trader calls on their way (Radio 0.339.0). Saved under PhobosRadio_TraderCalls; a gone map, faction or friendship drops a call on load.</summary>
public class GameComponent_PhobosTraderCalls : GameComponent
{
    List<TraderCall> calls = new();
    List<WantedVisit> visits = new();
    List<HelpOnRoad> helped = new();
    /// <summary>Caravans coming in this tick with someone hurt: the game fills their list as it spawns them. Never saved (a tick at most).</summary>
    readonly List<(List<Pawn> Pawns, int Hurt, bool Met, int Since)> arriving = new();

    public IReadOnlyList<WantedVisit> Visits => visits;

    public void Visit(WantedVisit visit)
    {
        visits.RemoveAll(old => old.faction == visit.faction && old.map == visit.map && old.orderAffair == visit.orderAffair);
        visits.Add(visit);
    }

    public void Hurt(IncidentParms parms, int hurt, bool met)
    {
        parms.storeGeneratedNeutralPawns ??= new List<Pawn>();
        arriving.Add((parms.storeGeneratedNeutralPawns, hurt, met, Verse.Find.TickManager.TicksGame));
    }

    const int LookTicks = 60;

    public override void GameComponentTick()
    {
        int now = Verse.Find.TickManager.TicksGame;
        if (now % LookTicks != 0) return;
        for (int i = arriving.Count - 1; i >= 0; i--)
        {
            (List<Pawn> pawns, int hurt, bool met, int since) = arriving[i];
            if (pawns.Count == 0 && now - since < GenDate.TicksPerHour) continue;
            arriving.RemoveAt(i);
            if (pawns.Count > 0 && TraderCalls.HurtOne(pawns, hurt, met) is { } help) helped.Add(help);
        }
        if (now % GenDate.TicksPerHour != 0) return;
        visits.RemoveAll(visit => visit.faction == null || visit.map == null || now > visit.until);
        for (int i = helped.Count - 1; i >= 0; i--)
            if (TraderCalls.LookedAfter(helped[i])) helped.RemoveAt(i);
    }
    int nextId = 1;

    public GameComponent_PhobosTraderCalls(Game game) { }

    public static GameComponent_PhobosTraderCalls? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosTraderCalls>();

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
        Scribe_Collections.Look(ref visits, "PhobosRadio_WantedVisits", LookMode.Deep);
        Scribe_Collections.Look(ref helped, "PhobosRadio_HelpOnRoad", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            calls ??= new List<TraderCall>();
            calls.RemoveAll(call => call.faction == null || call.map == null || call.kind == null || call.faction.HostileTo(Faction.OfPlayer));
            visits ??= new List<WantedVisit>();
            visits.RemoveAll(static visit => visit.faction == null || visit.map == null || visit.goods.Count == 0);
            helped ??= new List<HelpOnRoad>();
            helped.RemoveAll(static help => help.pawn == null || help.faction == null);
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
            (bool asks, bool promised) = TraderCalls.HelpOf(callId);
            if (asks) yield return Answer("PhobosRadioTraderCall_AnswerHelp".Translate().Resolve(), () => TraderCalls.Help(callId),
                promised ? "PhobosRadioTraderCall_HelpPromised".Translate().Resolve() : null, keepsLetter: true);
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

/// <summary>
/// The better price for goods a caravan wants (Radio 0.340.0, NR9 1b): a postfix on the trade window's price for a row, run last so every
/// other mod's factor is already in it (RimMarket, RimPacts, Vanilla Gravship Expanded, Ascension Megacorp; docs/development/trade-price-mods.md).
/// It only ever raises a colony sale, and never above the trader's own price for the same thing.
/// </summary>
[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.GetPriceFor))]
internal static class Patch_Tradeable_GetPriceFor_Wanted
{
    [HarmonyPriority(Priority.Last)]
    static void Postfix(Tradeable __instance, TradeAction action, ref float __result) => __result = TraderCalls.PriceFor(__instance, action, __result);
}

/// <summary>
/// Counts goods sold to a caravan collecting a town's order (MD3), as each row changes hands. A prefix that never skips: it reads the count first.
/// Radio 0.341.0 (MD17): the postfix counts what is left of an order of goods bought from a town, once the row has changed hands.
/// </summary>
[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.ResolveTrade))]
internal static class Patch_Tradeable_ResolveTrade_Orders
{
    static void Prefix(Tradeable __instance, out int __state)
    {
        TraderCalls.NoteWanted(__instance);
        TraderCalls.Selling(__instance);
        GazetteTowns.NotePlenty(__instance);
        GazetteTowns.Sold(__instance);
        __state = TownGoods.Buying(__instance);
    }

    static void Postfix(int __state) => TownGoods.Bought(__state);
}
