using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

// What war, conquest and ruin do to the colony's shares (SX11 to SX14). The freeze answers a fact the same day and is told by letter; what becomes of frozen
// shares is an ordinary incident any storyteller may pick while its facts hold; and where none is picked, peace or a year gives them back.
public static partial class Market
{
    /// <summary>Once a day: whether anything held froze, thawed by itself, or is gone with its town.</summary>
    static void FollowHoldings(GameComponent_PhobosMarket store)
    {
        foreach (ShareHolding holding in store.Holdings.ToList())
        {
            if (Gone(holding) is { } why)
            {
                store.Holdings.Remove(holding);
                Letter("PhobosMarket_LostLabel", why, holding, LetterDefOf.NegativeEvent, null);
                store.Changed();
                if (Seen.Wants("radio.market-lost", null)) Seen.Note("radio.market-lost", null, why);
                continue;
            }
            if (holding.freeze == ShareFreeze.None && Row(holding.key) is { } row) holding.lastPrice = row.Price;
            Faction holder = HolderOf(holding)!;
            bool hostile = holder.HostileTo(Faction.OfPlayer), taken = holder != holding.faction;
            ShareFreeze now = taken ? ShareFreeze.Taken : hostile ? ShareFreeze.Hostile : ShareFreeze.None;
            if (holding.freeze == ShareFreeze.None)
            {
                if (now != ShareFreeze.None) Freeze(store, holding, now, holder);
                continue;
            }
            // A town given back to those the shares were bought from, or one conquered while its owners were already at war with the colony.
            if (now != holding.freeze && now != ShareFreeze.None)
            {
                Freeze(store, holding, now, holder);
                continue;
            }
            int quadrums = (Find.TickManager.TicksGame - holding.frozenAt) / GenDate.TicksPerQuadrum;
            if (now == ShareFreeze.None || ShareFates.ByItself(Facts(holding), quadrums, F) != null)
            {
                Thaw(store, new List<ShareHolding> { holding }, 1.0);
                string text = (now == ShareFreeze.None ? "PhobosMarket_Thawed" : "PhobosMarket_ThawedYear").Translate(holding.name.Named("NAME"), holding.count.Named("COUNT"), holder.Name.Named("FACTION")).Resolve();
                Letter("PhobosMarket_ThawedLabel", text, holding, LetterDefOf.PositiveEvent, holder);
                if (Seen.Wants("radio.market-thawed", null)) Seen.Note("radio.market-thawed", null, text, null, new[] { new KeyValuePair<string, double>("quadrums", quadrums) });
            }
        }
    }

    /// <summary>Who has it now: the town's holder, or the faction whose papers they are.</summary>
    static Faction? HolderOf(ShareHolding holding) => holding.town is { Destroyed: false } town ? TownHolders.OfOthers(town) ?? town.Faction : holding.town == null && holding.key.StartsWith("f") ? holding.faction : null;

    /// <summary>Why a holding is worth nothing any more (SX14): its town is gone, or is the colony's own now, or its faction has no town left. Null while it lives.</summary>
    static string? Gone(ShareHolding holding)
    {
        if (holding.key.StartsWith("f"))
            return holding.faction is { defeated: false } faction && Find.WorldObjects.Settlements.Any(town => LivingEconomy.Counts(town) && (TownHolders.OfOthers(town) ?? town.Faction) == faction)
                ? null : "PhobosMarket_LostPapers".Translate(holding.count.Named("COUNT"), holding.name.Named("NAME"), holding.paid.Named("SILVER")).Resolve();
        if (holding.town is not { Destroyed: false } town_)
            return "PhobosMarket_LostTown".Translate(holding.count.Named("COUNT"), holding.name.Named("NAME"), holding.paid.Named("SILVER")).Resolve();
        return town_.Faction is { IsPlayer: true } ? "PhobosMarket_LostOurs".Translate(holding.count.Named("COUNT"), holding.name.Named("NAME")).Resolve()
            : town_.Faction == null ? "PhobosMarket_LostTown".Translate(holding.count.Named("COUNT"), holding.name.Named("NAME"), holding.paid.Named("SILVER")).Resolve() : null;
    }

    static void Freeze(GameComponent_PhobosMarket store, ShareHolding holding, ShareFreeze why, Faction holder)
    {
        (holding.freeze, holding.frozenAt, holding.fate) = (why, Find.TickManager.TicksGame, ShareFate.Held);
        store.Orders.RemoveAll(order => order.key == holding.key);
        store.Changed();
        string text = (why == ShareFreeze.Hostile ? "PhobosMarket_FrozenHostile" : "PhobosMarket_FrozenTaken")
            .Translate(holding.count.Named("COUNT"), holding.name.Named("NAME"), holder.Name.Named("FACTION")).Resolve();
        Letter("PhobosMarket_FrozenLabel", text, holding, LetterDefOf.NegativeEvent, holder);
        if (Seen.Wants("radio.market-frozen", null, why.ToString())) Seen.Note("radio.market-frozen", null, text, why.ToString());
    }

