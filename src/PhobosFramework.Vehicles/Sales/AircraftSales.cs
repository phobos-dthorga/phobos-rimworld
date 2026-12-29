using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Items;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>One seller's terms for one aircraft, as shown before anything is paid.</summary>
public sealed record AircraftOffer(PhobosAircraftSaleDef Def, bool Dealer, Faction Pilot, string Seller, int Price, int Deposit, float Hours, int DeliveryTicks)
{
    public int Balance => AircraftSaleRule.Balance(Price, Deposit);
}

/// <summary>An aircraft paid for in part and on its way (docs/development/vehicle-f35b.md, JK19).</summary>
public sealed class AircraftOrder : IExposable
{
    public int id;
    public PhobosAircraftSaleDef def = null!;
    /// <summary>Whose pilot flies it in.</summary>
    public Faction pilot = null!;
    public bool dealer;
    public string seller = "";
    public int price, paid;
    public float hours;
    public int due, until;
    /// <summary>The home it was ordered from and is brought to, while that has a map.</summary>
    public Map? home;
    /// <summary>What the player was last told it waits for, so each is said once.</summary>
    public DeliveryWait told;
    /// <summary>It flies in over the map now.</summary>
    public VehiclePawn? aircraft;
    public bool flying;

    public int Owed => Math.Max(0, price - paid);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref pilot, "pilot");
        Scribe_Values.Look(ref dealer, "dealer");
        Scribe_Values.Look(ref seller, "seller", "");
        Scribe_Values.Look(ref price, "price");
        Scribe_Values.Look(ref paid, "paid");
        Scribe_Values.Look(ref hours, "hours");
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref until, "until");
        Scribe_Values.Look(ref told, "told", DeliveryWait.None);
        Scribe_Values.Look(ref flying, "flying");
        // One destroyed since is not written, nor a home left: a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            if (aircraft is { Destroyed: true }) aircraft = null;
            if (home != null && !Find.Maps.Contains(home)) home = null;
        }
        Scribe_References.Look(ref aircraft, "aircraft");
        Scribe_References.Look(ref home, "home");
        seller ??= "";
    }
}

/// <summary>
/// The aircraft bought and still to come, and the comms console's line to their sellers (D'thorga Framework; docs/development/vehicle-f35b.md, JK19 and
/// JK23). Buttons read <see cref="AircraftSales"/> and call it. Nothing with nothing on order; else a look every 250 ticks, and once an hour while
/// one waits for the buyer.
/// </summary>
public sealed class GameComponent_PhobosAircraftSales : GameComponent, ICommunicable, ILoadReferenceable
{
    const int LookTicks = 250;

    List<AircraftOrder> orders = new();
    int nextId = 1;

    public GameComponent_PhobosAircraftSales(Game game) { }

    public static GameComponent_PhobosAircraftSales? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosAircraftSales>();

    public IReadOnlyList<AircraftOrder> Orders => orders;

    public AircraftOrder? Order(int id) => orders.Find(o => o.id == id);

    internal void Add(AircraftOrder order)
    {
        order.id = nextId++;
        orders.Add(order);
    }

    internal void Remove(AircraftOrder order) => orders.Remove(order);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref orders, "PhobosAircraftSales_Orders", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosAircraftSales_NextId", 1);
        orders ??= new List<AircraftOrder>();
        // A seller or an aircraft of a mod since removed: the order goes with it.
        if (Scribe.mode == LoadSaveMode.PostLoadInit) orders.RemoveAll(static o => o?.def?.aircraft == null || o.pilot == null);
    }

    public override void GameComponentTick()
    {
        if (orders.Count == 0 || Find.TickManager.TicksGame is var now && now % LookTicks != 0) return;
        for (int i = orders.Count - 1; i >= 0; i--) AircraftSales.Look(this, orders[i], now);
    }

    // ---- The comms console ----

    public string GetUniqueLoadID() => "PhobosAircraftSales";

    public string GetCallLabel() => "PhobosSale_CallLabel".Translate().Resolve();

    public string GetInfoText() => "PhobosSale_CallInfo".Translate().Resolve();

    public Faction? GetFaction() => null;

    public void TryOpenComms(Pawn negotiator) => KitWindow.Open(new Dialog_PhobosAircraftSales(negotiator.Map));

    public FloatMenuOption CommFloatMenuOption(Building_CommsConsole console, Pawn negotiator) =>
        FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(GetCallLabel(), () => console.GiveUseCommsJob(negotiator, this), MenuOptionPriority.InitiateSocial), negotiator, console);
}

