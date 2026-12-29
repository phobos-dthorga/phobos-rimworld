using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Submarines.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Submarines;

/// <summary>One faction that keeps, or kept, a vessel of the kind, as the order window lists it: where she lies and how the faction stands as a seller.</summary>
public sealed record VesselSeller(PhobosVesselSaleDef Def, Faction Faction, PhobosFactionVessel Vessel, Settlement? Town, SellerStanding Standing)
{
    public bool Ready => Standing == SellerStanding.Ready;
}

/// <summary>What a treaty that limits launchers makes of buying her: whose treaty, its number, what the buyer holds now and how many over they would be.</summary>
public readonly record struct VesselTreaty(Faction With, int Limit, int Held, int Over);

/// <summary>The ways of learning this mod's sales use.</summary>
[DefOf]
public static class VesselSaleDefOf
{
    /// <summary>A faction built the boat it sold, so it knows that she exists and how many tubes she has (SO17).</summary>
    public static PhobosWayOfLearningDef PhobosSubmarines_WayBuiltHer = null!;

    static VesselSaleDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VesselSaleDefOf));
}

/// <summary>
/// The vessels bought and not yet taken over, and the comms console's line to the factions that sell one (D'thorga Submarines 0.42.0;
/// docs/development/strategic-submarine-order.md, slice sub-so-s1). Buttons read <see cref="VesselSales"/> and call it.
/// <para>Cost: nothing with none bought; else one look an hour of the game at each that waits, and one every 250 ticks at one her seller's crew is sailing in.</para>
/// </summary>
public sealed class GameComponent_PhobosVesselSales : GameComponent, ICommunicable, ILoadReferenceable
{
    List<VesselOrder> orders = new();
    int nextId = 1;

    public GameComponent_PhobosVesselSales(Game game) { }

    public static GameComponent_PhobosVesselSales? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosVesselSales>();

    public IReadOnlyList<VesselOrder> Orders => orders;

    internal void Add(VesselOrder order)
    {
        order.id = nextId++;
        orders.Add(order);
    }

    internal void Remove(VesselOrder order) => orders.Remove(order);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref orders, "PhobosVesselSales_Orders", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosVesselSales_NextId", 1);
        orders ??= new List<VesselOrder>();
        // A seller or a kind of a mod since removed: the order goes with it, and what was paid with the order.
        if (Scribe.mode == LoadSaveMode.PostLoadInit) orders.RemoveAll(static o => o?.def?.kind?.vehicle == null || o.seller == null);
    }

    public override void GameComponentTick()
    {
        if (orders.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if (now % VesselBring.WatchTicks != 0) return;
        bool hour = now % GenDate.TicksPerHour == 0;
        for (int i = orders.Count - 1; i >= 0; i--)
        {
            if (VesselBring.StageOf(orders[i]) == BringStage.SailingIn) VesselBring.Watch(this, orders[i]);
            else if (hour) VesselSales.Look(this, orders[i]);
        }
    }

    // ---- The comms console ----

    public string GetUniqueLoadID() => "PhobosVesselSales";

    public string GetCallLabel() => "PhobosVesselSale_CallLabel".Translate().Resolve();

    public string GetInfoText() => "PhobosVesselSale_CallInfo".Translate().Resolve();

    public Faction? GetFaction() => null;

    public void TryOpenComms(Pawn negotiator) => KitWindow.Open(new Dialog_PhobosVesselSales(negotiator.Map));

    public FloatMenuOption CommFloatMenuOption(Building_CommsConsole console, Pawn negotiator) =>
        FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(GetCallLabel(), () => console.GiveUseCommsJob(negotiator, this), MenuOptionPriority.InitiateSocial), negotiator, console);
}

/// <summary>
/// The service (slice sub-so-s1): who sells a vessel whole and why not, buying the one a faction has, looking after one that waits at its seller's town, and
/// taking her over there. She is no thing until she is taken over: until then she is the order, as her seller's own boat is a line in its ledger.
/// </summary>
public static class VesselSales
{
    static Phobos.Logging.PhobosLog Logger => SubmarinesMod.Logger;

    /// <summary>Called once, at start-up: the console's line.</summary>
    public static void Register() => ConsoleLines.Add(Line);

    /// <summary>The vessels sold whole at all.</summary>
    public static IEnumerable<PhobosVesselSaleDef> Defs => DefDatabase<PhobosVesselSaleDef>.AllDefsListForReading.Where(static def => def.kind?.vehicle != null);

