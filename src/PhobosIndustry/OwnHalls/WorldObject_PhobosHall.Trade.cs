using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>
/// A hall that buys what it lacks and sells what it makes by itself (D'thorga Industry 0.28.0; world industry IN63 to IN66), through <see cref="TownTrade"/>: from towns with some to spare, to towns that lack
/// some, at their prices and with the carriage paid. Both are the player's to switch on, and off to begin with. Cost: once a day, a look at the towns within reach.
/// </summary>
public partial class WorldObject_PhobosHall
{
    bool sells, buys;
    // What silver stays there; below 0, all of it.
    int keepSilver = -1;

    int wanted; // not saved: asked again once a day
    int wantedAt = -1;
    RecipeDef? wantedFor;

    /// <summary>Sells what it makes, over what it should keep there.</summary>
    public bool Sells => sells;
    /// <summary>Buys what it lacks.</summary>
    public bool Buys => buys;
    public int KeepSilver => keepSilver;

    /// <summary>A town as the rules see it, for a good it lacks or has to spare.</summary>
    static HallTown AsTown(TradingTown town, ThingDef good, double worth, double silver) => new(town.Key, TownTrade.Price(town, good), town.CarriageEach, worth, silver);

    /// <summary>What one piece of its good is made from, in silver, by the cheapest it could be: it is never sold for less.</summary>
    /// <remarks>A works whose feed is worth more than what it is for, by-products and all, would never sell: it goes by the least a hall takes instead (<see cref="OwnHallFigures.leastSale"/>).</remarks>
    static double MadeFrom(HallWork work)
    {
        double from = (HallStoreRule.Cheapest(work.Ingredients)?.Worth ?? 0.0) / Math.Max(1, work.Count);
        return work.Design != null && from >= HallGoods.Worth(work.Makes) ? 0.0 : from;
    }

    List<HallDeal> Buyers(HallWork work, List<TradingTown> near, ThingDef? stuff, int pieces) => Buyers(work.Makes, stuff, pieces, MadeFrom(work), near, F);

    /// <summary>Who would buy so many of a good now, the best paid first.</summary>
    /// <param name="madeFrom">What one is made from, in silver: it is never sold for less.</param>
    internal static List<HallDeal> Buyers(ThingDef good, ThingDef? stuff, int pieces, double madeFrom, List<TradingTown> near, OwnHallFigures f) => OwnHallRule.Sell(pieces, HallGoods.Worth(good, stuff), HallGoods.Mass(good, stuff), madeFrom,
        near.Select(town => (town, Wants: TownTrade.Wants(town, good))).Where(static one => one.Wants > 0.0).Select(one => AsTown(one.town, good, one.Wants, TownTrade.SilverOf(one.town))), f);

    /// <summary>How many of a good towns within reach would take now, all told, at a price worth having.</summary>
    internal int WouldSell(HallWork work, List<TradingTown>? near = null)
    {
        ThingDef? stuff = HallStoreRule.Cheapest(work.Ingredients) is { } batch ? work.StuffOf(work.Makes, batch) : null;
        return Buyers(work, near ?? TownTrade.Near(Tile), stuff, int.MaxValue / 4).Sum(static deal => deal.Pieces);
    }

    /// <summary>How many more of its good towns would take, as asked today.</summary>
    public int TownsWant
    {
        get
        {
            if (Work is not { } work) return 0;
            int now = Find.TickManager.TicksGame;
            if (wantedFor == recipe && wantedAt >= 0 && now - wantedAt < GenDate.TicksPerDay) return wanted;
            (wantedFor, wantedAt) = (recipe, now);
            return wanted = WouldSell(work);
        }
    }

    void AskTowns() => wantedAt = -1;

    // ---- Orders ----

    public void Sell(bool on)
    {
        sells = on;
        AskTowns();
        if (Speaks) Learn();
    }

    public void Buy(bool on)
    {
        buys = on;
        if (Speaks) Learn();
    }

    public void KeepSilverUpTo(int silver) => keepSilver = Math.Max(-1, silver);

    // ---- The day's trade ----

