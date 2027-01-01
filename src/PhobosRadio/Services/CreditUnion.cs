using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The town credit union (Radio 0.342.0; docs/development/mail-and-data-connections.md, MD18, with the owner's cards of 8 Dec 2026). The colony
/// <b>joins</b> a town's credit union, at a town that knows it by letter (MA14), with a joining share that stays until it leaves. Silver is
/// paid in and taken out by a caravan of the colony's at the town: paid in, it leaves the caravan and is only a figure in the town's books, so
/// it is out of the colony's wealth and out of a raider's reach. The colony knows its balance <b>as of the last statement</b> that reached it:
/// the credit union writes after every change and with each quarter's dividend, and the letter comes by radio where there is a way, else by
/// road. When a town falls, the faction's nearest other town honours part of the account (more when the town trusted the colony) and the
/// rest is lost (the owner's card).
/// <para>Cost: nothing per tick. Once a game hour, a look at the statements on their way (a handful at most) while any account is open;
/// once a day, the dividend and the towns' fates. The Ledger page draws only while open, from saved figures. Saved: one small record per
/// account, its last 40 entries and its statements on their way.</para>
/// </summary>
public static partial class CreditUnion
{
    /// <summary>The tie a town must have with the colony before the colony may join (MA14, "known").</summary>
    public const int JoinFrom = 1;
    /// <summary>The tie a town must have before it lets the colony pay an order ahead from its account (MA14, "familiar").</summary>
    public const int PayAheadFrom = 2;
    /// <summary>How many entries an account keeps for its page.</summary>
    public const int KeepEntries = 40;

    static RadioRulesDef Rules => RadioRulesDef.Current;

    static GameComponent_PhobosCreditUnion? Store => GameComponent_PhobosCreditUnion.Current;

    public static IReadOnlyList<CreditUnionAccount> Accounts => Store?.Accounts ?? (IReadOnlyList<CreditUnionAccount>)System.Array.Empty<CreditUnionAccount>();

    public static CreditUnionAccount? Of(Settlement town) => Store?.Accounts.FirstOrDefault(account => account.town == town);

    /// <summary>The colony's caravan at the town, if one is there to pay in or take out.</summary>
    public static Caravan? CaravanAt(Settlement town) =>
        Find.WorldObjects.Caravans.FirstOrDefault(caravan => caravan.Faction == Faction.OfPlayer && caravan.Tile == town.Tile);

    public static int SilverIn(Caravan caravan) =>
        CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == ThingDefOf.Silver).Sum(thing => thing.stackCount);

    // ---- Refusals: every one says why ----

    /// <summary>Why the colony cannot deal with this town's credit union at all; null when it can.</summary>
    public static string? Refusal(Settlement town)
    {
        if (!RadioMod.Settings.creditUnions) return "PhobosRadioBank_Off".Translate().Resolve();
        if (town is not { Destroyed: false } || town.Faction is not { IsPlayer: false } faction) return "PhobosRadioBank_NoTown".Translate().Resolve();
        if (faction.HostileTo(Faction.OfPlayer)) return "PhobosRadioBank_Hostile".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>
    /// Why an account is frozen now (MD18 slice C, the owner's card of 9 Dec 2026: "hostile, besieged, or while there's no radio path"), or
    /// null: no deposits, withdrawals, transfers, payments ahead or dividends while it is, and the account is kept, not lost. Besieged is the living
    /// economy's (Radio 0.367.0, EC5). "No radio path" is read as no way for mail between the colony and the town.
    /// </summary>
    public static string? Frozen(CreditUnionAccount account)
    {
        // Asked by windows every frame: worked out at most every 250 ticks (finding a way for mail is not free). Not saved.
        int now = Find.TickManager.TicksGame;
        if (now - account.frozenAt < GenTicks.TickRareInterval && now >= account.frozenAt) return account.frozenWhy;
        account.frozenAt = now;
        account.frozenWhy = FrozenNow(account);
        if (account.frozenWhy != null && Seen.Wants("radio.credit-union", null, "frozen"))
            Seen.Note("radio.credit-union", null, account.townName + ": " + account.frozenWhy, "frozen");
        return account.frozenWhy;
    }

    static string? FrozenNow(CreditUnionAccount account)
    {
        if (account.town is not { Destroyed: false } town) return null;
        if (town.Faction is { } faction && faction.HostileTo(Faction.OfPlayer)) return "PhobosRadioBank_FrozenHostile".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (LivingEconomy.Besieged(town)) return "PhobosRadioBank_FrozenBesieged".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (Home(account) is { } home && SatelliteMail.NoWayAtAll(home, town) != null) return "PhobosRadioBank_FrozenNoWay".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>Why the colony cannot join here; null when it can.</summary>
    public static string? JoinRefusal(Settlement town, Caravan? caravan)
    {
        if (JoinAnyRefusal(town) is { } refused) return refused;
        if (caravan == null) return "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (SilverIn(caravan) < Rules.creditUnionShare) return "PhobosRadioBank_ShareShort".Translate(Rules.creditUnionShare.Named("SHARE")).Resolve();
        return null;
    }

    /// <summary>Why the colony cannot join here in any way: off, no town, hostile, already a member, or not known by letter. Null when it can.</summary>
    static string? JoinAnyRefusal(Settlement town)
    {
        if (Refusal(town) is { } refused) return refused;
        if (Of(town) != null) return "PhobosRadioBank_Member".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (!LedgerRule.CloseEnough(TownPost.Stage(town), JoinFrom)) return "PhobosRadioBank_NotKnown".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (Store?.Transfers.Any(each => each.joinTown == town) == true) return "PhobosRadioBank_JoinOnWay".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>Why this much cannot be paid in or taken out now; null when it can.</summary>
    public static string? MoveRefusal(Settlement town, Caravan? caravan, int amount, bool payIn)
    {
        if (Refusal(town) is { } refused) return refused;
        if (Of(town) is not { } account) return "PhobosRadioBank_NotMember".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if ((payIn ? Frozen(account) : OutHold(account)) is { } frozen) return frozen;
        if (caravan == null) return "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (amount <= 0) return "PhobosRadioBank_NoAmount".Translate().Resolve();
        if (payIn && SilverIn(caravan) < amount) return "PhobosRadioBank_CaravanShort".Translate(SilverIn(caravan).Named("SILVER")).Resolve();
        if (!payIn && LedgerRule.Free(account.balance, account.share) < amount)
            return "PhobosRadioBank_AccountShort".Translate(LedgerRule.Free(account.balance, account.share).Named("FREE"), account.share.Named("SHARE")).Resolve();
        return null;
    }

    // ---- What the colony does ----

    /// <summary>Joins: the share leaves the caravan into the account. Returns what happened, or why not.</summary>
    public static string Join(Settlement town, Caravan? caravan)
    {
        if (JoinRefusal(town, caravan) is { } refused) return refused;
        int share = Rules.creditUnionShare;
        Take(caravan!, share);
        var account = new CreditUnionAccount(Store!.NextId(), town, caravan!.Tile, share);
        account.vault += share;
        Store.Add(account);
        PhobosMail.Know(SenderKey(town), SenderName(town));
        Change(account, share, CreditUnionEntry.Joined);
        string text = "PhobosRadioBank_Joined".Translate(town.LabelCap.Named("TOWN"), share.Named("SHARE")).Resolve();
        Told(text, town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.credit-union", null, "joined")) Seen.Note("radio.credit-union", null, town.LabelCap + ": " + share, "joined");
        return text;
    }

    // ---- Joining by letter, and deposits with a courier (the rest of slice C, the owner's cards of 9 Dec 2026) ----

    /// <summary>Why the colony cannot join on a promise here: only a town at "familiar" or closer lets it (the share comes from the first deposits).</summary>
    public static string? JoinOnPromiseRefusal(Settlement town)
    {
        if (JoinAnyRefusal(town) is { } refused) return refused;
        if (!LedgerRule.CloseEnough(TownPost.Stage(town), PayAheadFrom)) return "PhobosRadioBank_NotFamiliar".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>Joins on a promise: the account opens empty, and the share is the first silver paid in (nothing is free until it is there).</summary>
    public static string JoinOnPromise(Settlement town)
    {
        if (JoinOnPromiseRefusal(town) is { } refused) return refused;
        var account = Open(town);
        Change(account, 0, CreditUnionEntry.Joined);
        string text = "PhobosRadioBank_JoinedOnPromise".Translate(town.LabelCap.Named("TOWN"), account.share.Named("SHARE")).Resolve();
        Told(text, town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.credit-union", null, "joined on promise")) Seen.Note("radio.credit-union", null, town.LabelCap, "joined on promise");
        return text;
    }

    /// <summary>Why the colony cannot join here with the share sent from another account; null when it can.</summary>
    public static string? JoinByTransferRefusal(CreditUnionAccount from, Settlement town)
    {
        if (JoinAnyRefusal(town) is { } refused) return refused;
        if (from.town is not { Destroyed: false }) return "PhobosRadioBank_NoTown".Translate().Resolve();
        if (OutHold(from) is { } frozen) return frozen;
        int share = Rules.creditUnionShare, fee = FeeTo(from, town.Tile, share);
        if (!LedgerRule.CanPay(from.balance, from.share, share, fee))
            return "PhobosRadioBank_TransferShort".Translate(share.Named("AMOUNT"), fee.Named("FEE"), LedgerRule.Free(from.balance, from.share).Named("FREE")).Resolve();
        return null;
    }

    /// <summary>Joins by letter, the share sent from another account as a transfer: the account opens when it lands.</summary>
    public static string JoinByTransfer(CreditUnionAccount from, Settlement town)
    {
        if (JoinByTransferRefusal(from, town) is { } refused) return refused;
        int share = Rules.creditUnionShare, fee = FeeTo(from, town.Tile, share);
        Change(from, -(share + fee), CreditUnionEntry.TransferOut);
        var transfer = new CreditUnionTransfer(Store!.NextId(), from, town, share, fee, 0) { journey = Journey(from.tile, town.Tile), joinTown = town };
        Store.AddTransfer(transfer);
        Instruct(transfer);
        string text = "PhobosRadioBank_JoinSent".Translate(share.Named("SHARE"), fee.Named("FEE"), from.townName.Named("FROM"), town.LabelCap.Named("TOWN")).Resolve();
        Told(text, town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "join by transfer")) Seen.Note("radio.credit-union", null, from.townName + " → " + town.LabelCap, "join by transfer");
        return text;
    }

    /// <summary>A trader of the town's faction visiting one of the colony's homes now, to carry silver to the town's credit union; null when none is.</summary>
    public static Pawn? CourierFor(Settlement town) =>
        town.Faction is not { } faction || faction.HostileTo(Faction.OfPlayer) ? null
            : Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(map => map.mapPawns.SpawnedPawnsInFaction(faction))
                .FirstOrDefault(static pawn => pawn.TraderKind != null && !pawn.Downed && !pawn.Dead);

    /// <summary>The colony's own silver on a map: not forbidden, in storage or the home area. What a courier can be handed.</summary>
    static List<Thing> SilverOn(Map map) => map.listerThings.ThingsOfDef(ThingDefOf.Silver)
        .Where(thing => !thing.IsForbidden(Faction.OfPlayer) && (thing.IsInAnyStorage() || map.areaManager.Home[thing.Position])).ToList();

    public static int SilverHome(Pawn courier) => SilverOn(courier.Map).Sum(static thing => thing.stackCount);

    /// <summary>Why this much cannot go with the courier now: to deposit, or, not a member yet, to join (at least the share). Null when it can.</summary>
    public static string? CourierRefusal(Settlement town, int amount)
    {
        if (Refusal(town) is { } refused) return refused;
        if (CourierFor(town) is not { } courier) return "PhobosRadioBank_NoCourier".Translate((town.Faction?.Name ?? town.LabelCap).Named("FACTION")).Resolve();
        if (Of(town) is { } account)
        {
            if (Frozen(account) is { } frozen) return frozen;
        }
        else
        {
            if (JoinAnyRefusal(town) is { } join) return join;
            if (amount < Rules.creditUnionShare) return "PhobosRadioBank_ShareShort".Translate(Rules.creditUnionShare.Named("SHARE")).Resolve();
        }
        if (amount <= 0) return "PhobosRadioBank_NoAmount".Translate().Resolve();
        if (SilverHome(courier) < amount) return "PhobosRadioBank_HomeShort".Translate(SilverHome(courier).Named("SILVER")).Resolve();
        return null;
    }

    /// <summary>
    /// Hands silver to the town's visiting trader, to carry to its credit union at a caravan's pace: a deposit, or the share and the rest to join.
    /// The owner's card ("its own traders, risky"): the road's ambush is rolled now, as for a trader the radio calls; robbed, the silver is lost
    /// with a letter when it would have come.
    /// </summary>
    public static string SendWithCourier(Settlement town, int amount)
    {
        if (CourierRefusal(town, amount) is { } refused) return refused;
        Pawn courier = CourierFor(town)!;
        Map map = courier.Map;
        Stacks.Spend(SilverOn(map), amount);
        (int ambush, Faction? by) = RadioDiplomacy.Ambush(map);
        CreditUnionAccount? account = Of(town);
        var transfer = new CreditUnionTransfer(Store!.NextId(), map, town, amount, account)
            { journey = Journey(map.Tile, town.Tile), robbedBy = ambush == 2 ? by?.Name ?? "" : null };
        transfer.arrive = transfer.sent + transfer.journey;
        Store.AddTransfer(transfer);
        string text = "PhobosRadioBank_CourierSent".Translate(courier.LabelShort.Named("COURIER"), amount.Named("AMOUNT"), town.LabelCap.Named("TOWN"),
            transfer.journey.ToStringTicksToPeriod().Named("TIME")).Resolve();
        Told(text, town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", courier, "courier sent"))
            Seen.Note("radio.credit-union", courier, town.LabelCap + ": " + amount, "courier sent", new[] { new KeyValuePair<string, double>("silver", amount) });
        return text;
    }

    /// <summary>Opens an empty account at the town, its share owed until paid in.</summary>
    static CreditUnionAccount Open(Settlement town)
    {
        var account = new CreditUnionAccount(Store!.NextId(), town, town.Tile, Rules.creditUnionShare);
        Store.Add(account);
        PhobosMail.Know(SenderKey(town), SenderName(town));
        return account;
    }

    /// <summary>A courier's silver, or a joining share sent by transfer, has come to the town (or not).</summary>
    static void CourierOrJoinCame(CreditUnionTransfer transfer)
    {
        if (transfer.robbedBy != null)
        {
            string lost = "PhobosRadioBank_CourierRobbed".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TOWN"),
                (transfer.robbedBy.Length > 0 ? transfer.robbedBy : "PhobosRadioBank_Raiders".Translate().Resolve()).Named("BY")).Resolve();
            Find.LetterStack.ReceiveLetter("PhobosRadioBank_CourierRobbedLabel".Translate(transfer.toName.Named("TOWN")), lost, LetterDefOf.NegativeEvent);
            RadioLog.Add(RadioLogKind.Diplomacy, lost);
            if (Seen.Wants("radio.credit-union", null, "courier robbed")) Seen.Note("radio.credit-union", null, transfer.toName + ": " + transfer.amount, "courier robbed");
            return;
        }
        Settlement? town = transfer.joinTown ?? Store?.Accounts.FirstOrDefault(each => each.id == transfer.toId)?.town;
        CreditUnionAccount? account = town != null ? Of(town) : null;
        string text;
        if (account == null && town is { Destroyed: false } && transfer.joinTown != null && Refusal(town) == null)
        {
            account = Open(town);
            account.vault += transfer.amount;
            Change(account, transfer.amount, CreditUnionEntry.Joined);
            text = "PhobosRadioBank_JoinedByLetter".Translate(town.LabelCap.Named("TOWN"), transfer.amount.Named("AMOUNT")).Resolve();
            if (Seen.Wants("radio.credit-union", null, "joined by letter")) Seen.Note("radio.credit-union", null, town.LabelCap + ": " + transfer.amount, "joined by letter");
        }
        else if (account != null)
        {
            account.vault += transfer.amount;
            Change(account, transfer.amount, CreditUnionEntry.PaidIn);
            text = "PhobosRadioBank_CourierCame".Translate(transfer.amount.Named("AMOUNT"), account.townName.Named("TOWN"), account.balance.Named("BALANCE")).Resolve();
            if (Seen.Wants("radio.credit-union", null, "courier came")) Seen.Note("radio.credit-union", null, account.townName + ": " + transfer.amount, "courier came");
        }
        else if (Store?.Accounts.FirstOrDefault(each => each.id == transfer.fromId) is { } payer)
        {
            // Sent from an account, with nowhere to go: back to it, the vault too if it had left it.
            if (transfer.instructed) payer.vault += transfer.amount;
            Change(payer, transfer.amount, CreditUnionEntry.Refund);
            text = "PhobosRadioBank_PayCameBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TO"), payer.townName.Named("FROM")).Resolve();
        }
        else
        {
            // A courier with nowhere to leave it brings it home with the town's next trader: here, at once, at the home's trade spot.
            text = "PhobosRadioBank_CourierBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TOWN")).Resolve();
            if (transfer.home is { HasMap: true } parent && parent.Map is { } map)
            {
                int left = transfer.amount;
                while (left > 0)
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = Mathf.Min(left, ThingDefOf.Silver.stackLimit);
                    left -= silver.stackCount;
                    GenPlace.TryPlaceThing(silver, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near);
                }
            }
        }
        Told(text, account?.town ?? town, MessageTypeDefOf.PositiveEvent);
    }

    /// <summary>Pays silver in from the caravan, or takes it out to the caravan. Returns what happened, or why not.</summary>
    public static string Move(Settlement town, Caravan? caravan, int amount, bool payIn)
    {
        if (MoveRefusal(town, caravan, amount, payIn) is { } refused) return refused;
        CreditUnionAccount account = Of(town)!;
        int asked = amount;
        if (payIn)
        {
            Take(caravan!, amount);
            account.vault += amount; // The owner's card: deposits join the town's own silver.
        }
        else
        {
            // The owner's card: a town short of silver pays what it has, and owes the rest, which stays in the account.
            amount = Draw(account, amount);
            if (amount <= 0) return "PhobosRadioBank_TownHasNone".Translate(town.LabelCap.Named("TOWN")).Resolve();
            Give(caravan!, amount);
        }
        Change(account, payIn ? amount : -amount, payIn ? CreditUnionEntry.PaidIn : CreditUnionEntry.TakenOut);
        string text = (payIn ? "PhobosRadioBank_PaidIn" : "PhobosRadioBank_TookOut").Translate(amount.Named("AMOUNT"), town.LabelCap.Named("TOWN"), account.balance.Named("BALANCE")).Resolve();
        if (amount < asked)
        {
            string owed = "PhobosRadioBank_PaidPart".Translate(town.LabelCap.Named("TOWN"), asked.Named("ASKED"), amount.Named("AMOUNT"), (asked - amount).Named("OWED")).Resolve();
            Find.LetterStack.ReceiveLetter("PhobosRadioBank_PaidPartLabel".Translate(town.LabelCap.Named("TOWN")), owed, LetterDefOf.NeutralEvent, new LookTargets(town));
            if (Seen.Wants("radio.credit-union", null, "paid part"))
                Seen.Note("radio.credit-union", null, town.LabelCap + ": " + amount + " of " + asked, "paid part", new[] { new KeyValuePair<string, double>("owed", asked - amount) });
        }
        Told(text, town, MessageTypeDefOf.NeutralEvent);
        string variant = payIn ? "paid in" : "taken out";
        if (Seen.Wants("radio.credit-union", null, variant))
            Seen.Note("radio.credit-union", null, town.LabelCap + ": " + amount, variant, new[] { new KeyValuePair<string, double>("balance", account.balance) });
        return text;
    }

    /// <summary>
    /// Silver that a work of the colony's out in the world pays into an account (Radio 0.638.0; world industry IN65): it joins the town's own silver, as every deposit does. Answers what went in: all of it, or nothing
    /// while the account is frozen.
    /// </summary>
    public static int PayInFromWorks(CreditUnionAccount account, int amount)
    {
        if (amount <= 0 || account.town is not { Destroyed: false } || Frozen(account) != null || !Accounts.Contains(account)) return 0;
        account.vault += amount;
        Change(account, amount, CreditUnionEntry.PaidIn);
        return amount;
    }

    /// <summary>Leaves: everything, the share too, goes out to the caravan, and the account closes.</summary>
    public static string Leave(Settlement town, Caravan? caravan)
    {
        if (Refusal(town) is { } refused) return refused;
        if (Of(town) is not { } account) return "PhobosRadioBank_NotMember".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (caravan == null) return "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (LeaveRefusal(town) is { } open) return open;
        if (Frozen(account) is { } frozen) return frozen;
        int all = account.balance;
        if (Holds(account) < all) return "PhobosRadioBank_CannotPayAll".Translate(town.LabelCap.Named("TOWN"), Holds(account).Named("HOLDS"), all.Named("AMOUNT")).Resolve();
        Draw(account, all);
        Give(caravan, all);
        Store!.Remove(account);
        string text = "PhobosRadioBank_Left".Translate(town.LabelCap.Named("TOWN"), all.Named("AMOUNT")).Resolve();
        Told(text, town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "left")) Seen.Note("radio.credit-union", null, town.LabelCap + ": " + all, "left");
        return text;
    }

    /// <summary>Why the colony cannot leave yet: an order paid ahead from this account is still open, and its refund would have nowhere to go.</summary>
    public static string? LeaveRefusal(Settlement town) =>
        GameComponent_PhobosTownGoods.Current?.Orders.Any(order => order.paid > 0 && order.town == town) == true
            ? "PhobosRadioBank_PaidOrderOpen".Translate(town.LabelCap.Named("TOWN")).Resolve()
            : Of(town) is { } account && Loans.Any(loan => loan.accountId == account.id)
            ? "PhobosRadioLoan_LeaveOpen".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;

    // ---- Paying a town's order ahead (MD17's window) ----

    /// <summary>Why this order cannot be paid ahead from the account at its town; null when it can.</summary>
    public static string? PayAheadRefusal(Settlement town, int amount)
    {
        if (Refusal(town) is { } refused) return refused;
        if (Of(town) is not { } account) return "PhobosRadioBank_NotMember".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (OutHold(account) is { } frozen) return frozen;
        if (!LedgerRule.CloseEnough(TownPost.Stage(town), PayAheadFrom)) return "PhobosRadioBank_NotFamiliar".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (!LedgerRule.CanPay(account.balance, account.share, amount, 0))
            return "PhobosRadioBank_AccountShort".Translate(LedgerRule.Free(account.balance, account.share).Named("FREE"), account.share.Named("SHARE")).Resolve();
        return null;
    }

    /// <summary>Pays an order ahead from the account at its town: the town's own credit union, so no fee and no letter on the road. Null when paid.</summary>
    public static string? PayAhead(Settlement town, int amount, string goods)
    {
        if (PayAheadRefusal(town, amount) is { } refused) return refused;
        CreditUnionAccount account = Of(town)!;
        Change(account, -amount, CreditUnionEntry.Paid);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioBank_PaidAhead".Translate(amount.Named("AMOUNT"), goods.Named("GOODS"), town.LabelCap.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.credit-union", null, "paid ahead"))
            Seen.Note("radio.credit-union", null, town.LabelCap + ": " + amount, "paid ahead", new[] { new KeyValuePair<string, double>("silver", amount) });
        return null;
    }

    /// <summary>
    /// Why an order at <paramref name="town"/> cannot be paid from this account; null when it can (the rest of slice C, the owner's card of
    /// 9 Dec 2026). The account at the ordering town itself goes by <see cref="PayAheadRefusal"/>; any other pays by transfer, with its fee.
    /// </summary>
    public static string? PayFromRefusal(CreditUnionAccount from, Settlement town, int amount)
    {
        if (from.town == town) return PayAheadRefusal(town, amount);
        if (Refusal(town) is { } refused) return refused;
        if (from.town is not { Destroyed: false }) return "PhobosRadioBank_NoTown".Translate().Resolve();
        if (OutHold(from) is { } frozen) return frozen;
        if (!LedgerRule.CloseEnough(TownPost.Stage(town), PayAheadFrom)) return "PhobosRadioBank_NotFamiliar".Translate(town.LabelCap.Named("TOWN")).Resolve();
        int fee = FeeTo(from, town.Tile, amount);
        if (!LedgerRule.CanPay(from.balance, from.share, amount, fee))
            return "PhobosRadioBank_TransferShort".Translate(amount.Named("AMOUNT"), fee.Named("FEE"), LedgerRule.Free(from.balance, from.share).Named("FREE")).Resolve();
        return null;
    }

    /// <summary>
    /// Pays an order from another town's account (the owner's card: "goods held till paid"): a transfer to the ordering town, its instruction a
    /// letter as any transfer's. The town sets the goods aside until it lands (<see cref="TownGoods.PaymentLanded"/>); if it cannot come, the
    /// order goes on unpaid (<see cref="TownGoods.PaymentFailed"/>). Null when sent.
    /// </summary>
    public static string? PayFrom(CreditUnionAccount from, Settlement town, int amount, string goods, int orderId)
    {
        if (PayFromRefusal(from, town, amount) is { } refused) return refused;
        int fee = FeeTo(from, town.Tile, amount);
        Change(from, -(amount + fee), CreditUnionEntry.TransferOut);
        var transfer = new CreditUnionTransfer(Store!.NextId(), from, town, amount, fee, orderId) { journey = Journey(from.tile, town.Tile) };
        Store.AddTransfer(transfer);
        Instruct(transfer);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioBank_PaySent".Translate(amount.Named("AMOUNT"), fee.Named("FEE"), from.townName.Named("FROM"), goods.Named("GOODS"),
            town.LabelCap.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.credit-union", null, "pay from sent"))
            Seen.Note("radio.credit-union", null, from.townName + " → " + town.LabelCap + ": " + amount, "pay from sent", new[] { new KeyValuePair<string, double>("fee", fee) });
        return null;
    }

    /// <summary>Whether a payment for this order is still on its way.</summary>
    public static bool Paying(int orderId) => orderId > 0 && Store?.Transfers.Any(each => each.orderId == orderId) == true;

    /// <summary>
    /// What was paid ahead for goods never bought comes back to the colony's account at the town, or, if that town fell, at its faction's
    /// next town that holds one. With no account of the colony's at that faction left, it is lost with the town, and the letter says so.
    /// </summary>
    public static void Refund(Settlement? town, Faction? faction, string townName, int amount)
    {
        if (amount <= 0) return;
        CreditUnionAccount? account = (town != null ? Of(town) : null) ?? Accounts.FirstOrDefault(each => each.faction == faction && faction != null);
        string text;
        if (account == null)
            text = "PhobosRadioBank_RefundLost".Translate(amount.Named("AMOUNT"), townName.Named("TOWN")).Resolve();
        else
        {
            Change(account, amount, CreditUnionEntry.Refund);
            text = "PhobosRadioBank_Refunded".Translate(amount.Named("AMOUNT"), account.townName.Named("TOWN")).Resolve();
        }
        Told(text, account?.town, account == null ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "refunded"))
            Seen.Note("radio.credit-union", null, townName + ": " + amount, "refunded", new[] { new KeyValuePair<string, double>("silver", amount) });
    }

    // ---- Transfers between two accounts ----

    /// <summary>A transfer's fee: by the tiles between the two towns, never under the least.</summary>
    public static int FeeFor(CreditUnionAccount from, CreditUnionAccount to, int amount) => FeeTo(from, to.tile, amount);

    /// <summary>The fee from an account to any town's tile, by the tiles between, never under the least.</summary>
    public static int FeeTo(CreditUnionAccount from, PlanetTile tile, int amount)
    {
        float tiles = WorldPlaces.TilesApart(from.tile, tile);
        return LedgerRule.Fee(amount, float.IsInfinity(tiles) ? 0 : Mathf.RoundToInt(tiles), Rules.creditUnionFeePerTile, Rules.creditUnionFeeLeast);
    }

    /// <summary>How long silver takes between two towns once it sets off: a caravan's pace, at least an hour, a day where no way is known.</summary>
    static int Journey(PlanetTile from, PlanetTile to)
    {
        float tiles = WorldPlaces.TilesApart(from, to);
        return float.IsInfinity(tiles) ? GenDate.TicksPerDay
            : Mathf.Max(GenDate.TicksPerHour, Mathf.RoundToInt(tiles * CaravanTicksPerMoveUtility.DefaultTicksPerMove * Rules.radioTraderTravelFactor));
    }

    /// <summary>Why this transfer cannot be sent; null when it can.</summary>
    public static string? TransferRefusal(CreditUnionAccount from, CreditUnionAccount to, int amount)
    {
        if (!RadioMod.Settings.creditUnions) return "PhobosRadioBank_Off".Translate().Resolve();
        if (from == to) return "PhobosRadioBank_SameAccount".Translate().Resolve();
        if (from.town is not { Destroyed: false } || to.town is not { Destroyed: false }) return "PhobosRadioBank_NoTown".Translate().Resolve();
        if (amount <= 0) return "PhobosRadioBank_NoAmount".Translate().Resolve();
        if ((OutHold(from) ?? Frozen(to)) is { } frozen) return frozen;
        int fee = FeeFor(from, to, amount);
        if (!LedgerRule.CanPay(from.balance, from.share, amount, fee))
            return "PhobosRadioBank_TransferShort".Translate(amount.Named("AMOUNT"), fee.Named("FEE"), LedgerRule.Free(from.balance, from.share).Named("FREE")).Resolve();
        return null;
    }

    /// <summary>
    /// A transfer is a letter between the two credit unions: the amount and its fee leave the first account at once, and the amount reaches
    /// the second when the letter does, at a caravan's pace between the towns. Returns what happened, or why not.
    /// </summary>
    public static string Transfer(CreditUnionAccount from, CreditUnionAccount to, int amount)
    {
        if (TransferRefusal(from, to, amount) is { } refused) return refused;
        int fee = FeeFor(from, to, amount);
        Change(from, -(amount + fee), CreditUnionEntry.TransferOut);
        int ticks = Journey(from.tile, to.tile);
        var transfer = new CreditUnionTransfer(Store!.NextId(), from, to, amount, fee, 0) { journey = ticks };
        Store.AddTransfer(transfer);
        Instruct(transfer);
        string text = "PhobosRadioBank_Sent".Translate(amount.Named("AMOUNT"), from.townName.Named("FROM"), to.townName.Named("TO"), fee.Named("FEE"),
            ticks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        Told(text, from.town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "transfer sent"))
            Seen.Note("radio.credit-union", null, from.townName + " → " + to.townName + ": " + amount, "transfer sent", new[] { new KeyValuePair<string, double>("fee", fee) });
        return text;
    }

    /// <summary>
    /// Sends a transfer's instruction to the paying town as a letter (Radio 0.347.0, MD18 slice B); its receipt coming home sets the silver
    /// off between the towns. Lost or with no way now, the record sends it again at the next hourly look: never lost silver.
    /// </summary>
    internal static void Instruct(CreditUnionTransfer transfer)
    {
        if (transfer.instructed || transfer.asking) return;
        CreditUnionAccount? from = Store?.Accounts.FirstOrDefault(each => each.id == transfer.fromId);
        if (from?.town is not { Destroyed: false } town)
        {
            // The paying town is gone before it heard: nothing left it, so the record settles as a letter that came (to, or back).
            Store?.RemoveTransfer(transfer);
            if (transfer.joinTown != null)
            {
                if (from != null) Change(from, transfer.amount + transfer.fee, CreditUnionEntry.Refund);
                return;
            }
            if (transfer.orderId > 0)
            {
                // An order's payment never set off: what left the account comes back, and the order goes on unpaid.
                if (from != null) Change(from, transfer.amount + transfer.fee, CreditUnionEntry.Refund);
                TownGoods.PaymentFailed(transfer.orderId, "PhobosRadioBank_PayNoTown".Translate(transfer.fromName.Named("FROM")).Resolve());
                return;
            }
            TransferCame(transfer);
            return;
        }
        if (Home(from) is not { } home
            || SatelliteMail.SendSized(CreditUnionDefOf.PhobosRadio_BankTransfer, home, town, TransferKilobytes, TransferAnswerHours) is not { } item) return;
        item.data = transfer.id.ToString();
        transfer.asking = true;
        transfer.letters++;
    }

    /// <summary>The paying town's receipt is home: the silver sets off between the towns.</summary>
    internal static void Receipt(SatelliteMailItem item)
    {
        if (TransferOf(item) is not { } transfer || transfer.instructed) return;
        // Slice C, the owner's card: a transfer moves the towns' own silver too. The paying town draws it from its vault and shop now; short,
        // it sends what it has and the rest stays in the account, as a withdrawal does, with a letter. With nothing at all, nothing sets off.
        if (Store?.Accounts.FirstOrDefault(each => each.id == transfer.fromId) is { } from)
        {
            int asked = transfer.amount;
            int sent = Draw(from, asked);
            if (sent < asked && transfer.joinTown != null)
            {
                from.vault += sent;
                Change(from, asked + transfer.fee, CreditUnionEntry.Refund);
                Store.RemoveTransfer(transfer);
                Told("PhobosRadioBank_JoinShort".Translate(from.townName.Named("FROM"), transfer.toName.Named("TOWN")).Resolve(), from.town, MessageTypeDefOf.NegativeEvent);
                return;
            }
            if (sent < asked && transfer.orderId > 0)
            {
                // An order's payment goes whole or not at all (agent's choice): what was drawn goes back, the account gets all of it and the fee
                // back, and the order goes on unpaid, to pay on collection.
                from.vault += sent;
                Change(from, asked + transfer.fee, CreditUnionEntry.Refund);
                Store.RemoveTransfer(transfer);
                TownGoods.PaymentFailed(transfer.orderId, "PhobosRadioBank_PayShort".Translate(from.townName.Named("FROM"), asked.Named("AMOUNT")).Resolve());
                return;
            }
            if (sent < asked)
            {
                Change(from, asked - sent, CreditUnionEntry.Refund);
                transfer.amount = sent;
                Find.LetterStack.ReceiveLetter("PhobosRadioBank_PaidPartLabel".Translate(from.townName.Named("TOWN")),
                    "PhobosRadioBank_TransferPart".Translate(from.townName.Named("TOWN"), asked.Named("ASKED"), sent.Named("AMOUNT"), (asked - sent).Named("OWED"),
                        transfer.toName.Named("TO")).Resolve(), LetterDefOf.NeutralEvent, from.town is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid);
                if (Seen.Wants("radio.credit-union", null, "transfer part"))
                    Seen.Note("radio.credit-union", null, transfer.fromName + " → " + transfer.toName + ": " + sent + " of " + asked, "transfer part",
                        new[] { new KeyValuePair<string, double>("owed", asked - sent) });
                if (sent <= 0)
                {
                    Change(from, transfer.fee, CreditUnionEntry.Refund); // Nothing was sent, so no fee is kept.
                    Store.RemoveTransfer(transfer);
                    return;
                }
            }
        }
        transfer.instructed = true;
        transfer.asking = false;
        transfer.sent = Find.TickManager.TicksGame;
        transfer.arrive = transfer.sent + transfer.journey;
        if (Seen.Wants("radio.credit-union", null, "transfer instructed"))
            Seen.Note("radio.credit-union", null, transfer.fromName + " → " + transfer.toName + ": " + transfer.amount, "transfer instructed",
                new[] { new KeyValuePair<string, double>("letters", transfer.letters) });
        Store?.Changed();
    }

    /// <summary>The instruction was lost or jammed: the record sends it again at the next hourly look.</summary>
    internal static void InstructionLost(SatelliteMailItem item)
    {
        if (TransferOf(item) is { instructed: false } transfer) transfer.asking = false;
    }

    static CreditUnionTransfer? TransferOf(SatelliteMailItem item) =>
        int.TryParse(item.data, out int id) ? Store?.Transfers.FirstOrDefault(each => each.id == id) : null;

    /// <summary>
    /// A transfer's letter has come: the amount is the second account's. If that account is gone (left, or its town fell), the letter goes back
    /// and the amount returns to the first; with neither left, it is lost, and a letter says so. Never lost silver while an account remains.
    /// </summary>
    internal static void TransferCame(CreditUnionTransfer transfer)
    {
        if (transfer.vteFaction != null)
        {
            VteCame(transfer);
            return;
        }
        if (transfer.joinTown != null || transfer.courier)
        {
            CourierOrJoinCame(transfer);
            return;
        }
        if (transfer.orderId > 0)
        {
            // The rest of slice C: an order's payment is the ordering town's income, not a deposit. With the order gone, it comes back.
            if (TownGoods.PaymentLanded(transfer.orderId, transfer.amount)) return;
            if (Store?.Accounts.FirstOrDefault(each => each.id == transfer.fromId) is { } payer)
            {
                if (transfer.instructed) payer.vault += transfer.amount;
                Change(payer, transfer.amount, CreditUnionEntry.Refund);
                Told("PhobosRadioBank_PayCameBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TO"), transfer.fromName.Named("FROM")).Resolve(),
                    payer.town, MessageTypeDefOf.NeutralEvent);
            }
            else Told("PhobosRadioBank_TransferLost".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve(),
                null, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.credit-union", null, "payment back"))
                Seen.Note("radio.credit-union", null, transfer.fromName + " → " + transfer.toName + ": " + transfer.amount, "payment back");
            return;
        }
        CreditUnionAccount? to = Store?.Accounts.FirstOrDefault(each => each.id == transfer.toId);
        CreditUnionAccount? back = to == null ? Store?.Accounts.FirstOrDefault(each => each.id == transfer.fromId) : null;
        string text;
        if (to != null)
        {
            to.vault += transfer.amount; // Slice C: it joins the receiving town's own silver, as a deposit does.
            Change(to, transfer.amount, CreditUnionEntry.TransferIn);
            text = "PhobosRadioBank_Arrived".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve();
        }
        else if (back != null)
        {
            if (transfer.instructed) back.vault += transfer.amount; // Silver that left the paying town's vault goes back into it.
            Change(back, transfer.amount, CreditUnionEntry.TransferIn);
            text = "PhobosRadioBank_CameBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TO"), transfer.fromName.Named("FROM")).Resolve();
        }
        else text = "PhobosRadioBank_TransferLost".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve();
        Told(text, (to ?? back)?.town, to != null || back != null ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent);
        string variant = to != null ? "transfer arrived" : back != null ? "transfer back" : "transfer lost";
        if (Seen.Wants("radio.credit-union", null, variant))
            Seen.Note("radio.credit-union", null, transfer.fromName + " → " + transfer.toName + ": " + transfer.amount, variant);
    }

    static void Take(Caravan caravan, int amount) =>
        Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == ThingDefOf.Silver), amount);

    static void Give(Caravan caravan, int amount)
    {
        while (amount > 0)
        {
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = Mathf.Min(amount, ThingDefOf.Silver.stackLimit);
            amount -= silver.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, silver);
        }
    }

    static void Told(string text, Settlement? town, MessageTypeDef kind)
    {
        Messages.Message(text, town is { Destroyed: false } ? new LookTargets(town) : LookTargets.Invalid, kind, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
    }

    // ---- The books ----

    /// <summary>A change to the account: the balance moves, the entry is kept, and the credit union writes a statement.</summary>
    internal static void Change(CreditUnionAccount account, int amount, int kind)
    {
        account.balance += amount;
        account.lastChange = Find.TickManager.TicksGame;
        account.Keep(new CreditUnionEntry(account.lastChange, amount, kind));
        Write(account);
        Store?.Changed();
    }

    /// <summary>
    /// The credit union writes a statement of the balance as it is now. Since Radio 0.347.0 (MD18 slice B) it comes as real mail, by whatever
    /// carries the town's answers to the colony, late, jammed or lost as any letter; lost, nothing is resent and the page waits for the next.
    /// Where nothing carries mail from the town, it comes by road at a caravan's pace. Until then the page shows the last one that came.
    /// </summary>
    static void Write(CreditUnionAccount account)
    {
        if (account.town is not { Destroyed: false } town || Home(account) is not { } home) return;
        int now = Find.TickManager.TicksGame;
        if (SatelliteMail.SendBack(CreditUnionDefOf.PhobosRadio_BankStatement, home, town, StatementKilobytes) is { } item)
        {
            item.data = account.id + ":" + account.balance + ":" + now;
            return;
        }
        account.onWay.Add(new CreditUnionStatement(account.balance, now, now + TownGoods.TravelTicks(town, home), radio: false));
    }

    const float StatementKilobytes = 1f, TransferKilobytes = 0.5f, TransferAnswerHours = 1f;

    /// <summary>A statement that came by mail (Radio 0.347.0): the page learns the balance as of its date.</summary>
    internal static void StatementByMail(SatelliteMailItem item)
    {
        if (item.data.Split(':') is not [{ } who, { } balance, { } written] || !int.TryParse(who, out int id) || !int.TryParse(balance, out int held)
            || !int.TryParse(written, out int at) || Store?.Accounts.FirstOrDefault(each => each.id == id) is not { } account) return;
        Came(account, new CreditUnionStatement(held, at, Find.TickManager.TicksGame, radio: true), item.marks.ToList());
    }

    /// <summary>Statements of this account still in the mail, for the Ledger's count of those on their way.</summary>
    public static int InMail(CreditUnionAccount account)
    {
        string prefix = account.id + ":";
        return SatelliteMail.Items.Count(item => item.def == CreditUnionDefOf.PhobosRadio_BankStatement && item.data.StartsWith(prefix));
    }

    static Map? Home(CreditUnionAccount account) => account.home is { HasMap: true } parent ? parent.Map : Find.AnyPlayerHomeMap;

    /// <summary>A statement reaches the colony: the page learns the balance as of its date, and the letter is in the mail.</summary>
    static void Came(CreditUnionAccount account, CreditUnionStatement statement, List<MailPostmark>? marks = null)
    {
        if (statement.written < account.knownAt) return; // An older letter that came later tells nothing new.
        account.known = statement.balance;
        account.knownAt = statement.written;
        if (account.town is not { Destroyed: false } town || Home(account) is not { } home) return;
        string subject = "PhobosRadioBank_StatementSubject".Translate(town.LabelCap.Named("TOWN")).Resolve();
        string words = "PhobosRadioBank_StatementWords".Translate(town.LabelCap.Named("TOWN"), statement.balance.Named("BALANCE"),
            GenDate.DateFullStringAt(GenDate.TickGameToAbs(statement.written), Find.WorldGrid.LongLatOf(town.Tile)).Named("DATE"),
            LedgerRule.Free(statement.balance, account.share).Named("FREE")).Resolve();
        PhobosMessage message = new PhobosMessage(RadioMailDefOf.PhobosRadio_Letter, MailGrade.Routine, subject, words)
        {
            signed = SenderName(town),
        }.Weigh().From(town, SenderName(town)).To(home.Parent);
        message.sender = SenderKey(town);
        PhobosMailWayDef way = statement.radio ? RadioMailDefOf.PhobosRadio_ByDataRadio : RadioMailDefOf.PhobosRadio_ByHand;
        message.marks = marks ?? MailRoutes.Straight(town, home.Parent, way, GenDate.TickGameToAbs(statement.written), Find.TickManager.TicksAbs);
        PhobosMail.Deliver(message, null);
        if (Seen.Wants("radio.credit-union", null, "statement"))
            Seen.Note("radio.credit-union", null, town.LabelCap + ": " + statement.balance, "statement",
                new[] { new KeyValuePair<string, double>("hours", (Find.TickManager.TicksGame - statement.written) / (double)GenDate.TicksPerHour) });
    }

    static string SenderKey(Settlement town) => "PhobosCreditUnion_" + town.ID;

    static string SenderName(Settlement town) => "PhobosRadioBank_Sender".Translate(town.LabelCap.Named("TOWN")).Resolve();

    // ---- Time ----

    /// <summary>Once a game hour: statements that have come.</summary>
    internal static void Hourly(CreditUnionAccount account)
    {
        int now = Find.TickManager.TicksGame;
        for (int i = account.onWay.Count - 1; i >= 0; i--)
        {
            CreditUnionStatement statement = account.onWay[i];
            if (statement.arrive > now) continue;
            account.onWay.RemoveAt(i);
            Came(account, statement);
        }
    }

    /// <summary>Once a day: a fallen town's account goes to its faction's next town, and the quarter's dividend is paid.</summary>
    internal static void Daily(CreditUnionAccount account)
    {
        if (Fell(account)) return;
        Lend(account);
        int today = GenDate.DaysPassed;
        int quarters = LedgerRule.QuartersDue(today, account.lastDividendDay);
        if (quarters <= 0) return;
        account.lastDividendDay += quarters * LedgerRule.DaysPerQuarter;
        // Frozen (slice C), a quarter's dividend is not paid, and not paid later.
        if (Frozen(account) != null) return;
        int due = 0;
        for (int i = 0; i < quarters; i++) due += LedgerRule.Dividend(account.balance + due, Rules.creditUnionDividendYearly);
        if (due <= 0) return;
        // Slice C: from the town's own silver; a poor town pays less, and its letter says why.
        int dividend = Draw(account, due);
        if (dividend < due && account.town is { } poor)
        {
            if (Seen.Wants("radio.credit-union", null, "poor dividend"))
                Seen.Note("radio.credit-union", null, poor.LabelCap + ": " + dividend + " of " + due, "poor dividend", new[] { new KeyValuePair<string, double>("silver", dividend) });
            Find.LetterStack.ReceiveLetter("PhobosRadioBank_PoorDividendLabel".Translate(poor.LabelCap.Named("TOWN")),
                "PhobosRadioBank_PoorDividend".Translate(poor.LabelCap.Named("TOWN"), due.Named("DUE"), dividend.Named("PAID")).Resolve(), LetterDefOf.NeutralEvent, new LookTargets(poor));
        }
        if (dividend <= 0) return;
        Change(account, dividend, CreditUnionEntry.Dividend);
        if (Seen.Wants("radio.credit-union", null, "dividend"))
            Seen.Note("radio.credit-union", null, account.townName + ": " + dividend, "dividend", new[] { new KeyValuePair<string, double>("silver", dividend) });
    }

    // ---- The town's own silver (slice C) ----

    /// <summary>The silver in the town's shop now, its own (the game renews it at each restock).</summary>
    static int ShopSilver(Settlement town) => Shop(town) is { } shop ? Stacks.Count(Silver(shop)) : 0;

    /// <summary>
    /// The shop's stock itself, as it changes, or null with no trader or where the goods cannot be read (Radio 0.572.2): the day's round goes from town to town,
    /// and one town's broken goods must not cost the others their dividends and loans. No silver is moved in or out of such a shop.
    /// </summary>
    static List<Thing>? Shop(Settlement town) => SellerGoods.Ask(town.trader, RadioMod.Logger, "Credit union", static stock => stock);

    static List<Thing> Silver(List<Thing> shop) => shop.Where(static thing => thing?.def == ThingDefOf.Silver).ToList();

    /// <summary>What the town can pay out now: its credit union's vault, then its shop's silver.</summary>
    public static int Holds(CreditUnionAccount account) => account.vault + (account.town is { Destroyed: false } town ? ShopSilver(town) : 0);

    /// <summary>
    /// The silver the town holds beyond what this account may already take out (Radio 0.630.0, SX9): what it can still promise the colony for shares sold and
    /// payouts, so neither makes silver from nothing.
    /// </summary>
    public static int Room(CreditUnionAccount account) => Mathf.Max(0, Holds(account) - account.balance);

    /// <summary>
    /// Takes up to <paramref name="amount"/> from the town's silver, the vault first, then the shop's silver things (counted from the things,
    /// never from the game's answer). Returns what it could take.
    /// </summary>
    static int Draw(CreditUnionAccount account, int amount)
    {
        int fromVault = Mathf.Min(account.vault, amount);
        account.vault -= fromVault;
        int rest = amount - fromVault;
        if (rest <= 0 || account.town is not { Destroyed: false } town || Shop(town) is not { } shop) return fromVault;
        int before = Stacks.Count(Silver(shop));
        Stacks.Spend(Silver(shop), rest);
        return fromVault + Mathf.Max(0, before - Stacks.Count(Silver(shop)));
    }

    /// <summary>
    /// Once a day (the owner's card: "just like a credit union in real life"), the town puts a share of the vault into its shop's silver to
    /// trade with, so a big deposit lets it buy more from the colony's caravans. The game renews a shop's stock now and then, silver too, so
    /// what was put in and not spent by then is the town's, spent: an engine limit, and the reason the vault is a figure of ours.
    /// </summary>
    static void Lend(CreditUnionAccount account)
    {
        if (account.vault <= 0 || account.town is not { Destroyed: false } town || town.trader == null) return;
        int lend = Mathf.Min(account.vault, Mathf.CeilToInt(account.vault * Rules.creditUnionLendDaily));
        if (lend <= 0 || Shop(town) is not { } shop) return;
        int before = Stacks.Count(Silver(shop));
        Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
        silver.stackCount = lend;
        town.trader.GetDirectlyHeldThings().TryAdd(silver, canMergeWithExistingStacks: true);
        account.vault -= Mathf.Max(0, Stacks.Count(Silver(shop)) - before);
    }

    /// <summary>
    /// Whether the town has fallen (destroyed, or no longer its faction's): the faction's nearest other town takes the account on at the
    /// honoured part, more when the town trusted the colony, and the rest is lost; with no town left to take it, all of it is. A letter says so.
    /// </summary>
    static bool Fell(CreditUnionAccount account)
    {
        if (account.town is { Destroyed: false } town && town.Faction == account.faction) return false;
        bool trusted = account.trusted;
        int balance = account.balance;
        int honoured = LedgerRule.Honoured(balance, trusted, Rules.creditUnionFallShare, Rules.creditUnionFallTrustedShare);
        Settlement? next = account.faction is { } faction && !faction.HostileTo(Faction.OfPlayer)
            ? Find.WorldObjects.Settlements.Where(each => each.Faction == faction && each != account.town && Of(each) == null)
                .OrderBy(each => WorldPlaces.TilesApart(each.Tile, account.tile)).FirstOrDefault()
            : null;
        string lostFrom = account.townName;
        Store!.Remove(account);
        string text;
        if (next == null || honoured <= 0)
            text = "PhobosRadioBank_FellAll".Translate(lostFrom.Named("TOWN"), balance.Named("BALANCE")).Resolve();
        else
        {
            var moved = new CreditUnionAccount(Store.NextId(), next, account.tile, Mathf.Min(account.share, honoured)) { home = account.home, lastDividendDay = account.lastDividendDay };
            moved.entries.AddRange(account.entries);
            // Its crop insurance goes with it (CI): the faction's next union takes the policy on, as it takes the account.
            (moved.cover, moved.coverPaid, moved.coverFrom, moved.coverPaidThrough, moved.coverIn, moved.coverOut) =
                (account.cover, account.coverPaid, account.coverFrom, account.coverPaidThrough, account.coverIn, account.coverOut);
            Store.Add(moved);
            PhobosMail.Know(SenderKey(next), SenderName(next));
            Change(moved, honoured, CreditUnionEntry.Honoured);
            text = "PhobosRadioBank_FellPart".Translate(lostFrom.Named("TOWN"), balance.Named("BALANCE"), next.LabelCap.Named("NEXT"), honoured.Named("HONOURED"),
                (balance - honoured).Named("LOST")).Resolve();
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioBank_FellLabel".Translate(lostFrom.Named("TOWN")), text, LetterDefOf.NegativeEvent,
            next != null ? new LookTargets(next) : LookTargets.Invalid, account.faction);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.credit-union", null, "fell"))
            Seen.Note("radio.credit-union", null, lostFrom + ": " + balance, "fell", new[] { new KeyValuePair<string, double>("honoured", next == null ? 0 : honoured) });
        return true;
    }

    /// <summary>A town's tie is noted as it changes, so a fall can tell whether it trusted the colony after the town is gone.</summary>
    internal static void NoteTrust(CreditUnionAccount account)
    {
        if (account.town is { Destroyed: false } town) account.trusted = TownPost.Stage(town) >= TownPost.HoldsFrom;
    }

    /// <summary>The town's page line: membership and the balance as last heard.</summary>
    public static string TabLine(Settlement town) => Of(town) is { } account
        ? "PhobosRadioBank_TabMember".Translate(account.known.Named("BALANCE"), account.KnownDate.Named("DATE")).Resolve()
        : "PhobosRadioBank_TabNotMember".Translate().Resolve();
}