/// <summary>
/// Lines of ours on the comms console (Framework 0.983.0; docs/development/strategic-submarine-order.md, "Where the code goes"): whoever sells something whole
/// adds a line here, so the console is patched once. A line answers null while it has nothing to offer, and is then left off the list. Never saved.
/// Its two users are the aircraft sales here and D'thorga Submarines' boats.
/// </summary>
public static class ConsoleLines
{
    static readonly List<Func<ICommunicable?>> lines = new() { Aircraft };

    /// <summary>Adds a line; call once, at start-up.</summary>
    public static void Add(Func<ICommunicable?> line) => lines.Add(line);

    /// <summary>The lines that have something to offer now.</summary>
    internal static IEnumerable<ICommunicable> Now()
    {
        foreach (Func<ICommunicable?> line in lines)
            if (line() is { } offered) yield return offered;
    }

    /// <summary>The aircraft's line: while some aircraft may be bought, or is on its way.</summary>
    static ICommunicable? Aircraft() => GameComponent_PhobosAircraftSales.Current is { } sales && (sales.Orders.Count > 0 || AircraftSales.Known.Any()) ? sales : null;
}

/// <summary>The game builds the comms console's list; this adds our lines to it (<see cref="ConsoleLines"/>). A postfix that only adds.</summary>
[HarmonyPatch(typeof(Building_CommsConsole), nameof(Building_CommsConsole.GetCommTargets))]
static class Patch_CommsConsole_GetCommTargets_Aircraft
{
    static void Postfix(ref IEnumerable<ICommunicable> __result)
    {
        // Read now, not when the game walks the list: the list is built for one menu.
        List<ICommunicable> ours = ConsoleLines.Now().ToList();
        if (ours.Count > 0) __result = __result.Concat(ours);
    }
}

/// <summary>The service: who offers an aircraft now and on what terms, why not, buying it, sending it, and handing it over.</summary>
public static class AircraftSales
{
    /// <summary>The aircraft the colony's research lets it buy.</summary>
    public static IEnumerable<PhobosAircraftSaleDef> Known => DefDatabase<PhobosAircraftSaleDef>.AllDefsListForReading.Where(static def => def.Known);

    // ---- Who sells ----

    /// <summary>The close ally who would sell it: the one who thinks most of the colony; null for none.</summary>
    public static AircraftOffer? Ally(PhobosAircraftSaleDef def)
    {
        if (!def.soldByAllies) return null;
        Faction? best = Find.FactionManager.AllFactionsVisible.Where(f => CanFlyIn(f) && f.def.techLevel >= def.allyTechLevel
            && (f.PlayerRelationKind == FactionRelationKind.Ally || f.PlayerGoodwill >= def.allyGoodwill)).OrderByDescending(static f => f.PlayerGoodwill).FirstOrDefault();
        // Another of theirs each season, so one turned down for its hours is not the only one there will ever be.
        int seed = best == null ? 0 : Gen.HashCombineInt(best.loadID, GenDate.DaysPassed / GenDate.DaysPerQuadrum);
        return best == null ? null : Offer(def, false, best, best.Name, def.allyPriceFactor, def.allyHours, seed);
    }

