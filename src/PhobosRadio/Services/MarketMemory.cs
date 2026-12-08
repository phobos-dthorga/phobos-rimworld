using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A market that remembers what the colony buys (Radio 0.345.0; docs/development/mail-and-data-connections.md, MD17 #4, the owner's card of 8 Dec 2026: all three
/// parts). Goods ordered from a town (MD17) are counted for a while: a town whose orders took most of a good says on the trade net it is short of it, its
/// neighbours sell that good a little dearer, and a town the colony keeps ordering from counts it a regular, with a little off its prices and a call now and then
/// with what it has. The sums are D'thorga Framework's <see cref="MarketMemoryRule"/>.
/// <para>Cost: nothing per tick. Placing an order notes its goods once. <b>Once a game day</b>, one pass over the counts (a handful of towns) works out who is short,
/// who is dearer and who is a regular; the trade window's price patch then asks one dictionary, and returns at once while nothing is remembered. Saved: per town,
/// the goods counted and until when, and the dates of its deals.</para>
/// </summary>
public static class MarketMemory
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    static GameComponent_PhobosMarketMemory? Store => GameComponent_PhobosMarketMemory.Current;

    static bool On => RadioMod.Settings.marketsRemember;

    /// <summary>An order has taken goods from a town's shop: what of each good, and how much the shop held of it before.</summary>
    internal static void Ordered(Settlement town, IEnumerable<(ThingDef Def, int Count, int HeldBefore)> goods)
    {
        if (!On || Store is not { } store) return;
        int now = Find.TickManager.TicksGame;
        int until = now + (int)(Rules.marketMemoryDays * GenDate.TicksPerDay);
        foreach ((ThingDef def, int count, int heldBefore) in goods) store.Note(town, def, count, heldBefore, until);
        store.Deal(town, now);
    }

    /// <summary>What orders have left this town short of, as the last daily pass found it: empty while nothing is remembered.</summary>
    public static IEnumerable<ThingDef> ShortAt(Settlement town) =>
        On && Store is { } store && store.shortNow.TryGetValue(town, out HashSet<ThingDef>? goods) ? goods : Enumerable.Empty<ThingDef>();

    /// <summary>Whether the colony is this town's regular now.</summary>
    public static bool IsRegular(Settlement town) => On && Store is { } store && store.RegularUntil(town) > Find.TickManager.TicksGame;

    /// <summary>
    /// The factor this town's prices take when the colony buys a good: dearer where its neighbours are short of it, a little less for a regular. 1 while nothing
    /// is remembered. Used when ordering (MD17's price for one) and in the town's own trade window.
    /// </summary>
    public static float BuyFactor(Settlement town, ThingDef def)
    {
        if (!On || Store is not { } store || !store.Any) return 1f;
        float factor = store.dearer.TryGetValue(town, out Dictionary<ThingDef, float>? goods) && goods.TryGetValue(def, out float rise) ? rise : 1f;
        if (IsRegular(town)) factor *= MarketMemoryRule.RegularFactor(Rules.marketRegularDiscount);
        return factor;
    }

    /// <summary>The trade window's buying price at a town, by <see cref="BuyFactor"/>. Every other price as it was: an order's goods keep the price agreed.</summary>
    internal static float BuyPrice(Tradeable row, float price)
    {
        if (!On || Store is not { Any: true } || TradeSession.trader is not Settlement town || row.ThingDef is not { } def) return price;
        if (row.thingsTrader.Count > 0 && TownGoods.OrderOf(row.thingsTrader[0]) != null) return price;
        return price * BuyFactor(town, def);
    }

    /// <summary>Once a game day: who is short, who is dearer, who is a regular; and a regular's call when it is due.</summary>
    internal static void Daily(GameComponent_PhobosMarketMemory store)
    {
        int now = Find.TickManager.TicksGame;
        store.Prune(now);
        store.shortNow.Clear();
        store.dearer.Clear();
        foreach (MarketCount count in store.counts)
        {
            if (count.town is not { Destroyed: false } town || count.def == null || !MarketMemoryRule.Short(count.ordered, count.heldBefore, Rules.marketShortShare)) continue;
            if (!store.shortNow.TryGetValue(town, out HashSet<ThingDef>? goods)) store.shortNow[town] = goods = new HashSet<ThingDef>();
            goods.Add(count.def);
        }
        if (store.shortNow.Count > 0)
        {
            foreach (Settlement other in Find.WorldObjects.Settlements)
            {
                if (other.Faction is not { IsPlayer: false } || other.trader == null) continue;
                Dictionary<ThingDef, int>? near = null;
                foreach ((Settlement town, HashSet<ThingDef> goods) in store.shortNow)
                {
                    if (town == other || WorldPlaces.TilesApart(town.Tile, other.Tile) > Rules.marketNeighbourTiles) continue;
                    near ??= new Dictionary<ThingDef, int>();
                    foreach (ThingDef def in goods) near[def] = near.TryGetValue(def, out int n) ? n + 1 : 1;
                }
                if (near == null) continue;
                store.dearer[other] = near.ToDictionary(static pair => pair.Key,
                    pair => MarketMemoryRule.NeighbourFactor(pair.Value, Rules.marketNeighbourRise, Rules.marketNeighbourRiseMost));
            }
        }
        int window = (int)(Rules.marketRegularWindowDays * GenDate.TicksPerDay);
        foreach (MarketDeals deals in store.deals.ToList())
        {
            if (deals.town is not { Destroyed: false } town) continue;
            int recent = deals.at.Count(at => now - at <= window);
            if (deals.regularUntil <= now && MarketMemoryRule.Regular(recent, Rules.marketRegularDeals))
            {
                deals.regularUntil = now + (int)(Rules.marketRegularDays * GenDate.TicksPerDay);
                deals.nextCall = now + GenDate.TicksPerQuadrum;
                string text = "PhobosRadioMarket_Regular".Translate(town.LabelCap.Named("TOWN"), recent.Named("DEALS"),
                    UnityEngine.Mathf.RoundToInt(Rules.marketRegularDiscount * 100f).Named("PERCENT"), ((int)Rules.marketRegularDays).Named("DAYS")).Resolve();
                Messages.Message(text, new LookTargets(town), MessageTypeDefOf.PositiveEvent, historical: true);
                RadioLog.Add(RadioLogKind.Diplomacy, text);
                if (Seen.Wants("radio.market-memory", null, "regular")) Seen.Note("radio.market-memory", null, town.LabelCap, "regular");
            }
            else if (deals.regularUntil > now && deals.nextCall <= now) CallWithOffer(deals, town, now);
        }
        if (store.dearer.Count > 0 && Seen.Wants("radio.market-memory", null, "dearer"))
            Seen.Note("radio.market-memory", null, string.Join(", ", store.shortNow.Keys.Select(static town => town.LabelCap.ToString())), "dearer",
                new[] { new KeyValuePair<string, double>("dearer towns", store.dearer.Count) });
    }

    /// <summary>A regular's call, once a quadrum while it lasts: heard only where a home's stations reach the town, else it waits for the next day.</summary>
    static void CallWithOffer(MarketDeals deals, Settlement town, int now)
    {
        Map? home = Find.Maps.FirstOrDefault(map => map.IsPlayerHome && RadioDiplomacy.InReach(map).Any(link => link.Settlement == town));
        if (home == null || RadioTradeNet.CallOut(town, Rules) is not { } said) return;
        deals.nextCall = now + GenDate.TicksPerQuadrum;
        string text = "PhobosRadioMarket_Offer".Translate(town.LabelCap.Named("TOWN"), said.Plenty.Named("PLENTY")).Resolve();
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.NeutralEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.market-memory", null, "offer")) Seen.Note("radio.market-memory", null, town.LabelCap, "offer");
    }
}