/// <summary>One line in an account's books.</summary>
public sealed class CreditUnionEntry : IExposable
{
    public const int Joined = 0, PaidIn = 1, TakenOut = 2, Dividend = 3, Honoured = 4, Paid = 5, TransferOut = 6, TransferIn = 7, Refund = 8, Loan = 9, LoanRepaid = 10,
        Premium = 11, CoverPaid = 12, Supplied = 13, SharesBought = 14, SharesSold = 15, Payout = 16, BetStaked = 17, BetWon = 18, OwnSharesSold = 19, HoldersPaid = 20,
        OwnSharesBought = 21;

    /// <summary>Whether this kind of entry is silver coming into the account.</summary>
    public static bool In(int kind) => kind is Joined or PaidIn or Dividend or Honoured or TransferIn or Refund or Loan or CoverPaid or Supplied or SharesSold or Payout or BetWon or OwnSharesSold;

    public int tick, amount, kind;

    public CreditUnionEntry() { }

    public CreditUnionEntry(int tick, int amount, int kind) => (this.tick, this.amount, this.kind) = (tick, amount, kind);

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "PhobosTick");
        Scribe_Values.Look(ref amount, "PhobosAmount");
        Scribe_Values.Look(ref kind, "PhobosKind");
    }
}

/// <summary>A statement on its way: the balance when written, and when it reaches the colony.</summary>
public sealed class CreditUnionStatement : IExposable
{
    public int balance, written, arrive;
    public bool radio;

