using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Every town's price factors by family of goods (world industry slice 2, piece 1; Radio 0.519.0; docs/development/world-industry-slice-2.md): <b>the one
/// place a regional price is asked for</b>, held by the <c>goods-price</c> code guard. The table is the Framework's <see cref="GoodsPriceTable"/>, kept in
/// world industry's saved book and built once a quadrum after its deliveries (<see cref="Build"/>).
/// <para>Piece 1 (Radio 0.519.0) shows the factors on the Ledger's Industry page. <b>Piece 2</b> (Radio 0.528.0) puts them in the trade window through
/// <see cref="TradeFactor"/>, which <see cref="TraderCalls.PriceFor"/> asks before its sale cap.</para>
/// <para>Cost: nothing per tick or frame. Once a quadrum, 469 towns by 20 families of small sums. <see cref="Factor"/> is one array read; a trade window
/// finds its trader's town once, and each good's family is found once a session.</para>
/// <para><b>Piece 3</b> (Radio 0.529.0) scales a trader's stock and silver as it is made, through <see cref="Restock"/>, which
/// <see cref="Patch_ThingSetMaker_TraderStock_Generate"/> calls.</para>
/// </summary>
public static class GoodsPrices
{
    /// <summary>RimPacts' package ID: with it on, our prices and silver stand down, since two layers would count one famine twice (slice 2's plan).</summary>
    public const string RimPactsId = "wowgag.rimpacts";

    static bool? rimPacts;

    /// <summary>Whether RimPacts is active, asked once a session.</summary>
    public static bool RimPacts => rimPacts ??= ModsConfig.IsActive(RimPactsId);

    /// <summary>The setting's span: how far prices may move down and up.</summary>
    public static GoodsPriceSpan Span => GoodsPriceRule.Span(RadioMod.Settings.economyPriceSpan);

    /// <summary>Whether prices stand down: world industry off, the strength at none, or RimPacts on.</summary>
    public static bool StandDown => !WorldIndustry.Enabled || RadioMod.Settings.economyPriceSpan == GoodsPriceStrength.None || RimPacts;

    static GoodsPriceTable? Table => GameComponent_PhobosIndustry.Current?.world.Prices;

    /// <summary>A town's factor for a family by its index in <see cref="GoodsFamilies.Figures"/>: 1 where prices stand down or nothing is known.</summary>
    public static double Factor(string town, int family) => StandDown || Table is not { } table ? 1.0 : table.Factor(town, family);

    /// <summary>A town's factors in the families' order, for the Ledger's snapshot of what was heard; none where nothing is known.</summary>
    internal static double[]? Of(string town) => Table?.Of(town);

    /// <summary>World industry's step 4, after the deliveries: every summed town's prices a third of the way to its own goods' target.</summary>
    internal static void Build(GameComponent_PhobosIndustry store)
    {
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        // Radio 0.567.0 (YD27): with what the colony itself took and brought in the quadrum.
        var traded = store.trade.In(store.passFor);
        store.world.UpdatePrices(families, Span, traded);
        if (traded == null) return;
        ((string town, string family), (double took, double gave)) = traded.OrderByDescending(static each => each.Value.Took + each.Value.Gave).ThenBy(static each => each.Key.Town, System.StringComparer.Ordinal).First();
        double factor = 1.0;
        for (int i = 0; i < families.Count; i++)
            if (families[i].Key == family) factor = store.world.Prices.Factor(town, i);
        if (Seen.Wants("radio.colony-trade-prices", null))
            Seen.Note("radio.colony-trade-prices", null, town + " " + family, null, new[]
                { new KeyValuePair<string, double>("took", took), new KeyValuePair<string, double>("gave", gave), new KeyValuePair<string, double>("factor", factor) });
    }

    /// <summary>World industry turned off: the table is cleared, so prices return to the game's at once and enter again a third of the way a quadrum.</summary>
    internal static void Clear(GameComponent_PhobosIndustry store) => store.world.Prices.Clear();

    // ---- Piece 2: the trade window (Radio 0.528.0; EC8, IN23) ----

    /// <summary>Ascension Megacorp's corpse storage, which trades at its contents' worth by that mod's own price step: left alone.</summary>
    const string CorpseStorage = "USAC_CorpseStorage";

    static readonly Dictionary<ThingDef, int> familyIndex = new();
    static IReadOnlyList<GoodsFamilyFigures>? indexedFor;

    /// <summary>A good's family as an index into <see cref="GoodsFamilies.Figures"/>, or -1 for a thing the families do not sort. Worked out once a good.</summary>
    internal static int FamilyIndex(ThingDef def)
    {
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        if (!ReferenceEquals(indexedFor, families))
        {
            familyIndex.Clear();
            indexedFor = families;
        }
        if (familyIndex.TryGetValue(def, out int index)) return index;
        index = -1;
        if (GoodsFamilies.FamilyOf(def) is { } family)
            for (int i = 0; i < families.Count; i++)
                if (families[i].Key == family.defName) { index = i; break; }
        return familyIndex[def] = index;
    }