    /// <summary>The arms dealer trading with the colony now who would sell it: a ship overhead, or a caravan at this home; null for none.</summary>
    public static AircraftOffer? Dealer(PhobosAircraftSaleDef def, Map map)
    {
        if (def.dealerTag.NullOrEmpty()) return null;
        foreach (PassingShip ship in map.passingShipManager.passingShips)
        {
            if (ship is not TradeShip trader || !Deals(trader.def, def.dealerTag)) continue;
            // A ship of nobody's hires a pilot from people on the ground who are at peace with the colony.
            Faction? pilot = trader.Faction is { } own && CanFlyIn(own) ? own
                : Find.FactionManager.AllFactionsVisible.Where(CanFlyIn).OrderByDescending(static f => f.def.techLevel).ThenByDescending(static f => f.PlayerGoodwill).FirstOrDefault();
            if (pilot != null) return Offer(def, true, pilot, trader.FullTitle, def.dealerPriceFactor, def.dealerHours, trader.RandomPriceFactorSeed);
        }
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn.trader?.traderKind is { } kind && pawn.CanTradeNow && pawn.Faction is { } faction && CanFlyIn(faction) && Deals(kind, def.dealerTag))
                return Offer(def, true, faction, pawn.trader.TraderName, def.dealerPriceFactor, def.dealerHours, pawn.thingIDNumber);
        }
        return null;
    }

    /// <summary>People who could send a pilot: industrial or better, at peace with the colony.</summary>
    static bool CanFlyIn(Faction f) =>
        !f.IsPlayer && !f.defeated && !f.temporary && !f.Hidden && f.def.humanlikeFaction && f.def.techLevel >= TechLevel.Industrial && !f.HostileTo(Faction.OfPlayer);

    static bool Deals(TraderKindDef kind, string tag) => kind.stockGenerators.Any(g => g is StockGenerator_Tag byTag && byTag.tradeTag == tag);

    static AircraftOffer Offer(PhobosAircraftSaleDef def, bool dealer, Faction pilot, string seller, float factor, FloatRange hours, int seed)
    {
        seed = Gen.HashCombineInt(seed, def.shortHash);
        int price = AircraftSaleRule.Price(def.aircraft.BaseMarketValue, factor);
        return new AircraftOffer(def, dealer, pilot, seller, price, AircraftSaleRule.Deposit(price, def.depositShare),
            (float)Math.Round(AircraftSaleRule.Between(hours.min, hours.max, seed)),
            (int)(AircraftSaleRule.Between(def.deliveryDays.min, def.deliveryDays.max, seed + 1) * GenDate.TicksPerDay));
    }

    // ---- Buying ----

    /// <summary>The one on order now, or null: one of a kind at a time.</summary>
    public static AircraftOrder? OnOrder(PhobosAircraftSaleDef def) => GameComponent_PhobosAircraftSales.Current?.Orders.FirstOrDefault(o => o.def == def);

    /// <summary>
    /// Why this offer cannot be taken now, or null. <paramref name="ground"/> is <see cref="DeliveryGround.Refusal"/>'s answer, asked once by the window:
    /// it looks over the whole map.
    /// </summary>
    public static string? Refusal(AircraftOffer offer, Map map, string? ground)
    {
        if (OnOrder(offer.Def) != null) return "PhobosSale_RefuseOnOrder".Translate().Resolve();
        if (ground != null) return ground;
        return TradeUtility.ColonyHasEnoughSilver(map, offer.Deposit) ? null : "PhobosSale_RefuseSilver".Translate(offer.Deposit.ToString("N0").Named("SILVER")).Resolve();
    }

    /// <summary>Takes the offer: the deposit is paid now, and it comes in its time. False, having said why, when it no longer can.</summary>
    public static bool Buy(AircraftOffer offer, Map map)
    {
        // The terms are asked again: the trader may have left while the window stood open.
        AircraftOffer? stands = offer.Dealer ? Dealer(offer.Def, map) : Ally(offer.Def);
        string? refused = stands != offer ? "PhobosSale_RefuseGone".Translate(offer.Seller.Named("SELLER")).Resolve() : Refusal(offer, map, DeliveryGround.Refusal(offer.Def, map));
        if (refused != null || GameComponent_PhobosAircraftSales.Current is not { } sales)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        TradeUtility.LaunchSilver(map, offer.Deposit);
        int now = Find.TickManager.TicksGame;
        sales.Add(new AircraftOrder
        {
            def = offer.Def, pilot = offer.Pilot, dealer = offer.Dealer, seller = offer.Seller, price = offer.Price, paid = offer.Deposit, hours = offer.Hours, home = map,
            due = now + offer.DeliveryTicks, until = now + offer.DeliveryTicks + (int)(offer.Def.waitDays * GenDate.TicksPerDay),
        });
        string variant = offer.Dealer ? "dealer" : "ally";
        if (Seen.Wants("aircraft.bought", null, variant))
            Seen.Note("aircraft.bought", null, offer.Def.defName, variant, new List<KeyValuePair<string, double>> { new("price", offer.Price), new("paid", offer.Deposit), new("hours", offer.Hours) });
        return true;
    }

    /// <summary>Dev mode: one bought and paid for is sent now, by whoever thinks most of the colony. False when nobody could fly it.</summary>
    internal static bool SendForTrial(PhobosAircraftSaleDef def, Map map)
    {
        if (GameComponent_PhobosAircraftSales.Current is not { } sales
            || Find.FactionManager.AllFactionsVisible.Where(CanFlyIn).OrderByDescending(static f => f.PlayerGoodwill).FirstOrDefault() is not { } pilot) return false;
        AircraftOffer offer = Offer(def, false, pilot, pilot.Name, def.allyPriceFactor, def.allyHours, Find.TickManager.TicksGame);
        sales.Add(new AircraftOrder { def = def, pilot = pilot, seller = offer.Seller, price = offer.Price, paid = offer.Price, hours = offer.Hours, home = map, due = Find.TickManager.TicksGame,
            until = int.MaxValue });
        return true;
    }

    // ---- Sending ----

    static NamedArgument Name(AircraftOrder order) => order.def.aircraft.LabelCap.Named("VEHICLE");

    /// <summary>Every 250 ticks for each on order: whether one that flies in is lost, and whether one that is due can be sent.</summary>
    internal static void Look(GameComponent_PhobosAircraftSales sales, AircraftOrder order, int now)
    {
        if (order.flying)
        {
            if (order.aircraft?.GetComp<CompPhobosFlight>() is { OnDelivery: true } && !order.aircraft.Destroyed) return;
            Lost(sales, order);
            return;
        }
        // While it waits for the buyer, once an hour: the look for a strip goes over the whole map.
        if (order.told != DeliveryWait.None && now / GenDate.TicksPerHour == (now - 250) / GenDate.TicksPerHour) return;
        // With no home to bring it to, as with none that has room, it waits for ground.
        Map? home = now < order.due ? null : Home(order);
        bool danger = home != null && GenHostility.AnyHostileActiveThreatToPlayer(home, countDormantPawnsAsHostile: false);
        DeliveryWait wait = AircraftSaleRule.Waits(now, order.due, order.until, order.pilot.HostileTo(Faction.OfPlayer) || order.pilot.defeated, danger,
            home != null && (danger || DeliveryGround.Refusal(order.def, home) == null), home == null || order.Owed <= 0 || TradeUtility.ColonyHasEnoughSilver(home, order.Owed));
        if (wait == DeliveryWait.Time) return;
        if (AircraftSaleRule.Off(wait))
        {
            sales.Remove(order);
            Find.LetterStack.ReceiveLetter("PhobosSale_LetterOffLabel".Translate(Name(order)),
                ("PhobosSale_LetterOff" + wait).Translate(Name(order), order.seller.Named("SELLER"), order.paid.ToString("N0").Named("SILVER")), LetterDefOf.NegativeEvent);
            if (Seen.Wants("aircraft.sale-off", null, wait.ToString())) Seen.Note("aircraft.sale-off", null, order.def.defName, wait.ToString());
            return;
        }
        if (wait == DeliveryWait.None && Send(order, home!)) return;
        if (wait == DeliveryWait.None) wait = DeliveryWait.Ground;
        if (order.told == wait) return;
        order.told = wait;
        Find.LetterStack.ReceiveLetter("PhobosSale_LetterWaitsLabel".Translate(Name(order)), "PhobosSale_LetterWaits".Translate(Why(order, wait).Named("WHY"), Patience(order, now).Named("UNTIL")),
            LetterDefOf.NeutralEvent);
        if (Seen.Wants("aircraft.sale-waits", null, wait.ToString())) Seen.Note("aircraft.sale-waits", null, order.def.defName, wait.ToString());
    }

    /// <summary>What it waits for, as a sentence.</summary>
    static string Why(AircraftOrder order, DeliveryWait wait) =>
        ("PhobosSale_Waits" + wait).Translate(Name(order), order.seller.Named("SELLER"), order.Owed.ToString("N0").Named("SILVER"),
            (order.def.Flight?.LandingRollCells ?? 0).Named("CELLS")).Resolve();

    /// <summary>How long its seller waits, as a sentence.</summary>
    static string Patience(AircraftOrder order, int now) => order.until == int.MaxValue
        ? "PhobosSale_WaitsLong".Translate(Name(order)).Resolve()
        : "PhobosSale_WaitsUntil".Translate(order.seller.Named("SELLER"), Math.Max(0, order.until - now).ToStringTicksToPeriod().Named("TIME"), order.paid.ToString("N0").Named("SILVER")).Resolve();

    /// <summary>How an order stands now, for the window: where it is, what it waits for and what is still to pay.</summary>
    public static string Standing(AircraftOrder order)
    {
        int now = Find.TickManager.TicksGame;
        if (order.flying) return "PhobosSale_StandingFlying".Translate(Name(order), order.seller.Named("SELLER")).Resolve();
        if (order.told != DeliveryWait.None) return Why(order, order.told) + " " + Patience(order, now);
        string text = "PhobosSale_StandingDue".Translate(Name(order), order.seller.Named("SELLER"), Math.Max(0, order.due - now).ToStringTicksToPeriod().Named("TIME")).Resolve();
        return order.Owed <= 0 ? text : text + " " + "PhobosSale_StandingOwed".Translate(order.Owed.ToString("N0").Named("SILVER")).Resolve();
    }

    /// <summary>The home it is brought to: the one it was ordered from; that gone, the one with the most wealth. Null with none on the ground.</summary>
    static Map? Home(AircraftOrder order) => order.home is { } home && Find.Maps.Contains(home) ? home
        : Find.Maps.Where(static m => m.IsPlayerHome && !DispatchPlace.IsSpace(m)).OrderByDescending(static m => m.wealthWatcher.WealthTotal).FirstOrDefault();

    /// <summary>In over the edge with the seller's pilot; the rest of the price is paid as it comes. False when it could not be put there.</summary>
    static bool Send(AircraftOrder order, Map map)
    {
        VehiclePawn? vehicle = VehicleSpawner.GenerateVehicle(order.def.aircraft, order.pilot);
        if (vehicle?.GetComp<CompPhobosFlight>() is not { } flight)
        {
            vehicle?.Destroy();
            return false;
        }
        RaiderFlight.FuelAndCrew(vehicle, order.pilot, map);
        LightFuel(vehicle, order.def);
        if (!vehicle.HasEnoughOperators || !FlightArrival.EnterAt(vehicle, map, Rand.Range(0f, 360f)))
        {
            foreach (Pawn pawn in vehicle.AllPawnsAboard.ToList())
            {
                vehicle.RemovePawn(pawn);
                if (!pawn.Destroyed) pawn.Destroy();
            }
            if (!vehicle.Destroyed) vehicle.Destroy();
            return false;
        }
        Worn(vehicle, order);
        if (order.Owed > 0)
        {
            TradeUtility.LaunchSilver(map, order.Owed);
            order.paid = order.price;
        }
        order.flying = true;
        order.aircraft = vehicle;
        order.told = DeliveryWait.None;
        flight.BeginDelivery(order.id);
        Messages.Message("PhobosSale_MsgComing".Translate(Name(order), order.seller.Named("SELLER")).Resolve(), vehicle, MessageTypeDefOf.PositiveEvent);
        return true;
    }

    /// <summary>The fuel it arrives with, whatever is in it now.</summary>
    internal static void LightFuel(VehiclePawn vehicle, PhobosAircraftSaleDef def)
    {
        if (vehicle.CompFueledTravel is not { } fuel) return;
        float wanted = fuel.FuelCapacity * def.fuelShare;
        if (fuel.Fuel > wanted) fuel.ConsumeFuel(fuel.Fuel - wanted);
        else fuel.Refuel(wanted - fuel.Fuel);
    }

    /// <summary>The wear its hours say, and the fittings it is sold with.</summary>
    static void Worn(VehiclePawn vehicle, AircraftOrder order)
    {
        if (CompPhobosVehicleSystems.Anywhere(vehicle) is not { } systems) return;
        foreach (SoldWear each in order.def.wear)
            systems.PartWear.WearAll(each.role, (float)AircraftSaleRule.WornShare(order.hours, each.lifeHours), 1f - (float)AircraftSaleRule.MostWorn);
        systems.Fittings.GiveSold(order.def.fittings);
    }

    // ---- Handing it over ----

    /// <summary>Down: its pilot gets out and goes home, and it is the colony's.</summary>
    internal static void HandOver(VehiclePawn vehicle, int id)
    {
        Map map = vehicle.Map;
        List<Pawn> crew = vehicle.AllPawnsAboard.ToList();
        foreach (Pawn pawn in crew) vehicle.DisembarkPawn(pawn);
        crew.RemoveAll(static p => !p.Spawned || p.Dead);
        foreach (Pawn pawn in crew) pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.LeftVoluntarily);
        if (crew.Count > 0) LordMaker.MakeNewLord(crew[0].Faction, new LordJob_ExitMapBest(LocomotionUrgency.Walk, canDig: false, canDefendSelf: true), map, crew);
        vehicle.SetFaction(Faction.OfPlayer);
        if (vehicle.Drafted) vehicle.ignition.Drafted = false;
        AircraftOrder? order = GameComponent_PhobosAircraftSales.Current?.Order(id);
        if (order == null) return;
        GameComponent_PhobosAircraftSales.Current!.Remove(order);
        Find.LetterStack.ReceiveLetter("PhobosSale_LetterHereLabel".Translate(Name(order)),
            "PhobosSale_LetterHere".Translate(Name(order), order.seller.Named("SELLER"), order.hours.ToString("0").Named("HOURS")), LetterDefOf.PositiveEvent, vehicle);
        if (Seen.Wants("aircraft.delivered", vehicle))
            Seen.Note("aircraft.delivered", vehicle, order.seller, values: new List<KeyValuePair<string, double>> { new("paid", order.paid), new("price", order.price), new("hours", order.hours) });
    }

    /// <summary>It found nowhere to land and went back: it tries again a day later, with nothing more to pay.</summary>
    internal static void WentBack(int id)
    {
        if (GameComponent_PhobosAircraftSales.Current?.Order(id) is not { } order) return;
        order.flying = false;
        order.aircraft = null;
        order.due = Find.TickManager.TicksGame + GenDate.TicksPerDay;
        // Paid in full, it is the buyer's: it waits for as long as they need.
        order.until = int.MaxValue;
        if (Seen.Wants("aircraft.sale-waits", null, "WentBack")) Seen.Note("aircraft.sale-waits", null, order.def.defName, "WentBack");
    }

    /// <summary>Lost before it was handed over: the loss is its seller's, who send back all that was paid.</summary>
    static void Lost(GameComponent_PhobosAircraftSales sales, AircraftOrder order)
    {
        sales.Remove(order);
        if (Home(order) is { } home && order.paid > 0)
            DropPodUtility.DropThingsNear(DropCellFinder.TradeDropSpot(home), home, Stacks.Silver(order.paid), canRoofPunch: false, forbid: false);
        Find.LetterStack.ReceiveLetter("PhobosSale_LetterLostLabel".Translate(Name(order)),
            "PhobosSale_LetterLost".Translate(Name(order), order.seller.Named("SELLER"), order.paid.ToString("N0").Named("SILVER")), LetterDefOf.NegativeEvent);
        if (Seen.Wants("aircraft.sale-off", null, "Lost")) Seen.Note("aircraft.sale-off", null, order.def.defName, "Lost");
    }
}