/// <summary>So much of a good ordered from a town, against what its shop held before, remembered until a day (MD17 #4). Saved.</summary>
public sealed class MarketCount : IExposable
{
    public Settlement? town;
    public ThingDef? def;
    public int ordered, heldBefore, until;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Defs.Look(ref def, "PhobosDef");
        Scribe_Values.Look(ref ordered, "PhobosOrdered");
        Scribe_Values.Look(ref heldBefore, "PhobosHeldBefore");
        Scribe_Values.Look(ref until, "PhobosUntil");
    }
}

/// <summary>When the colony dealt with a town, and whether it is its regular (MD17 #4). Saved.</summary>
public sealed class MarketDeals : IExposable
{
    public Settlement? town;
    public List<int> at = new();
    public int regularUntil, nextCall;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Collections.Look(ref at, "PhobosAt", LookMode.Value);
        Scribe_Values.Look(ref regularUntil, "PhobosRegularUntil");
        Scribe_Values.Look(ref nextCall, "PhobosNextCall");
        at ??= new List<int>();
    }
}

/// <summary>The market's memory (Radio 0.345.0, MD17 #4). Saved under PhobosRadio_Market. Cost: once a game day while anything is remembered; nothing otherwise.</summary>
public class GameComponent_PhobosMarketMemory : GameComponent
{
    internal List<MarketCount> counts = new();
    internal List<MarketDeals> deals = new();
    /// <summary>Worked out once a day; never saved (made again on the first day after a load).</summary>
    internal readonly Dictionary<Settlement, HashSet<ThingDef>> shortNow = new();
    internal readonly Dictionary<Settlement, Dictionary<ThingDef, float>> dearer = new();

