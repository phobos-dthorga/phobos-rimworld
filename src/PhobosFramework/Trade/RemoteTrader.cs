using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// A trade wanted at a town with nobody beside the goods (Framework 0.400.0; docs/development/autonomous-vehicles.md, step 11, the owner's
/// cards of 1 Dec 2026): the town, the caravan whose goods are traded, the thing the player is told about, until when it waits, and where
/// bought goods go (<see cref="Stow"/>, else <see cref="Overflow"/>). Whoever posts it withdraws it as it leaves; whoever serves it (the
/// Radio Framework's duty list) says why nobody has traded yet. Not saved: the poster asks again after a load.
/// </summary>
public sealed class RemoteTradeAsk
{
    public RemoteTradeAsk(Settlement town, Caravan goods, Thing shown, int untilTick, Func<Thing, Thing?> stow, Action<Thing> overflow)
    {
        Town = town;
        Goods = goods;
        Shown = shown;
        UntilTick = untilTick;
        Stow = stow;
        Overflow = overflow;
        byShown.Set(shown, this);
    }

    /// <summary>The latest ask for each thing, kept two game days and emptied when a game starts or loads (Framework 0.400.2).</summary>
    static readonly Phobos.Framework.Persistence.TickCache<Thing, RemoteTradeAsk> byShown = new(2 * GenDate.TicksPerDay, 64);

    /// <summary>The open ask for this thing (a vehicle waiting at a town to trade), or null (Framework 0.400.2: the tank's bulk order reads it).</summary>
    public static RemoteTradeAsk? OpenFor(Thing shown) => byShown.TryGet(shown, out RemoteTradeAsk ask) && ask.Open ? ask : null;

    /// <summary>
    /// The colonist on the line for this trade now, set by whoever serves it (the Radio Framework's duty list), or null (Framework 0.400.2).
    /// Any other trade with the town while they hold the line (the tank's bulk order) uses them as its negotiator.
    /// </summary>
    public Pawn? OnTheLine { get; set; }

    /// <summary>Notes that something changed hands: the trade window's goods, or another way (the tank's bulk order).</summary>
    public void NoteTraded()
    {
        Traded = true;
        NoteUsed();
    }

    /// <summary>
    /// The player asked for this call themselves (Framework 0.404.0; docs/development/town-help-by-radio.md), so it is held at a town that has
    /// nothing to trade as well: its people may still help. An ask of a run's own is for its trade only.
    /// </summary>
    public bool ByHand { get; init; }

    /// <summary>How long the line is held after the last thing done over it; for ever unless the poster says.</summary>
    public int IdleTicks { get; init; } = int.MaxValue;

    int lastUsedTick = -1;

    /// <summary>Notes that something was done over the line, so it is held a while longer.</summary>
    public void NoteUsed() => lastUsedTick = Find.TickManager.TicksGame;

    /// <summary>Whether something was done over the line and nothing has been since, for longer than it is held.</summary>
    public bool Idle => lastUsedTick >= 0 && Find.TickManager.TicksGame - lastUsedTick >= IdleTicks;

    public Settlement Town { get; }

    /// <summary>The caravan whose goods are sold and which takes what is bought.</summary>
    public Caravan Goods { get; }

    /// <summary>What letters and messages name and point at (the vehicle).</summary>
    public Thing Shown { get; }

    /// <summary>The tick its wait ends; its poster may move it (Framework 0.404.0: the stop's wait changed while it stands there).</summary>
    public int UntilTick { get; set; }

    /// <summary>Puts as much of a bought thing in with the goods as fits; returns the rest, or null when all of it went in.</summary>
    public Func<Thing, Thing?> Stow { get; }

    /// <summary>Leaves a bought thing that did not fit (a depot on the town's tile).</summary>
    public Action<Thing> Overflow { get; }

    /// <summary>Whether anything changed hands.</summary>
    public bool Traded { get; private set; }

    /// <summary>How many bought things did not fit and were left.</summary>
    public int LeftOver { get; internal set; }

    /// <summary>Set by its poster as it leaves; the server drops it at its next look.</summary>
    public bool Withdrawn { get; set; }

    /// <summary>Why nobody is on the line for it now, in the player's words, as the server last found; null while someone is.</summary>
    public string? Why { get; set; }

    /// <summary>Whether someone may still be on the line for it: not withdrawn, in time, the town still there and not hostile, the goods beside it.</summary>
    public bool Open => !Withdrawn && Find.TickManager.TicksGame < UntilTick && TownOpen && Goods is { Spawned: true } && Goods.Tile == Town.Tile;

    /// <summary>Whether a trade may be made now: open, and someone at the town has something to trade (its own trader or a shop: Framework 0.690.0).</summary>
    public bool CanTrade => Open && AnySellerTrades;

