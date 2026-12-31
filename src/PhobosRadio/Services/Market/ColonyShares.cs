using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Who holds a part of the colony: a town, or a whole faction where <see cref="town"/> is null.</summary>
public sealed class ColonyHolder : IExposable
{
    public string key = "", name = "";
    public Settlement? town;
    public Faction? faction;
    public int count, paid;
    /// <summary>Payouts owed to it and not yet paid, and all paid so far.</summary>
    public double owed;
    public int payouts;

    public double PaidEach => count > 0 ? paid / (double)count : 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref count, "PhobosCount");
        Scribe_Values.Look(ref paid, "PhobosPaid");
        Scribe_Values.Look(ref owed, "PhobosOwed");
        Scribe_Values.Look(ref payouts, "PhobosPayouts");
    }
}

/// <summary>A promise to a holder not to arm somebody (SX24).</summary>
public sealed class ArmsPromise : IExposable
{
    public Faction? to, enemy;
    public int until;

    public void ExposeData()
    {
        Scribe_References.Look(ref to, "PhobosTo");
        Scribe_References.Look(ref enemy, "PhobosEnemy");
        Scribe_Values.Look(ref until, "PhobosUntil");
    }
}

/// <summary>Somebody who would buy a part of the colony now: with how much silver to spare, and the account it would come into.</summary>
public sealed record ColonyBuyer(string Key, string Name, Settlement? Town, Faction Faction, double Silver, CreditUnionAccount Account);

/// <summary>
/// The colony's own books and who holds a part of it (Radio 0.631.0; docs/development/world/stock-market.md, slice sx-s7).
/// <para>Cost: nothing per tick. A sum at each trade the player makes, one short line a quadrum, and the holders paid at the turn. Saved: 24 lines of about 25 bytes, and
/// one record for each holder.</para>
/// </summary>
public sealed class GameComponent_PhobosColonyShares : GameComponent
{
    /// <summary>Closed quadrums, newest last; and this one's silver taken in and spent so far.</summary>
    readonly List<ColonyQuadrum> books = new();
    public double takenIn, spent;
    public int killedBefore = -1;
    public List<double> prices = new();
    public List<ColonyHolder> holders = new();
    public List<ArmsPromise> promises = new();
    /// <summary>What refusals have taken off the price; and until which quadrum a breach lasts, with whom (SX25).</summary>
    public float refused;
    public int breachUntil = -1;
    public Faction? breachWith;
    List<string> lines = new();

    public const int Keep = 24;

    public GameComponent_PhobosColonyShares(Game game)
    {
    }

    public static GameComponent_PhobosColonyShares? Current => RememberedPart.Of<GameComponent_PhobosColonyShares>(Verse.Current.Game);

    public IReadOnlyList<ColonyQuadrum> Books => books;

    internal void Close(ColonyQuadrum quadrum)
    {
        books.Add(quadrum);
        while (books.Count > Keep) books.RemoveAt(0);
    }

    internal void Begin(IEnumerable<ColonyQuadrum> past)
    {
        books.Clear();
        books.AddRange(past);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving) lines = books.Select(static each => each.ToLine()).ToList();
        Scribe_Collections.Look(ref lines!, "PhobosColonyShares_Books", LookMode.Value);
        Scribe_Collections.Look(ref prices!, "PhobosColonyShares_Prices", LookMode.Value);
        Scribe_Collections.Look(ref holders!, "PhobosColonyShares_Holders", LookMode.Deep);
        Scribe_Collections.Look(ref promises!, "PhobosColonyShares_Promises", LookMode.Deep);
        Scribe_Values.Look(ref takenIn, "PhobosColonyShares_TakenIn");
        Scribe_Values.Look(ref spent, "PhobosColonyShares_Spent");
        Scribe_Values.Look(ref killedBefore, "PhobosColonyShares_KilledBefore", -1);
        Scribe_Values.Look(ref refused, "PhobosColonyShares_Refused");
        Scribe_Values.Look(ref breachUntil, "PhobosColonyShares_BreachUntil", -1);
        Scribe_References.Look(ref breachWith, "PhobosColonyShares_BreachWith");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Begin((lines ?? new List<string>()).Select(ColonyQuadrum.Parse).OfType<ColonyQuadrum>());
            prices ??= new List<double>();
            holders ??= new List<ColonyHolder>();
            holders.RemoveAll(static each => each == null || each.count <= 0);
            promises ??= new List<ArmsPromise>();
            promises.RemoveAll(static each => each is not { to: not null, enemy: not null });
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit) lines = new List<string>();
    }
}

