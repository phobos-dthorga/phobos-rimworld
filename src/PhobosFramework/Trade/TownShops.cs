using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// A shop some towns keep beside their own trader (Framework 0.689.0; docs/development/trade-stock.md, slice 5, the owner's cards of
/// 15 Dec 2026: "Second shop, built now", "1 town in 3"). The game gives each town one trader kind, picked from its ID; adding a kind to a
/// faction's list would turn a share of its towns into that kind instead. A shop of this Def stands beside the town's own trader, so
/// every town keeps what it had. Other modders add one with a Def: which factions' towns, which trader kind, one town in how many.
/// </summary>
public sealed class PhobosTownShopDef : Def
{
    /// <summary>What the shop stocks and buys: a trader kind that is in no faction's lists and never orbital.</summary>
    public TraderKindDef? traderKind;
    /// <summary>The factions whose towns may keep one, by name.</summary>
    public List<FactionDef> factions = new();
    /// <summary>
    /// And any faction like the ones that send these caravan kinds, at <see cref="minTechLevel"/> or above (Framework 0.736.0, the owner's card of
    /// 16 Dec 2026, "Industrial outlanders"): another mod's outlanders are found without being named. See <see cref="FactionChoice"/>.
    /// </summary>
    public List<TraderKindDef> factionsLike = new();
    /// <summary>The least tech level a faction found by <see cref="factionsLike"/> has [A].</summary>
    public TechLevel minTechLevel = TechLevel.Industrial;

    /// <summary>
    /// The family of goods a hall of the town's must make for it to keep this shop (Framework 0.936.0; a shipyard's, YD25 of
    /// docs/development/strategic-submarine-yard.md), whatever its faction unless <see cref="factions"/> says so. None: a hall is not asked for. Where no
    /// mod keeps halls (D'thorga Industry does), no town has one. The family's Def name: goods families are the Framework's world part's since
    /// Framework 0.957.0, and shops stay in the core, where every mod's goods are sold, so this names one without holding it.
    /// </summary>
    [NoTranslate] public string? hallMaking;
    /// <summary>What the shop sells by the size of that hall, small to large; <see cref="traderKind"/> for a size this has none for.</summary>
    public List<TraderKindDef> traderKindsByHall = new();

    FactionChoice? choice;

    FactionChoice Choice => choice ??= new FactionChoice { factions = factions, like = factionsLike, minTechLevel = minTechLevel };
    /// <summary>One town in so many keeps it [A], picked by <see cref="TownShopRule"/>; 1 for every town.</summary>
    public int oneTownIn = 3;

    /// <summary>Whether this town keeps the shop now: a faction of its list, not the player's, and picked by the rule.</summary>
    public bool KeptAt(Settlement town) =>
        traderKind != null && town.Faction is { IsPlayer: false } faction && (AnyFaction || Choice.Takes(faction.def)) && TownShopRule.Keeps(town.ID, defName, oneTownIn)
        && (hallMaking == null || HallAt(town) != null);

    bool AnyFaction => hallMaking != null && factions.Count == 0 && factionsLike.Count == 0;

    /// <summary>The size of the town's hall this shop sells for, or null where it has none or the shop asks for none.</summary>
    public HallSize? HallAt(Settlement town) => hallMaking == null ? null : IndustryHalls.Making(town.ID, hallMaking);

    /// <summary>What the shop stocks and buys at a hall of this size.</summary>
    public TraderKindDef? KindAt(HallSize? hall) => hall is { } size && (int)size < traderKindsByHall.Count ? traderKindsByHall[(int)size] : traderKind;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (traderKind == null) yield return "has no traderKind";
        foreach (TraderKindDef kind in traderKindsByHall.Prepend(traderKind!))
            if (kind is { orbital: true }) yield return $"trader kind {kind.defName} is orbital: a town's shop needs a trader kind of the ground";
        if (factions.Count == 0 && factionsLike.Count == 0 && hallMaking == null) yield return "names no factions, and asks for no hall";
        if (traderKindsByHall.Count > 0 && hallMaking == null) yield return "traderKindsByHall needs hallMaking";
        if (oneTownIn < 1) yield return "oneTownIn is below 1";
    }
}