    static TradeDeal? windowDeal;
    static string? windowTown;
    static bool windowCaravan;

    /// <summary>
    /// Whose prices a trader carries, by town key, or null for one that keeps the game's: a town its own; our road party its home town; a
    /// town's place out on its land that town's (<see cref="ITownPricedTrader"/>); a visiting caravan the town of its faction nearest the colony (the
    /// owner's card <c>wi2-caravan-home</c>: the game's trader caravans keep no home town); a trade ship in orbit, or anything else, none (the owner's card <c>ec-which-traders</c>).
    /// </summary>
    internal static string? TownOf(ITrader? trader, out bool caravan)
    {
        caravan = false;
        switch (trader)
        {
            case Settlement town when town.Faction is { IsPlayer: false }:
                return LivingEconomy.KeyOf(town);
            case RoadPartyTrader party when party.ParentHolder is WorldObject_PhobosRoadTraveller { from: { Destroyed: false } from }:
                caravan = true;
                return LivingEconomy.KeyOf(from);
            // A place of a town's, such as D'thorga Industry's mines and farms (Radio 0.563.0): its town's own.
            case ITownPricedTrader { PricesOf: { Destroyed: false } town }:
                return LivingEconomy.KeyOf(town);
            case Pawn { Faction: { IsPlayer: false } faction } pawn when pawn.MapHeld is { } map:
                caravan = true;
                return NearestTown(faction, map.Tile) is { } home ? LivingEconomy.KeyOf(home) : null;
            default:
                return null;
        }
    }

