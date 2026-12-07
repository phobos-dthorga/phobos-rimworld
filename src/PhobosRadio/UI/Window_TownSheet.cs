using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A town's sheet (Radio 0.280.0; docs/development/radio-mail-answers.md, MA64): one card for everything the colony knows of a town. On the left its land, its radios and how
/// far along it is saving for its next set; on the right where it stands with the colony, its fighters, and what it has and lacks by its last price list; its years as a strip
/// across the foot. Opened from a town's letter, from the Ties tab's map and from a tie's story. Presentation only: <see cref="TownSheet"/> reads it.
/// <para>Cost: its facts are read when it opens and again only when the town's radios, the mail or the prices change.</para>
/// </summary>
public sealed class Window_TownSheet : KitPanel
{
    const float Gap = 10f, RowHigh = 22f, BarHigh = 10f;

    readonly Settlement town;
    TownSheetFacts? facts;
    int factsVersion = -1;

    public Window_TownSheet(Settlement town)
    {
        this.town = town;
        if (Seen.Wants("radio.town-sheet", null)) Seen.Note("radio.town-sheet", null, town.LabelCap);
    }

    protected override Vector2 WantedSize => new(820f, 640f);

    protected override string? Title => town.LabelCap;

    /// <summary>Opens the sheet of a town, in place of any other town's sheet open.</summary>
    public static void Open(Settlement town)
    {
        if (Find.WindowStack.WindowOfType<Window_TownSheet>() is { } open && open.town == town) return;
        KitWindow.Open(new Window_TownSheet(town));
    }