/// <summary>
/// One town's shop: the game's own town trader, with the shop's kind (Framework 0.689.0). Everything else is the game's: the stock it
/// makes and keeps 30 days, what it buys, how a caravan's goods change hands (with any other mod's patches on that), and how it is saved.
/// The kind it answers is set by <see cref="Patch_SettlementTraderTracker_TraderKind_TownShop"/>, as the game reads it from the town.
/// </summary>
public sealed class TownShop : Settlement_TraderTracker
{
    public PhobosTownShopDef? def;
    // The size of the hall it sells for. Not saved: read again each time the town's shops are asked for, which every sale and order begins with.
    HallSize? hall;

    /// <summary>For loading: the town is passed in, the shop's Def read back.</summary>
    public TownShop(Settlement settlement) : base(settlement) { }

    public TownShop(Settlement settlement, PhobosTownShopDef def) : base(settlement) => this.def = def;

    /// <summary>What it stocks and buys now. A hall that grew is told in the next stock; what is on its shelves stays.</summary>
    public TraderKindDef? Kind => def?.KindAt(hall);

    /// <summary>Reads its hall's size again, for <see cref="TownShops.At"/>.</summary>
    internal void Look() => hall = def?.HallAt(settlement);

    /// <summary>The town's price seed, mixed with the shop's own, so the shop's prices are not the town trader's.</summary>
    public int PriceSeed => Gen.HashCombineInt(RandomPriceFactorSeed, (int)TownShopRule.StableHash(def?.defName ?? ""));

    public override string TraderName =>
        "PhobosTownShop_TraderName".Translate((def?.LabelCap ?? "").Named("SHOP"), settlement.LabelCap.Named("TOWN"));

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref def, "PhobosTownShopDef");
    }
}

/// <summary>
/// The game reads a town trader's kind from its town's faction, a property with no way to change it: a postfix gives a shop of ours its
/// own kind, so the game's stock, prices and trade work for it unchanged. Every other town trader is untouched. <b>Cost:</b> one type test.
/// </summary>
[HarmonyPatch(typeof(Settlement_TraderTracker), nameof(Settlement_TraderTracker.TraderKind), MethodType.Getter)]
public static class Patch_SettlementTraderTracker_TraderKind_TownShop
{
    public static void Postfix(Settlement_TraderTracker __instance, ref TraderKindDef __result)
    {
        if (__instance is TownShop shop) __result = shop.Kind!;
    }
}

/// <summary>
/// The go-between the game's trade window opens on for a shop (Framework 0.689.0): the town's faction and price seed, the shop's kind,
/// stock and name. Built as the game's town is a trader, by passing each question to its tracker. Since Framework 0.936.0 it sells at its town's
/// prices, where a mod keeps any, as the town's own trader does.
/// </summary>
public sealed class TownShopTrader : ITownPricedTrader
{
    readonly TownShop shop;

    public TownShopTrader(TownShop shop) => this.shop = shop;

    public TownShop Shop => shop;

    public Settlement? PricesOf => shop.settlement;

    public TraderKindDef TraderKind => shop.TraderKind;

    public IEnumerable<Thing> Goods => shop.StockListForReading;

    public int RandomPriceFactorSeed => shop.PriceSeed;

    public string TraderName => shop.TraderName;

    public bool CanTradeNow => shop.CanTradeNow && !shop.settlement.Destroyed;

    public float TradePriceImprovementOffsetForPlayer => shop.TradePriceImprovementOffsetForPlayer;

    public Faction Faction => shop.settlement.Faction;

    public TradeCurrency TradeCurrency => TraderKind.tradeCurrency;

    public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn playerNegotiator) => shop.ColonyThingsWillingToBuy(playerNegotiator);

    public void GiveSoldThingToTrader(Thing toGive, int countToGive, Pawn playerNegotiator) => shop.GiveSoldThingToTrader(toGive, countToGive, playerNegotiator);

    public void GiveSoldThingToPlayer(Thing toGive, int countToGive, Pawn playerNegotiator) => shop.GiveSoldThingToPlayer(toGive, countToGive, playerNegotiator);
}