/// <summary>
/// Shares in the colony itself (SX21 to SX25): what it earns by its own books, who buys a part of it and with what silver, what they are owed, and what those with a tenth
/// or more may ask. The Market window only reads what is here and hands clicks back to it.
/// </summary>
public static class ColonyShares
{
    internal static ColonyShareFigures F => RadioRulesDef.Current.colonyShares;

    public static bool On => RadioMod.Settings.colonyShares && Market.On;

    /// <summary>Whether those who hold more than half can make demands that must be met (SX25): a setting, off.</summary>
    public static bool CanRule => On && RadioMod.Settings.holdersRule;

    internal static GameComponent_PhobosColonyShares? Store => GameComponent_PhobosColonyShares.Current;

    public static IReadOnlyList<ColonyHolder> Holders => Store?.holders ?? (IReadOnlyList<ColonyHolder>)Array.Empty<ColonyHolder>();

    public static int Sold => Holders.Sum(static each => each.count);

    public static bool Ruled => CanRule && ColonyShareRule.Ruled(Sold, F);

    public static bool InBreach => CanRule && Ruled && Store is { } store && store.breachUntil >= GameComponent_PhobosEconomy.QuadrumNow;

    // ---- SX22: the colony's books ----

    /// <summary>What the colony's goods and buildings are worth now, at every home. Never its people.</summary>
    static double Goods() => Find.Maps.Where(static map => map.IsPlayerHome).Sum(static map => (double)map.wealthWatcher.WealthItems + map.wealthWatcher.WealthBuildings);

    /// <summary>
    /// The books begin in a game under way: the game's own daily history of the colony's wealth gives a year's growth back, so a colony has a price at once. What it traded
    /// before is not known and counts as nothing.
    /// </summary>
    static void Begin(GameComponent_PhobosColonyShares store)
    {
        List<float>? Past(string def) => Find.History?.Groups().SelectMany(static group => group.recorders).FirstOrDefault(each => each.def.defName == def)?.records;
        var past = new List<ColonyQuadrum>();
        if (Past("Wealth_Items") is { Count: > 0 } items && Past("Wealth_Buildings") is { } buildings && buildings.Count == items.Count)
        {
            // One entry a day; the quadrum's days gone by are this quadrum's.
            int today = items.Count - 1 - GenDate.DayOfQuadrum(Find.TickManager.TicksAbs, 0f);
            for (int back = 4; back >= 0; back--)
            {
                int day = today - back * GenDate.DaysPerQuadrum;
                if (day >= 0) past.Add(new ColonyQuadrum(0, 0, items[day] + buildings[day], -1)); // who died then is not known, so no bet counts it
            }
        }
        store.Begin(past);
        store.killedBefore = Find.StoryWatcher.statsRecord.colonistsKilled;
    }

    /// <summary>The quadrum ended: the colony's books close, its price is written down and its holders are paid. The books are kept whether or not anything was sold.</summary>
    internal static void Turn()
    {
        if (Store is not { } store) return;
        if (store.killedBefore < 0) Begin(store);
        int killed = Find.StoryWatcher.statsRecord.colonistsKilled;
        store.Close(new ColonyQuadrum(store.takenIn, store.spent, Goods(), Math.Max(0, killed - store.killedBefore)));
        double takenIn = store.takenIn;
        (store.takenIn, store.spent, store.killedBefore) = (0, 0, killed);
        store.refused = Mathf.Max(0f, store.refused - F.refusedPrice / 2f);
        store.promises.RemoveAll(static each => Find.TickManager.TicksGame > each.until);
        store.prices.Add(Price);
        while (store.prices.Count > GameComponent_PhobosColonyShares.Keep) store.prices.RemoveAt(0);
        if (store.holders.Count > 0 && On) PayHolders(store, takenIn);
        if (Seen.Wants("radio.colony-books", null))
            Seen.Note("radio.colony-books", null, store.Books.Count.ToString(), null, new[] { new KeyValuePair<string, double>("earnings", Yearly), new KeyValuePair<string, double>("price", Price), new KeyValuePair<string, double>("takenIn", takenIn) });
    }

