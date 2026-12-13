using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's wars (Radio 0.468.0; client-states-wars-diplomacy.md, WA7 to WA9): each faction the colony may go to war with and why, each war it fights
/// with its score and what peace would bring now, and a button to declare war or ask for peace, greyed with its reason. Presentation only: the rows are
/// read when the window opens and after a button, and every action is one call to <see cref="ColonyWars"/>.
/// </summary>
public class Dialog_PhobosColonyWars : KitDialog
{
    const float Row = 30f, Head = 28f, NameWidth = 240f, ButtonWidth = 170f;

    sealed class Line
    {
        public Faction faction = null!;
        public string standing = "", tip = "";
        public bool atWar;
        public string? refused;
    }

    readonly KitScroll scroll = new();
    List<Line> lines = new();
    readonly string intro;

    protected override Vector2 WantedSize => new(900f, 560f);

    protected override string? Title => "PhobosRadioColonyWar_Title".Translate();

    public Dialog_PhobosColonyWars()
    {
        WarFigures f = WarTensions.F;
        intro = "PhobosRadioColonyWar_Intro".Translate(f.causeDays.Named("DAYS"), f.scoreTownBySide.Named("SIDE"), f.scoreTownByColony.Named("COLONY"),
            f.scoreRepelled.Named("REPELLED"), f.scoreHeldLost.Named("HELD"), f.scoreClientLost.Named("CLIENT"), f.peaceScore.Named("PEACE")).Resolve();
        Rebuild();
        if (Seen.Wants("radio.colony-war-window", null))
            Seen.Note("radio.colony-war-window", null, lines.Count + " factions, " + lines.Count(static l => l.atWar) + " at war", null,
                new[] { new KeyValuePair<string, double>("factions", lines.Count), new KeyValuePair<string, double>("atWar", lines.Count(static l => l.atWar)) });
    }

    void Rebuild()
    {
        WarFigures f = WarTensions.F;
        var engine = GameComponent_PhobosWarEngine.Current;
        lines = ColonyWars.Shown().Select(faction =>
        {
            var line = new Line { faction = faction };
            if (ColonyWars.WarWith(faction) is { } war)
            {
                line.atWar = true;
                ColonyTerms terms = WarTensionRule.Terms(war.score, f);
                string termsText = (terms switch
                {
                    ColonyTerms.Won => "PhobosRadioColonyWar_TermsWon".Translate(),
                    ColonyTerms.Lost => "PhobosRadioColonyWar_TermsLost".Translate(WarTensionRule.ColonyPays(war.score, f).Named("SILVER")),
                    _ => "PhobosRadioColonyWar_TermsClose".Translate(),
                }).Resolve();
                line.standing = "PhobosRadioColonyWar_AtWarRow".Translate(ColonyWars.OverText(war).Named("CAUSE"), war.score.ToString("+0;-0;0").Named("SCORE"),
                    WarTensionRule.TermsWord(terms).Named("TERMS")).Resolve();
                string worn = (ColonyWars.FoeWorn(war) ? "PhobosRadioColonyWar_Worn".Translate() : "PhobosRadioColonyWar_NotWorn".Translate(f.peaceScore.Named("PEACE"))).Resolve();
                line.tip = "PhobosRadioColonyWar_AtWarRowTip".Translate(termsText.Named("TERMS"), worn.Named("WORN")).Resolve();
                line.refused = ColonyWars.PeaceRefusal(faction);
            }
            else
            {
                List<ColonyCause> causes = ColonyWars.Causes(faction);
                line.standing = causes.Count > 0
                    ? "PhobosRadioColonyWar_CauseRow".Translate(string.Join(", ", causes.Select(ColonyWars.CauseText)).Named("CAUSES")).Resolve()
                    : "PhobosRadioColonyWar_WarnedRow".Translate().Resolve();
                if (causes.Count > 0 && engine != null && engine.warned.ContainsKey(faction.loadID))
                    line.standing += "; " + "PhobosRadioColonyWar_WarnedRow".Translate().Resolve();
                line.tip = line.standing;
                line.refused = ColonyWars.DeclareRefusal(faction);
            }
            return line;
        }).ToList();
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
        if (lines.Count == 0)
        {
            using (new TextBlock(GameFont.Small, KitColours.Quiet)) Widgets.Label(new Rect(body.x, y, body.width, Head), "PhobosRadioColonyWar_None".Translate());
            return;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(body.x, y, NameWidth, Head), "PhobosRadioColonyWar_Faction".Translate());
            Widgets.Label(new Rect(body.x + NameWidth, y, body.width - NameWidth - ButtonWidth, Head), "PhobosRadioColonyWar_Standing".Translate());
        }
        y += Head;
        Widgets.DrawLineHorizontal(body.x, y, body.width);
        Rect view = scroll.Begin(new Rect(body.x, y + 2f, body.width, body.yMax - y - 2f));
        bool changed = false;
        for (int i = 0; i < lines.Count; i++)
        {
            float top = i * Row;
            if (!scroll.InView(top, Row)) continue;
            Line line = lines[i];
            var row = new Rect(0f, top, view.width, Row);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(4f, top, NameWidth - 8f, Row), line.faction.Name.Truncate(NameWidth - 8f));
                var standing = new Rect(NameWidth, top, view.width - NameWidth - ButtonWidth - 8f, Row);
                using (new TextBlock(line.atWar ? KitColours.Bad : Color.white)) Widgets.Label(standing, line.standing.Truncate(standing.width));
                TooltipHandler.TipRegion(standing, line.tip);
            }
            var button = new Rect(view.width - ButtonWidth, top + 2f, ButtonWidth, Row - 4f);
            bool pressed = line.atWar
                ? ClientsPage.Button(button, "PhobosRadioColonyWar_AskPeace".Translate().Resolve(), ClientIcons.Treaties, line.refused, "PhobosRadioColonyWar_AskPeaceTip".Translate().Resolve())
                : ClientsPage.Button(button, "PhobosRadioColonyWar_Declare".Translate().Resolve(), ClientIcons.Tensions, line.refused, "PhobosRadioColonyWar_DeclareTip".Translate().Resolve());
            if (!pressed) continue;
            string? no = line.atWar ? ColonyWars.AskPeace(line.faction) : ColonyWars.Declare(line.faction);
            if (no != null) Messages.Message(no, MessageTypeDefOf.RejectInput, historical: false);
            changed = true;
        }
        scroll.End(lines.Count * Row);
        if (changed) Rebuild();
    }
}