    /// <summary>Goods for the days to come are bought before the day's work, where somebody is there to work them.</summary>
    void BuyGoods()
    {
        if (!buys || Work is not { } work || Stop is not (HallStop.None or HallStop.Inputs or HallStop.Parts)) return;
        HallHands hands = Hands(work, Places);
        HallBatch? usual = HallStoreRule.Cheapest(work.Ingredients);
        List<TradingTown> near = TownTrade.Near(Tile);
        if (near.Count == 0) return;
        double purse = People.Purse - People.Hired * (double)F.payPerDay * Hall.buyDays;
        // What wore out in a works comes first: with no parts it stands still, whatever else lies there.
        if (Design is { Components: > 0 } works && IsPart(ThingDefOf.ComponentIndustrial) && ScaleUpRule.Wants(wearDue) > store.Count(ThingDefOf.ComponentIndustrial))
            BuyOne(new HallLack(new HallNeed(ThingDefOf.ComponentIndustrial.defName, 1, HallGoods.Worth(ThingDefOf.ComponentIndustrial), ThingDefOf.ComponentIndustrial.BaseMass), works.Components));
        int batches = usual == null ? 0 : (int)Math.Min(Wanted(work), Math.Ceiling(DayWorth(hands, work) * Hall.buyDays / work.WorkOn(usual)));
        if (batches <= 0 || purse <= 0.0) return;
        List<HallTown> Sellers(HallNeed need)
        {
            ThingDef good = DefDatabase<ThingDef>.GetNamed(need.Good);
            return near.Select(town => AsTown(town, good, TownTrade.Spares(town, good), double.PositiveInfinity)).ToList();
        }
        List<HallLack> lacks = HallTradeRule.Lacking(work.Ingredients, store.Count, batches, need => OwnHallRule.Buy(1, need.WorthEach, need.KilogramsEach, double.PositiveInfinity, Sellers(need), F) is { Count: > 0 } found ? found[0].Silver + found[0].Carriage : null, purse);
        foreach (HallLack lack in lacks) BuyOne(lack);

        void BuyOne(HallLack lack)
        {
            ThingDef good = DefDatabase<ThingDef>.GetNamed(lack.Need.Good);
            foreach (HallDeal deal in OwnHallRule.Buy(Math.Min(lack.Pieces, RoomFor(good)), lack.Need.WorthEach, lack.Need.KilogramsEach, purse, Sellers(lack.Need), F))
            {
                int silver = (int)Math.Ceiling(deal.Silver), all = (int)Math.Ceiling(deal.Silver + deal.Carriage), before = People.Purse, had = store.Count(good);
                if (all > before || !TownTrade.Buy(near.First(town => town.Key == deal.Town), good, deal.Pieces, lack.Need.WorthEach, silver)) continue;
                People.Silver(-all);
                purse -= all;
                store.Put(good, null, deal.Pieces);
                ThisQuadrum.bought += all;
                bool held = before - People.Purse == all && store.Count(good) - had == deal.Pieces;
                if (Seen.WantsResult("industry.hall-bought", held))
                    Seen.Result("industry.hall-bought", held, null, Label + ": " + deal.Pieces + " " + good.label, null, new[] { new KeyValuePair<string, double>("pieces", deal.Pieces), new KeyValuePair<string, double>("silver", all) });
            }
        }
    }

    /// <summary>What it has over what it should keep is sold after the day's work, the best paid first.</summary>
    void SellGoods()
    {
        if (!sells || shut || off || Places == 0 || Work is not { } work) return;
        List<TradingTown>? near = null;
        // A works sells all it makes: what it is for is kept as the player says, and the rest goes.
        foreach (ThingDef made in work.Design == null ? new[] { work.Makes } : ByProducts(work).Select(static one => one.thingDef).Prepend(work.Makes).Distinct().ToArray())
            if (store.CountAll(made) - (made == work.Makes ? keep : 0) is > 0 and int over) SellGood(work, made, over, near ??= TownTrade.Near(Tile));
        AskTowns();
    }

    void SellGood(HallWork work, ThingDef made, int over, List<TradingTown> near)
    {
        foreach (HallPile pile in store.Piles.Where(pile => pile.good == made).OrderByDescending(static pile => pile.Worth / pile.count).ToList())
        {
            if (over <= 0) break;
            double worth = HallGoods.Worth(pile.good, pile.stuff);
            foreach (HallDeal deal in Buyers(made, pile.stuff, Math.Min(over, pile.count), made == work.Makes ? MadeFrom(work) : 0.0, near, F))
            {
                TradingTown town = near.First(each => each.Key == deal.Town);
                int had = store.CountAll(made), there = TownTrade.SilverOf(town), asked = (int)Math.Floor(deal.Silver);
                int paid = TownTrade.Sell(town, pile.good, deal.Pieces, worth, asked), left = Math.Max(0, paid - (int)Math.Ceiling(deal.Carriage));
                if (paid <= 0) continue;
                store.Take(pile.good, pile.stuff, deal.Pieces);
                People.Silver(left);
                over -= deal.Pieces;
                HallQuadrum now = ThisQuadrum;
                (now.sold, now.soldFor) = (now.sold + deal.Pieces, now.soldFor + left);
                bool held = paid == asked && there - TownTrade.SilverOf(town) == paid && had - store.CountAll(made) == deal.Pieces;
                if (Seen.WantsResult("industry.hall-sold", held))
                    Seen.Result("industry.hall-sold", held, null, Label + " to " + town.Town.Label + ": " + deal.Pieces + " " + pile.Name, null, new[]
                        { new KeyValuePair<string, double>("pieces", deal.Pieces), new KeyValuePair<string, double>("paid", paid), new KeyValuePair<string, double>("left", left) });
            }
        }
    }

    /// <summary>At a quadrum's turn, what is over its mark goes into the colony's nearest account (IN65): once a quadrum, since the credit union writes each time.</summary>
    void SilverHome(bool turned)
    {
        if (!turned || TownTrade.AccountNear(Tile) is not { } account) return;
        int home = HallTradeRule.Home(People.Purse, keepSilver, People.Wanted * (double)F.payPerDay, Hall.payDaysKept), before = People.Purse;
        if (home < Hall.leastHome || CreditUnion.PayInFromWorks(account, home) is not (> 0 and int paid)) return;
        People.Silver(-paid);
        ThisQuadrum.sentHome += paid;
        Messages.Message("PhobosHall_PaidIn".Translate(Label.Named("HALL"), paid.Named("SILVER"), account.townName.Named("TOWN")).Resolve(), Look, MessageTypeDefOf.PositiveEvent, historical: false);
        bool held = before - People.Purse == paid;
        if (Seen.WantsResult("industry.hall-silver", held)) Seen.Result("industry.hall-silver", held, null, Label + " to " + account.townName, null, new[] { new KeyValuePair<string, double>("silver", paid), new KeyValuePair<string, double>("kept", People.Purse) });
    }

    void ExposeTrade()
    {
        Scribe_Values.Look(ref sells, "PhobosHall_Sells");
        Scribe_Values.Look(ref buys, "PhobosHall_Buys");
        Scribe_Values.Look(ref keepSilver, "PhobosHall_KeepSilver", -1);
    }
}