    public GameComponent_PhobosMarketMemory(Game game) { }

    public static GameComponent_PhobosMarketMemory? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosMarketMemory>();

    /// <summary>Whether anything changes a price now: the trade window's patch returns at once while not.</summary>
    public bool Any => dearer.Count > 0 || deals.Any(static d => d.regularUntil > Find.TickManager.TicksGame);

    internal void Note(Settlement town, ThingDef def, int count, int heldBefore, int until)
    {
        MarketCount? found = counts.Find(c => c.town == town && c.def == def);
        if (found == null) counts.Add(new MarketCount { town = town, def = def, ordered = count, heldBefore = heldBefore, until = until });
        else
        {
            // The first order's stock is the measure: later orders add to what was taken from it.
            found.ordered += count;
            found.until = until;
        }
    }

    internal void Deal(Settlement town, int now)
    {
        MarketDeals? found = deals.Find(d => d.town == town);
        if (found == null) deals.Add(found = new MarketDeals { town = town });
        found.at.Add(now);
    }

    internal int RegularUntil(Settlement town) => deals.Find(d => d.town == town)?.regularUntil ?? 0;

    internal void Prune(int now)
    {
        counts.RemoveAll(c => c.town is not { Destroyed: false } || c.def == null || c.until < now);
        int window = (int)(RadioRulesDef.Current.marketRegularWindowDays * GenDate.TicksPerDay);
        foreach (MarketDeals d in deals) d.at.RemoveAll(at => now - at > window);
        deals.RemoveAll(d => d.town is not { Destroyed: false } || (d.at.Count == 0 && d.regularUntil < now));
    }

    public override void GameComponentTick()
    {
        if ((counts.Count == 0 && deals.Count == 0) || Find.TickManager.TicksGame % GenDate.TicksPerDay != 0) return;
        MarketMemory.Daily(this);
    }

    public override void FinalizeInit()
    {
        // The day's working-out is not saved: made again at once, so a load does not wait a day for its prices.
        if (counts.Count > 0 || deals.Count > 0) MarketMemory.Daily(this);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref counts, "PhobosRadio_MarketCounts", LookMode.Deep);
        Scribe_Collections.Look(ref deals, "PhobosRadio_MarketDeals", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            counts ??= new List<MarketCount>();
            deals ??= new List<MarketDeals>();
            counts.RemoveAll(static c => c == null || c.town == null || c.def == null);
            deals.RemoveAll(static d => d == null || d.town == null);
        }
    }
}