    /// <summary>What the colony earns in a year, by its last four closed quadrums.</summary>
    public static double Yearly
    {
        get
        {
            if (Store is not { } store) return 0;
            if (store.killedBefore < 0) Begin(store);
            return ColonyShareRule.Earnings(store.Books);
        }
    }

    /// <summary>One share's price now.</summary>
    public static double Price => ColonyShareRule.Price(Yearly, Store?.refused ?? 0f, F, Market.F);

    /// <summary>What each quadrum pays now for a number of shares, as near as can be said before it ends.</summary>
    public static double PaysAQuadrum(int count) => count / (double)F.shares * Yearly * F.sharedOut / 4.0 * (InBreach ? F.breachTimes : 1f);

    static void PayHolders(GameComponent_PhobosColonyShares store, double takenIn)
    {
        double yearly = Yearly;
        var late = new HashSet<Faction>();
        foreach (ColonyHolder holder in store.holders.ToList())
        {
            if (Gone(holder))
            {
                // Shares of a town that is no more come back to the colony.
                store.holders.Remove(holder);
                Told("PhobosColony_HolderGone".Translate(holder.name.Named("NAME"), holder.count.Named("COUNT")).Resolve(), null, MessageTypeDefOf.NeutralEvent);
                continue;
            }
            if (holder.owed >= 1 && holder.faction is { } still) late.Add(still);
            holder.owed += ColonyShareRule.Due(holder.count, yearly, takenIn, InBreach, F);
        }
        foreach (Faction faction in late) faction.TryAffectGoodwillWith(Faction.OfPlayer, -F.refusedGoodwill);
        int paid = PayOwed(store);
        int left = (int)store.holders.Sum(static each => each.owed);
        if (paid <= 0 && left <= 0) return;
        string text = "PhobosColony_Paid".Translate(paid.Named("SILVER")).Resolve();
        if (left > 0) text += " " + "PhobosColony_PaidShort".Translate(left.Named("LEFT")).Resolve();
        Told(text, null, left > 0 ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.colony-holders-paid", null))
            Seen.Note("radio.colony-holders-paid", null, text, null, new[] { new KeyValuePair<string, double>("paid", paid), new KeyValuePair<string, double>("left", left) });
    }

    static bool Gone(ColonyHolder holder) => holder.faction is not { defeated: false } || holder.key.StartsWith("t") && holder.town is not { Destroyed: false };

    /// <summary>Pays what is owed to every holder from the colony's accounts, the fullest first; what they paid.</summary>
    static int PayOwed(GameComponent_PhobosColonyShares store)
    {
        int paid = 0;
        foreach (CreditUnionAccount account in CreditUnion.Accounts.Where(static each => CreditUnion.Frozen(each) == null).OrderByDescending(static each => each.balance).ToList())
        {
            int free = LedgerRule.Free(account.balance, account.share), from = 0;
            foreach (ColonyHolder holder in store.holders)
            {
                int silver = Math.Min((int)holder.owed, free - from);
                if (silver <= 0) continue;
                holder.owed -= silver;
                holder.payouts += silver;
                from += silver;
            }
            if (from > 0) CreditUnion.Change(account, -from, CreditUnionEntry.HoldersPaid);
            paid += from;
        }
        return paid;
    }

    /// <summary>Silver still owed to all holders.</summary>
    public static int Owed => (int)Holders.Sum(static each => Math.Floor(each.owed));

    public static string? PayRefusal() => Owed <= 0 ? "PhobosColony_NothingOwed".Translate().Resolve()
        : CreditUnion.Accounts.Any(static each => CreditUnion.Frozen(each) == null && LedgerRule.Free(each.balance, each.share) > 0) ? null : "PhobosColony_NoSilver".Translate().Resolve();

    public static string PayNow()
    {
        if (PayRefusal() is { } refused) return refused;
        int paid = PayOwed(Store!);
        return Owed > 0 ? "PhobosColony_PaidPart".Translate(paid.Named("SILVER"), Owed.Named("LEFT")).Resolve() : "PhobosColony_PaidAll".Translate(paid.Named("SILVER")).Resolve();
    }

    // ---- SX21: selling a part ----

    /// <summary>
    /// Who would buy, the richest first (SX21): towns that trade with the colony through one of its accounts, and whole factions by their towns together. What they can spare
    /// is what they had left over in the last year, less what they have in the colony already.
    /// </summary>
    public static List<ColonyBuyer> Buyers()
    {
        var found = new List<ColonyBuyer>();
        if (!On) return found;
        foreach (MarketRow row in Market.Rows.Values)
        {
            if (row.Holder.HostileTo(Faction.OfPlayer) || row.Sellers.FirstOrDefault(static each => CreditUnion.Frozen(each) == null) is not { } account) continue;
            // A faction puts in a fourth of what all its towns had left over, so its towns keep theirs.
            double silver = ShareRule.Yearly(row.Listing.leftovers) * (row.Papers ? 0.25 : 1.0) - (HolderOf(row.Key)?.paid ?? 0);
            if (silver >= 1) found.Add(new ColonyBuyer(row.Key, row.Name, row.Town, row.Holder, silver, account));
        }
        return found.OrderByDescending(static each => each.Silver).ThenBy(static each => each.Name, StringComparer.CurrentCulture).ToList();
    }

    public static ColonyHolder? HolderOf(string key) => Store?.holders.Find(each => each.key == key);

    /// <summary>How many of these it would really sell to this buyer now, for how much, and why not where it can't.</summary>
    public static OrderSum ToSell(ColonyBuyer? buyer, int count)
    {
        double price = Price;
        OrderSum No(string why) => new(count, (int)(count * price), 0, why);
        if (!On) return No("PhobosColony_Off".Translate().Resolve());
        if (price <= 0.005) return No("PhobosColony_RefusedWorthless".Translate().Resolve());
        int may = ColonyShareRule.MaySell(Sold, CanRule, F);
        if (may <= 0) return No("PhobosColony_RefusedMost".Translate(F.mostSold.ToStringPercent().Named("MOST")).Resolve());
        if (buyer == null) return No("PhobosColony_RefusedNobody".Translate().Resolve());
        int moved = Math.Min(Math.Min(count, may), ColonyShareRule.CanBuy(buyer.Silver, price));
        if (moved <= 0) return No("PhobosColony_RefusedPoor".Translate(buyer.Name.Named("NAME"), ((int)buyer.Silver).Named("SILVER"), price.ToString("0").Named("PRICE")).Resolve());
        return new OrderSum(moved, (int)Math.Floor(moved * price), 0, null);
    }

    public static string Sell(ColonyBuyer? buyer, int count)
    {
        OrderSum sum = ToSell(buyer, count);
        if (sum.Refused is { } refused) return refused;
        GameComponent_PhobosColonyShares store = Store!;
        ColonyHolder holder = HolderOf(buyer!.Key) ?? new ColonyHolder { key = buyer.Key, town = buyer.Town };
        if (!store.holders.Contains(holder)) store.holders.Add(holder);
        (holder.name, holder.faction) = (buyer.Name, buyer.Faction);
        holder.count += sum.Count;
        holder.paid += sum.Silver;
        // Their silver comes to the credit union, and so into its vault as well as the account.
        buyer.Account.vault += sum.Silver;
        CreditUnion.Change(buyer.Account, sum.Silver, CreditUnionEntry.OwnSharesSold);
        string text = "PhobosColony_Sold".Translate(sum.Count.Named("COUNT"), buyer.Name.Named("NAME"), sum.Silver.Named("SILVER"), buyer.Account.townName.Named("TOWN")).Resolve();
        if (Ruled) text += " " + "PhobosColony_NowRuled".Translate().Resolve();
        Told(text, buyer.Town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.colony-share-sold", null))
            Seen.Note("radio.colony-share-sold", null, text, null, new[] { new KeyValuePair<string, double>("shares", sum.Count), new KeyValuePair<string, double>("silver", sum.Silver) });
        return text;
    }

    // ---- SX23: buying back ----

    /// <summary>What buying these back from a holder comes to, and why not where it can't.</summary>
    public static OrderSum ToBuyBack(ColonyHolder holder, int count)
    {
        double price = Price;
        count = Math.Min(count, holder.count);
        int cost = Math.Max(count, ShareRule.CostToBuy(count, price, Market.F));
        OrderSum No(string why) => new(count, cost, 0, why);
        if (holder.faction?.HostileTo(Faction.OfPlayer) == true) return No("PhobosColony_BackWar".Translate(holder.name.Named("NAME")).Resolve());
        bool hard = LivingEconomy.Of(holder.town)?.run.Verdict == EconomyVerdict.Recession || holder.town == null && LivingEconomy.Of(holder.faction)?.run.Verdict == EconomyVerdict.Recession;
        if (!ColonyShareRule.WouldSell(price, holder.PaidEach, hard)) return No("PhobosColony_BackWont".Translate(holder.name.Named("NAME"), holder.PaidEach.ToString("0.0").Named("PAID")).Resolve());
        if (PayerOf(cost) == null) return No("PhobosColony_BackShort".Translate(cost.Named("SILVER")).Resolve());
        return new OrderSum(count, cost, 0, null);
    }

    static CreditUnionAccount? PayerOf(int silver) => CreditUnion.Accounts.Where(static each => CreditUnion.Frozen(each) == null).OrderByDescending(static each => LedgerRule.Free(each.balance, each.share))
        .FirstOrDefault(each => LedgerRule.Free(each.balance, each.share) >= silver);

    public static string BuyBack(ColonyHolder holder, int count)
    {
        OrderSum sum = ToBuyBack(holder, count);
        if (sum.Refused is { } refused) return refused;
        CreditUnionAccount account = PayerOf(sum.Silver)!;
        CreditUnion.Change(account, -sum.Silver, CreditUnionEntry.OwnSharesBought);
        holder.paid = holder.count <= sum.Count ? 0 : (int)Math.Round(holder.paid * (1.0 - sum.Count / (double)holder.count));
        holder.count -= sum.Count;
        // What it is still owed stays on its line until paid; with neither, the line goes.
        if (holder.count <= 0)
        {
            if (holder.owed >= 1) PayOwed(Store!);
            Store!.holders.Remove(holder);
        }
        string text = "PhobosColony_Back".Translate(sum.Count.Named("COUNT"), holder.name.Named("NAME"), sum.Silver.Named("SILVER"), account.townName.Named("TOWN")).Resolve();
        Told(text, holder.town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.colony-share-back", null)) Seen.Note("radio.colony-share-back", null, text, null, new[] { new KeyValuePair<string, double>("shares", sum.Count), new KeyValuePair<string, double>("silver", sum.Silver) });
        return text;
    }

    // ---- SX24: what holders ask, and SX25 ----

    /// <summary>What a holder with a tenth or more could truly ask for now: goods it is short of, medicine after a strike, or that the colony arms nobody it is at war with; null for nothing.</summary>
    static (ColonyHolder Holder, Settlement Town, HolderAsk What, SupplyNeed Need, int Worth, Faction? Enemy)? CouldAsk()
    {
        if (!On || Store is not { } store) return null;
        EconomyFigures f = LivingEconomy.F;
        foreach (ColonyHolder holder in store.holders.Where(static each => each.count >= F.shares * F.askFrom && each.faction is { defeated: false } faction && !faction.HostileTo(Faction.OfPlayer)).OrderByDescending(static each => each.count))
        {
            (Settlement Town, SupplyNeed Need, double Worth, int Hits)? worst = null;
            foreach (Settlement town in holder.town != null ? new[] { holder.town } : Find.WorldObjects.Settlements.Where(each => each.Faction == holder.faction))
            {
                if (town.Destroyed || SupplyContracts.Open(town) != null || LivingEconomy.Of(town) is not { } place) continue;
                float share = place.now.days > 0 ? place.now.HarvestShare(f) : 1f;
                if (SupplyContractRule.Ask(SupplyContractRule.Needs(place.now, share, LivingEconomy.PeopleOf(town), f), f) is { } ask && (worst == null || ask.Worth > worst.Value.Worth)) worst = (town, ask.Need, ask.Worth, place.now.hits);
            }
            if (worst is { } need)
                return (holder, need.Town, need.Need == SupplyNeed.Medicine && need.Hits > 0 ? HolderAsk.Help : HolderAsk.Goods, need.Need, Mathf.Clamp((int)need.Worth, F.askLeast, F.askMost), null);
            if (holder.faction is { } own && FactionWars.Listed && store.promises.All(each => each.to != own)
                && Find.FactionManager.AllFactionsVisible.FirstOrDefault(other => other != own && !other.IsPlayer && !other.defeated && !other.HostileTo(Faction.OfPlayer) && FactionWars.AtWar(own, other)) is { } enemy
                && (holder.town ?? Find.WorldObjects.Settlements.FirstOrDefault(each => each.Faction == own)) is { } asks)
                return (holder, asks, HolderAsk.NoArms, 0, 0, enemy);
        }
        return null;
    }

    internal static bool AnyCouldAsk => Find.LetterStack.LettersListForReading.All(static each => each is not ChoiceLetter_PhobosHolderAsks) && CouldAsk() != null;

    internal static bool Ask()
    {
        if (!AnyCouldAsk || CouldAsk() is not { } ask) return false;
        var letter = (ChoiceLetter_PhobosHolderAsks)LetterMaker.MakeLetter(ColonyDefOf.PhobosRadio_HolderAsks);
        letter.Set(ask.Holder, ask.Town, ask.What, ask.Need, ask.Worth, ask.Enemy);
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("radio.holder-asks", null, ask.What.ToString())) Seen.Note("radio.holder-asks", null, ask.Holder.name + ": " + ask.What, ask.What.ToString());
        return true;
    }

    internal static void Agreed(string key, Settlement town, HolderAsk what, SupplyNeed need, int worth, Faction? enemy)
    {
        if (Store is not { } store || HolderOf(key) is not { } holder) return;
        if (what == HolderAsk.NoArms && enemy != null)
        {
            store.promises.Add(new ArmsPromise { to = town.Faction, enemy = enemy, until = Find.TickManager.TicksGame + F.promiseDays * GenDate.TicksPerDay });
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, F.metGoodwill);
            Told("PhobosColony_PromisedArms".Translate(holder.name.Named("NAME"), enemy.Name.Named("ENEMY"), F.promiseDays.Named("DAYS")).Resolve(), town, MessageTypeDefOf.TaskCompletion);
        }
        // Help is given; goods are paid for.
        else SupplyContracts.Accept(town, need, worth, what == HolderAsk.Help ? 0 : worth, Find.TickManager.TicksGame + Mathf.RoundToInt(LivingEconomy.F.supplyDays * GenDate.TicksPerDay));
        if (Seen.Wants("radio.holder-answered", null, "agreed")) Seen.Note("radio.holder-answered", null, holder.name + ": " + what, "agreed");
    }

    /// <summary>An ask is refused, or a promise broken: goodwill and price fall; and where holders rule, the colony is in breach (SX25).</summary>
    internal static void Refused(string key, bool broken = false)
    {
        if (Store is not { } store || HolderOf(key) is not { faction: { } faction } holder) return;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, -(broken ? F.brokenGoodwill : F.refusedGoodwill));
        store.refused = Mathf.Min(F.refusedMost, store.refused + F.refusedPrice * (broken ? 2f : 1f));
        string text = (broken ? "PhobosColony_Broke" : "PhobosColony_Refused").Translate(holder.name.Named("NAME"), Price.ToString("0.0").Named("PRICE")).Resolve();
        if (Ruled)
        {
            (store.breachUntil, store.breachWith) = (GameComponent_PhobosEconomy.QuadrumNow + F.breachQuadrums, faction);
            Find.LetterStack.ReceiveLetter("PhobosColony_BreachLabel".Translate(), "PhobosColony_Breach".Translate(holder.name.Named("NAME"), faction.Name.Named("FACTION"), F.breachTimes.ToString("0.#").Named("TIMES"),
                (F.breachQuadrums * GenDate.DaysPerQuadrum).Named("DAYS")).Resolve(), LetterDefOf.NegativeEvent, holder.town is { Destroyed: false } at ? new LookTargets(at) : LookTargets.Invalid, faction);
        }
        Told(text, holder.town, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.holder-answered", null, Ruled ? "breach" : broken ? "broken" : "refused")) Seen.Note("radio.holder-answered", null, holder.name, Ruled ? "breach" : broken ? "broken" : "refused");
    }

    /// <summary>Whether a faction has stopped trading with the colony over a breach (SX25).</summary>
    internal static bool StopsTrading(Faction? faction) => faction != null && Store is { breachUntil: >= 0 } store && store.breachWith == faction && InBreach;

    /// <summary>A trade is done: its silver joins the colony's books, and arms sold to somebody a holder is at war with break a promise.</summary>
    internal static void Traded(double silver, Faction? with, bool arms)
    {
        if (Store is not { } store) return;
        if (silver > 0) store.takenIn += silver;
        else store.spent -= silver;
        if (!arms || with == null) return;
        foreach (ArmsPromise promise in store.promises.Where(each => each.enemy == with && Find.TickManager.TicksGame <= each.until).ToList())
        {
            store.promises.Remove(promise);
            if (store.holders.Find(each => each.faction == promise.to) is { } holder) Refused(holder.key, broken: true);
        }
    }

    static void Told(string text, WorldObject? place, MessageTypeDef kind)
    {
        Messages.Message(text, place is { Destroyed: false } ? new LookTargets(place) : LookTargets.Invalid, kind, historical: true);
        RadioLog.Add(RadioLogKind.World, text);
    }
}

/// <summary>
/// Counts the silver a trade brought or cost the colony, whoever the trader is, and whether arms were in it (SX22, SX24). What was agreed is read before, since the game clears
/// it, and counted only once the trade is made. Nothing of the trade is changed. Cost: one pass over the window's lines when the player accepts.
/// </summary>
[HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
public static class ColonyTradePatch
{
    public static void Prefix(TradeDeal __instance, out (double Silver, Faction? With, bool Arms) __state)
    {
        __state = default;
        if (TradeSession.giftMode || TradeSession.TradeCurrency != TradeCurrency.Silver) return;
        __instance.UpdateCurrencyCount();
        __state = (__instance.CurrencyTradeable?.CountToTransferToSource ?? 0, TradeSession.trader?.Faction,
            __instance.AllTradeables.Any(static each => each.ActionToDo == TradeAction.PlayerSells && each.HasAnyThing && each.ThingDef is { IsWeapon: true }));
    }

    public static void Postfix(bool __result, bool actuallyTraded, (double Silver, Faction? With, bool Arms) __state)
    {
        if (__result && actuallyTraded) ColonyShares.Traded(__state.Silver, __state.With, __state.Arms);
    }
}

/// <summary>A faction whose holders the colony is in breach with stops trading (SX25): only with "Holders can rule you" on. Cost: one field read where the game asks a trader if it trades.</summary>
[HarmonyPatch(typeof(Settlement_TraderTracker), nameof(Settlement_TraderTracker.CanTradeNow), MethodType.Getter)]
public static class Patch_Settlement_TraderTracker_CanTradeNow_Breach
{
    public static void Postfix(Settlement_TraderTracker __instance, ref bool __result)
    {
        if (__result && ColonyShares.StopsTrading(__instance.settlement?.Faction)) __result = false;
    }
}

/// <summary>The same for that faction's own traders, on the road or at the colony's door (SX25).</summary>
[HarmonyPatch(typeof(Pawn_TraderTracker), nameof(Pawn_TraderTracker.CanTradeNow), MethodType.Getter)]
public static class Patch_Pawn_TraderTracker_CanTradeNow_Breach
{
    public static void Postfix(Pawn ___pawn, ref bool __result)
    {
        if (__result && ColonyShares.StopsTrading(___pawn.Faction)) __result = false;
    }
}

/// <summary>A holder asks the colony for something (SX24): when is any storyteller's, what is what the town is truly short of or afraid of.</summary>
public sealed class IncidentWorker_PhobosHolderAsks : IncidentWorker_PhobosAsk
{
    protected override bool Could(Map home) => ColonyShares.Holders.Count > 0 && ColonyShares.AnyCouldAsk;
    protected override bool Asks(Map home) => ColonyShares.Ask();
}

/// <summary>The breach as a reason a raid may have (SX25). It never makes one, its day or its size.</summary>
public sealed class AttackReasonWorker_Breach : Phobos.Framework.Operations.AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<Phobos.Framework.Operations.AttackMatter> into)
    {
        if (ColonyShares.StopsTrading(faction)) into.Add(new Phobos.Framework.Operations.AttackMatter(Find.TickManager.TicksGame, PlanetTile.Invalid, "PhobosRadioAttackReason_Breach".Translate().Resolve(), Standing: true));
    }
}

