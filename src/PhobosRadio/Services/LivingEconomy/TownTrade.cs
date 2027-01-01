using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A town that one of the colony's works out in the world could trade with now, with nobody of the colony's there.</summary>
/// <param name="CarriageEach">What it costs to carry a kilogram between the two, in silver.</param>
public sealed record TradingTown(Settlement Town, string Key, float Tiles, double CarriageEach);

/// <summary>
/// The public door for a work of the colony's out in the world that sells to towns and buys from them by itself (Radio 0.638.0; docs/development/world/world-industry.md, IN63, IN64 and IN66): what each town
/// near by still lacks or has to spare of a good this quadrum, at what price, and the silver in its shop. <b>Nothing is made from nothing</b>: a town pays from its shop's silver and no more, and every sale and
/// purchase goes into the colony's own trade book, so it moves prices as a caravan's does.
/// <para>A town's wants are its economy's, in silver of worth for each family of goods, once its own deals are taken off and what the colony has already brought or taken this quadrum.</para>
/// <para>Cost: nothing unless asked. Once a day of asking, one pass over the towns' sums (<see cref="HallMarket"/>); a question is a few lookups.</para>
/// </summary>
public static class TownTrade
{
    static HallMarket? market;
    static IndustryWorld? marketOf;
    static int marketDay = -1;

    /// <summary>Why no town trades with such a work, or null when they do.</summary>
    public static string? Refusal => !WorldIndustry.Enabled ? "PhobosTownTrade_Off".Translate().Resolve() : WorldIndustry.Book() == null ? "PhobosTownTrade_NotYet".Translate().Resolve() : null;

    /// <summary>How far such a work trades, in tiles: as far as towns do with each other.</summary>
    public static float Reach => (float)WorldIndustry.DealRules.partnerTiles;

