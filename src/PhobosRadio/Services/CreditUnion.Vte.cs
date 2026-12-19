using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Transfers between our credit unions and Vanilla Trading Expanded's faction banks (Radio 0.363.0; MD18 slice E, the owner's card: "show it,
/// and transfer between"). Each side's own fee: ours by distance to the faction's nearest town, VTE's by its goodwill curve. The silver leaves
/// one side at once and reaches the other at a caravan's pace; VTE's balance moves only through its own setter (<see cref="VteBanks"/>).
/// Each side shows only its own balance, so no silver is ever held twice.
/// <para>Cost: nothing per tick; a VTE transfer is one more record in the hourly look. Saved: the faction and the direction on the record.</para>
/// </summary>
public static partial class CreditUnion
{
    /// <summary>The faction's town nearest an account, where a transfer to or from its VTE bank is reckoned; the account's own tile when none.</summary>
    static PlanetTile BankTile(Faction faction, PlanetTile near) =>
        Find.WorldObjects.Settlements.Where(each => each.Faction == faction).OrderBy(each => WorldPlaces.TilesApart(each.Tile, near))
            .FirstOrDefault()?.Tile ?? near;

    /// <summary>Our fee for a transfer between an account and a faction's VTE bank.</summary>
    public static int VteOurFee(CreditUnionAccount account, Faction faction, int amount) => FeeTo(account, BankTile(faction, account.tile), amount);

    /// <summary>What VTE keeps of an amount moving into or out of its bank now: its fee by goodwill, rounded up.</summary>
    public static int VteTheirFee(Faction faction, int amount) => Mathf.CeilToInt(amount * VteBanks.Fee(faction));

    public static string? ToVteRefusal(CreditUnionAccount from, Faction faction, int amount)
    {
        if (!RadioMod.Settings.creditUnions) return "PhobosRadioBank_Off".Translate().Resolve();
        if (!VteBanks.Ready) return "PhobosRadioVte_NotReady".Translate().Resolve();
        if (OutHold(from) is { } held) return held;
        if (amount <= 0) return "PhobosRadioBank_NoAmount".Translate().Resolve();
        int fee = VteOurFee(from, faction, amount);
        if (!LedgerRule.CanPay(from.balance, from.share, amount, fee))
            return "PhobosRadioBank_TransferShort".Translate(amount.Named("AMOUNT"), fee.Named("FEE"), LedgerRule.Free(from.balance, from.share).Named("FREE")).Resolve();
        return null;
    }