    public CreditUnionStatement() { }

    public CreditUnionStatement(int balance, int written, int arrive, bool radio) => (this.balance, this.written, this.arrive, this.radio) = (balance, written, arrive, radio);

    public void ExposeData()
    {
        Scribe_Values.Look(ref balance, "PhobosBalance");
        Scribe_Values.Look(ref written, "PhobosWritten");
        Scribe_Values.Look(ref arrive, "PhobosArrive");
        Scribe_Values.Look(ref radio, "PhobosRadio");
    }
}

/// <summary>The colony's account at one town's credit union.</summary>
public sealed class CreditUnionAccount : IExposable
{
    public int id;
    public Settlement? town;
    public string townName = "";
    public Faction? faction;
    public MapParent? home;
    public PlanetTile tile;
    /// <summary>The balance in the town's books, and the joining share kept in it.</summary>
    public int balance, share;
    /// <summary>The balance as the last statement to come gave it, and when that statement was written.</summary>
    public int known, knownAt;
    public int joined, lastChange, lastDividendDay;
    /// <summary>Whether the town trusted the colony when last looked at, for a fall.</summary>
    public bool trusted;
    /// <summary>MD18 slice C (Radio 0.348.0): the town's own silver in its credit union, as deposits feed it and withdrawals take it out.</summary>
    public int vault;
    /// <summary>Crop insurance (Radio 0.391.0, CI1 to CI4): the cover asked for (0: none); the cover the last premium paid for, the first quadrum it
    /// covers and the last one paid for (-1: none), counted from the world's start; and the silver paid in premiums and out in claims, all told.</summary>
    public int cover, coverPaid, coverFrom = -1, coverPaidThrough = -1, coverIn, coverOut;
    /// <summary>Why it is frozen, as last worked out, and when (not saved).</summary>
    public string? frozenWhy;
    public int frozenAt = -99999;
    public List<CreditUnionEntry> entries = new();
    public List<CreditUnionStatement> onWay = new();

