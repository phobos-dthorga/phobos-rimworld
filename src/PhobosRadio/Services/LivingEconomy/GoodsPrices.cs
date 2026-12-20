using System.Collections.Generic;
using Phobos.Framework.Rules;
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
        store.world.UpdatePrices(families, Span);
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
    /// Whose prices a trader carries, by town key, or null for one that keeps the game's: a town its own; our road party its home town; a visiting
    /// caravan the town of its faction nearest the colony (the owner's card <c>wi2-caravan-home</c>: the game's trader caravans keep no home town);
    /// a trade ship in orbit, or anything else, none (the owner's card <c>ec-which-traders</c>).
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
}