    /// <summary>Sends silver from one of our accounts to a faction's VTE bank. The paying town hands it over at once, whole or not at all.</summary>
    public static string ToVte(CreditUnionAccount from, Faction faction, int amount)
    {
        if (ToVteRefusal(from, faction, amount) is { } refused) return refused;
        int drawn = Draw(from, amount);
        if (drawn < amount)
        {
            from.vault += drawn;
            return "PhobosRadioVte_TownPoor".Translate(from.townName.Named("TOWN"), amount.Named("AMOUNT")).Resolve();
        }
        int fee = VteOurFee(from, faction, amount), theirs = VteTheirFee(faction, amount);
        Change(from, -(amount + fee), CreditUnionEntry.TransferOut);
        var transfer = new CreditUnionTransfer(Store!.NextId(), from, faction, amount - theirs, fee, toVte: true, Journey(from.tile, BankTile(faction, from.tile)));
        Store.AddTransfer(transfer);
        string text = "PhobosRadioVte_Sent".Translate(amount.Named("AMOUNT"), from.townName.Named("FROM"), transfer.toName.Named("TO"), fee.Named("FEE"), theirs.Named("THEIRS")).Resolve();
        Told(text, from.town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "vte sent"))
            Seen.Note("radio.credit-union", null, from.townName + " → " + transfer.toName + ": " + amount, "vte sent", new[] { new KeyValuePair<string, double>("theirs", theirs) });
        return text;
    }

    public static string? FromVteRefusal(Faction faction, CreditUnionAccount to, int amount)
    {
        if (!RadioMod.Settings.creditUnions) return "PhobosRadioBank_Off".Translate().Resolve();
        if (!VteBanks.Ready) return "PhobosRadioVte_NotReady".Translate().Resolve();
        if (Frozen(to) is { } frozen) return frozen;
        if (amount <= 0) return "PhobosRadioBank_NoAmount".Translate().Resolve();
        if (VteBanks.Balance(faction) < amount) return "PhobosRadioVte_Short".Translate(VteBanks.Balance(faction).Named("BALANCE")).Resolve();
        if (amount <= VteTheirFee(faction, amount) + VteOurFee(to, faction, amount)) return "PhobosRadioVte_FeesEatIt".Translate().Resolve();
        return null;
    }

    /// <summary>Takes silver out of a faction's VTE bank (through its own setter, its fee kept by it) to one of our accounts.</summary>
    public static string FromVte(Faction faction, CreditUnionAccount to, int amount)
    {
        if (FromVteRefusal(faction, to, amount) is { } refused) return refused;
        if (!VteBanks.Add(faction, -amount)) return "PhobosRadioVte_Short".Translate(VteBanks.Balance(faction).Named("BALANCE")).Resolve();
        int theirs = VteTheirFee(faction, amount), fee = VteOurFee(to, faction, amount);
        var transfer = new CreditUnionTransfer(Store!.NextId(), to, faction, amount - theirs - fee, fee, toVte: false, Journey(BankTile(faction, to.tile), to.tile));
        Store.AddTransfer(transfer);
        string text = "PhobosRadioVte_Taken".Translate(amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), to.townName.Named("TO"), theirs.Named("THEIRS"), fee.Named("FEE")).Resolve();
        Told(text, to.town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "vte taken"))
            Seen.Note("radio.credit-union", null, transfer.fromName + " → " + to.townName + ": " + amount, "vte taken", new[] { new KeyValuePair<string, double>("theirs", theirs) });
        return text;
    }

    /// <summary>A transfer to or from a VTE bank has come. With its end gone (the bank, or our account), it goes back to where it started.</summary>
    static void VteCame(CreditUnionTransfer transfer)
    {
        Faction faction = transfer.vteFaction!;
        CreditUnionAccount? ours = Store?.Accounts.FirstOrDefault(each => each.id == (transfer.toVte ? transfer.fromId : transfer.toId));
        string text;
        if (transfer.toVte && VteBanks.Add(faction, transfer.amount))
            text = "PhobosRadioBank_Arrived".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve();
        else if (!transfer.toVte && ours != null)
        {
            ours.vault += transfer.amount;
            Change(ours, transfer.amount, CreditUnionEntry.TransferIn);
            text = "PhobosRadioBank_Arrived".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve();
        }
        else if (transfer.toVte && ours != null)
        {
            ours.vault += transfer.amount;
            Change(ours, transfer.amount, CreditUnionEntry.Refund);
            text = "PhobosRadioBank_CameBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TO"), transfer.fromName.Named("FROM")).Resolve();
        }
        else if (!transfer.toVte && VteBanks.Add(faction, transfer.amount))
            text = "PhobosRadioBank_CameBack".Translate(transfer.amount.Named("AMOUNT"), transfer.toName.Named("TO"), transfer.fromName.Named("FROM")).Resolve();
        else text = "PhobosRadioBank_TransferLost".Translate(transfer.amount.Named("AMOUNT"), transfer.fromName.Named("FROM"), transfer.toName.Named("TO")).Resolve();
        Told(text, ours?.town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.credit-union", null, "vte arrived")) Seen.Note("radio.credit-union", null, transfer.fromName + " → " + transfer.toName + ": " + transfer.amount, "vte arrived");
    }
}