    public CreditUnionAccount() { }

    public CreditUnionAccount(int id, Settlement town, PlanetTile tile, int share)
    {
        this.id = id;
        this.town = town;
        townName = town.LabelCap;
        faction = town.Faction;
        home = Find.AnyPlayerHomeMap?.Parent;
        this.tile = town.Tile;
        this.share = share;
        joined = Find.TickManager.TicksGame;
        lastDividendDay = GenDate.DaysPassed;
        knownAt = -1;
    }

    /// <summary>Whether something changed after the last statement that came.</summary>
    public bool Behind => LedgerRule.Behind(lastChange, knownAt);

    public string KnownDate => knownAt < 0 ? "PhobosRadioBank_NoStatement".Translate().Resolve()
        : GenDate.DateFullStringAt(GenDate.TickGameToAbs(knownAt), Find.WorldGrid.LongLatOf(tile));

    public void Keep(CreditUnionEntry entry)
    {
        entries.Add(entry);
        if (entries.Count > CreditUnion.KeepEntries) entries.RemoveRange(0, entries.Count - CreditUnion.KeepEntries);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Values.Look(ref townName, "PhobosTownName", "");
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref tile, "PhobosTile");
        Scribe_Values.Look(ref balance, "PhobosBalance");
        Scribe_Values.Look(ref share, "PhobosShare");
        Scribe_Values.Look(ref known, "PhobosKnown");
        Scribe_Values.Look(ref knownAt, "PhobosKnownAt", -1);
        Scribe_Values.Look(ref joined, "PhobosJoined");
        Scribe_Values.Look(ref lastChange, "PhobosLastChange");
        Scribe_Values.Look(ref lastDividendDay, "PhobosLastDividendDay");
        // Older saves: the vault starts at the balance, as if the deposits had always fed it.
        Scribe_Values.Look(ref vault, "PhobosVault", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && vault < 0) vault = balance;
        Scribe_Values.Look(ref trusted, "PhobosTrusted");
        Scribe_Values.Look(ref cover, "PhobosCover");
        Scribe_Values.Look(ref coverPaid, "PhobosCoverPaid");
        Scribe_Values.Look(ref coverFrom, "PhobosCoverFrom", -1);
        Scribe_Values.Look(ref coverPaidThrough, "PhobosCoverPaidThrough", -1);
        Scribe_Values.Look(ref coverIn, "PhobosCoverIn");
        Scribe_Values.Look(ref coverOut, "PhobosCoverOut");
        Scribe_Collections.Look(ref entries, "PhobosEntries", LookMode.Deep);
        Scribe_Collections.Look(ref onWay, "PhobosOnWay", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            entries ??= new List<CreditUnionEntry>();
            onWay ??= new List<CreditUnionStatement>();
        }
    }
}

