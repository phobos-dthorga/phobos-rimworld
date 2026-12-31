using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// What a place has to sell, once a caravan has asked (D'thorga Industry 0.10.0; piece 9 of docs/development/world-industry-slice-4.md): the goods, and when
/// they were made. Kept and saved with its place, so what a caravan bought stays bought. <b>Every key here is in saves: never rename one.</b>
/// </summary>
public sealed class PlaceStock : IExposable, IThingHolder
{
    ThingOwner<Thing>? things;
    /// <summary>The game tick it was made.</summary>
    public int made;

    /// <summary>The goods, with the silver caravans have paid.</summary>
    public ThingOwner<Thing> Things => things ??= new ThingOwner<Thing>(this) { dontTickContents = true };

    public IThingHolder? ParentHolder => null;

    public ThingOwner GetDirectlyHeldThings() => Things;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

    public void ExposeData()
    {
        Scribe_Deep.Look(ref things, "PhobosIndustryStock_Things", this);
        Scribe_Values.Look(ref made, "PhobosIndustryStock_Made");
        if (Scribe.mode == LoadSaveMode.PostLoadInit && things != null) things.dontTickContents = true;
    }
}

/// <summary>
/// The go-between the game's trade window opens on at a place (0.10.0): its town's faction and prices, and its own goods. It buys nothing, so the only
/// thing of the caravan's it asks for is silver. Nothing here is saved.
/// </summary>
public sealed class PlaceTrader : ITownPricedTrader
{
    readonly IndustryPlace place;
    readonly PlaceStock stock;

    internal PlaceTrader(IndustryPlace place, PlaceStock stock) => (this.place, this.stock) = (place, stock);

    public Settlement? PricesOf => GameComponent_PhobosIndustryPlaces.TownOf(place);

    public TraderKindDef TraderKind => IndustryDefOf.PhobosIndustry_PlaceTrader;

    public IEnumerable<Thing> Goods => stock.Things.InnerListForReading;

    internal bool Has(ThingDef def)
    {
        foreach (Thing thing in stock.Things.InnerListForReading)
            if (thing.def == def) return true;
        return false;
    }

    public int RandomPriceFactorSeed => Gen.HashCombineInt(place.tile, stock.made);

    public string TraderName => PlaceWords.Name(place);

    public bool CanTradeNow => PlaceTrade.State(place) == null && stock.Things.Any;

    /// <summary>As at a town (the game's 0.02).</summary>
    public float TradePriceImprovementOffsetForPlayer => 0.02f;

    public Faction Faction => PricesOf?.Faction!;

    public TradeCurrency TradeCurrency => TradeCurrency.Silver;

    public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn playerNegotiator) =>
        CaravanInventoryUtility.AllInventoryItems(playerNegotiator.GetCaravan()).Where(static thing => thing.def == ThingDefOf.Silver);

    public void GiveSoldThingToTrader(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        Thing thing = toGive.SplitOff(countToGive);
        thing.PreTraded(TradeAction.PlayerSells, playerNegotiator, this);
        if (!stock.Things.TryAdd(thing, canMergeWithExistingStacks: true)) thing.Destroy();
    }

    public void GiveSoldThingToPlayer(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        Caravan caravan = playerNegotiator.GetCaravan();
        Thing thing = toGive.SplitOff(countToGive);
        thing.PreTraded(TradeAction.PlayerBuys, playerNegotiator, this);
        if (!PlaceTrade.Give(caravan, thing))
        {
            // Nobody can carry it: it stays at the place, never lost.
            stock.Things.TryAdd(thing, canMergeWithExistingStacks: true);
            return;
        }
        if (Seen.Wants("industry.place-trade", playerNegotiator, "bought"))
            Seen.Note("industry.place-trade", playerNegotiator, PlaceWords.Name(place) + ": " + thing.LabelCap, "bought", new[] { new KeyValuePair<string, double>("count", countToGive) });
    }
}

/// <summary>
/// What answers for the goods in a place's trade window (0.10.0). The stock is made by <see cref="PlaceTrade"/>, since it goes by what the place gave its
/// town and a trader's kind is not told whose it is. It answers only for silver and what the place in the window has, so neither the game's list of what a trader
/// takes nor another mod's of who sells what names everything there is.
/// </summary>
public sealed class StockGenerator_PhobosPlace : StockGenerator
{
    public override IEnumerable<Thing> GenerateThings(PlanetTile forTile, Faction? faction = null) => Enumerable.Empty<Thing>();

