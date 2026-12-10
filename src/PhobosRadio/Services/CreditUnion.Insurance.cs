using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The colony's crop insurance at a town's credit union (Radio 0.391.0; docs/development/living-economy-next.md, CI1 to CI4; the owner's answers of
/// 10 Dec 2026). The policy measures the colony's own tile's harvest share, as a town's is measured (CI-b), priced from that tile's past by
/// <see cref="InsuranceRule"/>. A quadrum's premium is paid from the account <b>in advance</b>, when the policy is taken and at each turn for the next
/// quadrum, so cover cannot be taken when a bad quadrum is already showing, nor dropped when a good one is; it goes into the town's vault, the union's
/// reserve, and a claim is paid from that vault and the town's silver, in part when it is short (CI4), with a letter.
/// <para>Cost: once a quadrum, a few sums an account with a policy. Saved: five numbers on the account.</para>
/// </summary>
public static partial class CreditUnion
{
    /// <summary>The colony's tile an account's policy measures: its home's, or any home's.</summary>
    static PlanetTile CoverTile(CreditUnionAccount account) => Home(account)?.Tile ?? PlanetTile.Invalid;

    /// <summary>The colony's place in the economy for an account's policy, its past worked out the first time it is asked for.</summary>
    public static EconomyPlace? CoverPlace(CreditUnionAccount account) => LivingEconomy.ColonyOf(CoverTile(account));

    /// <summary>The premium a quadrum for a cover at this account, priced from the colony's tile's past, in whole silver.</summary>
    public static int PremiumFor(CreditUnionAccount account, int cover) =>
        CoverPlace(account) is { } place ? Mathf.CeilToInt((float)InsuranceRule.Premium(cover, place.shares, LivingEconomy.F)) : 0;

    /// <summary>The most cover an account may take: what its town holds, so a claim on a full shortfall could be met in ordinary times.</summary>
    public static int CoverMost(CreditUnionAccount account) => Mathf.Max(0, Mathf.Min(Rules.creditUnionCoverMost, Holds(account)));

    /// <summary>Why the colony cannot take cover at this account now; null when it can.</summary>
    public static string? CoverRefusal(CreditUnionAccount account)
    {
        if (!LivingEconomy.Insuring) return "PhobosLedger_InsureOff".Translate().Resolve();
        if (Frozen(account) is { } frozen) return frozen;
        if (CoverPlace(account) is not { } place) return "PhobosLedger_InsureNoHome".Translate().Resolve();
        if (!InsuranceRule.Offered(place.shares, LivingEconomy.F))
            return "PhobosLedger_InsureTooNew".Translate(LivingEconomy.F.insuranceHistoryLeast.Named("QUADRUMS"), place.shares.Count.Named("KNOWN")).Resolve();
        if (CoverMost(account) < CoverLeast) return "PhobosLedger_InsureTownPoor".Translate(account.townName.Named("TOWN")).Resolve();
        int least = PremiumFor(account, CoverLeast);
        if (LedgerRule.Free(account.balance, account.share) < least)
            return "PhobosRadioBank_AccountShort".Translate(LedgerRule.Free(account.balance, account.share).Named("FREE"), account.share.Named("SHARE")).Resolve();
        return null;
    }

    /// <summary>The least cover offered, in silver of a quadrum's harvest.</summary>
    public const int CoverLeast = 50;

    /// <summary>The terms, read before taking: the cover, the premium a quadrum, the line, how often the tile's harvest fell below it and by how much.</summary>
    public static string CoverTerms(CreditUnionAccount account, int cover)
    {
        EconomyFigures f = LivingEconomy.F;
        IReadOnlyList<float> shares = CoverPlace(account)?.shares ?? (IReadOnlyList<float>)new List<float>();
        return "PhobosLedger_InsureTerms".Translate(cover.Named("COVER"), PremiumFor(account, cover).Named("PREMIUM"), Mathf.RoundToInt(f.insuranceLine * 100f).Named("LINE"),
            Mathf.RoundToInt((float)InsuranceRule.Risk(shares, f) * 100f).Named("RISK"), Mathf.RoundToInt((float)InsuranceRule.MeanLoss(shares, f) * 100f).Named("LOSS"),
            shares.Count.Named("QUADRUMS"), account.townName.Named("TOWN")).Resolve();
    }

    /// <summary>Takes cover: the first quadrum's premium paid now, the cover running from the next quadrum.</summary>
    public static string TakeCover(CreditUnionAccount account, int cover)
    {
        if (CoverRefusal(account) is { } refused) return refused;
        cover = Mathf.Clamp(cover, CoverLeast, CoverMost(account));
        int premium = PremiumFor(account, cover);
        if (LedgerRule.Free(account.balance, account.share) < premium)
            return "PhobosRadioBank_AccountShort".Translate(LedgerRule.Free(account.balance, account.share).Named("FREE"), account.share.Named("SHARE")).Resolve();
        int next = GameComponent_PhobosEconomy.QuadrumNow + 1;
        account.cover = cover;
        // Taken again while a quadrum ahead is already paid for: the new cover starts with the next premium, at the turn.
        if (account.coverPaidThrough >= next) premium = 0;
        else
        {
            account.coverFrom = account.coverPaidThrough = next;
            account.coverPaid = cover;
            Pay(account, premium);
        }
        if (Seen.Wants("radio.crop-insurance", null, "taken"))
            Seen.Note("radio.crop-insurance", null, account.townName + ": " + cover, "taken",
                new[] { new KeyValuePair<string, double>("cover", cover), new KeyValuePair<string, double>("premium", premium) });
        return "PhobosLedger_InsureTaken".Translate(account.townName.Named("TOWN"), cover.Named("COVER"), premium.Named("PREMIUM")).Resolve();
    }

    /// <summary>Drops cover: what was paid for the quadrum under way still covers it; nothing comes back.</summary>
    public static string DropCover(CreditUnionAccount account)
    {
        account.cover = 0;
        Store?.Changed();
        return "PhobosLedger_InsureDropped".Translate(account.townName.Named("TOWN")).Resolve();
    }

    static void Pay(CreditUnionAccount account, int premium)
    {
        if (premium <= 0) return;
        account.vault += premium;
        account.coverIn += premium;
        Change(account, -premium, CreditUnionEntry.Premium);
    }

    /// <summary>
    /// A quadrum's turn for every policy (after the colonies' harvests are closed): a claim on the quadrum that closed if it was paid for, from the town's
    /// vault and silver, in part when short (CI4); then the next quadrum's premium, or the policy lapses with a letter saying why.
    /// </summary>
    internal static void CoverTurn(int closed)
    {
        if (Store is not { } store) return;
        EconomyFigures f = LivingEconomy.F;
        foreach (CreditUnionAccount account in store.Accounts.ToArray())
        {
            if (account.coverPaidThrough < 0 || CoverPlace(account) is not { } place) continue;
            if (account.coverFrom <= closed && account.coverPaidThrough >= closed && place.shareNow >= 0f)
                Claim(account, Mathf.FloorToInt((float)InsuranceRule.Claim(account.coverPaid, place.shareNow, f)), place.shareNow);
            if (account.cover <= 0)
            {
                if (account.coverPaidThrough <= closed) (account.coverPaidThrough, account.coverFrom, account.coverPaid) = (-1, -1, 0);
                continue;
            }
            // Already paid for the quadrum ahead (taken in the quadrum that just closed).
            if (account.coverPaidThrough > closed)
            {
                account.coverPaid = account.cover;
                continue;
            }
            string? why = Frozen(account);
            int premium = PremiumFor(account, account.cover);
            if (why == null && LedgerRule.Free(account.balance, account.share) < premium)
                why = "PhobosRadioBank_AccountShort".Translate(LedgerRule.Free(account.balance, account.share).Named("FREE"), account.share.Named("SHARE")).Resolve();
            if (why != null)
            {
                account.cover = account.coverPaid = 0;
                account.coverPaidThrough = account.coverFrom = -1;
                Find.LetterStack.ReceiveLetter("PhobosLedger_InsureLapsedLabel".Translate(account.townName.Named("TOWN")),
                    "PhobosLedger_InsureLapsed".Translate(account.townName.Named("TOWN"), why.Named("WHY")).Resolve(), LetterDefOf.NegativeEvent,
                    account.town is { Destroyed: false } lapsed ? new LookTargets(lapsed) : LookTargets.Invalid);
                continue;
            }
            account.coverPaidThrough = closed + 1;
            account.coverPaid = account.cover;
            Pay(account, premium);
        }
    }

    static void Claim(CreditUnionAccount account, int claim, float share)
    {
        if (claim <= 0) return;
        int paid = Draw(account, claim);
        account.coverOut += paid;
        if (paid > 0) Change(account, paid, CreditUnionEntry.CoverPaid);
        string text = paid >= claim
            ? "PhobosLedger_InsurePaid".Translate(account.townName.Named("TOWN"), Mathf.RoundToInt(share * 100f).Named("SHARE"), paid.Named("PAID")).Resolve()
            : "PhobosLedger_InsurePaidPart".Translate(account.townName.Named("TOWN"), Mathf.RoundToInt(share * 100f).Named("SHARE"), claim.Named("CLAIM"), paid.Named("PAID")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosLedger_InsurePaidLabel".Translate(account.townName.Named("TOWN")), text, paid >= claim ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent,
            account.town is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.crop-insurance", null, paid >= claim ? "paid" : "paid in part"))
            Seen.Note("radio.crop-insurance", null, account.townName + ": " + paid + " of " + claim, paid >= claim ? "paid" : "paid in part",
                new[] { new KeyValuePair<string, double>("claim", claim), new KeyValuePair<string, double>("paid", paid) });
    }
}
