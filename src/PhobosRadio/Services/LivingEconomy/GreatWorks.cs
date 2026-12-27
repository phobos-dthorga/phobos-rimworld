using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

// What a great work of the colony's does to its region (Radio 0.567.0; Part five of docs/development/strategic-submarine-yard.md, SB70, YD27 to YD29). The
// works are D'thorga Framework's (NoticedWorks): nothing here names a submarine. Its goods are bought somewhere, so prices move; traders talk about who
// buys so much; and a town that knows, with the works to make what is still wanted, writes to offer it. No setting of its own: it goes with world industry.

/// <summary>
/// What the colony trades with towns, kept by family of goods (YD27): the price table counts what was taken from a town as wanted there, and what was brought
/// as had (<see cref="GoodsPriceTable.Update"/>), inside the span the player set. Cost: a few sums when a trade ends.
/// </summary>
public static class ColonyTrade
{
    /// <summary>A trade with a town, or a gift to it, went through: what the colony took and what it gave, by family, at the goods' own worth.</summary>
    internal static void Record(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> took, IEnumerable<(ThingDef Thing, int Count, float Worth)> gave)
    {
        if (!WorldIndustry.Enabled || GameComponent_PhobosIndustry.Current is not { } store || !LivingEconomy.Counts(town)) return;
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        var sums = new Dictionary<int, (double Took, double Gave)>();
        void Sum(IEnumerable<(ThingDef Thing, int Count, float Worth)> goods, bool taken)
        {
            foreach ((ThingDef thing, int count, float worth) in goods)
            {
                int family = GoodsPrices.FamilyIndex(thing);
                if (family < 0) continue;
                (double t, double g) = sums.TryGetValue(family, out (double, double) had) ? had : (0.0, 0.0);
                double silver = (double)count * worth;
                sums[family] = taken ? (t + silver, g) : (t, g + silver);
            }
        }
        Sum(took, taken: true);
        Sum(gave, taken: false);
        int today = GenDate.DaysPassed;
        foreach ((int family, (double t, double g)) in sums)
            store.trade.Add(GameComponent_PhobosEconomy.QuadrumNow, today, LivingEconomy.KeyOf(town), town.Faction.loadID, families[family].Key, t, g);
        store.trade.Prune(today);
    }
}

/// <summary>
/// Traders talk (YD29): once the colony has bought enough of what a work of its own swallows, the peoples who sold it guess that something large is being
/// built. Told to the player, in the radio log and in the colony's paper. Only what was bought since the work was begun counts, and a people that has guessed
/// guesses again only once it has forgotten. Cost: once a day, one walk of the trades kept, and only with such a work at a home.
/// </summary>
public static class WorkTalk
{
    internal static void Daily()
    {
        if (!WorldIndustry.Enabled || GameComponent_PhobosIndustry.Current is not { } store) return;
        int today = GenDate.DaysPassed;
        store.trade.Prune(today);
        if (store.trade.Entries.Count == 0) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach ((IPhobosNoticedWork work, PhobosNoticedWorkExtension rules) in NoticedWorks.On(map))
                if (rules.boughtFamily is { } family) Talk(work, family, store.trade.Talk(today, family.defName, ColonyTradeBook.Within(rules.boughtDays, today, BegunDay(work)), rules.boughtWorth));
        }
    }

    static int? BegunDay(IPhobosNoticedWork work) => work.BegunTick < 0 ? null : work.BegunTick / GenDate.TicksPerDay;

    static void Talk(IPhobosNoticedWork work, PhobosGoodsFamilyDef family, List<(int Faction, double Took)> talk)
    {
        if (talk.Count == 0) return;
        Thing thing = work.Building;
        var heard = new List<Faction>();
        foreach ((int id, _) in talk)
            if (Find.FactionManager.AllFactionsListForReading.FirstOrDefault(each => each.loadID == id) is { IsPlayer: false, defeated: false } faction
                && !NoticedWorks.KnowsBy(faction, thing, RadioKnowledgeDefOf.PhobosRadio_WayGoodsBought)
                && NoticedWorks.Learn(faction, thing, RadioKnowledgeDefOf.PhobosRadio_WayGoodsBought, work.StagesStanding, told: true)) heard.Add(faction);
        if (heard.Count == 0) return;
        double worth = talk.Sum(static each => each.Took);
        NamedArgument who = heard.Select(static each => each.Name).ToCommaList(useAnd: true).Named("FACTIONS"), goods = family.label.Named("GOODS");
        string text = "PhobosRadioWork_Talk".Translate(who, goods, thing.LabelShort.Named("WORK")).Resolve();
        Messages.Message(text, thing, MessageTypeDefOf.CautionInput, historical: true);
        RadioLog.Add(RadioLogKind.World, text);
        Gazette.Work(thing.LabelShort, "PhobosRadioWork_TalkPaper".Translate(who, goods).Resolve(), worth);
        if (Seen.Wants("radio.work-talk", thing))
            Seen.Note("radio.work-talk", thing, heard.Select(static each => each.Name).ToCommaList(), null, new[]
                { new KeyValuePair<string, double>("worth", worth), new KeyValuePair<string, double>("factions", heard.Count) });
    }
}