/// <summary>A transfer on its way between two of the colony's accounts: a letter between two credit unions.</summary>
public sealed class CreditUnionTransfer : IExposable
{
    public int id, fromId, toId, amount, fee, sent, arrive;
    /// <summary>Radio 0.347.0: how long the silver takes between the towns, set off once the paying town's receipt is home.</summary>
    public int journey;
    /// <summary>Whether the paying town's receipt is home (the silver is on its way); whether its letter is in the mail now; how many were sent.</summary>
    public bool instructed = true, asking;
    public int letters;
    /// <summary>The rest of slice C: the town order this transfer pays (MD17), or 0 for a transfer between two accounts.</summary>
    public int orderId;
    /// <summary>The rest of slice C: the town joined when this lands (a share sent by transfer or with a courier); null otherwise.</summary>
    public Settlement? joinTown;
    /// <summary>Silver carried by a visiting trader of the town's (no letter); robbed on the road by whom ("" for nameless raiders), or null.</summary>
    public bool courier;
    public string? robbedBy;
    /// <summary>Radio 0.363.0 (slice E): the faction whose Vanilla Trading Expanded bank is one end, and whether the silver is going to it.</summary>
    public Faction? vteFaction;
    public bool toVte;
    /// <summary>A courier's home, for silver it brings back when there is nowhere to leave it.</summary>
    public MapParent? home;
    public string fromName = "", toName = "";
    public PlanetTile fromTile, toTile;

