using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>One line on the Market's board: a town's shares, or a faction's papers, as the colony knows them.</summary>
public sealed record MarketLine(string Key, string Name, string Faction, Color FactionColour, bool Papers)
{
    /// <summary>The price the colony has, or null with none; its change since the price before it, as a part; and how old it is, in words.</summary>
    public double? Price { get; init; }
    public double Change { get; init; }
    public string Heard { get; init; } = "";
    public bool Old { get; init; }
    /// <summary>What moved it last, in words, and its mark on the graph.</summary>
    public string Why { get; init; } = "";
    public EconomyCause Cause { get; init; }
    public int Held { get; init; }
    public bool Frozen { get; init; }
    /// <summary>Whether an account of the colony's sells it now.</summary>
    public bool Sold { get; init; }
    public float Away { get; init; }
    public PlanetTile Tile { get; init; } = PlanetTile.Invalid;
    public EconomyVerdict Verdict { get; init; }
}

/// <summary>One piece of news on the ticker tape.</summary>
public sealed record MarketTapeItem(string Key, string Text, int Way);

/// <summary>An account an order may go through, as the picker shows it.</summary>
public sealed record MarketSeller(int Id, string Name, int Free, string? Refused);

/// <summary>Everything the right half of the window says of the line picked.</summary>
public sealed record MarketSheet(MarketLine Line, IReadOnlyList<double> Prices, IReadOnlyList<EconomyCause> Causes)
{
    /// <summary>The price at this moment, where the colony knows it (the last point of the graph), and each past point's date.</summary>
    public double? Now { get; init; }
    public Func<int, string> When { get; init; } = static _ => "";
    /// <summary>What the colony paid for each share it holds, or 0; how many quadrums of the graph's end it has been frozen for, or 0.</summary>
    public double PaidEach { get; init; }
    public int FrozenFor { get; init; }
    public IReadOnlyList<KitTile> Tiles { get; init; } = Array.Empty<KitTile>();
    /// <summary>What has been heard and is not in the price yet (SX15).</summary>
    public IReadOnlyList<string> HeardFirst { get; init; } = Array.Empty<string>();
    public IReadOnlyList<MarketSeller> Sellers { get; init; } = Array.Empty<MarketSeller>();
    /// <summary>Where to go when no account sells it, or what its shares wait for while frozen; null where there is nothing to say.</summary>
    public string? Note { get; init; }
    /// <summary>What leaving at half the price would do, where the storyteller has allowed it.</summary>
    public (string Button, string? Refused)? Leave { get; init; }
}

/// <summary>An order on its way, as the window lists it.</summary>
public sealed record MarketOrderLine(int Id, string Text);

/// <summary>
/// What the Market window is drawn from, and where its clicks go (Radio 0.630.0): the game's own (<see cref="LiveMarketDesk"/>), or a scene's made-up one, so the window can be looked
/// at without a game (tools/Previews/MarketScenes.cs).
/// </summary>
public interface IMarketDesk
{
    /// <summary>Changes when anything drawn may have: the lists are asked for again only then.</summary>
    int Version { get; }
    /// <summary>Why there is nothing to show, in place of the board; null when there is.</summary>
    string? Closed { get; }
    string Date { get; }
    string Turns { get; }
    IReadOnlyList<MarketLine> Lines();
    IReadOnlyList<MarketTapeItem> Tape();
    MarketSheet? Sheet(string key);
    IReadOnlyList<MarketOrderLine> Orders();
    OrderSum Sum(string key, int seller, bool buy, int amount);
    string Place(string key, int seller, bool buy, int amount, float worst);
    void Cancel(int order);
    string Leave(string key);
    /// <summary>Whether the way to the map is shown; and the map of markets, or null where there is no planet to draw.</summary>
    bool HasMap { get; }
    MarketMap? Map { get; }
    /// <summary>The betting room and the colony's own page, or null where that setting is off.</summary>
    IBetDesk? Bets { get; }
    IColonyDesk? Colony { get; }
}

/// <summary>The desk over the running game. Presentation only: it words what <see cref="Market"/> and the living economy say, and hands every click to them.</summary>
public sealed class LiveMarketDesk : IMarketDesk
{
    MarketMap? map;

    readonly LiveBetDesk bets = new();
    readonly LiveColonyDesk colony = new();