/// <summary>
/// Towns come to the yard (YD28): once a quadrum, the nearest town whose people know of a work the colony is building, and whose own hall makes something it
/// still wants, writes to offer it, newly made, at a price agreed now. Yes makes an order of goods like any other (<see cref="TownGoods.Supply"/>): paid for in
/// the trade window, brought by their caravan or held to be collected. One letter a quadrum at most.
/// <para>Cost: once a quadrum, one walk of the world's towns, and only with such a work at a home.</para>
/// </summary>
public static class WorkOffers
{
    /// <summary>One look; true when a town wrote.</summary>
    internal static bool Ask()
    {
        if (!WorldIndustry.Enabled || !RadioMod.Settings.townGoods || !IndustryHalls.Kept) return false;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach ((IPhobosNoticedWork work, _) in NoticedWorks.On(map))
                if (Ask(map, work)) return true;
        }
        return false;
    }

    static bool Ask(Map home, IPhobosNoticedWork work)
    {
        Dictionary<ThingDef, int> wanted = Wanted(home, work);
        if (wanted.Count == 0) return false;
        Thing thing = work.Building;
        foreach ((Settlement town, _) in Find.WorldObjects.Settlements.Where(LivingEconomy.Counts).Select(town => (Town: town, Tiles: WorldPlaces.TilesApart(home.Tile, town.Tile)))
            .Where(static each => each.Tiles <= WorkOfferRule.MostTiles).OrderBy(static each => each.Tiles))
        {
            if (!NoticedWorks.Knows(town.Faction, thing) || TownGoods.Refusal(town) != null || Best(town, wanted) is not var (good, count, price)) continue;
            var letter = (ChoiceLetter_PhobosWorkOffer)LetterMaker.MakeLetter(WorkOfferDefOf.PhobosRadio_WorkOffer);
            letter.Set(town, home, thing.LabelShort, good, count, price, Find.TickManager.TicksGame + WorkOfferRule.Days * GenDate.TicksPerDay);
            Find.LetterStack.ReceiveLetter(letter);
            if (Seen.Wants("radio.work-offer", thing, "offered"))
                Seen.Note("radio.work-offer", thing, town.LabelCap + ": " + count + " " + good.label, "offered", new[]
                    { new KeyValuePair<string, double>("count", count), new KeyValuePair<string, double>("price", price), new KeyValuePair<string, double>("wanted", wanted[good]) });
            return true;
        }
        return false;
    }

    /// <summary>What a work still wants that does not lie at its home already, and is not ordered from a town: its stages' own goods, and one step back what those are made from.</summary>
    static Dictionary<ThingDef, int> Wanted(Map home, IPhobosNoticedWork work)
    {
        var wanted = new Dictionary<ThingDef, int>();
        void Want(ThingDef what, int count) => wanted[what] = (wanted.TryGetValue(what, out int had) ? had : 0) + count;
        foreach ((ThingDef what, int count) in work.StillWanted())
        {
            Want(what, count);
            int toMake = count - Has(home, what);
            if (toMake > 0 && what.costList != null)
                foreach (ThingDefCountClass part in what.costList) Want(part.thingDef, part.count * toMake);
        }
        foreach (ThingDef what in wanted.Keys.ToList())
        {
            wanted[what] -= Has(home, what);
            if (wanted[what] <= 0) wanted.Remove(what);
        }
        return wanted;
    }

    static int Has(Map home, ThingDef what) => home.listerThings.ThingsOfDef(what).Sum(static thing => thing.stackCount) + TownGoods.OnOrder(home, what);

    /// <summary>The good its halls make that is worth the most of what is wanted, how many of it, and the price for one; null for none worth a letter.</summary>
    static (ThingDef Good, int Count, float Price)? Best(Settlement town, Dictionary<ThingDef, int> wanted)
    {
        (ThingDef Good, int Count, float Price)? best = null;
        double most = 0.0;
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        foreach (HallAt hall in IndustryHalls.At(town.ID) ?? System.Array.Empty<HallAt>())
            foreach ((ThingDef good, int count) in wanted)
            {
                if (good.tradeability == Tradeability.None || good.MadeFromStuff || good.HasComp(typeof(CompQuality))) continue;
                int family = GoodsPrices.FamilyIndex(good);
                if (family < 0 || families[family].Key != hall.Kind.Family) continue;
                int offers = WorkOfferRule.Count(count, good.BaseMarketValue, hall.Kind.GoodsAt(hall.Size));
                double worth = (double)offers * good.BaseMarketValue;
                if (worth <= most) continue;
                most = worth;
                best = (good, offers, (float)WorkOfferRule.Price(good.BaseMarketValue, GoodsPrices.Factor(LivingEconomy.KeyOf(town), family)));
            }
        return best;
    }
}