    public CreditUnionTransfer() { }

    public CreditUnionTransfer(int id, CreditUnionAccount from, CreditUnionAccount to, int amount, int fee, int arrive)
    {
        this.id = id;
        (fromId, toId, fromName, toName, fromTile, toTile) = (from.id, to.id, from.townName, to.townName, from.tile, to.tile);
        (this.amount, this.fee, this.arrive) = (amount, fee, arrive);
        sent = Find.TickManager.TicksGame;
        // Radio 0.353.0: a new transfer waits for its letter. Before, it began marked instructed (the default kept for older saves), so no letter
        // went and the silver arrived at the next hourly look.
        instructed = false;
    }

    /// <summary>A payment for a town order, from an account to the ordering town (no account there needed).</summary>
    public CreditUnionTransfer(int id, CreditUnionAccount from, Settlement town, int amount, int fee, int orderId)
    {
        this.id = id;
        (fromId, fromName, fromTile, toName, toTile, this.orderId) = (from.id, from.townName, from.tile, town.LabelCap, town.Tile, orderId);
        (this.amount, this.fee) = (amount, fee);
        sent = Find.TickManager.TicksGame;
        instructed = false;
    }

    /// <summary>Between one of our accounts and a faction's VTE bank, either way; on its way at once (no letter: VTE's bank has no post).</summary>
    public CreditUnionTransfer(int id, CreditUnionAccount ours, Faction faction, int amount, int fee, bool toVte, int journey)
    {
        this.id = id;
        string bank = "PhobosRadioVte_BankName".Translate(faction.Name.Named("FACTION")).Resolve();
        (vteFaction, this.toVte, this.amount, this.fee, this.journey) = (faction, toVte, amount, fee, journey);
        if (toVte) (fromId, fromName, fromTile, toName, toTile) = (ours.id, ours.townName, ours.tile, bank, ours.tile);
        else (toId, toName, toTile, fromName, fromTile) = (ours.id, ours.townName, ours.tile, bank, ours.tile);
        sent = Find.TickManager.TicksGame;
        arrive = sent + journey;
    }

