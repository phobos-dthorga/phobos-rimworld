using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's wars (Radio 0.468.0; client-states-wars-diplomacy.md, WA7 to WA9): each faction the colony may go to war with and why, each war it fights
/// with its score and what peace would bring now, and a button to declare war or ask for peace, greyed with its reason. Presentation only: the rows are
/// read when the window opens and after a button, and every action is one call to <see cref="ColonyWars"/>.
/// <para>Radio 0.492.0 (slice 3 of docs/development/faction-attacks.md, the owner's cards fa-threats-list and fa-raid-accounts-window, both "the colony's
/// wars window"): each faction's tooltip lists its last raids on the colony, and below the factions, the threats the colony knows of (FA35): each enemy
/// plan it has learned of, the stage it last saw, what it was told and how. Only what is known: a plan the colony never learned of is never listed.</para>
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

    sealed class Threat
    {
        public string who = "", what = "", tip = "";
        public WorldObject? town;
    }

    readonly KitScroll scroll = new();
    List<Line> lines = new();
    List<Threat> threats = new();
    bool raidsShown;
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
        if (threats.Count > 0 && Seen.Wants("radio.threats-listed", null))
            Seen.Note("radio.threats-listed", null, threats.Count + " threats: " + threats[0].who + ", " + threats[0].what, null,
                new[] { new KeyValuePair<string, double>("threats", threats.Count) });
        if (raidsShown && Seen.Wants("radio.colony-war-raids", null)) Seen.Note("radio.colony-war-raids", null, "a faction's last raids in its tooltip");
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
            if (RaidAccounts.Of(faction) is { Count: > 0 } raids)
            {
                raidsShown = true;
                line.tip += "\n\n" + "PhobosRadioThreat_LastRaids".Translate(string.Join("\n", raids.Select(raid => "- " + RaidAccounts.Line(raid, AnyTile(raid)))).Named("RAIDS")).Resolve();
            }
            return line;
        }).ToList();
        threats = PlanKnowledge.Known().Select(ThreatOf).ToList();
    }

    /// <summary>A raid's place, for its date's longitude: its town while it stands, else the colony's first home.</summary>
    static PlanetTile AnyTile(PhobosRaidAccount raid)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == raid.town) return town.Tile;
        return Find.AnyPlayerHomeMap?.Tile ?? PlanetTile.Invalid;
    }

    /// <summary>A plan the colony knows of, in words: only what it was told, and the stage it last saw (or that it came or dispersed).</summary>
    static Threat ThreatOf(PhobosAttackPlan plan)
    {
        List<PhobosKnownFact> facts = PlanKnowledge.FactsOf(plan);
        PlanTold told = PlanKnowledge.Told(plan);
        PlanStage stage = plan.stage is PlanStage.Struck or PlanStage.StoodDown || facts.Count == 0 ? plan.stage : PlanKnowledge.SeenBy(facts[0]);
        string ago = facts.Count > 0 ? (Find.TickManager.TicksGame - facts[0].learned).ToStringTicksToPeriod() : "";
        // Radio 0.545.0 (RC21): the colony only ever sees the ready stage as a lull on their net, which may as well mean they gave up.
        bool lull = stage == PlanStage.Ripe && facts.Count > 0;
        string stageWords = lull ? "PhobosRadioThreat_Quiet".Translate().Resolve() : PlanKnowledge.StageWords(stage);
        string what = "PhobosRadioThreat_Row".Translate(stageWords.Named("STAGE"), plan.townName.Named("TOWN"), ago.Named("AGO")).Resolve();
        if (told.HasFlag(PlanTold.Target) && Known.MapOf(plan.target)?.Parent is { } home)
            what += " " + "PhobosRadioThreat_Against".Translate(home.LabelCap.Named("HOME")).Resolve();
        if (told.HasFlag(PlanTold.Cause) && plan.cause.Length > 0) what += " " + "PhobosRadioThreat_For".Translate(plan.cause.Named("CAUSE")).Resolve();
        var how = facts.Select(fact => "- " + "PhobosRadioThreat_How".Translate((PhobosWayOfLearningDef.Named(fact.way)?.LabelCap.ToString() ?? fact.way).Named("WAY"),
            (Find.TickManager.TicksGame - fact.learned).ToStringTicksToPeriod().Named("AGO")).Resolve());
        WorldObject? town = Find.WorldObjects.Settlements.FirstOrDefault(each => each.ID == plan.town && !each.Destroyed);
        return new Threat
        {
            who = plan.faction?.Name ?? "", what = what, town = town,
            tip = what + "\n\n" + string.Join("\n", how) + "\n\n" + (lull ? "PhobosRadioThreat_QuietTip".Translate().Resolve() + " " : "") + "PhobosRadioThreat_Honest".Translate().Resolve(),
        };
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
        if (lines.Count == 0 && threats.Count == 0)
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
        float threatsTop = lines.Count * Row;
        if (threats.Count > 0) DrawThreats(view, threatsTop);
        scroll.End(threatsTop + (threats.Count > 0 ? Head + threats.Count * Row : 0f));
        if (changed) Rebuild();
    }

    /// <summary>The threats the colony knows of (FA35), below the factions: the faction, then what is known; clicking a row shows its town.</summary>
    void DrawThreats(Rect view, float top)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(4f, top, view.width, Head), "PhobosRadioThreat_Head".Translate());
        Widgets.DrawLineHorizontal(0f, top + Head - 1f, view.width);
        for (int i = 0; i < threats.Count; i++)
        {
            float rowTop = top + Head + i * Row;
            if (!scroll.InView(rowTop, Row)) continue;
            Threat threat = threats[i];
            var row = new Rect(0f, rowTop, view.width, Row);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            Widgets.DrawHighlightIfMouseover(row);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(4f, rowTop, NameWidth - 8f, Row), threat.who.Truncate(NameWidth - 8f));
                var what = new Rect(NameWidth, rowTop, view.width - NameWidth - 8f, Row);
                Widgets.Label(what, threat.what.Truncate(what.width));
            }
            TooltipHandler.TipRegion(row, threat.tip + (threat.town != null ? "\n\n" + "PhobosRadioThreat_Jump".Translate().Resolve() : ""));
            if (threat.town != null && Widgets.ButtonInvisible(row))
            {
                CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(threat.town));
                Close();
            }
        }
    }
}