    /// <summary>Every town within reach of a tile that is not hostile, has a market and is in the book, the nearest first.</summary>
    public static List<TradingTown> Near(PlanetTile tile)
    {
        var near = new List<TradingTown>();
        if (Refusal != null || !tile.Valid) return near;
        IndustryDealFigures deals = WorldIndustry.DealRules;
        (bool coast, bool road, bool river) = Ways(tile);
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Tile.Layer != tile.Layer || !LivingEconomy.Counts(town) || town.Faction.HostileTo(Faction.OfPlayer) || town.trader is not { CanTradeNow: true, TraderKind: not null }) continue;
            float tiles = WorldPlaces.TilesApart(tile, town.Tile);
            if (tiles > deals.partnerTiles) continue;
            (bool coastThere, bool roadThere, bool riverThere) = Ways(town.Tile);
            CarriageWay way = coast && coastThere ? CarriageWay.Harbour : river && riverThere ? CarriageWay.River : road && roadThere ? CarriageWay.Road : CarriageWay.Overland;
            near.Add(new TradingTown(town, LivingEconomy.KeyOf(town), tiles, CarriageRule.PerKilogram(tiles, way, deals.carriage)));
        }
        near.SortBy(static each => each.Tiles, static each => each.Key);
        return near;
    }

    static (bool Coast, bool Road, bool River) Ways(PlanetTile tile) => (Find.World.CoastDirectionAt(tile).IsValid, Find.WorldGrid[tile] is SurfaceTile { Roads.Count: > 0 }, Find.WorldGrid[tile] is SurfaceTile { Rivers.Count: > 0 });

    static HallMarket? Market()
    {
        if (WorldIndustry.Book() is not { } world) return market = null;
        int day = GenDate.DaysPassed;
        if (market != null && ReferenceEquals(marketOf, world) && marketDay == day) return market;
        (marketOf, marketDay) = (world, day);
        return market = new HallMarket(world, GoodsFamilies.WorthPerKg, WorldIndustry.DealRules);
    }

    /// <summary>What the colony took from a town, and brought it, of a family this quadrum, in silver of worth.</summary>
    static (double Took, double Gave) Done(string town, string family) => GameComponent_PhobosIndustry.Current?.trade.In(GameComponent_PhobosEconomy.QuadrumNow) is { } sums && sums.TryGetValue((town, family), out var had) ? had : default;

    static string? Family(ThingDef good) => GoodsPrices.FamilyIndex(good) is >= 0 and int index ? GoodsFamilies.Figures[index].Key : null;

    /// <summary>A town's price for a good beside what it is worth: 1 where the two are the same.</summary>
    public static double Price(TradingTown town, ThingDef good) => GoodsPrices.FamilyIndex(good) is >= 0 and int family ? GoodsPrices.Factor(town.Key, family) : 1.0;

    /// <summary>How much more of a good a town would buy this quadrum, in silver of worth: nothing where its traders do not take it.</summary>
    public static double Wants(TradingTown town, ThingDef good) => Family(good) is { } family && Market() is { } all && good.tradeability.PlayerCanSell() && town.Town.trader.TraderKind.WillTrade(good)
        ? Math.Max(0.0, all.Lack(town.Key, family) - Done(town.Key, family).Gave) : 0.0;

    /// <summary>How much more of a good a town would sell this quadrum, in silver of worth: nothing of what its people could not make, or its traders do not carry.</summary>
    public static double Spares(TradingTown town, ThingDef good) => Family(good) is { } family && Market() is { } all && good.tradeability.TraderCanSell() && good.techLevel <= town.Town.Faction.def.techLevel
        && town.Town.trader.TraderKind.WillTrade(good) ? Math.Max(0.0, all.Free(town.Key, family) - Done(town.Key, family).Took) : 0.0;

    static List<Thing>? Shop(Settlement town) => SellerGoods.Ask(town.trader, RadioMod.Logger, "Trade without a visit", static stock => stock);

    static IEnumerable<Thing> Silver(List<Thing> shop) => shop.Where(static thing => thing?.def == ThingDefOf.Silver);

    /// <summary>The silver in a town's shop now.</summary>
    public static int SilverOf(TradingTown town) => Shop(town.Town) is { } shop ? Stacks.Count(Silver(shop)) : 0;

    /// <summary>A town buys: the silver leaves its shop, and the trade goes in the book. Answers the silver it paid, which is never more than it had.</summary>
    /// <param name="worthEach">What one of them is worth.</param>
    /// <param name="silver">What it is asked to pay for them all.</param>
    public static int Sell(TradingTown town, ThingDef good, int count, double worthEach, int silver)
    {
        if (count <= 0 || silver <= 0 || Shop(town.Town) is not { } shop) return 0;
        int before = Stacks.Count(Silver(shop));
        Stacks.Spend(Silver(shop).ToList(), Math.Min(silver, before));
        int paid = Math.Max(0, before - Stacks.Count(Silver(shop)));
        if (paid > 0) Note(town.Town, good, count, worthEach, brought: true);
        return paid;
    }

    /// <summary>A town sells: the silver joins its shop's, and the trade goes in the book. False, and nothing done, where its shop cannot be read.</summary>
    public static bool Buy(TradingTown town, ThingDef good, int count, double worthEach, int silver)
    {
        if (count <= 0 || Shop(town.Town) == null) return false;
        ThingOwner held = town.Town.trader.GetDirectlyHeldThings();
        foreach (Thing pile in Stacks.Silver(silver)) held.TryAdd(pile, canMergeWithExistingStacks: true);
        Note(town.Town, good, count, worthEach, brought: false);
        return true;
    }

    /// <summary>In the colony's trade book, as a caravan's trade is (IN66); nobody of the colony's was there, so nothing is heard of how the town fares.</summary>
    static void Note(Settlement town, ThingDef good, int count, double worthEach, bool brought)
    {
        var goods = new[] { (good, count, (float)worthEach) };
        var none = Array.Empty<(ThingDef, int, float)>();
        ColonyTrade.Record(town, brought ? none : goods, brought ? goods : none);
        TownSavings.Traded(town, count * worthEach, away: true, seen: false);
    }

    // ---- The silver's way home (IN65) ----

    /// <summary>The colony's account that a work at a tile would pay into: the nearest that is open, or null.</summary>
    public static CreditUnionAccount? AccountNear(PlanetTile tile) => CreditUnion.Accounts.Where(static account => account.town is { Destroyed: false } && CreditUnion.Frozen(account) == null)
        .OrderBy(account => WorldPlaces.TilesApart(tile, account.town!.Tile)).ThenBy(static account => account.id).FirstOrDefault();
}
