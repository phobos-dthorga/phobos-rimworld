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
/// with the parts of their tension, each explained in its column's tooltip and the facts behind them in the row's, and whether a war stands to
/// begin between them and why not (Radio 0.458.0, WA3). Presentation only: the figures are <see cref="WarTensions.Now"/>, read once when the window
/// opens, and each pair's standing is <see cref="WarTensions.StandingOf"/>. Since Radio 0.584.0 the standings are read again twice a second while it is
/// open, with a live line under a pair of the colony's whose other side knows of a deterrent of ours (WM12, the owner's card wm-deter-shown).
/// </summary>
public class Dialog_PhobosWarTensions : KitDialog
{
    const float ReadEverySeconds = 0.5f;

    readonly IReadOnlyList<WarTension> pairs;
    readonly string intro, line;
    readonly WarTensionTable table;
    readonly List<WarTensionRow> rows = new();
    float readAgain;

    protected override Vector2 WantedSize => new(960f, 620f);

    protected override string? Title => "PhobosRadioWar_TensionsTitle".Translate();

    public Dialog_PhobosWarTensions()
    {
        pairs = WarTensions.Now;
        WarFigures f = WarTensions.F;
        int tiles = Mathf.RoundToInt(WorldWarKeeper.F.frontTiles);
        string half = f.pastHalf.ToString("0.##");
        line = WarTensions.Line.ToString("0.##");
        bool byLand = WarTensions.ByLand;
        intro = (pairs.Count == 0 ? (byLand ? "PhobosRadioWar_TensionsNoneLand".Translate() : "PhobosRadioWar_TensionsNone".Translate())
            : byLand ? "PhobosRadioWar_TensionsIntroLand".Translate(pairs.Count.Named("COUNT"), f.frontWildSteps.Named("STEPS"), half.Named("HALF"), line.Named("LINE"))
            : "PhobosRadioWar_TensionsIntro".Translate(pairs.Count.Named("COUNT"), tiles.Named("TILES"), half.Named("HALF"), line.Named("LINE"))).Resolve();
        table = new WarTensionTable("PhobosRadioWar_TensionsPair".Translate(), new[]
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
            ("PhobosRadioWar_TensionsPact".Translate().Resolve(), "PhobosRadioWar_TensionsPactTip".Translate(Most(f.pactWeight).Named("MOST")).Resolve()),
            ("PhobosRadioWar_TensionsArms".Translate().Resolve(), "PhobosRadioWar_TensionsArmsTip".Translate(Most(f.armsWeight).Named("MOST")).Resolve()),
        }, ("PhobosRadioWar_TensionsStanding".Translate(), "PhobosRadioWar_TensionsStandingTip".Translate()));
        foreach (WarTension pair in pairs) rows.Add(RowOf(pair, f));
        Read();
        // The case is the line the player chose (WA13), for row 2470.
        if (Seen.Wants("radio.war-tension-window", null, WarTensions.Warlike.ToString()))
            Seen.Note("radio.war-tension-window", null, pairs.Count + " pairs, line " + line, WarTensions.Warlike.ToString(),
                new[] { new KeyValuePair<string, double>("pairs", pairs.Count), new KeyValuePair<string, double>("line", WarTensions.Line) });
    }

    static string Most(float weight) => weight.ToString("0.##");

    static WarTensionRow RowOf(WarTension pair, WarFigures f)
    {
        var row = new WarTensionRow { Names = pair.a.Name + " / " + pair.b.Name, Tip = RowTip(pair) };
        TensionParts parts = pair.parts;
        row.Cells.Add((Figure(pair.Tension), WarTensionRule.PastHalf(pair.Tension, f) ? KitColours.Bad : pair.Tension >= f.pastHalf * 0.8f ? KitColours.Caution : Color.white));
        foreach (double part in new[] { parts.Border, parts.Hunger, parts.Losses, parts.Faith, parts.Goodwill, parts.Pact, parts.Arms })
            row.Cells.Add((Figure(part), part <= 0 ? KitColours.Quiet : Color.white));
        return row;
    }

    static string Figure(double part) => part.ToString("0.00");

    /// <summary>What can change while the window is open: each pair's standing, and the line under a pair of the colony's.</summary>
    void Read()
    {
        readAgain = Time.realtimeSinceStartup + ReadEverySeconds;
        for (int i = 0; i < pairs.Count; i++)
        {
            WarStanding standing = WarTensions.StandingOf(pairs[i]);
            (string word, string tip) = Standing(standing, pairs[i], line);
            rows[i].Standing = (word, tip, ColourOf(standing));
            rows[i].Line = Deterrence(pairs[i]);
        }
    }

    /// <summary>
    /// The live line (WM12): whether the colony's deterrent holds this neighbour back, while the colony can tell that they know of it. The owner's exception to the
    /// rule that the player never learns what the crew could not: it says when she has been found.
    /// </summary>
    static (string Words, string Tip, Color Colour)? Deterrence(WarTension pair)
    {
        if (!pair.Colony) return null;
        DeterrentReading reading = Deterrents.Of(pair.Other, pair.a.IsPlayer ? pair.a : pair.b);
        if (!reading.Told || reading.What is not { } what || reading.State == DeterrentState.None) return null;
        NamedArgument boat = what.LabelShort.Named("BOAT"), times = WarTensions.F.deterredHopeMargin.ToString("0.##").Named("TIMES"), faction = pair.Other.Name.Named("FACTION");
        string state = reading.State.ToString();
        if (Seen.Wants("radio.deterrence-line", null, state)) Seen.Note("radio.deterrence-line", null, pair.Other.Name + ": " + what.LabelShort, state);
        return reading.State switch
        {
            DeterrentState.Holds => ("PhobosRadioWar_DeterredLine".Translate(boat, times).Resolve(), "PhobosRadioWar_DeterredLineTip".Translate(faction, boat, times).Resolve(), KitColours.Good),
            DeterrentState.Found => ("PhobosRadioWar_DeterredFound".Translate(boat).Resolve(), "PhobosRadioWar_DeterredFoundTip".Translate(faction, boat).Resolve(), KitColours.Bad),
            _ => ("PhobosRadioWar_DeterredEmpty".Translate(boat).Resolve(), "PhobosRadioWar_DeterredEmptyTip".Translate(faction, boat).Resolve(), KitColours.Caution),
        };
    }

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
            WarStanding.Deterred => ("PhobosRadioWar_StandingDeterred".Translate(),
                "PhobosRadioWar_StandingDeterredTip".Translate(stronger, WarTensions.F.deterredHopeMargin.ToString("0.##").Named("TIMES")).Resolve()),
            _ => ("PhobosRadioWar_StandingBelow".Translate(), "PhobosRadioWar_StandingBelowTip".Translate(atLine).Resolve()),
        };
    }

    static Color ColourOf(WarStanding standing) => standing switch
    {
        WarStanding.AtWar or WarStanding.WouldBegin or WarStanding.Threat => KitColours.Bad,
        WarStanding.NoHope or WarStanding.Losing or WarStanding.Off or WarStanding.Held => KitColours.Caution,
        WarStanding.Below => KitColours.Quiet,
        WarStanding.Deterred => KitColours.Good,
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
        if (Time.realtimeSinceStartup >= readAgain) Read();
        table.Draw(new Rect(body.x, y, body.width, body.yMax - y), rows);
    }
}