    static Settlement? NearestTown(Faction faction, PlanetTile tile)
    {
        Settlement? best = null;
        float bestTiles = float.PositiveInfinity;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != faction || town.Destroyed) continue;
            float tiles = WorldPlaces.TilesApart(town.Tile, tile);
            if (tiles < bestTiles) (best, bestTiles) = (town, tiles);
        }
        return best;
    }

    /// <summary>
    /// The factor a trade window row's price takes, buying and selling alike: the trader's town's factor for the row's family. 1 where prices stand
    /// down, for currency and favour, for an order's goods (their price is agreed), for Ascension Megacorp's corpse storage, in gift mode, for a trade
    /// ship in orbit and for a good no family sorts. The trader's town is found once a window; after that, one array read a row.
    /// </summary>
    internal static float TradeFactor(Tradeable row)
    {
        if (StandDown || TradeSession.giftMode || TradeSession.TradeCurrency == TradeCurrency.Favor || row.IsCurrency || row.IsFavor
            || row.ThingDef is not { } def || def.defName == CorpseStorage || Table is not { Count: > 0 } table) return 1f;
        if (row.thingsTrader.Count > 0 && TownGoods.OrderOf(row.thingsTrader[0]) != null) return 1f;
        if (!ReferenceEquals(windowDeal, TradeSession.deal))
        {
            windowDeal = TradeSession.deal;
            windowTown = TownOf(TradeSession.trader, out windowCaravan);
        }
        if (windowTown == null) return 1f;
        int family = FamilyIndex(def);
        if (family < 0) return 1f;
        float factor = (float)table.Factor(windowTown, family);
        if (factor != 1f)
        {
            string variant = windowCaravan ? "caravan" : factor > 1f ? "dear" : "cheap";
            if (Seen.Wants("radio.industry-price", null, variant))
                Seen.Note("radio.industry-price", null, windowTown + " " + def.defName, variant, new[] { new KeyValuePair<string, double>("factor", factor) });
        }
        return factor;
    }

    // ---- Piece 3: traders' stock and silver (Radio 0.529.0; EC9) ----

    /// <summary>The setting's stock span: half to one and a half times at Ordinary (the owner's card <c>wi2-stock-spread</c>: stock follows prices).</summary>
    public static GoodsPriceSpan StockSpan => GoodsStockRule.Span(RadioMod.Settings.economyPriceSpan);

    /// <summary>Whether stock stands down: world industry off, or the strength at none. RimPacts stands down our silver alone (slice 2's plan).</summary>
    public static bool StockStandDown => !WorldIndustry.Enabled || RadioMod.Settings.economyPriceSpan == GoodsPriceStrength.None;

    /// <summary>
    /// The town whose goods a stock being made follows, or null for one left as the game makes it: a town its own; our road party the town it set out
    /// from; a caravan, or a visitor's small trader, its faction's town nearest where it was made (the colony's map), as its prices do (piece 2). A trade
    /// ship (an orbital kind), a stock of no faction or the player's, keeps the game's.
    /// </summary>
    internal static Settlement? StockTown(ThingSetMakerParams parms)
    {
        if (parms.traderDef is not { orbital: false } || parms.makingFaction is not { IsPlayer: false } faction) return null;
        PlanetTile tile = parms.tile ?? Find.AnyPlayerHomeMap?.Tile ?? PlanetTile.Invalid;
        if (!tile.Valid) return null;
        if (Find.WorldObjects.SettlementAt(tile) is { } here && here.Faction == faction) return here;
        foreach (WorldObject thing in Find.WorldObjects.ObjectsAt(tile))
            if (thing is WorldObject_PhobosRoadTraveller { from: { Destroyed: false } from } party && party.Faction == faction) return from;
        return NearestTown(faction, tile);
    }

    /// <summary>
    /// A stock just made, by its town's goods: each family's lines scaled by <see cref="GoodsStockRule.CountFactor"/> from the town's price for it (fewer
    /// where it is short, more where it has plenty, never below one of a line that had some), and its silver by its output against its trend. A town not
    /// in the price table yet, living things, and goods of no family stay as made; an order's goods never pass through here. Cost: one pass over the
    /// made stock (tens of things), only when a stock is made.
    /// </summary>
    internal static void Restock(ThingSetMakerParams parms, List<Thing> things)
    {
        if (StockStandDown || things.Count == 0 || Table is not { Count: > 0 } table || StockTown(parms) is not { } town) return;
        if (table.Of(LivingEconomy.KeyOf(town)) is not { } prices) return;
        GoodsPriceSpan priceSpan = Span, stockSpan = StockSpan;
        var lines = new Dictionary<ThingDef, List<Thing>>();
        var silver = new List<Thing>();
        foreach (Thing thing in things)
        {
            if (thing is Pawn || thing.def == null) continue;
            if (thing.def == ThingDefOf.Silver) { silver.Add(thing); continue; }
            int family = FamilyIndex(thing.def);
            if (family < 0 || family >= prices.Length) continue;
            if (!lines.TryGetValue(thing.def, out List<Thing>? line)) lines[thing.def] = line = new List<Thing>();
            line.Add(thing);
        }
        int fewer = 0, more = 0;
        foreach ((ThingDef def, List<Thing> line) in lines)
        {
            double factor = GoodsStockRule.CountFactor(prices[FamilyIndex(def)], priceSpan, stockSpan);
            int moved = Resize(line, things, factor, parms);
            if (moved < 0) fewer++;
            else if (moved > 0) more++;
        }
        double silverFactor = 1.0;
        if (!RimPacts && silver.Count > 0 && LivingEconomy.Of(town) is { outputs.Count: > 1 } place)
        {
            silverFactor = GoodsStockRule.SilverFactor(place.Output, place.Trend(LivingEconomy.F), stockSpan);
            Resize(silver, things, silverFactor, parms);
        }
        if (fewer + more > 0 && Seen.Wants("radio.industry-stock", null, "stock"))
            Seen.Note("radio.industry-stock", null, town.LabelCap, "stock", new[]
            {
                new KeyValuePair<string, double>("fewer", fewer), new KeyValuePair<string, double>("more", more),
            });
        if (silverFactor != 1.0 && Seen.Wants("radio.industry-stock", null, "silver"))
            Seen.Note("radio.industry-stock", null, town.LabelCap, "silver", new[] { new KeyValuePair<string, double>("silver", silverFactor) });
    }

    /// <summary>
    /// One line (every thing of one good in a stock) brought to its count by the factor: fewer by taking from its last stacks; more by filling its stacks
    /// to their limit, then new stacks of the same good and material, for goods that stack and have no quality. A good that does not stack is never
    /// added to [O, the owner's "I agree with your leans", 20 Dec 2026]: a new one would need its quality and condition chosen, which the game
    /// rolls. Answers -1 where it took, 1 where it added, 0 otherwise.
    /// </summary>
    static int Resize(List<Thing> line, List<Thing> things, double factor, ThingSetMakerParams parms)
    {
        if (factor == 1.0) return 0;
        int had = 0;
        foreach (Thing thing in line) had += thing.stackCount;
        int want = GoodsStockRule.Count(had, factor);
        if (want < had)
        {
            int take = had - want;
            for (int i = line.Count - 1; i >= 0 && take > 0; i--)
            {
                Thing thing = line[i];
                if (thing.stackCount > take) { thing.stackCount -= take; break; }
                take -= thing.stackCount;
                things.Remove(thing);
                thing.Destroy();
            }
            return -1;
        }
        Thing first = line[0];
        int limit = first.def.stackLimit;
        if (want <= had || limit <= 1 || first.TryGetComp<CompQuality>() != null || first is MinifiedThing) return 0;
        int add = want - had;
        foreach (Thing thing in line)
        {
            int room = System.Math.Min(add, limit - thing.stackCount);
            if (room <= 0) continue;
            thing.stackCount += room;
            add -= room;
        }
        while (add > 0)
        {
            Thing made = ThingMaker.MakeThing(first.def, first.Stuff);
            made.stackCount = System.Math.Min(add, limit);
            add -= made.stackCount;
            made.PostGeneratedForTrader(parms.traderDef, parms.tile ?? PlanetTile.Invalid, parms.makingFaction);
            things.Add(made);
        }
        return 1;
    }
}