    public IBetDesk? Bets => Betting.On ? bets : null;

    public IColonyDesk? Colony => ColonyShares.On ? colony : null;

    public int Version => Gen.HashCombineInt(Gen.HashCombineInt(Market.Store?.Version ?? 0, Gen.HashCombineInt(GameComponent_PhobosCreditUnion.Current?.Version ?? 0, GameComponent_PhobosBetting.Current?.Version ?? 0)),
        Gen.HashCombineInt(GameComponent_PhobosEconomy.Current?.Version ?? 0, Find.TickManager.TicksGame / GenDate.TicksPerHour));

    public string? Closed => !Market.On ? "PhobosMarket_Off".Translate().Resolve() : Market.Rows.Count == 0 ? "PhobosMarket_NonePriced".Translate().Resolve() : null;

    public string Date => GenDate.DateFullStringAt(Find.TickManager.TicksAbs, At);

    static Vector2 At => Find.AnyPlayerHomeMap is { } home ? Find.WorldGrid.LongLatOf(home.Tile) : Vector2.zero;

    public string Turns => "PhobosMarket_Turns".Translate(Market.TicksToTurn.ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();

    public bool HasMap => true;

    public MarketMap? Map => map ??= new MarketMap();

    public void Free() => map?.Free();

    public IReadOnlyList<MarketLine> Lines() => Market.Rows.Values.Select(Line).ToList();

    static MarketLine Line(MarketRow row)
    {
        int? behind = Market.Behind(row);
        IReadOnlyList<double> prices = row.Listing.prices;
        ShareHolding? holding = Market.HoldingOf(row.Key);
        double? price = Market.KnownPrice(row);
        double before = behind switch
        {
            null => 0,
            // Moved by news since the turn, or, with none, by the turn itself.
            0 => System.Math.Abs(row.Price - row.Listing.Last) >= 0.005 ? row.Listing.Last : prices.Count > 1 ? prices[prices.Count - 2] : row.Price,
            { } old => prices.Count > old + 1 ? prices[prices.Count - 2 - old] : price ?? 0,
        };
        MarketNews? news = behind == 0 ? Market.Store?.News.Where(each => each.Key == row.Key).Select(static each => (MarketNews?)each).LastOrDefault() : null;
        EconomyCause cause = news?.Cause ?? (behind is { } at && row.Listing.causes.Count > at ? (EconomyCause)row.Listing.causes[row.Listing.causes.Count - 1 - at] : EconomyCause.None);
        return new MarketLine(row.Key, row.Name, row.Holder.Name, row.Holder.Color, row.Papers)
        {
            Price = price,
            Change = price is { } now && before > 0 ? now / before - 1 : 0,
            Heard = behind switch
            {
                null => "PhobosMarket_NotHeard".Translate().Resolve(),
                0 => "PhobosMarket_HeardToday".Translate().Resolve(),
                { } old => "PhobosMarket_HeardOld".Translate(old.Named("COUNT")).Resolve(),
            },
            Old = behind != 0,
            Cause = cause,
            Why = behind == null ? "" : row.Papers ? "PhobosMarket_WhyPapers".Translate().Resolve() : LivingEconomy.CauseText(cause),
            Held = holding?.count ?? 0,
            Frozen = holding is { freeze: not ShareFreeze.None },
            Sold = row.Sellers.Any(static each => CreditUnion.Frozen(each) == null) && !row.Holder.HostileTo(Faction.OfPlayer),
            Away = row.Town is { } town ? Market.Away(town) : 0,
            Tile = row.Town?.Tile ?? PlanetTile.Invalid,
            Verdict = row.Town is { } place && behind != null ? LivingEconomy.Of(place)?.run.Verdict ?? EconomyVerdict.Normal : EconomyVerdict.Normal,
        };
    }

    public IReadOnlyList<MarketTapeItem> Tape()
    {
        var items = new List<MarketTapeItem>();
        if (Market.Store is not { } store) return items;
        // Public news first, the newest first; then the biggest moves among the prices the colony has; then every faction's papers.
        var said = new HashSet<string>();
        foreach (MarketNews news in store.News.AsEnumerable().Reverse())
            if (Market.Row(news.Key) is { } row && Market.Behind(row) is 0 && said.Add(row.Key)) items.Add(Item(Line(row)));
        foreach (MarketLine line in Lines().Where(static each => !each.Papers && each.Price != null && System.Math.Abs(each.Change) >= 0.005).OrderByDescending(static each => System.Math.Abs(each.Change)).Take(12))
            if (said.Add(line.Key)) items.Add(Item(line));
        foreach (MarketLine line in Lines().Where(static each => each.Papers).OrderBy(static each => each.Name)) items.Add(Item(line));
        return items;
    }

    static MarketTapeItem Item(MarketLine line) => new(line.Key, (line.Why.Length > 0 && !line.Papers && line.Cause != EconomyCause.None ? "PhobosMarket_TapeWhy" : "PhobosMarket_Tape")
        .Translate(line.Name.Named("NAME"), MarketWords.Price(line.Price).Named("PRICE"), MarketWords.Move(line.Change).Named("MOVE"), line.Why.Named("WHY")).Resolve(), MarketWords.Way(line.Change));

    public MarketSheet? Sheet(string key)
    {
        if (Market.Row(key) is not { } row) return null;
        MarketLine line = Line(row);
        int behind = Market.Behind(row) ?? row.Listing.prices.Count;
        List<double> prices = row.Listing.prices.Take(row.Listing.prices.Count - behind).ToList();
        ShareHolding? holding = Market.HoldingOf(key);
        var tiles = new List<KitTile>
        {
            new("PhobosMarket_TilePrice".Translate(), MarketWords.Price(line.Price), line.Old ? KitColours.Quiet : Color.white, "PhobosMarket_TilePriceTip".Translate(line.Heard.Named("HEARD")).Resolve()),
            new("PhobosMarket_TileYield".Translate(), line.Price is > 0 ? (row.Leftover / System.Math.Max(1e-6, row.Listing.shares) / line.Price.Value).ToString("0.0%") : "-", Color.white, "PhobosMarket_TileYieldTip".Translate().Resolve()),
            new("PhobosMarket_TileHeld".Translate(), holding == null ? "0" : holding.count.ToString(), holding == null ? KitColours.Quiet : Color.white, "PhobosMarket_TileHeldTip".Translate((row.Papers ? Market.F.mostPapers : Market.F.mostTown).Named("MOST")).Resolve()),
            new("PhobosMarket_TileWorth".Translate(), holding == null ? "-" : ShareRule.FromSelling(holding.count, line.Price ?? holding.lastPrice, Market.F).ToString(), Color.white, "PhobosMarket_TileWorthTip".Translate((holding?.paid ?? 0).Named("PAID")).Resolve()),
            new("PhobosMarket_TilePaidOut".Translate(), holding == null ? "-" : holding.payouts.ToString(), Color.white, "PhobosMarket_TilePaidOutTip".Translate((holding == null ? "0" : (holding.owed + holding.setAside).ToString("0.0")).Named("OWED")).Resolve()),
        };
        string? note = null;
        if (holding is { freeze: not ShareFreeze.None })
            note = (holding.freeze == ShareFreeze.Hostile ? "PhobosMarket_NoteHostile" : "PhobosMarket_NoteTaken").Translate(row.Holder.Name.Named("FACTION"), ((int)holding.setAside).Named("SILVER"),
                (Find.TickManager.TicksGame - holding.frozenAt).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
        else if (row.Sellers.Count == 0)
        {
            List<Settlement> would = Market.WouldSell(row);
            note = would.Count == 0 ? "PhobosMarket_NoteNobody".Translate(row.Name.Named("NAME")).Resolve()
                : "PhobosMarket_NoteJoin".Translate(row.Name.Named("NAME"), would.Select(static each => each.LabelCap).ToCommaListOr().Named("TOWNS")).Resolve();
        }
        (string, string?)? leave = null;
        if (holding is { fate: ShareFate.MayLeave })
        {
            (int silver, CreditUnionAccount? _, string? refused) = Market.ToLeave(holding);
            leave = ("PhobosMarket_LeaveButton".Translate(holding.count.Named("COUNT"), silver.Named("SILVER")).Resolve(), refused);
        }
        // Each past price was written as a quadrum turned: the newest one at the start of this quadrum, or of the last one heard of.
        int newest = Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum - (Market.Behind(row) ?? 0), count = prices.Count;
        return new MarketSheet(line, prices, row.Listing.causes.Take(count).Select(static each => (EconomyCause)each).ToList())
        {
            Now = Market.Behind(row) == 0 ? row.Price : null,
            When = index => GenDate.QuadrumDateStringAt((long)(newest - (count - 1 - index)) * GenDate.TicksPerQuadrum, 0f),
            PaidEach = holding is { count: > 0 } ? holding.paid / (double)holding.count : 0,
            FrozenFor = holding is { frozenAt: >= 0 } ? 1 + (Find.TickManager.TicksGame - holding.frozenAt) / GenDate.TicksPerQuadrum : 0,
            Tiles = tiles,
            HeardFirst = Market.NotInPrice(row),
            Sellers = row.Sellers.Select(static each => new MarketSeller(each.id, each.townName, LedgerRule.Free(each.balance, each.share), CreditUnion.Frozen(each))).ToList(),
            Note = note,
            Leave = leave,
        };
    }

    public IReadOnlyList<MarketOrderLine> Orders() => Market.Orders.Select(static order => new MarketOrderLine(order.id,
        ((order.buy ? order.there ? "PhobosMarket_LineBuyThere" : "PhobosMarket_LineBuy" : order.there ? "PhobosMarket_LineSellThere" : "PhobosMarket_LineSell")
            .Translate(order.count.Named("COUNT"), order.name.Named("NAME"))).Resolve())).ToList();

    static CreditUnionAccount? Seller(MarketRow row, int id) => row.Sellers.FirstOrDefault(each => each.id == id);

    public OrderSum Sum(string key, int seller, bool buy, int amount) =>
        Market.Row(key) is not { } row ? default : buy ? Market.ToBuy(row, Seller(row, seller), amount) : Market.ToSell(row, Seller(row, seller), amount);

    public string Place(string key, int seller, bool buy, int amount, float worst) => Market.Row(key) is { } row ? Market.Place(row, Seller(row, seller), buy, amount, worst) : "";

    public void Cancel(int order)
    {
        if (Market.Orders.FirstOrDefault(each => each.id == order) is { } found) Market.Cancel(found);
    }

    public string Leave(string key) => Market.HoldingOf(key) is { } holding ? Market.Leave(holding) : "";
}

/// <summary>How the Market writes a price, a move and a cause's mark: the same on the board, the tape, the map and the graph.</summary>
public static class MarketWords
{
    public static string Price(double? price) => price is { } known ? known.ToString("0.0") : "-";

    /// <summary>1 up, -1 down, 0 as before (within half a part in a hundred).</summary>
    public static int Way(double change) => change >= 0.005 ? 1 : change <= -0.005 ? -1 : 0;

    public static string Move(double change) => Way(change) switch
    {
        1 => "\u25B2" + (change * 100).ToString("0") + "%",
        -1 => "\u25BC" + (-change * 100).ToString("0") + "%",
        _ => "=",
    };

    public static readonly Color Up = new(0.52f, 0.88f, 0.47f), Down = new(0.98f, 0.47f, 0.36f), Steady = new(0.97f, 0.83f, 0.52f);

    public static Color ColourOf(double change) => Way(change) switch { 1 => Up, -1 => Down, _ => Steady };

    /// <summary>The letter a cause has on the graph; none where nothing in particular moved it.</summary>
    public static string Mark(EconomyCause cause) => cause switch
    {
        EconomyCause.None => "",
        EconomyCause.PoorHarvest or EconomyCause.GoodHarvest => "PhobosMarket_MarkHarvest".Translate().Resolve(),
        EconomyCause.Frost => "PhobosMarket_MarkFrost".Translate().Resolve(),
        EconomyCause.TradeUp or EconomyCause.TradeDown or EconomyCause.Spill or EconomyCause.GoodsShort or EconomyCause.GoodsPlenty => "PhobosMarket_MarkTrade".Translate().Resolve(),
        EconomyCause.Stormbound or EconomyCause.FedBySea => "PhobosMarket_MarkSea".Translate().Resolve(),
        EconomyCause.Supplied => "PhobosMarket_MarkHelp".Translate().Resolve(),
        _ => "PhobosMarket_MarkWar".Translate().Resolve(),
    };
}