public class WorldObjectCompProperties_PhobosTownShops : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosTownShops() => compClass = typeof(WorldObjectComp_PhobosTownShops);
}

/// <summary>
/// A town's shops of ours (Framework 0.689.0), saved with the town, so they go when it goes. Holds only shops a caravan has been offered;
/// a town with none holds nothing. Presentation only: every change goes through <see cref="TownShops"/>.
/// </summary>
[StaticConstructorOnStartup]
public class WorldObjectComp_PhobosTownShops : WorldObjectComp
{
    /// <summary>The game's own trade button, which exists in every install.</summary>
    static readonly Texture2D TradeIcon = ContentFinder<Texture2D>.Get("UI/Commands/Trade");

    internal List<TownShop>? shops;

    public Settlement? Town => parent as Settlement;

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (Town is not { } town || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) yield break;
        foreach (TownShop shop in TownShops.At(town))
        {
            TraderKindDef kind = shop.TraderKind;
            Pawn? negotiator = BestCaravanPawnUtility.FindBestNegotiator(caravan, town.Faction, kind);
            var trade = new Command_Action
            {
                defaultLabel = "PhobosTownShop_Trade".Translate(shop.def!.label.Named("SHOP")),
                defaultDesc = shop.def!.hallMaking == null
                    ? "PhobosTownShop_TradeDesc".Translate(shop.def.label.Named("SHOP"), town.LabelCap.Named("TOWN"))
                    : "PhobosTownShop_TradeHallDesc".Translate(shop.def.label.Named("SHOP"), town.LabelCap.Named("TOWN")),
                icon = TradeIcon,
                action = () => TownShops.Open(shop, negotiator!),
            };
            if (TownShops.Refusal(shop, caravan, negotiator) is { } why) trade.Disable(why);
            yield return trade;
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref shops, "PhobosTownShops", LookMode.Deep, parent);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) TownShops.DropUnknown(this);
    }
}

/// <summary>
/// The towns' shops (Framework 0.689.0): which a town keeps now, opening one's trade window, and why one cannot be traded with.
/// <para><b>Cost:</b> nothing until a caravan stands at a town; then, while it is selected, a look over the shop Defs (one today) each
/// frame its buttons are drawn. A shop's stock is made when its window first opens, as the game makes a town's.</para>
/// </summary>
public static class TownShops
{
    static List<PhobosTownShopDef>? defs;

    static List<PhobosTownShopDef> Defs => defs ??= DefDatabase<PhobosTownShopDef>.AllDefsListForReading.Where(static def => def.traderKind != null).ToList();

    /// <summary>Every kind of shop a town may keep.</summary>
    public static IReadOnlyList<PhobosTownShopDef> ShopDefs => Defs;

    /// <summary>The shops this town keeps now, made on first asking; a shop the town no longer keeps (its faction changed) is closed.</summary>
    public static IReadOnlyList<TownShop> At(Settlement town)
    {
        if (town.GetComponent<WorldObjectComp_PhobosTownShops>() is not { } comp) return [];
        List<TownShop>? shops = comp.shops;
        if (shops != null)
            for (int i = shops.Count - 1; i >= 0; i--)
                if (shops[i].def is not { } def || !def.KeptAt(town)) Close(shops, i);
        foreach (PhobosTownShopDef def in Defs)
        {
            if (!def.KeptAt(town) || (shops != null && shops.Any(shop => shop.def == def))) continue;
            (comp.shops ??= new List<TownShop>()).Add(new TownShop(town, def));
            shops = comp.shops;
        }
        if (shops != null)
            foreach (TownShop shop in shops)
            {
                shop.Look();
                shop.TraderTrackerTick(); // the game's own expiry of old stock, run when looked at instead of each tick
            }
        return (IReadOnlyList<TownShop>?)shops ?? [];
    }