    public override bool HandlesThingDef(ThingDef thingDef) => TradeSession.trader is PlaceTrader at && (thingDef == ThingDefOf.Silver || at.Has(thingDef));
}

/// <summary>
/// What a caravan may do at a place (0.10.0; the owner, card wi4-visit: "See and trade"; world industry IN32 and IN44): buy what it works for, and strip one
/// its people have left, once. The mark's buttons ask and say; everything is decided here.
/// <para><b>What it sells</b> goes by what it gave its town last quadrum, so a place nobody could be spared for has little. A mine sells what it digs; a kind
/// whose Def names goods sells those; any other the common goods of its family. It is made when first asked for, and again after 30 days, as a town's is.</para>
/// <para>Cost: nothing until a caravan stands at a place and is selected; then a few comparisons a frame. A stock is made once in 30 days, for a place a
/// caravan trades with.</para>
/// </summary>
public static class PlaceTrade
{
    /// <summary>Why nobody can trade at a place whoever comes, in the player's words; null where somebody could.</summary>
    public static string? State(IndustryPlace place)
    {
        if (place.Abandoned) return "PhobosIndustry_TradeLeft".Translate();
        if (place.Opening) return "PhobosIndustry_TradeNotOpen".Translate();
        if (!Territory.On || place.Shut) return "PhobosIndustry_TradeShut".Translate();
        if (GameComponent_PhobosIndustryPlaces.TownOf(place)?.Faction is not { } faction) return "PhobosIndustry_TradeShut".Translate();
        if (faction.HostileTo(Faction.OfPlayer)) return "PhobosIndustry_TradeHostile".Translate(faction.Name.Named("FACTION"));
        if (place.digs == ThingDefOf.Silver.defName) return "PhobosIndustry_TradeSilver".Translate();
        // What it holds from an earlier quadrum can still be bought.
        if (Fresh(place) is { } stock) return stock.Things.Any(static thing => thing.def != ThingDefOf.Silver) ? null : "PhobosIndustry_TradeSoldOut".Translate(RestockIn(stock));
        return IndustryPlaceRule.StockWorth(place.gave, PhobosPlaceKindDef.F) < 1.0 ? "PhobosIndustry_TradeNothing".Translate() : null;
    }

    static NamedArgument RestockIn(PlaceStock stock) =>
        Math.Max(0, stock.made + (int)(PhobosPlaceKindDef.F.stockDays * GenDate.TicksPerDay) - Find.TickManager.TicksGame).ToStringTicksToPeriod(allowSeconds: false).Named("TIME");

    /// <summary>Why this caravan cannot trade at a place now, in the player's words; null when it can. The last reasons are the game's own, as at a town.</summary>
    public static string? Refusal(IndustryPlace place, Caravan caravan, Pawn? negotiator)
    {
        if (State(place) is { } why) return why;
        if (CaravanTravel.UnderWay(caravan)) return "PhobosIndustry_PlaceMoving".Translate();
        if (negotiator == null) return "CommandTradeFailNoNegotiator".Translate();
        return negotiator.skills?.GetSkill(SkillDefOf.Social).TotallyDisabled == true ? "CommandTradeFailSocialDisabled".Translate() : null;
    }

    /// <summary>What it has to sell, if that was made within the days its goods stand; else null.</summary>
    static PlaceStock? Fresh(IndustryPlace place) => place.stock is { } stock && Find.TickManager.TicksGame - stock.made < PhobosPlaceKindDef.F.stockDays * GenDate.TicksPerDay ? stock : null;

