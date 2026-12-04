using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A town's card on the world map (Radio 0.199.0; docs/development/living-region.md, LR2): what kind of town it is, and each thing it may have on the air as far as the colony
/// knows; and beside it, what it was told of the town's past (Radio 0.201.0, LR31). Presentation only; what is known is <see cref="TownRadios"/>'. Added at start-up to every kind of settlement, other mods' as well as the game's.
/// <para>Cost: nothing unless the tab is open; then the rows as <see cref="TownRadios.CardOf"/> keeps them.</para>
/// </summary>
public class WITab_PhobosTownRadio : WITab
{
    const float Pad = 14f, Row = 26f, Gap = 8f, StateWidth = 150f, LeftWidth = 402f, RightWidth = 360f, Between = 20f, YearWidth = 52f;

    public WITab_PhobosTownRadio()
    {
        size = new Vector2(Pad * 2f + LeftWidth + Between + RightWidth, 380f);
        labelKey = "PhobosRadioTown_Tab";
    }

    Settlement? Town => SelObject is Settlement { Faction.IsPlayer: false } town && TownKinds.Of(town) != null ? town : null;

    public override bool IsVisible => Town != null;

    protected override void UpdateSize()
    {
        base.UpdateSize();
        if (Town is not { } town) return;
        Text.Font = GameFont.Small;
        TownRadios.Card card = TownRadios.CardOf(town);
        float left = 34f + Text.CalcHeight(About(town), LeftWidth) + Gap + Text.CalcHeight(Hint(town), LeftWidth);
        if (SettlementRadios.HasRadio(town.Faction)) left += card.Parts.Count * Row + Gap;
        float right = 34f + Text.CalcHeight(PastHint(card), RightWidth);
        foreach ((int _, string words) in card.Past) right += Text.CalcHeight(words, RightWidth - YearWidth) + Gap;
        size.y = Pad * 2f + Mathf.Max(left, right);
    }

    protected override void FillTab()
    {
        if (Town is not { } town) return;
        var area = new Rect(Pad, Pad, LeftWidth, size.y - Pad * 2f);
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(area.x, area.y, area.width, 32f), town.LabelCap.Truncate(area.width));
        Text.Font = GameFont.Small;
        float y = area.y + 34f;
        Paragraph(About(town), area, ref y);
        y += Gap;
        if (SettlementRadios.HasRadio(town.Faction))
        {
            IReadOnlyList<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> parts = TownRadios.CardOf(town).Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var row = new Rect(area.x, y, area.width, Row);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                TooltipHandler.TipRegion(row, parts[i].Part.description);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(row.x + 4f, row.y, row.width - StateWidth - 4f, row.height), parts[i].Part.LabelCap);
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = ColourOf(parts[i].Known);
                Widgets.Label(new Rect(row.xMax - StateWidth, row.y, StateWidth - 4f, row.height), TextOf(parts[i].Known));
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                y += Row;
            }
            y += Gap;
        }
        GUI.color = ColoredText.SubtleGrayColor;
        Paragraph(Hint(town), area, ref y);
        GUI.color = Color.white;
        DrawPast(TownRadios.CardOf(town), new Rect(area.xMax + Between, area.y, RightWidth, area.height));
    }

    static void DrawPast(TownRadios.Card card, Rect area)
    {
        Widgets.DrawLineVertical(area.x - Between / 2f, area.y, area.height);
        Text.Anchor = TextAnchor.LowerLeft;
        // Clear of the tab's own close button.
        Widgets.Label(new Rect(area.x, area.y, area.width - 24f, 28f), "PhobosRadioTown_PastTitle".Translate());
        Text.Anchor = TextAnchor.UpperLeft;
        float y = area.y + 34f;
        foreach ((int year, string words) in card.Past)
        {
            GUI.color = ColoredText.DateTimeColor;
            Widgets.Label(new Rect(area.x, y, YearWidth, Row), year.ToString());
            GUI.color = Color.white;
            Paragraph(words, new Rect(area.x + YearWidth, area.y, area.width - YearWidth, area.height), ref y);
            y += Gap;
        }
        GUI.color = ColoredText.SubtleGrayColor;
        Paragraph(PastHint(card), area, ref y);
        GUI.color = Color.white;
    }

    static string PastHint(TownRadios.Card card) =>
        (card.Past.Count == 0 ? "PhobosRadioTown_PastNone" : card.MorePast ? "PhobosRadioTown_PastMore" : "PhobosRadioTown_PastAll").Translate();

    static void Paragraph(string text, Rect area, ref float y)
    {
        float tall = Text.CalcHeight(text, area.width);
        Widgets.Label(new Rect(area.x, y, area.width, tall), text);
        y += tall;
    }

    static string About(Settlement town)
    {
        TownKind kind = TownKinds.Of(town)!;
        string text = "PhobosRadioTown_About".Translate(kind.Def.LabelCap.Named("KIND"), kind.People.ToString("N0").Named("PEOPLE")).Resolve();
        return SettlementRadios.IsMain(town) ? text + "\n" + "PhobosRadioTown_Main".Translate(town.Faction.Name.Named("FACTION")).Resolve() : text;
    }

    static string Hint(Settlement town) =>
        !SettlementRadios.HasRadio(town.Faction) ? "PhobosRadioTown_NoRadio".Translate().Resolve()
        : !TownRadios.AllKnown(town) ? "PhobosRadioTown_HintListen".Translate().Resolve()
        : TownRadios.CardOf(town).Parts.Any(static each => each.Known != TownRadioKnown.None) ? "PhobosRadioTown_HintAll".Translate().Resolve()
        : "PhobosRadioTown_HintNothing".Translate().Resolve();

    static string TextOf(TownRadioKnown known) => (known switch
    {
        TownRadioKnown.Heard => "PhobosRadioTown_Heard",
        TownRadioKnown.Told => "PhobosRadioTown_Told",
        TownRadioKnown.None => "PhobosRadioTown_None",
        _ => "PhobosRadioTown_NotHeard",
    }).Translate();

    static Color ColourOf(TownRadioKnown known) => known switch
    {
        TownRadioKnown.Heard => new Color(0.55f, 0.9f, 0.55f),
        TownRadioKnown.Told => new Color(0.75f, 0.85f, 1f),
        TownRadioKnown.None => new Color(0.85f, 0.6f, 0.5f),
        _ => ColoredText.SubtleGrayColor,
    };
}

/// <summary>Adds the card to every kind of settlement. Cost: once at start-up, one pass over the world object Defs.</summary>
[StaticConstructorOnStartup]
public static class TownRadioTabStartup
{
    static TownRadioTabStartup()
    {
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(WITab_PhobosTownRadio));
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass) && !(def.inspectorTabsResolved ??= new List<InspectTabBase>()).Contains(tab))
                def.inspectorTabsResolved.Add(tab);
    }
}
