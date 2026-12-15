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
/// with the five parts of their tension, each explained in its column's tooltip and the facts behind them in the row's, and whether a war stands to
/// begin between them and why not (Radio 0.458.0, WA3). Presentation only: the figures are <see cref="WarTensions.Now"/>, read once when the window
/// opens, and each pair's standing is <see cref="WarTensions.StandingOf"/>.
/// </summary>
public class Dialog_PhobosWarTensions : KitDialog
{
    const float Row = 26f, Head = 28f, NameWidth = 300f, StandingWidth = 80f;

    readonly KitScroll scroll = new();
    readonly IReadOnlyList<WarTension> pairs;
    readonly string intro;
    readonly (string Label, string Tip)[] columns;
    readonly List<string> rowTips = new();
    readonly List<(string Word, string Tip, WarStanding Standing)> standings = new();
    readonly string standingHead, standingTip;

    protected override Vector2 WantedSize => new(900f, 620f);

    protected override string? Title => "PhobosRadioWar_TensionsTitle".Translate();

    public Dialog_PhobosWarTensions()
    {
        pairs = WarTensions.Now;
        WarFigures f = WarTensions.F;
        int tiles = Mathf.RoundToInt(WorldWarKeeper.F.frontTiles);
        string half = f.pastHalf.ToString("0.##"), line = WarTensions.Line.ToString("0.##");
        bool byLand = WarTensions.ByLand;
        intro = (pairs.Count == 0 ? (byLand ? "PhobosRadioWar_TensionsNoneLand".Translate() : "PhobosRadioWar_TensionsNone".Translate())
            : byLand ? "PhobosRadioWar_TensionsIntroLand".Translate(pairs.Count.Named("COUNT"), f.frontWildSteps.Named("STEPS"), half.Named("HALF"), line.Named("LINE"))
            : "PhobosRadioWar_TensionsIntro".Translate(pairs.Count.Named("COUNT"), tiles.Named("TILES"), half.Named("HALF"), line.Named("LINE"))).Resolve();
        standingHead = "PhobosRadioWar_TensionsStanding".Translate();
        standingTip = "PhobosRadioWar_TensionsStandingTip".Translate();
        columns = new[]
        {
            ("PhobosRadioWar_TensionsTotal".Translate().Resolve(), "PhobosRadioWar_TensionsTotalTip".Translate(half.Named("HALF")).Resolve()),
            ("PhobosRadioWar_TensionsBorder".Translate().Resolve(), (byLand
                ? "PhobosRadioWar_TensionsBorderLandTip".Translate(f.frontWildSteps.Named("STEPS"), f.borderEdgesFull.Named("FULL"), Most(f.borderWeight).Named("MOST"))
                : "PhobosRadioWar_TensionsBorderTip".Translate(tiles.Named("TILES"), f.borderFull.Named("FULL"), Most(f.borderWeight).Named("MOST"))).Resolve()),
            ("PhobosRadioWar_TensionsHunger".Translate().Resolve(), "PhobosRadioWar_TensionsHungerTip".Translate(Most(f.hungerWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsLosses".Translate().Resolve(), "PhobosRadioWar_TensionsLossesTip".Translate((f.lossFadeDays / GenDate.DaysPerYear).Named("YEARS"),
                f.lossFull.ToString("0.#").Named("FULL"), Most(f.lossWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsFaith".Translate().Resolve(), "PhobosRadioWar_TensionsFaithTip".Translate(Most(f.faithWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsGoodwill".Translate().Resolve(), "PhobosRadioWar_TensionsGoodwillTip".Translate(Most(f.goodwillWeight).Named("MOST")).Resolve()),
        };
        foreach (WarTension pair in pairs)
        {
            rowTips.Add(RowTip(pair));
            WarStanding standing = WarTensions.StandingOf(pair);
            (string word, string tip) = Standing(standing, pair, line);
            standings.Add((word, tip, standing));
        }
        // The case is the line the player chose (WA13), for row 2470.
        if (Seen.Wants("radio.war-tension-window", null, WarTensions.Warlike.ToString()))
            Seen.Note("radio.war-tension-window", null, pairs.Count + " pairs, line " + line, WarTensions.Warlike.ToString(),
                new[] { new KeyValuePair<string, double>("pairs", pairs.Count), new KeyValuePair<string, double>("line", WarTensions.Line) });
    }

    static string Most(float weight) => weight.ToString("0.##");

    /// <summary>A pair's standing as to war: its word in the column, and why, in the cell's tooltip.</summary>
    static (string Word, string Tip) Standing(WarStanding standing, WarTension pair, string line)
    {
        NamedArgument stronger = pair.Stronger.Name.Named("STRONGER"), atLine = line.Named("LINE");
        return standing switch
        {
            WarStanding.WouldBegin => ("PhobosRadioWar_StandingWouldBegin".Translate(), "PhobosRadioWar_StandingWouldBeginTip".Translate(stronger).Resolve()),
            WarStanding.NoHope => ("PhobosRadioWar_StandingNoHope".Translate(), "PhobosRadioWar_StandingNoHopeTip".Translate()),
            WarStanding.Losing => ("PhobosRadioWar_StandingLosing".Translate(), "PhobosRadioWar_StandingLosingTip".Translate(stronger).Resolve()),
            WarStanding.AtWar => ("PhobosRadioWar_StandingAtWar".Translate(), "PhobosRadioWar_StandingAtWarTip".Translate()),
            WarStanding.Truce => ("PhobosRadioWar_StandingTruce".Translate(), "PhobosRadioWar_StandingTruceTip".Translate()),
            WarStanding.Allied => ("PhobosRadioWar_StandingAllied".Translate(), "PhobosRadioWar_StandingAlliedTip".Translate()),
            WarStanding.Colony => ("PhobosRadioWar_StandingColony".Translate(), "PhobosRadioWar_StandingColonyTip".Translate()),
            WarStanding.Threat => ("PhobosRadioWar_StandingThreat".Translate(), "PhobosRadioWar_StandingThreatTip".Translate(stronger).Resolve()),
            WarStanding.Client => ("PhobosRadioWar_StandingClient".Translate(), "PhobosRadioWar_StandingClientTip".Translate()),
            WarStanding.Held => ("PhobosRadioWar_StandingHeld".Translate(), "PhobosRadioWar_StandingHeldTip".Translate()),
            WarStanding.Off => ("PhobosRadioWar_StandingOff".Translate(), "PhobosRadioWar_StandingOffTip".Translate()),
            WarStanding.Treaty => ("PhobosRadioWar_StandingTreaty".Translate(), "PhobosRadioWar_StandingTreatyTip".Translate()),
            _ => ("PhobosRadioWar_StandingBelow".Translate(), "PhobosRadioWar_StandingBelowTip".Translate(atLine).Resolve()),
        };
    }

    static Color ColourOf(WarStanding standing) => standing switch
    {
        WarStanding.AtWar or WarStanding.WouldBegin or WarStanding.Threat => KitColours.Bad,
        WarStanding.NoHope or WarStanding.Losing or WarStanding.Off or WarStanding.Held => KitColours.Caution,
        WarStanding.Below => KitColours.Quiet,
        _ => Color.white,
    };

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
        float cell = (body.width - NameWidth - StandingWidth - 20f) / columns.Length;
        float standingX = NameWidth + columns.Length * cell;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(body.x, y, NameWidth, Head), "PhobosRadioWar_TensionsPair".Translate());
            for (int c = 0; c < columns.Length; c++)
            {
                var head = new Rect(body.x + NameWidth + c * cell, y, cell, Head);
                Widgets.Label(head, columns[c].Label);
                TooltipHandler.TipRegion(head, columns[c].Tip);
            }
            var standingRect = new Rect(body.x + standingX, y, StandingWidth, Head);
            Widgets.Label(standingRect, standingHead);
            TooltipHandler.TipRegion(standingRect, standingTip);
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
                var standingCell = new Rect(standingX, top, StandingWidth, Row);
                using (new TextBlock(ColourOf(standings[i].Standing))) Widgets.Label(standingCell, standings[i].Word);
                TooltipHandler.TipRegion(standingCell, standings[i].Tip);
            }
        }
        scroll.End(pairs.Count * Row);
    }
}
