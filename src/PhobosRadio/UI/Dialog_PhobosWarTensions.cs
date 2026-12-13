using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Tensions between neighbours (Radio 0.456.0; client-states-wars-diplomacy.md, WA1): every pair of factions whose towns meet, the tensest first,
/// with the five parts of their tension, each explained in its column's tooltip and the facts behind them in the row's. Presentation only: the
/// figures are <see cref="WarTensions.Now"/>, read once when the window opens.
/// </summary>
public class Dialog_PhobosWarTensions : KitDialog
{
    const float Row = 26f, Head = 28f, NameWidth = 330f;

    readonly KitScroll scroll = new();
    readonly IReadOnlyList<WarTension> pairs;
    readonly string intro;
    readonly (string Label, string Tip)[] columns;
    readonly List<string> rowTips = new();

    protected override Vector2 WantedSize => new(900f, 620f);

    protected override string? Title => "PhobosRadioWar_TensionsTitle".Translate();

    public Dialog_PhobosWarTensions()
    {
        pairs = WarTensions.Now;
        WarFigures f = WarTensions.F;
        int tiles = Mathf.RoundToInt(WorldWarKeeper.F.frontTiles);
        string half = f.pastHalf.ToString("0.##");
        intro = (pairs.Count == 0 ? "PhobosRadioWar_TensionsNone".Translate()
            : "PhobosRadioWar_TensionsIntro".Translate(pairs.Count.Named("COUNT"), tiles.Named("TILES"), half.Named("HALF"))).Resolve();
        columns = new[]
        {
            ("PhobosRadioWar_TensionsTotal".Translate().Resolve(), "PhobosRadioWar_TensionsTotalTip".Translate(half.Named("HALF")).Resolve()),
            ("PhobosRadioWar_TensionsBorder".Translate().Resolve(), "PhobosRadioWar_TensionsBorderTip".Translate(tiles.Named("TILES"), f.borderFull.Named("FULL"),
                Most(f.borderWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsHunger".Translate().Resolve(), "PhobosRadioWar_TensionsHungerTip".Translate(Most(f.hungerWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsLosses".Translate().Resolve(), "PhobosRadioWar_TensionsLossesTip".Translate((f.lossFadeDays / GenDate.DaysPerYear).Named("YEARS"),
                f.lossFull.ToString("0.#").Named("FULL"), Most(f.lossWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsFaith".Translate().Resolve(), "PhobosRadioWar_TensionsFaithTip".Translate(Most(f.faithWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsGoodwill".Translate().Resolve(), "PhobosRadioWar_TensionsGoodwillTip".Translate(Most(f.goodwillWeight).Named("MOST")).Resolve()),
        };
        foreach (WarTension pair in pairs) rowTips.Add(RowTip(pair));
        if (Seen.Wants("radio.war-tension-window"))
            Seen.Note("radio.war-tension-window", null, pairs.Count + " pairs", null, new[] { new KeyValuePair<string, double>("pairs", pairs.Count) });
    }

    static string Most(float weight) => weight.ToString("0.##");

    static string RowTip(WarTension pair)
    {
        string faith = (pair.differentFaiths && pair.conquest ? "PhobosRadioWar_FaithConquest".Translate()
            : pair.differentFaiths ? "PhobosRadioWar_FaithDifferent".Translate() : "PhobosRadioWar_FaithSame".Translate()).Resolve();
        return "PhobosRadioWar_TensionsRowTip".Translate(pair.a.Name.Named("FIRST"), pair.b.Name.Named("SECOND"), pair.facingA.Named("FACINGA"),
            pair.facingB.Named("FACINGB"), ((float)pair.hardA).ToStringPercent().Named("HARDA"), ((float)pair.hardB).ToStringPercent().Named("HARDB"),
            pair.lostByA.ToString("0.#").Named("LOSTA"), pair.lostByB.ToString("0.#").Named("LOSTB"), faith.Named("FAITH"),
            pair.goodwill.ToString("+0;-0;0").Named("GOODWILL"), pair.Stronger.Name.Named("STRONGER")).Resolve();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y;
        using (new TextBlock(GameFont.Small))
        {
            float introHeight = Text.CalcHeight(intro, body.width);
            Widgets.Label(new Rect(body.x, y, body.width, introHeight), intro);
            y += introHeight + 8f;
        }
        if (pairs.Count == 0) return;
        float cell = (body.width - NameWidth - 20f) / columns.Length;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(body.x, y, NameWidth, Head), "PhobosRadioWar_TensionsPair".Translate());
            for (int c = 0; c < columns.Length; c++)
            {
                var head = new Rect(body.x + NameWidth + c * cell, y, cell, Head);
                Widgets.Label(head, columns[c].Label);
                TooltipHandler.TipRegion(head, columns[c].Tip);
            }
        }
        y += Head;
        Widgets.DrawLineHorizontal(body.x, y, body.width);
        Rect view = scroll.Begin(new Rect(body.x, y + 2f, body.width, body.yMax - y - 2f));
        WarFigures f = WarTensions.F;
        for (int i = 0; i < pairs.Count; i++)
        {
            float top = i * Row;
            if (!scroll.InView(top, Row)) continue;
            WarTension pair = pairs[i];
            var row = new Rect(0f, top, view.width, Row);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
            TooltipHandler.TipRegion(row, rowTips[i]);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(4f, top, NameWidth - 8f, Row), (pair.a.Name + " / " + pair.b.Name).Truncate(NameWidth - 8f));
                double[] values = { pair.Tension, pair.parts.Border, pair.parts.Hunger, pair.parts.Losses, pair.parts.Faith, pair.parts.Goodwill };
                for (int c = 0; c < values.Length; c++)
                {
                    Color colour = c == 0 ? WarTensionRule.PastHalf(pair.Tension, f) ? KitColours.Bad : pair.Tension >= f.pastHalf * 0.8f ? KitColours.Caution : Color.white
                        : values[c] <= 0 ? KitColours.Quiet : Color.white;
                    using (new TextBlock(colour)) Widgets.Label(new Rect(NameWidth + c * cell, top, cell, Row), values[c].ToString("0.00"));
                }
            }
        }
        scroll.End(pairs.Count * Row);
    }
}
