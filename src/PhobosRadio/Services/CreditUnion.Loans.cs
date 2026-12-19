using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Loans from a town's credit union (Radio 0.356.0; MD18 slice D, from the owner's cards of 9 Dec 2026). A member town at "familiar" or closer
/// lends by trust from its own vault (a quarter at familiar, half at trusted [A]); interest is daily and simple, at a yearly rate times the
/// economy's mood for the town (1 until the living economy is designed). Each day the account pays that day's interest from what it holds above
/// its share, and from the due day on, all that is owed; Repay pays more at any time. (The borrowed silver sits in the same account, so a daily
/// repayment of everything would take it straight back.) One loan a faction at a time, and the next only once the last one's term has passed, even if repaid early (VTE's fix, held here and
/// saved). Missed, the answer is measured by how late, how heavy the debt is for the town and the mood: the account cannot be drawn on and the
/// faction lends no more, then goodwill falls, then the town's tie by letter slips, and at last, for a heavy debt, the faction's debt collectors
/// visit (Radio 0.359.0; the owner's card: our own visit, an exception to the storyteller rule with its setting, "Debt collectors").
/// <para>Cost: nothing per tick. Once a day, a few sums per open loan (a handful at most). Saved: one small record per loan, one date per faction.</para>
/// </summary>
public static partial class CreditUnion
{
    /// <summary>Plain days late before goodwill falls, and before the town's tie slips (both measured by <see cref="LoanRule.StepAfter"/>) [A].</summary>
    const int GoodwillAfterDays = 7, TieAfterDays = 30, GoodwillEveryDays = 30;
    /// <summary>Debt collectors [A]: plain days late (measured as the other steps), how heavy the debt must be, how often they come, and the
    /// goodwill a refusal costs and a payment wins back.</summary>
    const int CollectorsAfterDays = 120, CollectorsEveryDays = 30, RefusedGoodwill = 40, PaidGoodwill = 5;
    const float CollectorsWeight = 0.5f;

    public static IReadOnlyList<CreditUnionLoan> Loans => Store?.Loans ?? (IReadOnlyList<CreditUnionLoan>)System.Array.Empty<CreditUnionLoan>();

    /// <summary>The economy's view of a town, for every loan sum: the living economy's hardship for it (Radio 0.367.0, EC3), above 1 in hard times.</summary>
    public static float Mood(Settlement? town) => LivingEconomy.Hardship(town);

    public static CreditUnionLoan? LoanOf(Faction? faction) => faction == null ? null : Loans.FirstOrDefault(loan => loan.faction == faction);

    /// <summary>The share of its vault a town lends the colony by trust: none below familiar.</summary>
    static float TrustShare(Settlement town) => TownPost.Stage(town) >= TownPost.HoldsFrom ? Rules.creditUnionLoanTrustedShare
        : LedgerRule.CloseEnough(TownPost.Stage(town), PayAheadFrom) ? Rules.creditUnionLoanFamiliarShare : 0f;

    /// <summary>The most this account's town lends now.</summary>
    public static int LoanLimit(CreditUnionAccount account) =>
        account.town is { Destroyed: false } town ? LoanRule.Limit(account.vault, TrustShare(town), Mood(town)) : 0;