    /// <summary>Silver handed to a visiting trader at a home, for the town's credit union: a deposit, or, with no account there, to join.</summary>
    public CreditUnionTransfer(int id, Map home, Settlement town, int amount, CreditUnionAccount? account)
    {
        this.id = id;
        (fromName, fromTile, toName, toTile, this.home) = (home.Parent.LabelCap, home.Tile, town.LabelCap, town.Tile, home.Parent);
        (this.amount, courier) = (amount, true);
        toId = account?.id ?? 0;
        joinTown = account == null ? town : null;
        sent = Find.TickManager.TicksGame;
    }

    /// <summary>How far along its way it is, 0 to 1.</summary>
    public float Done => !instructed ? 0f : arrive <= sent ? 1f : Mathf.Clamp01((Find.TickManager.TicksGame - sent) / (float)(arrive - sent));

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Values.Look(ref fromId, "PhobosFromId");
        Scribe_Values.Look(ref toId, "PhobosToId");
        Scribe_Values.Look(ref amount, "PhobosAmount");
        Scribe_Values.Look(ref fee, "PhobosFee");
        Scribe_Values.Look(ref sent, "PhobosSent");
        Scribe_Values.Look(ref arrive, "PhobosArrive");
        Scribe_Values.Look(ref journey, "PhobosJourney");
        // Older saves had no letter: their transfers were already on the road (default true).
        Scribe_Values.Look(ref instructed, "PhobosInstructed", true);
        Scribe_Values.Look(ref asking, "PhobosAsking");
        Scribe_Values.Look(ref letters, "PhobosLetters");
        Scribe_Values.Look(ref orderId, "PhobosOrderId");
        Scribe_References.Look(ref joinTown, "PhobosJoinTown");
        Scribe_Values.Look(ref courier, "PhobosCourier");
        Scribe_References.Look(ref vteFaction, "PhobosVteFaction");
        Scribe_Values.Look(ref toVte, "PhobosToVte");
        Scribe_Values.Look(ref robbedBy, "PhobosRobbedBy");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref fromName, "PhobosFromName", "");
        Scribe_Values.Look(ref toName, "PhobosToName", "");
        Scribe_Values.Look(ref fromTile, "PhobosFromTile");
        Scribe_Values.Look(ref toTile, "PhobosToTile");
    }
}