    /// <summary>Frozen shares are the colony's to use again, all of them or a part, with that part of what was set aside.</summary>
    static void Thaw(GameComponent_PhobosMarket store, List<ShareHolding> holdings, double part)
    {
        foreach (ShareHolding holding in holdings)
        {
            if (part < 1)
            {
                int kept = UnityEngine.Mathf.FloorToInt((float)(holding.count * part));
                holding.paid = holding.count > 0 ? (int)(holding.paid * (double)kept / holding.count) : 0;
                holding.count = kept;
            }
            holding.faction = HolderOf(holding) ?? holding.faction;
            holding.owed += holding.setAside * part;
            (holding.setAside, holding.freeze, holding.frozenAt, holding.fate) = (0, ShareFreeze.None, -1, ShareFate.Held);
            if (holding.count <= 0) store.Holdings.Remove(holding);
        }
        store.Changed();
        foreach (IGrouping<CreditUnionAccount?, ShareHolding> group in holdings.GroupBy(static each => PaidInto(each))) PayOwed(group.Key, group.ToList());
    }

    static void Letter(string label, string text, ShareHolding holding, LetterDef kind, Faction? faction)
    {
        Find.LetterStack.ReceiveLetter(label.Translate(holding.name.Named("NAME")), text, kind, holding.town is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid, faction);
        RadioLog.Add(RadioLogKind.World, text);
    }

    // ---- SX12: the fates ----

    /// <summary>An account that works with silver to spare: where a leaver's half price can be paid.</summary>
    static CreditUnionAccount? Payer() => CreditUnion.Accounts.Where(static each => CreditUnion.Frozen(each) == null).OrderByDescending(CreditUnion.Room).FirstOrDefault(static each => CreditUnion.Room(each) > 0);

    /// <summary>The facts a fate stands on, as they are now.</summary>
    static FateFacts Facts(ShareHolding holding)
    {
        Faction? holder = HolderOf(holding);
        EconomyPlace? place = holding.town is { } town ? LivingEconomy.Of(town) : null;
        CreditUnionAccount? there = holding.town is { } held ? CreditUnion.Of(held) : null;
        return new FateFacts(holding.freeze, holding.fate, holder?.HostileTo(Faction.OfPlayer) == true, holder?.def.permanentEnemy == true, Payer() != null, holder != null && Blood(holder),
            place?.now.Damage(Economy) ?? 0, there != null && CreditUnion.Room(there) < holding.count * holding.lastPrice);
    }

    /// <summary>
    /// Whether the quarrel is over blood: within a year the colony attacked a town or caravan of theirs, killed one of their people while at peace (each the game's own
    /// record), or struck a town from afar and was known for it.
    /// </summary>
    static bool Blood(Faction faction)
    {
        HistoryEventsManager past = Find.HistoryEventsManager;
        return past.GetRecentCountWithinTicks(HistoryEventDefOf.AttackedSettlement, GenDate.TicksPerYear, faction) > 0
            || past.GetRecentCountWithinTicks(HistoryEventDefOf.AttackedCaravan, GenDate.TicksPerYear, faction) > 0
            || past.GetRecentCountWithinTicks(HistoryEventDefOf.MemberKilled, GenDate.TicksPerYear, faction) > 0
            || TownPapers.Deeds.Any(deed => deed.kind == PaperDeedKind.Struck && deed.faction == faction.loadID);
    }

    /// <summary>The holdings a fate would fall on: all with one faction, those frozen the longest first; empty where its facts hold for none.</summary>
    static List<ShareHolding> Falls(ShareFate fate)
    {
        List<ShareHolding> could = Holdings.Where(each => each.freeze != ShareFreeze.None && ShareFates.Possible(fate, Facts(each), F)).OrderBy(static each => each.frozenAt).ToList();
        return could.Count == 0 ? could : could.Where(each => HolderOf(each) == HolderOf(could[0])).ToList();
    }

    internal static bool CouldBe(ShareFate fate) => On && Falls(fate).Count > 0;