    /// <summary>Why this caravan cannot trade with the shop now, in the player's words; null when it can. The same reasons as the town's own button.</summary>
    public static string? Refusal(TownShop shop, Caravan caravan, Pawn? negotiator)
    {
        TraderKindDef kind = shop.TraderKind;
        if (negotiator == null)
        {
            if (kind.permitRequiredForTrading != null && !caravan.PawnsListForReading.Any(pawn => pawn.royalty != null && pawn.royalty.HasPermit(kind.permitRequiredForTrading, shop.settlement.Faction)))
                return "CommandTradeFailNeedPermit".Translate(kind.permitRequiredForTrading.LabelCap);
            return "CommandTradeFailNoNegotiator".Translate();
        }
        if (negotiator.skills?.GetSkill(SkillDefOf.Social).TotallyDisabled == true) return "CommandTradeFailSocialDisabled".Translate();
        if (!shop.CanTradeNow) return "PhobosTownShop_SoldOut".Translate(shop.def!.label.Named("SHOP"));
        return null;
    }

    /// <summary>Opens the game's trade window on the shop.</summary>
    public static void Open(TownShop shop, Pawn negotiator)
    {
        if (Refusal(shop, negotiator.GetCaravan(), negotiator) != null) return;
        Find.WindowStack.Add(new Dialog_Trade(negotiator, new TownShopTrader(shop)));
        if (Seen.Wants("framework.town-shop", negotiator, shop.def!.defName))
            Seen.Note("framework.town-shop", negotiator, shop.settlement.LabelCap, shop.def!.defName, shop.def.HallAt(shop.settlement) is { } hall ? new[]
            {
                new KeyValuePair<string, double>("hallSize", (int)hall + 1), new KeyValuePair<string, double>("goods", shop.StockListForReading.Count),
            } : null);
    }

    /// <summary>After a load: a shop whose Def is gone (a mod removed) is closed, its stock with it.</summary>
    internal static void DropUnknown(WorldObjectComp_PhobosTownShops comp)
    {
        if (comp.shops == null) return;
        for (int i = comp.shops.Count - 1; i >= 0; i--)
            if (comp.shops[i] == null || comp.shops[i].def?.traderKind == null) Close(comp.shops, i);
        if (comp.shops.Count == 0) comp.shops = null;
    }

    static void Close(List<TownShop> shops, int index)
    {
        shops[index]?.TryDestroyStock();
        shops.RemoveAt(index);
    }
}

/// <summary>
/// Everyone who sells at a town (Framework 0.690.0; docs/development/trade-stock.md, "Radio trade and trucks at a town's shop", the owner's
/// card of 15 Dec 2026): its own trader first, then its shops. A seller is the game's own town trader either way, so whatever trades with a
/// town at a distance (by radio, an order of goods, a truck) takes one seller and works the same for both. A shop is named by its Def,
/// which is what a saved order keeps; null names the town's own trader.
/// </summary>
public static class TownSellers
{
    /// <summary>The town's own trader, then each shop it keeps now.</summary>
    public static List<Settlement_TraderTracker> At(Settlement town)
    {
        var sellers = new List<Settlement_TraderTracker>();
        if (town.trader != null) sellers.Add(town.trader);
        sellers.AddRange(TownShops.At(town));
        return sellers;
    }

    /// <summary>The seller a shop's Def names at this town, or the town's own trader for null; null where the town no longer keeps that shop.</summary>
    public static Settlement_TraderTracker? Of(Settlement town, PhobosTownShopDef? shop) =>
        shop == null ? town.trader : TownShops.At(town).FirstOrDefault(each => each.def == shop);

    /// <summary>The shop's Def, or null for the town's own trader.</summary>
    public static PhobosTownShopDef? ShopOf(Settlement_TraderTracker? seller) => (seller as TownShop)?.def;

    /// <summary>The seller as the player reads it in a choice, after "the": the shop's name, or "town's trader".</summary>
    public static string Name(Settlement_TraderTracker seller) =>
        seller is TownShop { def: { } def } ? def.label : "PhobosTownShop_TownTrader".Translate().Resolve();

    /// <summary>The seller's price seed: a shop's own, else the town's, as the game's trade window would use.</summary>
    public static int PriceSeed(Settlement_TraderTracker seller) => seller is TownShop shop ? shop.PriceSeed : seller.RandomPriceFactorSeed;
}