    /// <summary>Opens the game's trade window on a place.</summary>
    public static void Open(IndustryPlace place, Caravan caravan)
    {
        Pawn? negotiator = Negotiator(place, caravan);
        if (Refusal(place, caravan, negotiator) != null) return;
        PlaceStock stock = Fresh(place) ?? Make(place);
        var trader = new PlaceTrader(place, stock);
        if (!trader.CanTradeNow)
        {
            Messages.Message("PhobosIndustry_TradeNothing".Translate(), caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.WindowStack.Add(new Dialog_Trade(negotiator, trader));
        if (Seen.Wants("industry.place-trade", negotiator, "opened"))
            Seen.Note("industry.place-trade", negotiator, PlaceWords.Name(place) + ": " + stock.Things.InnerListForReading.Select(static thing => thing.LabelCap).ToCommaList(), "opened", new[]
            {
                new KeyValuePair<string, double>("goods", stock.Things.Count), new KeyValuePair<string, double>("worth", Worth(stock)),
                new KeyValuePair<string, double>("gave", place.gave),
                new KeyValuePair<string, double>("days", (Find.TickManager.TicksGame - stock.made) / (double)GenDate.TicksPerDay),
            });
    }

    static double Worth(PlaceStock stock) => stock.Things.Where(static thing => thing.def != ThingDefOf.Silver).Sum(static thing => (double)thing.def.BaseMarketValue * thing.stackCount);

    static Pawn? Negotiator(IndustryPlace place, Caravan caravan) =>
        BestCaravanPawnUtility.FindBestNegotiator(caravan, GameComponent_PhobosIndustryPlaces.TownOf(place)?.Faction, IndustryDefOf.PhobosIndustry_PlaceTrader);

    // ---- Its goods ----

    /// <summary>Makes a place's goods anew. Which of its family's goods they are is drawn as a trader's are, from the place and the day, so asking twice changes nothing.</summary>
    static PlaceStock Make(IndustryPlace place)
    {
        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        place.stock?.Things.ClearAndDestroyContents();
        var stock = new PlaceStock { made = Find.TickManager.TicksGame };
        Rand.PushState(Gen.HashCombineInt(place.tile, stock.made));
        try
        {
            foreach (Thing thing in Goods(Sells(place, f.stockKinds), IndustryPlaceRule.StockWorth(place.gave, f)))
                if (!stock.Things.TryAdd(thing, canMergeWithExistingStacks: false)) thing.Destroy();
        }
        finally
        {
            Rand.PopState();
        }
        // One with nothing in it is not kept, or it would stand as sold out for 30 days, whatever the place gave meanwhile.
        place.stock = stock.Things.Any ? stock : null;
        return stock;
    }

    /// <summary>So many of each good as make up a worth, in stacks the game would make.</summary>
    static IEnumerable<Thing> Goods(IReadOnlyList<(ThingDef Thing, double Weight)> goods, double worth)
    {
        int[] counts = IndustryPlaceRule.Counts(worth, goods.Select(static good => ((double)good.Thing.BaseMarketValue, good.Weight)).ToList());
        for (int i = 0; i < counts.Length; i++)
            for (int left = counts[i]; left > 0;)
            {
                Thing thing = ThingMaker.MakeThing(goods[i].Thing);
                thing.stackCount = Math.Min(left, Math.Max(1, goods[i].Thing.stackLimit));
                left -= thing.stackCount;
                yield return thing;
            }
    }

    /// <summary>What a place sells, each with its weight: what it digs; else the goods its kind's Def names for its family; else a few of the family's common goods.</summary>
    static List<(ThingDef Thing, double Weight)> Sells(IndustryPlace place, int kinds)
    {
        if (place.digs.Length > 0 && DefDatabase<ThingDef>.GetNamedSilentFail(place.digs) is { } dug && Won(dug) is { } won) return Dug(won).ToList();
        if (place.Kind?.works.Find(work => work.family?.defName == place.family) is { sells.Count: > 0 } named)
            return named.sells.Where(static good => good.thing != null).Select(static good => (good.thing!, (double)good.share)).ToList();
        TechLevel most = GameComponent_PhobosIndustryPlaces.TownOf(place)?.Faction?.def.techLevel is { } level and > TechLevel.Industrial ? level : TechLevel.Industrial;
        List<ThingDef> pool = Common(place.family).Where(def => def.techLevel <= most).ToList();
        var picked = new List<(ThingDef, double)>();
        while (picked.Count < kinds && pool.TryRandomElementByWeight(static def => def.generateCommonality, out ThingDef good))
        {
            pool.Remove(good);
            picked.Add((good, 1.0));
        }
        return picked;
    }

    /// <summary>What a mine sells: what it digs, and with it the same metal's ore where an installed mod has one (0.20.0; HM191 and HM192 of
    /// docs/development/machines-and-chemistry/blast-furnace.md). The mine keeps its name and its metal; the ore is one more good of its.</summary>
    static IEnumerable<(ThingDef Thing, double Weight)> Dug(ThingDef won)
    {
        List<ThingDef> ores = PhobosOreOf.Of(won).Where(static ore => ore.tradeability.TraderCanSell()).ToList();
        yield return (won, ores.Count == 0 ? 1.0 : 1.0 - OreShare);
        foreach (ThingDef ore in ores) yield return (ore, OreShare / ores.Count);
    }

    /// <summary>The share by worth of a mine's goods that is ore. Authored: at the usual prices, a few hundred kilograms of ore beside its steel.</summary>
    const double OreShare = 0.4;

    /// <summary>What digging a thing out gives to sell: an ore as it is named; a rock's own blocks, or its chunks where it has none.</summary>
    static ThingDef? Won(ThingDef dug)
    {
        if (dug.category == ThingCategory.Item) return dug.tradeability.TraderCanSell() ? dug : null;
        ThingDef? chunk = dug.building?.mineableThing;
        ThingDef? block = chunk?.butcherProducts?.FirstOrDefault()?.thingDef;
        return block != null && block.tradeability.TraderCanSell() ? block : chunk != null && chunk.tradeability.TraderCanSell() ? chunk : null;
    }

    static readonly Dictionary<string, List<ThingDef>> common = new(StringComparer.Ordinal);

    /// <summary>
    /// A family's goods sold by the heap: they stack, are made of nothing in particular and have no quality, and a trader may sell them. Nothing that was
    /// ever part of a person. Worked out once a session.
    /// </summary>
    static List<ThingDef> Common(string family)
    {
        if (common.TryGetValue(family, out List<ThingDef>? known)) return known;
        HashSet<ThingDef> people = DefDatabase<ThingDef>.AllDefsListForReading.Where(static def => def.race is { Humanlike: true })
            .SelectMany(static def => new[] { def.race.meatDef, def.race.leatherDef }).Where(static def => def != null).ToHashSet();
        return common[family] = DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.category == ThingCategory.Item && def != ThingDefOf.Silver && def.stackLimit > 1 && def.BaseMarketValue > 0f
            && !def.MadeFromStuff && !def.HasComp<CompQuality>() && def.tradeability.TraderCanSell() && !people.Contains(def) && GoodsFamilies.FamilyOf(def)?.defName == family).ToList();
    }

    /// <summary>Hands a thing to whoever of a caravan can best carry it, as the game does. False, with the thing as it was, where nobody can.</summary>
    internal static bool Give(Caravan caravan, Thing thing) =>
        CaravanInventoryUtility.FindPawnToMoveInventoryTo(thing, caravan.PawnsListForReading, null) is { } carrier && carrier.inventory.innerContainer.TryAdd(thing);

    // ---- Stripping what is left (the owner, IN32) ----

    /// <summary>How much of what its people left is still at a place, 1 to 0; 0 for one that is worked, or stripped.</summary>
    public static double LeftNow(IndustryPlace place) => !place.Abandoned ? 0.0
        : IndustryPlaceRule.LeftNow((Find.TickManager.TicksGame - place.left) / (double)GenDate.TicksPerYear, place.Kind?.years.max ?? 0f, place.stripped);

    /// <summary>What it cost to open, in silver, by the choice that opens its kind; 0 where no choice does any more.</summary>
    static int Cost(IndustryPlace place) => PhobosPlaceKindDef.Of(place.was) is { } was ? OpenPlaceWorker.ChoiceOf(was)?.cost ?? 0 : 0;

    static double StripWorth(IndustryPlace place) => IndustryPlaceRule.StripWorth(Cost(place), LeftNow(place), PhobosPlaceKindDef.F);

    /// <summary>What stripping a place would give now, as goods and how many.</summary>
    static List<(ThingDef Thing, int Count)> Leavings(IndustryPlace place)
    {
        var goods = (place.Kind?.works ?? new List<PlaceWork>()).SelectMany(static work => work.sells).Where(static good => good.thing != null).ToList();
        int[] counts = IndustryPlaceRule.Counts(StripWorth(place), goods.Select(static good => ((double)good.thing!.BaseMarketValue, (double)good.share)).ToList());
        return goods.Select((good, i) => (good.thing!, counts[i])).Where(static one => one.Item2 > 0).ToList();
    }

    /// <summary>Whether anything is left at a place worth a caravan's stop.</summary>
    public static bool AnythingLeft(IndustryPlace place) => place.Abandoned && !place.stripped && Leavings(place).Count > 0;

    /// <summary>Why this caravan cannot strip a place now, in the player's words; null when it can.</summary>
    public static string? StripRefusal(IndustryPlace place, Caravan caravan)
    {
        if (!AnythingLeft(place)) return "PhobosIndustry_StripNothing".Translate();
        if (CaravanTravel.UnderWay(caravan)) return "PhobosIndustry_PlaceMoving".Translate();
        return CaravanHands.All(caravan).Any() ? null : "PhobosIndustry_StripNobody".Translate();
    }

    static string Words(IEnumerable<(ThingDef Thing, int Count)> goods) => goods.Select(static good => GenLabel.ThingLabel(good.Thing, null, good.Count)).ToCommaList(useAnd: true);

    /// <summary>A caravan takes what is left of a place, once. The place itself stands until its year is out.</summary>
    public static void Strip(IndustryPlace place, Caravan caravan)
    {
        if (StripRefusal(place, caravan) != null) return;
        List<(ThingDef Thing, int Count)> left = Leavings(place);
        double worth = StripWorth(place), given = 0.0;
        place.stripped = true;
        foreach ((ThingDef def, int count) in left)
            for (int more = count; more > 0;)
            {
                Thing thing = ThingMaker.MakeThing(def);
                thing.stackCount = Math.Min(more, Math.Max(1, def.stackLimit));
                more -= thing.stackCount;
                given += def.BaseMarketValue * thing.stackCount;
                CaravanInventoryUtility.GiveThing(caravan, thing);
            }
        Messages.Message("PhobosIndustry_Stripped".Translate(caravan.LabelCap.Named("CARAVAN"), PlaceWords.What(place).Named("PLACE"), Words(left).Named("GOODS")).Resolve(), caravan, MessageTypeDefOf.PositiveEvent, historical: false);
        bool held = given <= worth + 0.5 && !AnythingLeft(place);
        if (Seen.WantsResult("industry.place-stripped", held))
            Seen.Result("industry.place-stripped", held, null, PlaceWords.Name(place) + ": " + Words(left), null, new[]
            {
                new KeyValuePair<string, double>("given", given), new KeyValuePair<string, double>("worth", worth),
            });
    }

    // ---- The buttons ----

    /// <summary>What a caravan standing at a place is offered: trade at one that is worked, stripping at one that was left. Greyed with the reason where it cannot.</summary>
    internal static IEnumerable<Gizmo> Buttons(IndustryPlace place, Caravan caravan)
    {
        if (place.Abandoned)
        {
            var strip = new Command_Action
            {
                defaultLabel = "PhobosIndustry_Strip".Translate(),
                defaultDesc = "PhobosIndustry_StripDesc".Translate(PlaceWords.What(place).Named("PLACE"),
                    (Leavings(place) is { Count: > 0 } left ? Words(left) : "PhobosIndustry_StripNone".Translate().Resolve()).Named("GOODS")).Resolve(),
                icon = KitIcons.Get("UI/Designators/Deconstruct"),
                action = () => Strip(place, caravan),
            };
            if (StripRefusal(place, caravan) is { } nothing) strip.Disable(nothing);
            yield return strip;
            yield break;
        }
        var trade = new Command_Action
        {
            defaultLabel = "PhobosIndustry_Trade".Translate(PlaceWords.What(place).Named("PLACE")).Resolve(),
            defaultDesc = "PhobosIndustry_TradeDesc".Translate(PlaceWords.Name(place).Named("PLACE"), PlaceWords.SellsWords(place).Named("GOODS")).Resolve(),
            icon = KitIcons.Get("UI/Commands/Trade"),
            action = () => Open(place, caravan),
        };
        if (Refusal(place, caravan, Negotiator(place, caravan)) is { } why) trade.Disable(why);
        yield return trade;
    }

    /// <summary>The goods its kind's Def names for its family, or what it digs, for the words of what it sells; null for one that sells its family's.</summary>
    internal static IReadOnlyList<ThingDef>? Named(IndustryPlace place)
    {
        if (place.digs.Length > 0 && DefDatabase<ThingDef>.GetNamedSilentFail(place.digs) is { } dug && Won(dug) is { } won) return Dug(won).Select(static good => good.Thing).ToList();
        return place.Kind?.works.Find(work => work.family?.defName == place.family) is { sells.Count: > 0 } named
            ? named.sells.Where(static good => good.thing != null).Select(static good => good.thing!).ToList() : null;
    }
}
