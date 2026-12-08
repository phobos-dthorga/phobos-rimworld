using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A town's credit union, at the counter (Radio 0.342.0; MD18): the account as the town's books have it and as the colony last heard, the
/// caravan's silver, the game's own count box and arrows for an amount, and join, pay in, take out and leave, each greyed with its reason.
/// Presentation only: each button is one call to <see cref="CreditUnion"/>.
/// </summary>
public sealed class Dialog_PhobosCreditUnion : KitDialog
{
    const float ButtonHeight = 34f, ButtonWidth = 160f, Gap = 8f;

    readonly Settlement town;
    int amount = 100;
    string buffer = "100";

    public Dialog_PhobosCreditUnion(Settlement town) => this.town = town;

    protected override Vector2 WantedSize => new(620f, 460f);

    protected override string Title => "PhobosRadioBank_Title".Translate(town.LabelCap.Named("TOWN")).Resolve();

    protected override void DrawBody(Rect body, Rect whole)
    {
        Caravan? caravan = CreditUnion.CaravanAt(town);
        CreditUnionAccount? account = CreditUnion.Of(town);
        float y = body.y;
        string intro = account == null
            ? "PhobosRadioBank_IntroJoin".Translate(town.LabelCap.Named("TOWN"), RadioRulesDef.Current.creditUnionShare.Named("SHARE")).Resolve()
            : "PhobosRadioBank_IntroMember".Translate(town.LabelCap.Named("TOWN")).Resolve();
        using (new TextBlock(GameFont.Small))
        {
            float height = Text.CalcHeight(intro, body.width);
            Widgets.Label(new Rect(body.x, y, body.width, height), intro);
            y += height + Gap;
        }
        var tiles = new List<KitTile>
        {
            new("PhobosRadioBank_TileBalance".Translate().Resolve(), account == null ? "-" : account.balance.ToString(), KitColours.Good,
                "PhobosRadioBank_TileBalanceTip".Translate().Resolve()),
            new("PhobosRadioBank_TileFree".Translate().Resolve(), account == null ? "-" : LedgerRule.Free(account.balance, account.share).ToString(), Color.white,
                "PhobosRadioBank_TileFreeTip".Translate((account?.share ?? RadioRulesDef.Current.creditUnionShare).Named("SHARE")).Resolve()),
            new("PhobosRadioBank_TileCaravan".Translate().Resolve(), caravan == null ? "-" : CreditUnion.SilverIn(caravan).ToString(),
                caravan == null ? KitColours.Quiet : Color.white, caravan == null ? "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve() : caravan.LabelCap),
        };
        y += KitTiles.Grid(new Rect(body.x, y, body.width, 0f), tiles, tiles.Count) + Gap * 2f;

        if (account == null)
        {
            // The rest of slice C (the owner's card): join in person, by a transfer of the share from another account, or on a promise.
            Button(new Rect(body.x, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_Join".Translate().Resolve(), CreditUnion.JoinRefusal(town, caravan), () => CreditUnion.Join(town, caravan));
            DrawJoinByTransfer(new Rect(body.x + ButtonWidth + Gap, y, ButtonWidth, ButtonHeight));
            Button(new Rect(body.x + 2f * (ButtonWidth + Gap), y, ButtonWidth, ButtonHeight), "PhobosRadioBank_JoinOnPromise".Translate().Resolve(),
                CreditUnion.JoinOnPromiseRefusal(town), () => CreditUnion.JoinOnPromise(town), "PhobosRadioBank_JoinOnPromiseTip".Translate(RadioRulesDef.Current.creditUnionShare.Named("SHARE")).Resolve());
            y += ButtonHeight + Gap * 2f;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(body.x, y, 120f, 28f), "PhobosRadioBank_Amount".Translate());
        Widgets.IntEntry(new Rect(body.x + 120f, y, body.width - 120f, 28f), ref amount, ref buffer, 10);
        if (amount < 0) { amount = 0; buffer = "0"; }
        y += 28f + Gap * 2f;
        // With their trader (the owner's card): a deposit, or the share and the rest to join. Shown only while one of theirs visits a home.
        if (CreditUnion.CourierFor(town) is { } courier)
            Button(new Rect(body.xMax - ButtonWidth, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_Courier".Translate().Resolve(), CreditUnion.CourierRefusal(town, amount),
                () => CreditUnion.SendWithCourier(town, amount),
                "PhobosRadioBank_CourierTip".Translate(courier.LabelShort.Named("COURIER"), CreditUnion.SilverHome(courier).Named("SILVER"), town.LabelCap.Named("TOWN")).Resolve());
        if (account == null) return;
        Button(new Rect(body.x, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_PayIn".Translate().Resolve(), CreditUnion.MoveRefusal(town, caravan, amount, payIn: true),
            () => CreditUnion.Move(town, caravan, amount, payIn: true));
        Button(new Rect(body.x + ButtonWidth + Gap, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_TakeOut".Translate().Resolve(), CreditUnion.MoveRefusal(town, caravan, amount, payIn: false),
            () => CreditUnion.Move(town, caravan, amount, payIn: false));
        Button(new Rect(body.xMax - ButtonWidth, body.yMax - ButtonHeight, ButtonWidth, ButtonHeight), "PhobosRadioBank_Leave".Translate().Resolve(),
            caravan == null ? "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve() : null, () => CreditUnion.Leave(town, caravan));
    }

    /// <summary>Join with the share sent from another of the colony's accounts: a menu of them, each greyed with its reason.</summary>
    void DrawJoinByTransfer(Rect rect)
    {
        var accounts = CreditUnion.Accounts;
        string? refused = accounts.Count == 0 ? "PhobosRadioBank_NoAccountYet".Translate().Resolve() : null;
        TooltipHandler.TipRegion(rect, refused ?? "PhobosRadioBank_JoinByTransferTip".Translate(town.LabelCap.Named("TOWN")).Resolve());
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (!Widgets.ButtonText(rect, "PhobosRadioBank_JoinByTransfer".Translate().Resolve())) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var options = new List<FloatMenuOption>();
        foreach (CreditUnionAccount from in accounts)
        {
            CreditUnionAccount payer = from;
            string label = "PhobosRadioBank_PayFromOption".Translate(from.townName.Named("FROM"),
                CreditUnion.FeeTo(from, town.Tile, RadioRulesDef.Current.creditUnionShare).Named("FEE")).Resolve();
            options.Add(CreditUnion.JoinByTransferRefusal(from, town) is { } why ? new FloatMenuOption(label + " (" + why + ")", null)
                : new FloatMenuOption(label, () => Messages.Message(CreditUnion.JoinByTransfer(payer, town), MessageTypeDefOf.NeutralEvent, historical: false)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>A button greyed with its reason; pressed all the same, it says why not.</summary>
    static void Button(Rect rect, string label, string? refused, System.Func<string> act, string? tip = null)
    {
        if ((refused ?? tip) is { } shown) TooltipHandler.TipRegion(rect, shown);
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (Widgets.ButtonText(rect, label))
            {
                if (refused != null) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
                else act();
            }
    }
}