/// <summary>A town's offer to supply a great work (YD28): its caravan brings the goods, or it holds them to be collected, or no. Its terms are in its words.</summary>
public class ChoiceLetter_PhobosWorkOffer : ChoiceLetter_PhobosOffer
{
    Settlement? town;
    Map? home;
    ThingDef? good;
    int count;
    float price;

    public void Set(Settlement from, Map to, string work, ThingDef what, int many, float each, int ends)
    {
        (town, home, good, count, price) = (from, to, what, many, each);
        EndsAt(ends);
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        NamedArgument townName = from.LabelCap.Named("TOWN");
        Label = "PhobosRadioWork_OfferLabel".Translate(townName, what.label.Named("GOOD"));
        Text = "PhobosRadioWork_Offer".Translate(townName, work.Named("WORK"), (many + " " + what.label).Named("GOODS"), Silver(each).Named("EACH"), Silver(each * many).Named("TOTAL"),
            Mathf.RoundToInt((ends - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).Named("DAYS")).Resolve();
    }

    static string Silver(float silver) => silver.ToStringMoney();

    protected override bool StillOpen => town is { Destroyed: false } && good != null && home != null && Find.Maps.Contains(home);

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            string? closed = TownGoods.Refusal(town!);
            yield return Answer("PhobosRadioWork_ByCaravan".Translate(TownGoods.TravelTicks(town!, home!).ToStringTicksToPeriod().Named("TIME"),
                TownGoods.Charge(town!, home!, TownGoods.WayCaravan).Named("SILVER")), () => Take(TownGoods.WayCaravan), closed ?? TownGoods.WayRefusal(town!, home!, TownGoods.WayCaravan));
            yield return Answer("PhobosRadioWork_Collect".Translate(TownGoods.HoldDays(town!).Named("DAYS")), () => Take(TownGoods.WayCollect), closed);
            yield return Answer("PhobosRadioWork_No".Translate(), () =>
            {
                if (Seen.Wants("radio.work-offer", null, "declined")) Seen.Note("radio.work-offer", null, town?.LabelCap ?? "?", "declined");
            });
        }
    }

    void Take(int way)
    {
        if (TownGoods.Supply(town!, home!, good!, count, price, way) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        string how = way == TownGoods.WayCaravan ? "caravan" : "collect";
        if (Seen.Wants("radio.work-offer", null, how))
            Seen.Note("radio.work-offer", null, town!.LabelCap + ": " + count + " " + good!.label, how, new[] { new KeyValuePair<string, double>("count", count), new KeyValuePair<string, double>("price", price) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref town, "PhobosWorkTown");
        Scribe_References.Look(ref home, "PhobosWorkHome");
        Scribe_Defs.Look(ref good, "PhobosWorkGood");
        Scribe_Values.Look(ref count, "PhobosWorkCount");
        Scribe_Values.Look(ref price, "PhobosWorkPrice");
    }
}

[DefOf]
public static class WorkOfferDefOf
{
    public static LetterDef PhobosRadio_WorkOffer = null!;

    static WorkOfferDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WorkOfferDefOf));
}