/// <summary>What a holder asks, and the colony's answer. Refusing is always open; unanswered, it counts as refused.</summary>
public class ChoiceLetter_PhobosHolderAsks : Phobos.Framework.Kit.ChoiceLetter_PhobosOffer
{
    string key = "";
    Settlement? town;
    Faction? enemy;
    int what, need, worth;
    bool answered;

    public void Set(ColonyHolder holder, Settlement from, HolderAsk asked, SupplyNeed of, int worthOf, Faction? against)
    {
        (key, town, what, need, worth, enemy) = (holder.key, from, (int)asked, (int)of, worthOf, against);
        EndsAt(Find.TickManager.TicksGame + ColonyShares.F.askDays * GenDate.TicksPerDay);
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        Label = "PhobosColony_AskLabel".Translate(holder.name.Named("NAME"));
        string part = (holder.count / (float)ColonyShares.F.shares).ToStringPercent();
        string body = asked switch
        {
            HolderAsk.NoArms => "PhobosColony_AskNoArms".Translate(against!.Name.Named("ENEMY"), ColonyShares.F.promiseDays.Named("DAYS")).Resolve(),
            HolderAsk.Help => "PhobosColony_AskHelp".Translate(from.LabelCap.Named("TOWN"), SupplyContracts.NeedLabel(of).Named("NEED"), worthOf.Named("WORTH"), SupplyContracts.ExamplesOf(of).Named("EXAMPLES")).Resolve(),
            _ => "PhobosColony_AskGoods".Translate(from.LabelCap.Named("TOWN"), SupplyContracts.NeedLabel(of).Named("NEED"), worthOf.Named("WORTH"), SupplyContracts.ExamplesOf(of).Named("EXAMPLES")).Resolve(),
        };
        Text = "PhobosColony_AskOpening".Translate(holder.name.Named("NAME"), part.Named("PART")).Resolve() + "\n\n" + body + "\n\n"
            + (ColonyShares.Ruled ? "PhobosColony_AskMust" : "PhobosColony_AskMay").Translate(holder.name.Named("NAME"), ColonyShares.F.refusedGoodwill.Named("GOODWILL")).Resolve();
    }