/// <summary>The colony's credit union accounts, saved with the game.</summary>
public sealed class GameComponent_PhobosCreditUnion : GameComponent
{
    List<CreditUnionAccount> accounts = new();
    List<CreditUnionTransfer> transfers = new();
    /// <summary>Radio 0.356.0 (slice D): open loans, and when each faction last lent (the wait before the next).</summary>
    List<CreditUnionLoan> loans = new();
    List<CreditUnionLoanWait> waits = new();
    int nextId = 1;
    /// <summary>Bumped on every change, so the Ledger page rebuilds its rows only then.</summary>
    public int Version { get; private set; }

    public GameComponent_PhobosCreditUnion(Game game) { }

    public static GameComponent_PhobosCreditUnion? Current => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosCreditUnion>(Verse.Current.Game);

    public IReadOnlyList<CreditUnionAccount> Accounts => accounts;

    public IReadOnlyList<CreditUnionTransfer> Transfers => transfers;

    public void AddTransfer(CreditUnionTransfer transfer)
    {
        transfers.Add(transfer);
        Changed();
    }

    public void RemoveTransfer(CreditUnionTransfer transfer)
    {
        transfers.Remove(transfer);
        Changed();
    }

    public int NextId() => nextId++;

    public IReadOnlyList<CreditUnionLoan> Loans => loans;

    public void AddLoan(CreditUnionLoan loan)
    {
        loans.Add(loan);
        Changed();
    }

    public void RemoveLoan(CreditUnionLoan loan)
    {
        loans.Remove(loan);
        Changed();
    }

    public CreditUnionLoanWait? Wait(Faction? faction) => faction == null ? null : waits.Find(each => each.faction == faction);

    public void Waited(Faction faction, int day, int term)
    {
        CreditUnionLoanWait wait = Wait(faction) ?? new CreditUnionLoanWait { faction = faction };
        if (!waits.Contains(wait)) waits.Add(wait);
        (wait.day, wait.term) = (day, term);
    }

    public void Add(CreditUnionAccount account)
    {
        accounts.Add(account);
        Changed();
    }

    public void Remove(CreditUnionAccount account)
    {
        accounts.Remove(account);
        Changed();
    }

    public void Changed() => Version++;

    public override void GameComponentTick()
    {
        if (accounts.Count == 0 && transfers.Count == 0 && loans.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if (now % GenDate.TicksPerHour != 0) return;
        for (int i = transfers.Count - 1; i >= 0; i--)
        {
            // Radio 0.347.0: one still waiting for its letter (lost, or no way before) is sent again.
            if (!transfers[i].instructed)
            {
                CreditUnion.Instruct(transfers[i]);
                continue;
            }
            if (transfers[i].arrive > now) continue;
            CreditUnionTransfer transfer = transfers[i];
            transfers.RemoveAt(i);
            CreditUnion.TransferCame(transfer);
        }

        foreach (CreditUnionAccount account in accounts.ToList())
        {
            CreditUnion.Hourly(account);
            if (now % GenDate.TicksPerDay != 0) continue;
            CreditUnion.NoteTrust(account);
            CreditUnion.Daily(account);
        }
        if (now % GenDate.TicksPerDay == 0)
            foreach (CreditUnionLoan loan in loans.ToList()) CreditUnion.LoanDaily(loan);
        Changed(); // A statement that came changes what the page knows.
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref accounts, "PhobosRadio_CreditUnions", LookMode.Deep);
        Scribe_Collections.Look(ref transfers, "PhobosRadio_CreditUnionTransfers", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadio_CreditUnionNextId", 1);
        Scribe_Collections.Look(ref loans, "PhobosRadio_CreditUnionLoans", LookMode.Deep);
        Scribe_Collections.Look(ref waits, "PhobosRadio_CreditUnionLoanWaits", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            loans ??= new List<CreditUnionLoan>();
            loans.RemoveAll(static loan => loan == null);
            waits ??= new List<CreditUnionLoanWait>();
            waits.RemoveAll(static wait => wait?.faction == null);
            transfers ??= new List<CreditUnionTransfer>();
            transfers.RemoveAll(static transfer => transfer == null);
            accounts ??= new List<CreditUnionAccount>();
            accounts.RemoveAll(static account => account == null);
            Changed();
        }
    }
}