    /// <summary>The console's line: while somebody keeps such a vessel, or one of ours waits. Shown before the research is done, so the window can say what is lacking.</summary>
    static ICommunicable? Line()
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales) return null;
        if (sales.Orders.Count > 0) return sales;
        if (WorldComponent_PhobosFactionVessels.Current is not { } ledger) return null;
        foreach (PhobosVesselSaleDef def in Defs)
            foreach (PhobosFactionVessel vessel in ledger.Vessels)
                if (vessel.kind == def.kind.defName && vessel.faction is { IsPlayer: false, defeated: false }) return sales;
        return null;
    }

    // ---- Who sells ----

    /// <summary>A faction's town by its ID, while it still stands and is still theirs.</summary>
    public static Settlement? TownOf(int id, Faction faction)
    {
        if (id < 0) return null;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == id) return town.Faction == faction ? town : null;
        return null;
    }

    /// <summary>Whether a vessel of this kind may sail from a town's tile: Vehicle Framework's own answer, which wants a sea beside it, where the game's coast also counts a lake's shore.</summary>
    static bool SailsFrom(Settlement town, VehicleDef vessel) => WorldVehiclePathGrid.Instance is { } grid && grid.Passable(town.Tile, vessel);

    /// <summary>Every faction that keeps, or kept, one of the kind (SO1): those ready to sell first, then by goodwill.</summary>
    public static List<VesselSeller> Sellers(PhobosVesselSaleDef def)
    {
        var found = new List<VesselSeller>();
        if (WorldComponent_PhobosFactionVessels.Current is not { } ledger || def.kind?.vehicle == null) return found;
        foreach (PhobosFactionVessel vessel in ledger.Vessels)
        {
            if (vessel.kind != def.kind.defName || vessel.faction is not { IsPlayer: false, defeated: false } faction) continue;
            bool home = vessel.state == FactionVesselState.Home;
            Settlement? town = home ? TownOf(vessel.town, faction) : null;
            SellerStanding standing = VesselSaleRule.Standing(faction.HostileTo(Faction.OfPlayer), faction.PlayerRelationKind == FactionRelationKind.Ally, faction.PlayerGoodwill,
                def.closeGoodwill, home, town != null && SailsFrom(town, def.Vessel));
            found.Add(new VesselSeller(def, faction, vessel, town, standing));
        }
        return found.OrderBy(static s => s.Ready ? 0 : 1).ThenByDescending(static s => s.Faction.PlayerGoodwill).ToList();
    }

    /// <summary>How a seller stands, in words: ready, or the one thing it lacks.</summary>
    public static string StandingWords(VesselSeller seller)
    {
        NamedArgument who = seller.Faction.Name.Named("SELLER");
        switch (seller.Standing)
        {
            case SellerStanding.Ready:
                return "PhobosVesselSale_StandReady".Translate(seller.Town!.Label.Named("TOWN")).Resolve();
            case SellerStanding.Enemies:
                return "PhobosVesselSale_StandEnemies".Translate().Resolve();
            case SellerStanding.NotClose:
                return "PhobosVesselSale_StandNotClose".Translate(
                    VesselSaleRule.GoodwillLacking(false, seller.Faction.PlayerGoodwill, seller.Def.closeGoodwill).Named("GOODWILL")).Resolve();
            case SellerStanding.Building:
                double days = VesselSaleRule.DaysUntilRebuilt(seller.Vessel.endedAt, Find.TickManager.TicksGame, seller.Def.kind.BuildTicks, GenDate.TicksPerDay);
                return "PhobosVesselSale_StandBuilding".Translate(Math.Ceiling(days).ToString("0").Named("DAYS")).Resolve();
            default:
                return "PhobosVesselSale_StandNoWayOut".Translate(who).Resolve();
        }
    }

    /// <summary>Her maker's grade in words (SO2), as told before anything is paid.</summary>
    public static string GradeWords(float quietDecibels) => VesselSaleRule.Grade(quietDecibels) switch
    {
        VesselGrade.MuchQuieter => "PhobosVesselSale_GradeMuchQuieter".Translate().Resolve(),
        VesselGrade.Quieter => "PhobosVesselSale_GradeQuieter".Translate().Resolve(),
        VesselGrade.Louder => "PhobosVesselSale_GradeLouder".Translate().Resolve(),
        _ => "PhobosVesselSale_GradeAsMost".Translate().Resolve(),
    };

    /// <summary>How old a boat somebody keeps is, in days, and how far her systems are toward their next refit (0 to 1), by the sums her wear is set by.</summary>
    public static (double AgeDays, double Wear) Kept(PhobosVesselSaleDef def, int built)
    {
        double age = Math.Max(0, Find.TickManager.TicksGame - built) / (double)GenDate.TicksPerDay;
        float wearsOut = def.Vessel.GetCompProperties<CompProperties_PhobosHullYard>()?.keptWearsOutDays ?? 0f;
        return (age, HullUpkeepRule.KeptWear(age, HullUpkeep.KeptPatrolDays, wearsOut));
    }

    /// <summary>
    /// The treaty that would be broken furthest by buying her (SO22), or null where none limits launchers. With her tubes sealed at the yard she adds
    /// nothing, so <see cref="VesselTreaty.Over"/> is then what the buyer is over already.
    /// </summary>
    public static VesselTreaty? Treaty(PhobosVesselSaleDef def, bool sealTubes)
    {
        VesselTreaty? worst = null;
        int held = -1;
        foreach (PhobosTreaty pact in LauncherLimits.On(Faction.OfPlayer))
        {
            if (pact.with == null) continue;
            if (held < 0) held = LauncherLimits.Held(Faction.OfPlayer);
            int over = VesselSaleRule.OverLimit(held, def.Launchers, sealTubes, pact.limit);
            if (worst == null || over > worst.Value.Over) worst = new VesselTreaty(pact.with, pact.limit, held, over);
        }
        return worst;
    }

    // ---- Buying the one they have ----

    /// <summary>Why this seller's boat cannot be bought now, or null (SO1, SO5): the seller's standing, the buyer's research, then the silver.</summary>
    public static string? Refusal(VesselSeller seller, Map map)
    {
        if (!seller.Ready) return StandingWords(seller);
        if (seller.Def.research.FirstOrDefault(static r => r is { IsFinished: false }) is { } lacking)
            return "PhobosVesselSale_RefuseResearch".Translate(lacking.LabelCap.Named("RESEARCH")).Resolve();
        return TradeUtility.ColonyHasEnoughSilver(map, seller.Def.price) ? null
            : "PhobosVesselSale_RefuseSilver".Translate(seller.Def.price.ToString("N0").Named("SILVER")).Resolve();
    }

    /// <summary>
    /// Buys the boat a faction has (SO3): the whole price now, and she is the buyer's, lying at her seller's town until a caravan takes her over. Her seller's
    /// ledger shows her sold, and it builds another (SO23). False, having said why, when it no longer can.
    /// </summary>
    public static bool Buy(VesselSeller seller, Map map, bool sealTubes)
    {
        // Asked again: goodwill, a war or the silver may have changed while the window stood open.
        VesselSeller? stands = Sellers(seller.Def).FirstOrDefault(s => s.Faction == seller.Faction && s.Vessel == seller.Vessel);
        string? refused = stands == null ? "PhobosVesselSale_RefuseGone".Translate(seller.Faction.Name.Named("SELLER")).Resolve() : Refusal(stands, map);
        if (refused != null || GameComponent_PhobosVesselSales.Current is not { } sales || WorldComponent_PhobosFactionVessels.Current is not { } ledger)
        {
            Messages.Message(refused ?? "PhobosVesselSale_RefuseGone".Translate(seller.Faction.Name.Named("SELLER")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        int before = SilverAt(map);
        TradeUtility.LaunchSilver(map, stands!.Def.price);
        Agree(sales, ledger, stands, sealTubes, "theirs", before - SilverAt(map));
        return true;
    }

    /// <summary>The silver the trade beacons of a map reach.</summary>
    public static int SilverAt(Map map) => TradeUtility.AllLaunchableThingsForTrade(map).Where(static t => t.def == ThingDefOf.Silver).Sum(static t => t.stackCount);

    /// <summary>The sale itself, once paid for: the order, her seller's ledger, the letter and the note.</summary>
    static void Agree(GameComponent_PhobosVesselSales sales, WorldComponent_PhobosFactionVessels ledger, VesselSeller stands, bool sealTubes, string variant, int taken)
    {
        PhobosVesselSaleDef def = stands.Def;
        Settlement town = stands.Town!;
        var order = new VesselOrder
        {
            def = def, seller = stands.Faction, town = town.ID, townName = town.Label, price = def.price, paid = def.price, signed = Find.TickManager.TicksGame,
            quietDecibels = stands.Vessel.quietDecibels, built = stands.Vessel.built, sealTubes = sealTubes,
        };
        VehiclePawn? here = AtQuay(stands);
        sales.Add(order);
        ledger.End(stands.Vessel, FactionVesselState.Sold);
        if (here != null) HandOverAtQuay(order, here);
        else
            Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterBoughtLabel".Translate(Name(order)),
                "PhobosVesselSale_LetterBought".Translate(Name(order), Seller(order), Town(order), def.price.ToString("N0").Named("SILVER")) + VesselBring.Hint(def), LetterDefOf.PositiveEvent, town);
        if (Seen.Wants("submarines.boat-bought", null, variant))
            Seen.Note("submarines.boat-bought", null, $"{def.defName}: {stands.Faction.Name} at {town.Label}", variant, new List<KeyValuePair<string, double>>
            {
                new("price", order.price), new("taken", taken), new("sealed", sealTubes ? 1 : 0), new("sold", stands.Vessel.state == FactionVesselState.Sold ? 1 : 0),
                new("waiting", sales.Orders.Count),
            });
        Logger.Debug($"Bought {def.defName} from {stands.Faction.Name} at {town.Label} for {def.price}.");
    }

    /// <summary>Dev mode: the first boat kept at a town she can sail from is bought with nothing paid, whatever her keeper thinks of the colony. Null when none is.</summary>
    internal static VesselOrder? BuyForTrial()
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || WorldComponent_PhobosFactionVessels.Current is not { } ledger) return null;
        foreach (PhobosVesselSaleDef def in Defs)
        {
            VesselSeller? keeper = Sellers(def).FirstOrDefault(static s => s.Standing is not (SellerStanding.Building or SellerStanding.NoWayOut) && s.Town != null
                && SailsFrom(s.Town, s.Def.Vessel));
            if (keeper == null) continue;
            Agree(sales, ledger, keeper, sealTubes: false, "trial", taken: 0);
            return sales.Orders[sales.Orders.Count - 1];
        }
        return null;
    }

    internal static NamedArgument Name(VesselOrder order) => order.def.Vessel.label.Named("VEHICLE");
    internal static NamedArgument Seller(VesselOrder order) => order.seller.Name.Named("SELLER");
    internal static NamedArgument Town(VesselOrder order) => order.townName.Named("TOWN");

    // ---- Bought while her town's map is open (0.44.0; the owner's card so-sold-on-a-map: "Hand her over on that map at once") ----

    /// <summary>
    /// The seller's boat where it lies on its town's open map, or null: no map is open there, or no water on it took her and she is at sea that day. A faction
    /// keeps one of a kind, so the one of theirs on that map is the one in its ledger.
    /// </summary>
    public static VehiclePawn? AtQuay(VesselSeller seller)
    {
        if (seller.Town is not { HasMap: true } town) return null;
        foreach (Pawn pawn in town.Map.mapPawns.SpawnedPawnsInFaction(seller.Faction))
            if (pawn is VehiclePawn boat && boat.VehicleDef == seller.Def.Vessel) return boat;
        return null;
    }

    /// <summary>
    /// She becomes the buyer's where she lies, with nobody aboard. Her yard's grade and her wear are on her already: the berth gave her both as the map was
    /// made. The order stays, holding her, until she leaves that map.
    /// </summary>
    static void HandOverAtQuay(VesselOrder order, VehiclePawn boat)
    {
        boat.SetFaction(Faction.OfPlayer);
        order.atQuay = boat;
        int sealedNow = SealAsAgreed(order, boat);
        Handed(order, boat);
        Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterBoughtLabel".Translate(Name(order)),
            "PhobosVesselSale_LetterBoughtHere".Translate(Name(order), Seller(order), Town(order), order.price.ToString("N0").Named("SILVER"),
                ToOperate(order.def).Named("COUNT")), LetterDefOf.PositiveEvent, boat);
        if (Seen.Wants("submarines.boat-at-quay", boat, "handed-over"))
            Seen.Note("submarines.boat-at-quay", boat, $"{order.seller.Name} at {order.townName}", "handed-over", new List<KeyValuePair<string, double>>
            {
                new("ours", boat.Faction == Faction.OfPlayer ? 1 : 0), new("onMap", boat.Spawned && boat.Map.Parent?.ID == order.town ? 1 : 0),
                new("aboard", boat.AllPawnsAboard.Count), new("sealed", sealedNow), new("counted", KnownArms.Counted(boat)),
                new("inCommission", HullYards.Standing(boat) == HullStanding.InCommission ? 1 : 0),
            });
    }

    /// <summary>
    /// Looks after a boat handed over at the quay: once she has sailed, or is lost or taken there, the order ends; left behind as the map closed, she waits at
    /// the town for a caravan, as one bought from afar does. True while the order still holds her at the quay, or has ended.
    /// </summary>
    static bool AtQuayStill(GameComponent_PhobosVesselSales sales, VesselOrder order)
    {
        if (order.atQuay is not { } boat) return false;
        switch (VesselSaleRule.AtQuay(boat.Destroyed, boat.Faction == Faction.OfPlayer, boat.Spawned && boat.Map.Parent?.ID == order.town, boat.ParentHolder != null))
        {
            case QuayStanding.There:
                return true;
            case QuayStanding.Ended:
                sales.Remove(order);
                if (Seen.Wants("submarines.boat-at-quay", null, "sailed") && !boat.Destroyed) Seen.Note("submarines.boat-at-quay", null, order.def.defName, "sailed");
                return true;
        }
        order.atQuay = null;
        LetGo(boat);
        Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterLeftLabel".Translate(Name(order)),
            "PhobosVesselSale_LetterLeft".Translate(Name(order), Seller(order), Town(order)), LetterDefOf.NeutralEvent, TownOf(order.town, order.seller));
        if (Seen.Wants("submarines.boat-at-quay", null, "left-behind"))
            Seen.Note("submarines.boat-at-quay", null, order.def.defName + ": " + order.townName, "left-behind", new[] { new KeyValuePair<string, double>("waiting", sales.Orders.Contains(order) ? 1 : 0) });
        return false;
    }

    /// <summary>The hull the game took off a closed map is let go, unless somebody is still in her: whoever takes her over is handed her as her seller keeps her.</summary>
    internal static void LetGo(VehiclePawn boat)
    {
        KnownArms.Gone(boat);
        if (boat.AllPawnsAboard.Count == 0 && Find.WorldPawns.Contains(boat)) Find.WorldPawns.RemoveAndDiscardPawnViaGC(boat);
    }

    /// <summary>A town's map has closed: a boat of ours left at its quay waits there again from this moment, before the game lets the hull go.</summary>
    public static void MapClosed(Settlement town)
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 } sales) return;
        for (int i = sales.Orders.Count - 1; i >= 0; i--)
            if (sales.Orders[i].atQuay != null && sales.Orders[i].town == town.ID) AtQuayStill(sales, sales.Orders[i]);
    }

    /// <summary>Seals her tubes where that was agreed (SO22), and says how many are sealed now.</summary>
    static int SealAsAgreed(VesselOrder order, VehiclePawn boat)
    {
        int sealedNow = 0;
        if (order.sealTubes && boat.GetComp<CompPhobosLaunchTubes>() is { } tubes)
            for (int tube = 0; tube < tubes.Props.tubes; tube++)
                if (tubes.Seal.SealAsBuilt(tube)) sealedNow++;
        return sealedNow;
    }

    /// <summary>What follows from handing her over, whichever way it was done: a caravan at the town, the quay of its open map, or her seller's crew at the buyer's mooring.</summary>
    internal static void Handed(VesselOrder order, VehiclePawn boat) => MakersKnow(order, boat);

    /// <summary>How old her hull is, in days; 0 for a new one.</summary>
    internal static double AgeDays(VesselOrder order) =>
        order.built < 0 ? 0 : Math.Max(0, Find.TickManager.TicksGame - order.built) / (double)GenDate.TicksPerDay;

    /// <summary>Makes her as her seller kept her: her yard's grade on her, as worn as her age for one they had (SO3) and unworn for a new one, her tubes sealed if that was agreed.</summary>
    internal static (VehiclePawn Boat, int Sealed) Make(VesselOrder order, Faction faction)
    {
        VehiclePawn boat = VehicleSpawner.GenerateVehicle(order.def.Vessel, faction);
        HullRooms.Of(boat)?.SetYard(order.seller, order.quietDecibels);
        if (order.built >= 0) HullUpkeep.AsKept(boat, AgeDays(order));
        return (boat, SealAsAgreed(order, boat));
    }

    /// <summary>Her makers know that she exists, how many tubes of hers count, and that they are empty (SO17): told, since they built her.</summary>
    static void MakersKnow(VesselOrder order, VehiclePawn boat) =>
        KnownArms.Learn(order.seller, boat, VesselSaleDefOf.PhobosSubmarines_WayBuiltHer, told: true, KnownArms.Counted(boat), LoadsKnown.None);

    // ---- While she waits (SO14) ----

    /// <summary>Whether her seller holds her now: they and the buyer are enemies.</summary>
    public static bool Held(VesselOrder order) => order.seller.HostileTo(Faction.OfPlayer);

    /// <summary>Whether her seller keeps a boat it has held for its days (SO12): the setting, and a kind with such days.</summary>
    static bool Keeps(VesselOrder order) => SubmarinesMod.Settings.yardMayKeep && order.def.heldDays > 0;

    /// <summary>What a buyer at odds with her seller can still do, in a sentence: peace within its days, or peace whenever it comes.</summary>
    public static string HeldLimit(PhobosVesselSaleDef def, string seller, int daysLeft) =>
        (SubmarinesMod.Settings.yardMayKeep && def.heldDays > 0 ? "PhobosVesselOrder_HeldLimit" : "PhobosVesselOrder_HeldNoLimit").Translate(
            seller.Named("SELLER"), daysLeft.Named("DAYS")).Resolve();

    /// <summary>The same for one of ours, with the days that are left.</summary>
    internal static string HeldWords(VesselOrder order) => HeldLimit(order.def, order.seller.Name, HeldDaysLeft(order));

    static int HeldDaysLeft(VesselOrder order) =>
        VesselOrderRule.DaysLeft(order.heldSince == VesselOrder.HeldSinceUnknown ? -1 : order.heldSince, Find.TickManager.TicksGame, order.def.heldDays, GenDate.TicksPerDay);

    /// <summary>How a bought boat stands now, in a sentence, for the window and the town's own line.</summary>
    public static string Standing(VesselOrder order)
    {
        if (order.atQuay != null) return "PhobosVesselSale_WaitsAtQuay".Translate(Name(order), Seller(order), Town(order)).Resolve();
        if (VesselBring.UnderWay(order)) return VesselBring.Describe(order);
        if (VesselOrders.InWork(order)) return VesselOrders.Describe(order) + (Held(order) ? " " + HeldWords(order) : "");
        return Held(order)
            ? "PhobosVesselSale_WaitsHeld".Translate(Name(order), Seller(order), Town(order)).Resolve() + " " + HeldWords(order)
            : "PhobosVesselSale_Waits".Translate(Name(order), Seller(order), Town(order)).Resolve();
    }

    /// <summary>The largest town of her seller's that she could sail from, where she lies if her own falls; null where they have none.</summary>
    internal static Settlement? OtherTown(VesselOrder order) => Find.WorldObjects.Settlements.Where(t => t.Faction == order.seller && SailsFrom(t, order.def.Vessel))
        .OrderByDescending(static t => TownKinds.Of(t)?.People ?? 0).FirstOrDefault();

    /// <summary>
    /// Once an hour for each bought boat, waiting or still in work: her seller gone, she is lost; her town fallen, one that waits goes to another coast town of
    /// theirs or is lost with it, and one in work is begun again or paid back (<see cref="VesselOrders.YardLost"/>); the day they and the buyer become
    /// enemies, and the day that ends, are each said once, and held for her days she is theirs (SO12, with its setting); and one in work is worked on.
    /// </summary>
    internal static void Look(GameComponent_PhobosVesselSales sales, VesselOrder order)
    {
        // Handed over at the quay (0.44.0): she is the buyer's, so nobody holds her, moves her or loses her for them.
        if (AtQuayStill(sales, order)) return;
        // At sea with her seller's crew (0.45.0): what happens to the town or to the seller does not reach her there.
        if (VesselBring.Look(sales, order)) return;
        if (order.seller.defeated)
        {
            Lost(sales, order, "PhobosVesselSale_LetterLostSeller", "seller");
            return;
        }
        int now = Find.TickManager.TicksGame;
        bool inWork = VesselOrders.InWork(order);
        Settlement? town = TownOf(order.town, order.seller);
        if (town == null)
        {
            Settlement? other = OtherTown(order);
            if (inWork)
            {
                VesselOrders.YardLost(sales, order, other);
                if (other == null) return;
            }
            else if (other == null)
            {
                Lost(sales, order, "PhobosVesselSale_LetterLostTown", "town");
                return;
            }
            else
            {
                NamedArgument fell = order.townName.Named("FELL");
                order.town = other.ID;
                order.townName = other.Label;
                Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterMovedLabel".Translate(Name(order)),
                    "PhobosVesselSale_LetterMoved".Translate(Name(order), Seller(order), Town(order), fell), LetterDefOf.NeutralEvent, other);
                if (Seen.Wants("submarines.boat-waits", null, "moved")) Seen.Note("submarines.boat-waits", null, order.def.defName + ": " + other.Label, "moved");
            }
            town = other;
        }
        if (Held(order))
        {
            // A save of 0.42.0 knew only that she was held: her days count from this hour, and the letter was sent then.
            if (order.heldSince == VesselOrder.HeldSinceUnknown) order.heldSince = now;
            else if (order.heldSince < 0)
            {
                order.heldSince = now;
                Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterHeldLabel".Translate(Name(order)),
                    (inWork ? "PhobosVesselOrder_LetterHeldInWork" : "PhobosVesselSale_LetterHeld").Translate(Name(order), Seller(order), Town(order),
                        HeldWords(order).Named("LIMIT")), LetterDefOf.NegativeEvent, town);
                if (Seen.Wants("submarines.boat-waits", null, "held"))
                    Seen.Note("submarines.boat-waits", null, order.def.defName, "held", new[] { new KeyValuePair<string, double>("keeps", Keeps(order) ? 1 : 0) });
            }
            else if (Keeps(order) && VesselOrderRule.Over(order.heldSince, now, order.def.heldDays, GenDate.TicksPerDay))
                Lost(sales, order, "PhobosVesselOrder_LetterKept", "kept");
            return;
        }
        if (order.heldSince >= 0)
        {
            // The days she was held are no part of her seller's wait for a part due: that wait goes on from where it stood.
            if (order.payWaitSince >= 0 && order.heldSince != VesselOrder.HeldSinceUnknown)
                order.payWaitSince = Math.Min(now, order.payWaitSince + Math.Max(0, now - order.heldSince));
            order.heldSince = -1;
            Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterFreedLabel".Translate(Name(order)),
                (inWork ? "PhobosVesselOrder_LetterFreedInWork" : "PhobosVesselSale_LetterFreed").Translate(Name(order), Seller(order), Town(order)), LetterDefOf.PositiveEvent, town);
            if (Seen.Wants("submarines.boat-waits", null, "freed")) Seen.Note("submarines.boat-waits", null, order.def.defName, "freed");
        }
        // One finished and paid for since the last look (the last part in goods, or by hand) is no longer in work, and still owes the buyer the letter that she is ready.
        if (inWork || VesselOrders.ReadyUntold(order)) VesselOrders.Hour(sales, order);
    }

    internal static void Lost(GameComponent_PhobosVesselSales sales, VesselOrder order, string letter, string how)
    {
        sales.Remove(order);
        Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterLostLabel".Translate(Name(order)),
            letter.Translate(Name(order), Seller(order), Town(order), order.paid.ToString("N0").Named("SILVER")), LetterDefOf.NegativeEvent);
        if (Seen.Wants("submarines.boat-waits", null, "lost-" + how)) Seen.Note("submarines.boat-waits", null, order.def.defName, "lost-" + how);
    }

    // ---- Taking her over (SO15) ----

    /// <summary>Whether she lies at her seller's town for the buyer: paid for and finished, and neither on her way with their crew nor at an open quay.</summary>
    public static bool Waits(VesselOrder order) => order.atQuay == null && !VesselOrders.InWork(order) && !VesselBring.UnderWay(order);

    /// <summary>The boats of ours that lie at this town, paid for and finished.</summary>
    public static IEnumerable<VesselOrder> WaitingAt(Settlement town)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales) yield break;
        foreach (VesselOrder order in sales.Orders)
            if (order.town == town.ID && order.seller == town.Faction && Waits(order)) yield return order;
    }

    /// <summary>Whether a caravan lies at a town, stopped: where she can be taken over.</summary>
    public static bool LiesAt(Caravan caravan, Settlement town) =>
        caravan.IsPlayerControlled && caravan.Tile == town.Tile && !(caravan is VehicleCaravan convoy ? convoy.vehiclePather.Moving : caravan.pather.Moving);

    /// <summary>Why this caravan cannot take her over at all now, or null: her seller holds her, or nobody in it can sail her.</summary>
    public static string? TakeOverRefusal(VesselOrder order, Caravan caravan)
    {
        if (Held(order)) return "PhobosVesselSale_TakeHeld".Translate(Seller(order)).Resolve();
        return People(caravan).Any(p => Choosable(caravan, p) == null && CanSail(p)) ? null : "PhobosVesselSale_TakeNobody".Translate(ToOperate(order.def).Named("COUNT")).Resolve();
    }

    /// <summary>The people of a caravan, those riding in its vehicles too.</summary>
    public static IEnumerable<Pawn> People(Caravan caravan) =>
        (caravan is VehicleCaravan convoy ? convoy.AllPawnsAndVehiclePassengers : caravan.PawnsListForReading).Where(static p => p is not VehiclePawn && p.RaceProps.Humanlike);

    static bool CanSail(Pawn pawn) => pawn.IsFreeColonist && !pawn.Downed;

    /// <summary>
    /// Why one of the caravan's people cannot go aboard her, or null: not one of ours, unable to walk aboard, or at the helm of a vehicle, which goes on with
    /// the rest and must keep whoever drives it.
    /// </summary>
    public static string? Choosable(Caravan caravan, Pawn pawn)
    {
        if (!pawn.IsColonist) return "PhobosVesselSale_PersonNotOurs".Translate().Resolve();
        if (pawn.Downed) return "PhobosVesselSale_PersonDowned".Translate().Resolve();
        return pawn.GetVehicle() is { } seat && seat.PawnsByHandlingType[HandlingType.Movement].Contains(pawn)
            ? "PhobosVesselSale_PersonDrives".Translate(seat.LabelShort.Named("VEHICLE")).Resolve() : null;
    }

    /// <summary>How many it takes to sail her, and every place aboard, by her Def's roles.</summary>
    public static int ToOperate(PhobosVesselSaleDef def) =>
        def.Vessel.properties.roles.Where(static r => (r.HandlingTypes & HandlingType.Movement) != 0).Sum(static r => r.SlotsToOperate);

    public static int Seats(PhobosVesselSaleDef def) => def.Vessel.properties.roles.Sum(static r => r.Slots);

    /// <summary>Why these people cannot take her over, or null (<see cref="VesselSaleRule.Handover"/>).</summary>
    public static string? CrewRefusal(VesselOrder order, Caravan caravan, IReadOnlyCollection<Pawn> chosen)
    {
        int everything = (caravan is VehicleCaravan convoy ? convoy.AllPawnsAndVehiclePassengers : caravan.PawnsListForReading).Count;
        int inChargeLeft = People(caravan).Count(p => !chosen.Contains(p) && CanSail(p));
        int toOperate = ToOperate(order.def), seats = Seats(order.def);
        return VesselSaleRule.Handover(chosen.Count(CanSail), chosen.Count, toOperate, seats, inChargeLeft, everything - chosen.Count - inChargeLeft) switch
        {
            HandoverRefusal.TooFew => "PhobosVesselSale_CrewTooFew".Translate(toOperate.Named("COUNT")).Resolve(),
            HandoverRefusal.TooMany => "PhobosVesselSale_CrewTooMany".Translate(seats.Named("SEATS")).Resolve(),
            HandoverRefusal.NobodyLeftInCharge => "PhobosVesselSale_CrewNobodyLeft".Translate().Resolve(),
            _ => null,
        };
    }

    /// <summary>
    /// The chosen people take her over (SO15, SO16, SO17): she is made as her seller kept her, her tubes sealed if that was agreed, they go aboard with what they
    /// carry, and she lies at the town as a convoy of the buyer's. Everybody else goes on as the caravan they came in. Her seller knows that she exists, with
    /// her tubes counted and empty. False, having said why, when it cannot be done.
    /// </summary>
    public static bool TakeOver(VesselOrder order, Caravan caravan, List<Pawn> chosen)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || !sales.Orders.Contains(order) || !Waits(order)) return false;
        chosen = chosen.Where(p => Choosable(caravan, p) == null).ToList();
        if ((TakeOverRefusal(order, caravan) ?? CrewRefusal(order, caravan, chosen)) is { } refused)
        {
            Messages.Message(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        (VehiclePawn boat, int sealedNow) = Make(order, Faction.OfPlayer);
        // Each leaves the caravan, or the seat they rode in, and goes aboard; what they carry goes into her hold.
        foreach (Pawn pawn in chosen)
        {
            if (pawn.GetVehicle() is { } seat) seat.RemovePawn(pawn);
            else caravan.RemovePawn(pawn);
            pawn.inventory?.innerContainer.TryTransferAllToContainer(boat.inventory.innerContainer, false);
        }
        var boats = new List<VehiclePawn> { boat };
        var crew = chosen.ToList();
        RoleHelper.Distribute(in boats, crew);
        // Vehicle Framework seats who it can; anybody it could not goes on with the rest.
        int aboard = 0;
        foreach (Pawn pawn in chosen)
        {
            if (pawn.InVehicle()) aboard++;
            else caravan.AddPawn(pawn, true);
        }
        VehicleCaravan convoy = CaravanHelper.MakeVehicleCaravan(new Pawn[] { boat }, Faction.OfPlayer, caravan.Tile, addToWorldPawnsIfNotAlready: true);
        convoy.RecacheVehicles();
        if (caravan is VehicleCaravan old) old.RecacheVehicles();
        if (!caravan.Destroyed && caravan.PawnsListForReading.Count == 0) caravan.Destroy();
        sales.Remove(order);
        Handed(order, boat);
        Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterTakenLabel".Translate(Name(order)),
            "PhobosVesselSale_LetterTaken".Translate(Name(order), Seller(order), Town(order), aboard.Named("COUNT")), LetterDefOf.PositiveEvent, convoy);
        if (Seen.Wants("submarines.boat-taken-over", boat))
            Seen.Note("submarines.boat-taken-over", boat, $"{order.seller.Name} at {order.townName}", order.built < 0 ? "new" : "theirs", new List<KeyValuePair<string, double>>
            {
                new("aboard", aboard), new("convoy", boat.GetCaravan() == convoy ? 1 : 0), new("ours", boat.Faction == Faction.OfPlayer ? 1 : 0),
                new("counted", KnownArms.Counted(boat)), new("sealed", sealedNow), new("ageDays", AgeDays(order)),
                new("inCommission", HullYards.Standing(boat) == HullStanding.InCommission ? 1 : 0),
            });
        return true;
    }
}