    protected override bool StillOpen => !answered && town is { Destroyed: false } && ColonyShares.HolderOf(key) != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            yield return Answer("PhobosColony_AskYes".Translate(), () =>
            {
                answered = true;
                ColonyShares.Agreed(key, town!, (HolderAsk)what, (SupplyNeed)need, worth, enemy);
            }, (HolderAsk)what == HolderAsk.NoArms ? null : SupplyContracts.AcceptRefusal(town));
            yield return Answer("PhobosColony_AskNo".Translate(), () =>
            {
                answered = true;
                ColonyShares.Refused(key);
            });
        }
    }

    public override void Removed()
    {
        base.Removed();
        // Left unanswered until it ran out: that is a no.
        if (answered || !TimeoutPassed) return;
        answered = true;
        ColonyShares.Refused(key);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref key, "PhobosHolderKey", "");
        Scribe_References.Look(ref town, "PhobosHolderTown");
        Scribe_References.Look(ref enemy, "PhobosHolderEnemy");
        Scribe_Values.Look(ref what, "PhobosHolderWhat");
        Scribe_Values.Look(ref need, "PhobosHolderNeed");
        Scribe_Values.Look(ref worth, "PhobosHolderWorth");
        Scribe_Values.Look(ref answered, "PhobosHolderAnswered");
    }
}

[DefOf]
public static class ColonyDefOf
{
    public static LetterDef PhobosRadio_HolderAsks = null!;

    static ColonyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ColonyDefOf));
}