    /// <summary>A storyteller picked a fate: it falls on every holding with that faction that its facts allow. False when none does after all.</summary>
    internal static bool Decide(ShareFate fate)
    {
        if (!On || Store is not { } store || Falls(fate) is not { Count: > 0 } holdings) return false;
        ShareHolding first = holdings[0];
        Faction holder = HolderOf(first)!;
        string names = holdings.Select(static each => "PhobosMarket_FateEach".Translate(each.count.Named("COUNT"), each.name.Named("NAME")).Resolve()).ToCommaList(useAnd: true);
        int paid = holdings.Sum(static each => each.paid);
        string text = ("PhobosMarket_Fate" + fate).Translate(holder.Name.Named("FACTION"), names.Named("SHARES"), paid.Named("SILVER")).Resolve();
        switch (fate)
        {
            case ShareFate.MayLeave:
                foreach (ShareHolding holding in holdings) holding.fate = ShareFate.MayLeave;
                break;
            case ShareFate.HonouredFull:
                Thaw(store, holdings, 1.0);
                break;
            case ShareFate.HonouredHalf:
                Thaw(store, holdings, F.halfHonoured);
                break;
            default:
                store.Holdings.RemoveAll(holdings.Contains);
                break;
        }
        store.Changed();
        Letter("PhobosMarket_FateLabel" + fate, text, first, fate switch
        {
            ShareFate.HonouredFull => LetterDefOf.PositiveEvent,
            ShareFate.MayLeave or ShareFate.HonouredHalf => LetterDefOf.NeutralEvent,
            _ => LetterDefOf.NegativeEvent,
        }, holder);
        if (Seen.Wants("radio.market-fate", null, fate.ToString())) Seen.Note("radio.market-fate", null, text, fate.ToString(), new[] { new KeyValuePair<string, double>("holdings", holdings.Count) });
        return true;
    }

    /// <summary>What leaving at half the price would bring now, and through which account; why not where it can't be done.</summary>
    public static (int Silver, CreditUnionAccount? Account, string? Refused) ToLeave(ShareHolding holding)
    {
        if (holding.fate != ShareFate.MayLeave) return (0, null, "PhobosMarket_RefusedNoLeave".Translate(holding.name.Named("NAME")).Resolve());
        int silver = UnityEngine.Mathf.FloorToInt((float)(holding.count * (Row(holding.key)?.Price ?? holding.lastPrice) * F.leavingShare));
        if (Payer() is not { } account) return (silver, null, "PhobosMarket_RefusedNoPayer".Translate().Resolve());
        return CreditUnion.Room(account) < silver ? (silver, account, "PhobosMarket_RefusedPayerShort".Translate(account.townName.Named("TOWN"), CreditUnion.Room(account).Named("ROOM")).Resolve()) : (silver, account, null);
    }

    /// <summary>Leaves at half the price: the shares and what was set aside for them are gone, and the silver is in the account that paid.</summary>
    public static string Leave(ShareHolding holding)
    {
        (int silver, CreditUnionAccount? account, string? refused) = ToLeave(holding);
        if (refused != null || account == null || Store is not { } store) return refused ?? "";
        store.Holdings.Remove(holding);
        if (silver > 0) CreditUnion.Change(account, silver, CreditUnionEntry.SharesSold);
        store.Changed();
        string text = "PhobosMarket_LeftHalf".Translate(holding.count.Named("COUNT"), holding.name.Named("NAME"), silver.Named("SILVER"), account.townName.Named("TOWN")).Resolve();
        Told(text, account.town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.market-left-half", null)) Seen.Note("radio.market-left-half", null, text, null, new[] { new KeyValuePair<string, double>("silver", silver) });
        return text;
    }
}

/// <summary>
/// What becomes of frozen shares (SX12; the owner's word of 31 Dec 2026: "multiple options, perhaps determined by the storyteller"): each fate an ordinary small event any
/// storyteller may pick, and only while its facts hold for something the colony holds. How often each comes is its Def's chance (Defs/Radio/Market.xml).
/// </summary>
public abstract class IncidentWorker_PhobosShareFate : IncidentWorker_PhobosAsk
{
    protected abstract ShareFate Fate { get; }
    protected sealed override bool Could(Map home) => Market.CouldBe(Fate);
    protected sealed override bool Asks(Map home) => Market.Decide(Fate);
}

public sealed class IncidentWorker_PhobosSharesMayLeave : IncidentWorker_PhobosShareFate { protected override ShareFate Fate => ShareFate.MayLeave; }
public sealed class IncidentWorker_PhobosSharesSeized : IncidentWorker_PhobosShareFate { protected override ShareFate Fate => ShareFate.Seized; }
public sealed class IncidentWorker_PhobosSharesHonoured : IncidentWorker_PhobosShareFate { protected override ShareFate Fate => ShareFate.HonouredFull; }
public sealed class IncidentWorker_PhobosSharesHalfHonoured : IncidentWorker_PhobosShareFate { protected override ShareFate Fate => ShareFate.HonouredHalf; }
public sealed class IncidentWorker_PhobosSharesStruckOut : IncidentWorker_PhobosShareFate { protected override ShareFate Fate => ShareFate.StruckOut; }
