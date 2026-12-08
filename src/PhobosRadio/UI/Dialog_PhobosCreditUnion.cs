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

    protected override Vector2 WantedSize => new(620f, 400f);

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
            Button(new Rect(body.x, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_Join".Translate().Resolve(), CreditUnion.JoinRefusal(town, caravan), () => CreditUnion.Join(town, caravan));
            return;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(body.x, y, 120f, 28f), "PhobosRadioBank_Amount".Translate());
        Widgets.IntEntry(new Rect(body.x + 120f, y, body.width - 120f, 28f), ref amount, ref buffer, 10);
        if (amount < 0) { amount = 0; buffer = "0"; }
        y += 28f + Gap * 2f;
        Button(new Rect(body.x, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_PayIn".Translate().Resolve(), CreditUnion.MoveRefusal(town, caravan, amount, payIn: true),
            () => CreditUnion.Move(town, caravan, amount, payIn: true));
        Button(new Rect(body.x + ButtonWidth + Gap, y, ButtonWidth, ButtonHeight), "PhobosRadioBank_TakeOut".Translate().Resolve(), CreditUnion.MoveRefusal(town, caravan, amount, payIn: false),
            () => CreditUnion.Move(town, caravan, amount, payIn: false));
        Button(new Rect(body.xMax - ButtonWidth, body.yMax - ButtonHeight, ButtonWidth, ButtonHeight), "PhobosRadioBank_Leave".Translate().Resolve(),
            caravan == null ? "PhobosRadioBank_NoCaravan".Translate(town.LabelCap.Named("TOWN")).Resolve() : null, () => CreditUnion.Leave(town, caravan));
    }

    /// <summary>A button greyed with its reason; pressed all the same, it says why not.</summary>
    static void Button(Rect rect, string label, string? refused, System.Func<string> act)
    {
        if (refused != null) TooltipHandler.TipRegion(rect, refused);
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (Widgets.ButtonText(rect, label))
            {
                if (refused != null) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
                else act();
            }
    }
}