/// <summary>The sales' dev actions.</summary>
public static class VesselSalesDebug
{
    /// <summary>Writes who keeps a vessel sold whole, how each stands as a seller, and every boat bought that waits.</summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: who keeps one, and what waits", allowedGameStates = AllowedGameStates.Playing)]
    static void List()
    {
        var text = new StringBuilder();
        foreach (PhobosVesselSaleDef def in VesselSales.Defs)
            foreach (VesselSeller seller in VesselSales.Sellers(def))
                text.AppendLine($"{def.defName}: {seller.Faction.Name}, {seller.Standing}, {seller.Vessel.state}, at {seller.Town?.Label ?? "no town"}, goodwill {seller.Faction.PlayerGoodwill}");
        foreach (VesselOrder order in GameComponent_PhobosVesselSales.Current?.Orders ?? (IReadOnlyList<VesselOrder>)Array.Empty<VesselOrder>())
            text.AppendLine($"Bought: {order.def.defName} from {order.seller.Name} at {order.townName}, paid {order.paid} of {order.price} ({order.goods} in goods), "
                + $"{VesselOrders.Standing(order)}{(VesselOrders.ToOrder(order) ? $", {order.worked / (double)GenDate.TicksPerDay:0.0} of {order.buildTicks / GenDate.TicksPerDay} days' work done" : "")}");
        Log.Message("[D'thorga Submarines] Submarine sales:\n" + (text.Length == 0 ? "Nobody keeps one, and none is bought." : text.ToString()));
    }

    /// <summary>Buys the first boat kept at a sea town with nothing paid, whoever keeps her: for trying the handover without the silver or the goodwill.</summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: buy the first one kept, unpaid", allowedGameStates = AllowedGameStates.Playing)]
    static void BuyUnpaid() =>
        Log.Message(VesselSales.BuyForTrial() is { } order ? $"[D'thorga Submarines] Bought from {order.seller.Name}: she lies at {order.townName}."
            : "[D'thorga Submarines] No faction keeps one at a town she could sail from.");
}