    bool TownOpen => Town is { Spawned: true, Faction: { } faction } && !faction.HostileTo(Faction.OfPlayer) && (ByHand || AnySellerTrades);

    bool AnySellerTrades => Town.CanTradeNow || TownSellers.At(Town).Any(static seller => seller.CanTradeNow);

    /// <summary>
    /// The trader the game's own window opens on for this ask: with the seller chosen (the town's own trader, or one of its shops; Framework
    /// 0.690.0, the owner's card of 15 Dec 2026), else the town's own trader.
    /// </summary>
    public RemoteTrader Trader(Settlement_TraderTracker? seller = null) => new(this, seller ?? Town.trader);
}

/// <summary>
/// The go-between for a trade by radio (Framework 0.400.0): the seller's kind, stock, prices and currency (the town's own trader, or since
/// Framework 0.690.0 one of its shops), with the ask's caravan as the player's side, so the game's own trade window works with a negotiator who is not with the goods. The game's town trade starts from the
/// negotiator's own caravan (Settlement_TraderTracker); this never does, so Vehicle Framework's patches on that tracker are not reached.
/// People and animals are neither sold nor bought (the agent's rule: nobody beside the goods can look after them).
/// </summary>
public sealed class RemoteTrader : ITrader
{
    readonly RemoteTradeAsk ask;
    readonly Settlement_TraderTracker seller;

    public RemoteTrader(RemoteTradeAsk ask, Settlement_TraderTracker seller)
    {
        this.ask = ask;
        this.seller = seller;
    }

    public RemoteTradeAsk Ask => ask;

    /// <summary>Who sells: the town's own trader, or one of its shops.</summary>
    public Settlement_TraderTracker Seller => seller;

    Settlement Town => ask.Town;

    public TraderKindDef TraderKind => seller.TraderKind;

    public IEnumerable<Thing> Goods => seller.StockListForReading.Where(thing => thing is not Pawn);

    public int RandomPriceFactorSeed => TownSellers.PriceSeed(seller);

    public string TraderName => seller.TraderName;

    public bool CanTradeNow => ask.Open && seller.CanTradeNow;

    public float TradePriceImprovementOffsetForPlayer => seller.TradePriceImprovementOffsetForPlayer;

    public Faction Faction => Town.Faction;

    public TradeCurrency TradeCurrency => Town.TradeCurrency;

    public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn playerNegotiator) =>
        CaravanInventoryUtility.AllInventoryItems(ask.Goods).Where(thing => thing is not Pawn).ToList();

    /// <summary>The seller's own way in: for a thing (never a person here) it only adds it to the stock.</summary>
    public void GiveSoldThingToTrader(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        seller.GiveSoldThingToTrader(toGive, countToGive, playerNegotiator);
        ask.NoteTraded();
        ask.Goods.RecacheInventory();
    }

    /// <summary>Into the goods' caravan while it fits, else left where the ask says.</summary>
    public void GiveSoldThingToPlayer(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        Thing thing = toGive.SplitOff(countToGive);
        thing.PreTraded(TradeAction.PlayerBuys, playerNegotiator, Town);
        if (ask.Stow(thing) is { } rest)
        {
            ask.LeftOver += rest.stackCount;
            ask.Overflow(rest);
        }
        ask.NoteTraded();
        ask.Goods.RecacheInventory();
    }
}

/// <summary>
/// The game's trade offers a thing only where it lies ready to sell, unless the negotiator is a world pawn: for a trade by radio the goods
/// are in a caravan far from the negotiator, so each is ready. A postfix; any other trade is untouched.
/// </summary>
[HarmonyPatch(typeof(TradeDeal), "InSellablePosition")]
public static class Patch_TradeDeal_InSellablePosition_Remote
{
    public static void Postfix(ref bool __result)
    {
        if (!__result && TradeSession.trader is RemoteTrader) __result = true;
    }
}

/// <summary>
/// The trade window takes the negotiator's own caravan as the goods' (its mass, speed and food). For a trade by radio the negotiator's
/// caravan, if any, is not the goods', so the window shows none: a prefix that skips the original, recorded because it does: the original
/// would show the wrong caravan and mark it as trading. Bought goods that do not fit are left in a depot (the owner's card).
/// </summary>
[HarmonyPatch(typeof(Dialog_Trade), "SetupPlayerCaravanVariables")]
public static class Patch_DialogTrade_SetupPlayerCaravanVariables_Remote
{
    public static bool Prefix(ref bool ___playerIsCaravan)
    {
        if (TradeSession.trader is not RemoteTrader) return true;
        ___playerIsCaravan = false;
        return false;
    }
}