    /// <summary>Whether a place has a sheet: a town of somebody else's that still stands.</summary>
    public static bool Has(WorldObject? place) => place is Settlement { Destroyed: false, Faction.IsPlayer: false };

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (town.Destroyed)
        {
            Close();
            return;
        }
        int version = TownSheet.VersionOf();
        if (facts == null || version != factsVersion)
        {
            facts = TownSheet.Read(town);
            factsVersion = version;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 18f), string.Join("  ·  ", NonEmpty(facts.Kind, facts.Faction)));

        float years = TownYearsView.HeightFor(town);
        var body = new Rect(inRect.x, inRect.y + 24f, inRect.width, inRect.height - 24f - years - (years > 0f ? Gap : 0f));
        float half = (body.width - Gap * 2f) / 2f;
        var left = new Rect(body.x, body.y, half, body.height);
        var right = new Rect(left.xMax + Gap * 2f, body.y, half, body.height);
        Widgets.DrawLineVertical(left.xMax + Gap, body.y, body.height);
        Left(left, facts);
        Right(right, facts);
        if (years > 0f) TownYearsView.Draw(town, new Rect(inRect.x, inRect.yMax - years, inRect.width, years));
    }

    static IEnumerable<string> NonEmpty(params string[] texts)
    {
        foreach (string text in texts)
            if (text.Length > 0) yield return text;
    }

    void Left(Rect area, TownSheetFacts facts)
    {
        float y = area.y;
        Heading(area, ref y, "PhobosRadioSheet_Land");
        Text(area, ref y, facts.Land);
        y += Gap;
        Heading(area, ref y, "PhobosRadioSheet_Radios");
        if (facts.Radios.Count == 0) Text(area, ref y, "PhobosRadioSheet_NoRadios".Translate().Resolve(), KitColours.Quiet);
        for (int i = 0; i < facts.Radios.Count; i++)
        {
            (PhobosTownRadioPartDef part, TownRadioKnown known) = facts.Radios[i];
            var row = new Rect(area.x, y, area.width, RowHigh);
            KitRows.Row(row, i);
            TooltipHandler.TipRegion(row, part.description);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.white)) Widgets.Label(new Rect(row.x + 4f, row.y, row.width - 130f, row.height), part.LabelCap);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, WITab_PhobosTownRadio.ColourOf(known)))
                Widgets.Label(new Rect(row.xMax - 128f, row.y, 124f, row.height), WITab_PhobosTownRadio.TextOf(known));
            y += RowHigh;
        }
        y += Gap;
        Heading(area, ref y, "PhobosRadioSheet_Saving");
        if (facts.SavingFor == null) Text(area, ref y, "PhobosRadioSheet_SavingNone".Translate().Resolve(), KitColours.Quiet);
        else
        {
            Text(area, ref y, "PhobosRadioSheet_SavingFor".Translate(facts.SavingFor.Named("SET")).Resolve());
            KitRows.SegmentMeter(new Rect(area.x + 4f, y + 2f, area.width * 0.5f, BarHigh), facts.SavingAlong, TownSheet.AlongSteps, TownSheet.AlongSteps + 1,
                new Color(0.95f, 0.8f, 0.45f), new Color(0.95f, 0.8f, 0.45f), new Color(1f, 1f, 1f, 0.12f));
            y += BarHigh + 6f;
        }
    }

    void Right(Rect area, TownSheetFacts facts)
    {
        float y = area.y;
        Heading(area, ref y, "PhobosRadioSheet_WithUs");
        Text(area, ref y, "PhobosRadioSheet_Goodwill".Translate(facts.Goodwill.ToStringWithSign().Named("GOODWILL"), facts.Relation.Named("RELATION")).Resolve());
        if (facts.FavoursOwed > 0) Text(area, ref y, "PhobosRadioSheet_Favours".Translate(facts.FavoursOwed.Named("COUNT")).Resolve());
        Text(area, ref y, facts.TieStage > 0 ? "PhobosRadioSheet_Tie".Translate(facts.TieLabel.Named("STAGE")).Resolve() : "PhobosRadioSheet_TieNone".Translate().Resolve());
        if (facts.TieStages > 0)
        {
            Color tie = new(0.95f, 0.85f, 0.45f);
            KitRows.SegmentMeter(new Rect(area.x + 4f, y + 2f, area.width * 0.5f, BarHigh), facts.TieStage, facts.TieStages, facts.TieStages + 1, tie, tie, new Color(1f, 1f, 1f, 0.12f));
            y += BarHigh + 6f;
        }
        if (facts.TieNext.Length > 0) Text(area, ref y, "PhobosRadioTies_StoryNext".Translate(facts.TieNext.Named("NEXT")).Resolve(), KitColours.Quiet);
        y += Gap;
        Heading(area, ref y, "PhobosRadioSheet_Fighters");
        var bar = new Rect(area.x + 4f, y + 2f, area.width * 0.5f, BarHigh);
        Widgets.DrawBoxSolid(bar, new Color(1f, 1f, 1f, 0.12f));
        Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((float)facts.FighterShare), bar.height), facts.FighterShare < 0.999 ? new Color(0.9f, 0.5f, 0.4f) : new Color(0.55f, 0.85f, 0.55f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(bar.xMax + 8f, y - 2f, area.width - bar.width - 12f, 18f), "PhobosRadioSheet_FightersShare".Translate(((float)facts.FighterShare).ToStringPercent().Named("SHARE")));
        y += BarHigh + 6f;
        Text(area, ref y, facts.FightersLine.Length > 0 ? facts.FightersLine : "PhobosRadioSheet_FightersFull".Translate().Resolve(), KitColours.Quiet);
        // Radio 0.332.0 (VR11): its vehicles, as far as they are known.
        if (facts.VehiclesLine.Length > 0) Text(area, ref y, facts.VehiclesLine, KitColours.Quiet);
        y += Gap;
        Heading(area, ref y, "PhobosRadioSheet_Trade");
        if (facts.PricesAt is not { } at)
        {
            Text(area, ref y, "PhobosRadioSheet_TradeNone".Translate().Resolve(), KitColours.Quiet);
            return;
        }
        Text(area, ref y, (facts.PricesOld ? "PhobosRadioSheet_TradeOld" : "PhobosRadioSheet_TradeFrom").Translate(MailPaper.DateAt(at, town.Tile).Named("DATE")).Resolve(), KitColours.Quiet);
        Text(area, ref y, "PhobosRadioSheet_Has".Translate((facts.Has.Count > 0 ? string.Join(", ", facts.Has) : "PhobosRadioSheet_Nothing".Translate().Resolve()).Named("LIST")).Resolve());
        Text(area, ref y, "PhobosRadioSheet_Lacks".Translate((facts.Lacks.Count > 0 ? string.Join(", ", facts.Lacks) : "PhobosRadioSheet_Nothing".Translate().Resolve()).Named("LIST")).Resolve());
    }

    static void Heading(Rect area, ref float y, string key)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.white)) Widgets.Label(new Rect(area.x, y, area.width, 24f), key.Translate());
        Widgets.DrawLineHorizontal(area.x, y + 23f, area.width, new Color(1f, 1f, 1f, 0.12f));
        y += 28f;
    }

    static void Text(Rect area, ref float y, string text, Color? colour = null)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour ?? new Color(0.90f, 0.92f, 0.93f)))
        {
            float high = Verse.Text.CalcHeight(text, area.width - 4f);
            Widgets.Label(new Rect(area.x + 2f, y, area.width - 4f, high), text);
            y += high + 2f;
        }
    }
}