    /// <summary>Why the colony cannot borrow at this account now (any amount); null when it can.</summary>
    public static string? LoanRefusal(CreditUnionAccount account)
    {
        if (!RadioMod.Settings.creditUnions || !RadioMod.Settings.creditUnionLoans) return "PhobosRadioLoan_Off".Translate().Resolve();
        if (account.town is not { Destroyed: false } town) return "PhobosRadioBank_NoTown".Translate().Resolve();
        if (Refusal(town) is { } refused) return refused;
        if (OutHold(account) is { } held) return held;
        if (!LedgerRule.CloseEnough(TownPost.Stage(town), PayAheadFrom)) return "PhobosRadioBank_NotFamiliar".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (LoanOf(account.faction) is { } open) return "PhobosRadioLoan_Open".Translate(open.townName.Named("TOWN"), open.owed.Named("OWED")).Resolve();
        if (Store!.Wait(account.faction) is { } wait && !LoanRule.MayBorrowAgain(GenDate.DaysPassed, wait.day, wait.term))
            return "PhobosRadioLoan_Wait".Translate((wait.day + wait.term - GenDate.DaysPassed).Named("DAYS")).Resolve();
        if (LoanLimit(account) <= 0) return "PhobosRadioLoan_TownPoor".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>Borrows: the amount is credited to the account (drawn from the town's silver only when taken out), owed with daily interest until repaid. Returns what happened, or why not.</summary>
    public static string TakeLoan(CreditUnionAccount account, int amount, int term)
    {
        if (LoanRefusal(account) is { } refused) return refused;
        if (amount <= 0 || amount > LoanLimit(account)) return "PhobosRadioLoan_TooMuch".Translate(LoanLimit(account).Named("MOST")).Resolve();
        if (!LoanRule.Terms.Contains(term)) return "PhobosRadioLoan_NoTerm".Translate().Resolve();
        Settlement town = account.town!;
        // The loan is credited to the balance, which is a claim on the town's vault: the vault pays only when the silver is drawn out.
        Change(account, amount, CreditUnionEntry.Loan);
        int today = GenDate.DaysPassed;
        var loan = new CreditUnionLoan(Store!.NextId(), account, amount, today, term, Rules.creditUnionLoanYearly);
        Store.AddLoan(loan);
        Store.Waited(account.faction!, today, term);
        string text = "PhobosRadioLoan_Taken".Translate(amount.Named("AMOUNT"), town.LabelCap.Named("TOWN"), term.Named("DAYS"),
            LoanRule.OwedOnDueDay(amount, loan.yearly, Mood(town), term).Named("DUE")).Resolve();
        Told(text, town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "loan taken"))
            Seen.Note("radio.credit-union", null, town.LabelCap + ": " + amount, "loan taken", new[] { new KeyValuePair<string, double>("silver", amount), new KeyValuePair<string, double>("days", term) });
        return text;
    }

    /// <summary>Pays what the faction's account holds above its share into the loan now, interest first, as the daily look does. Returns what happened.</summary>
    public static string RepayNow(CreditUnionLoan loan)
    {
        int paid = Repay(loan, loan.owed);
        return paid > 0 ? "PhobosRadioLoan_Repaid".Translate(paid.Named("AMOUNT"), loan.townName.Named("TOWN"), loan.owed.Named("OWED")).Resolve()
            : "PhobosRadioLoan_NothingFree".Translate(loan.townName.Named("TOWN")).Resolve();
    }

    /// <summary>Why nothing can be paid now; null when something can.</summary>
    public static string? RepayRefusal(CreditUnionLoan loan) =>
        PayerFor(loan) is not { } account ? "PhobosRadioLoan_NoAccount".Translate(loan.townName.Named("TOWN")).Resolve()
        : Frozen(account) is { } frozen ? frozen
        : LedgerRule.Free(account.balance, account.share) <= 0 ? "PhobosRadioLoan_NothingFree".Translate(account.townName.Named("TOWN")).Resolve() : null;

    /// <summary>The account that repays a loan: the colony's account at the faction's towns, the one it was taken at first (it may have fallen and moved).</summary>
    static CreditUnionAccount? PayerFor(CreditUnionLoan loan) =>
        Accounts.FirstOrDefault(each => each.id == loan.accountId) ?? Accounts.FirstOrDefault(each => each.faction == loan.faction && each.faction != null);

    /// <summary>Pays up to <paramref name="most"/> from the account's free silver into the loan; interest owed is counted paid first.</summary>
    static int Repay(CreditUnionLoan loan, int most)
    {
        if (PayerFor(loan) is not { } account || Frozen(account) != null) return 0;
        int pay = Mathf.Min(LedgerRule.Free(account.balance, account.share), Mathf.Min(most, loan.owed));
        if (pay <= 0) return 0;
        loan.interestDue = Mathf.Max(0, loan.interestDue - pay);
        Change(account, -pay, CreditUnionEntry.LoanRepaid);
        loan.owed -= pay;
        if (loan.owed <= 0) Settled(loan);
        Store?.Changed();
        return pay;
    }

    static void Settled(CreditUnionLoan loan)
    {
        Store?.RemoveLoan(loan);
        string text = "PhobosRadioLoan_Settled".Translate(loan.townName.Named("TOWN")).Resolve();
        Told(text, loan.town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.credit-union", null, "loan settled"))
            Seen.Note("radio.credit-union", null, loan.townName + ": " + loan.principal, "loan settled", new[] { new KeyValuePair<string, double>("late", loan.DaysLate) });
    }

    // ---- Debt collectors (Radio 0.359.0) ----

    /// <summary>
    /// The lending faction's own visitors come to the home nearest the town to collect (the game's visitor group, its own size), and ask: pay
    /// from the silver at home, or refuse. Our event, on the owner's word and behind its setting; a refusal costs goodwill, and whatever follows
    /// is the game's own hostility, never a raid of ours.
    /// </summary>
    static void SendCollectors(CreditUnionLoan loan, Settlement town, Faction lender)
    {
        Map? home = Find.Maps.Where(static map => map.IsPlayerHome).OrderBy(map => WorldPlaces.TilesApart(map.Tile, town.Tile)).FirstOrDefault();
        if (home == null) return;
        loan.lastCollectorsDay = GenDate.DaysPassed;
        var parms = new IncidentParms { target = home, faction = lender, forced = true, points = StorytellerUtility.DefaultThreatPointsNow(home) };
        if (!IncidentDefOf.VisitorGroup.Worker.TryExecute(parms)) return;
        UI.DebtCollectorsDialog.Open(loan, home, SilverOn(home).Sum(static thing => thing.stackCount));
        if (Seen.Wants("radio.credit-union", null, "collectors came"))
            Seen.Note("radio.credit-union", null, loan.townName + ": " + loan.owed, "collectors came", new[] { new KeyValuePair<string, double>("owed", loan.owed) });
    }

    /// <summary>The colony pays the collectors from its silver at home: what is owed, or as much as there is. Returns what happened.</summary>
    public static string PayCollectors(CreditUnionLoan loan, Map home)
    {
        int held = SilverOn(home).Sum(static thing => thing.stackCount);
        int pay = Mathf.Min(held, loan.owed);
        if (pay <= 0) return RefuseCollectors(loan);
        Stacks.Spend(SilverOn(home), pay);
        loan.owed -= pay;
        loan.interestDue = Mathf.Max(0, loan.interestDue - pay);
        if (loan.faction != null) WorldPost.Goodwill(loan.faction, PaidGoodwill);
        string text = "PhobosRadioLoan_CollectorsPaid".Translate(pay.Named("AMOUNT"), loan.townName.Named("TOWN"), loan.owed.Named("OWED")).Resolve();
        if (Seen.Wants("radio.credit-union", null, "collectors paid"))
            Seen.Note("radio.credit-union", null, loan.townName + ": " + pay, "collectors paid", new[] { new KeyValuePair<string, double>("silver", pay) });
        if (loan.owed <= 0) Settled(loan);
        else Store?.Changed();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        return text;
    }

    /// <summary>The colony refuses the collectors (or has nothing to give): the faction thinks much less of it, by the game's own goodwill.</summary>
    public static string RefuseCollectors(CreditUnionLoan loan)
    {
        if (loan.faction != null) loan.faction.TryAffectGoodwillWith(Faction.OfPlayer, -RefusedGoodwill, canSendMessage: true, canSendHostilityLetter: true);
        string text = "PhobosRadioLoan_CollectorsRefused".Translate((loan.faction?.Name ?? loan.townName).Named("FACTION"), RefusedGoodwill.Named("GOODWILL"),
            loan.owed.Named("OWED")).Resolve();
        if (Seen.Wants("radio.credit-union", null, "collectors refused")) Seen.Note("radio.credit-union", null, loan.townName + ": " + loan.owed, "collectors refused");
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        return text;
    }

    /// <summary>Why the colony may not draw on this account now: frozen (slice C), or an overdue loan with its faction (slice D). Deposits still go in.</summary>
    static string? OutHold(CreditUnionAccount account) =>
        Frozen(account) ?? (LoanOf(account.faction) is { Overdue: true } loan
            ? "PhobosRadioLoan_Held".Translate(loan.townName.Named("TOWN"), loan.owed.Named("OWED")).Resolve() : null);

    /// <summary>Once a day per open loan: interest, repayment from the account, and, once overdue, the measured steps.</summary>
    internal static void LoanDaily(CreditUnionLoan loan)
    {
        Settlement? town = loan.town is { Destroyed: false } alive ? alive : PayerFor(loan)?.town;
        float mood = Mood(town);
        int interest = LoanRule.Accrue(loan.owed, loan.yearly, mood, ref loan.carry);
        loan.owed += interest;
        loan.interestDue += interest;
        if (Repay(loan, GenDate.DaysPassed >= loan.DueDay ? loan.owed : loan.interestDue) > 0 && loan.owed <= 0) return;
        int late = loan.DaysLate;
        if (late <= 0) return;
        float weight = LoanRule.Weight(loan.owed, PayerFor(loan)?.vault ?? 0);
        if (!loan.toldOverdue)
        {
            loan.toldOverdue = true;
            Find.LetterStack.ReceiveLetter("PhobosRadioLoan_OverdueLabel".Translate(loan.townName.Named("TOWN")),
                "PhobosRadioLoan_Overdue".Translate(loan.townName.Named("TOWN"), loan.owed.Named("OWED")).Resolve(), LetterDefOf.NegativeEvent,
                town != null ? new LookTargets(town) : LookTargets.Invalid, loan.faction);
            if (Seen.Wants("radio.credit-union", null, "loan overdue")) Seen.Note("radio.credit-union", null, loan.townName + ": " + loan.owed, "loan overdue");
        }
        if (late >= LoanRule.StepAfter(GoodwillAfterDays, weight, mood) && GenDate.DaysPassed - loan.lastGoodwillDay >= GoodwillEveryDays && loan.faction != null)
        {
            loan.lastGoodwillDay = GenDate.DaysPassed;
            int loss = LoanRule.GoodwillLoss(weight, mood, Rules.creditUnionLoanGoodwillLeast, Rules.creditUnionLoanGoodwillMost);
            WorldPost.Goodwill(loan.faction, -loss);
            Told("PhobosRadioLoan_Goodwill".Translate(loan.faction.Name.Named("FACTION"), loss.Named("GOODWILL"), loan.owed.Named("OWED")).Resolve(), town, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.credit-union", null, "loan goodwill"))
                Seen.Note("radio.credit-union", null, loan.townName + ": " + loss, "loan goodwill", new[] { new KeyValuePair<string, double>("goodwill", loss) });
        }
        if (RadioMod.Settings.debtCollectors && town != null && weight >= CollectorsWeight && late >= LoanRule.StepAfter(CollectorsAfterDays, weight, mood)
            && GenDate.DaysPassed - loan.lastCollectorsDay >= CollectorsEveryDays && loan.faction is { } lender && !lender.HostileTo(Faction.OfPlayer))
            SendCollectors(loan, town, lender);
        if (!loan.tieSlipped && town != null && late >= LoanRule.StepAfter(TieAfterDays, weight, mood))
        {
            loan.tieSlipped = true;
            MailTies.Dropped(town, null);
            Told("PhobosRadioLoan_TieSlipped".Translate(town.LabelCap.Named("TOWN")).Resolve(), town, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.credit-union", null, "loan tie")) Seen.Note("radio.credit-union", null, loan.townName, "loan tie");
        }
    }
}

/// <summary>A loan from a town's credit union (Radio 0.356.0, MD18 slice D). Saved.</summary>
public sealed class CreditUnionLoan : IExposable
{
    public int id, accountId, principal, owed, takenDay, term;
    public float yearly, carry;
    /// <summary>Interest added and not yet paid: what the daily repayment takes before the due day.</summary>
    public int interestDue;
    public Settlement? town;
    public Faction? faction;
    public string townName = "";
    public bool toldOverdue, tieSlipped;
    public int lastGoodwillDay = -99999, lastCollectorsDay = -99999;

    public CreditUnionLoan() { }

    public CreditUnionLoan(int id, CreditUnionAccount account, int amount, int today, int term, float yearly)
    {
        (this.id, accountId, town, faction, townName) = (id, account.id, account.town, account.faction, account.townName);
        (principal, owed, takenDay, this.term, this.yearly) = (amount, amount, today, term, yearly);
    }

    public int DueDay => takenDay + term;

    public int DaysLate => Mathf.Max(0, GenDate.DaysPassed - DueDay);

    public bool Overdue => owed > 0 && GenDate.DaysPassed > DueDay;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Values.Look(ref accountId, "PhobosAccountId");
        Scribe_Values.Look(ref principal, "PhobosPrincipal");
        Scribe_Values.Look(ref owed, "PhobosOwed");
        Scribe_Values.Look(ref takenDay, "PhobosTakenDay");
        Scribe_Values.Look(ref term, "PhobosTerm");
        Scribe_Values.Look(ref yearly, "PhobosYearly");
        Scribe_Values.Look(ref carry, "PhobosCarry");
        Scribe_Values.Look(ref interestDue, "PhobosInterestDue");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref townName, "PhobosTownName", "");
        Scribe_Values.Look(ref toldOverdue, "PhobosToldOverdue");
        Scribe_Values.Look(ref tieSlipped, "PhobosTieSlipped");
        Scribe_Values.Look(ref lastGoodwillDay, "PhobosLastGoodwillDay", -99999);
        Scribe_Values.Look(ref lastCollectorsDay, "PhobosLastCollectorsDay", -99999);
    }
}

/// <summary>When the colony last borrowed from a faction, and for how long: the wait before the next loan (VTE's fix). Saved.</summary>
public sealed class CreditUnionLoanWait : IExposable
{
    public Faction? faction;
    public int day, term;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref day, "PhobosDay");
        Scribe_Values.Look(ref term, "PhobosTerm");
    }
}
