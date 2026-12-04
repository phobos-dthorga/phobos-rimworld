using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A town's card on the world map (Radio 0.199.0; docs/development/living-region.md, LR2): what kind of town it is, and each thing it may have on the air as far as the colony
/// knows; and beside it, what it was told of the town's past (Radio 0.201.0, LR31); what is silent, what they save for and what gifts are for (0.208.0); and below, its years
/// as a strip (0.214.0). Presentation only; what is known is <see cref="TownRadios"/>', the rest
/// <see cref="TownSavings"/>' and <see cref="TownHappenings"/>'. Added at start-up to every kind of settlement, other mods' as well as the game's.
/// <para>Cost: nothing unless the tab is open; then a look at the town's parts and the caravans each frame, and the rows as <see cref="TownRadios.CardOf"/> keeps them.</para>
/// </summary>
public class WITab_PhobosTownRadio : WITab
{
    const float Pad = 14f, Row = 26f, Button = 30f, Gap = 8f, StateWidth = 150f, LeftWidth = 402f, RightWidth = 360f, Between = 20f, YearWidth = 52f;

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
        if (SettlementRadios.KitOf(town) != null) left += card.Parts.Count * Row + Gap;
        if (!card.State.NullOrEmpty()) left += Text.CalcHeight(card.State, LeftWidth) + Gap;
        if (Buttons(town)) left += Button + Gap;
        float right = 34f + Text.CalcHeight(PastHint(card), RightWidth);
        foreach ((int _, string words) in card.Past) right += Text.CalcHeight(words, RightWidth - YearWidth) + Gap;
        size.y = Pad * 2f + Mathf.Max(left, right) + TownYearsView.HeightFor(town);
    }

    protected override void FillTab()
    {
        if (Town is not { } town) return;
        // What happened to it over the years goes right across, below both halves (Radio 0.214.0).
        float years = TownYearsView.HeightFor(town);
        var area = new Rect(Pad, Pad, LeftWidth, size.y - Pad * 2f - years);
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(area.x, area.y, area.width, 32f), town.LabelCap.Truncate(area.width));
        Text.Font = GameFont.Small;
        float y = area.y + 34f;
        Paragraph(About(town), area, ref y);
        y += Gap;
        if (SettlementRadios.KitOf(town) != null)
        {
            IReadOnlyList<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> parts = TownRadios.CardOf(town).Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var row = new Rect(area.x, y, area.width, Row);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                TooltipHandler.TipRegion(row, parts[i].Part.description);
                Text.Anchor = TextAnchor.MiddleLeft;
                // Radio 0.213.0 (docs/development/history-views.md, HV6): a dot where a row says something else than when the player last had this tab open.
                WhatIsNew.Mark(new Vector2(row.x - WhatIsNew.Size / 2f - 1f, row.center.y), row, ViewOf(town), parts[i].Part.defName, TextOf(parts[i].Known));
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
        if (TownRadios.CardOf(town).State is { Length: > 0 } state)
        {
            Paragraph(state, area, ref y);
            // What they save for is the last line. How long something is silent yet changes by itself each day, and its own row above says that it is.
            if (TownSavings.CardLine(town) is { } saving) WhatIsNew.Mark(new Vector2(area.x - WhatIsNew.Size / 2f - 1f, y - 11f), new Rect(area.x, y - 22f, area.width, 22f), ViewOf(town), "saving", saving);
            y += Gap;
        }
        if (Buttons(town))
        {
            DrawButtons(town, new Rect(area.x, y, area.width, Button));
            y += Button + Gap;
        }
        GUI.color = ColoredText.SubtleGrayColor;
        Paragraph(Hint(town), area, ref y);
        GUI.color = Color.white;
        DrawPast(town, TownRadios.CardOf(town), new Rect(area.xMax + Between, area.y, RightWidth, area.height));
        if (years > 0f) TownYearsView.Draw(town, new Rect(Pad, area.yMax, size.x - Pad * 2f, years));
    }

    // ---- What the player may do (Radio 0.208.0) ----

    static bool Buttons(Settlement town) => TownHappenings.CanBeMended(town) || TownSavings.Purposes(town).Count > 0;

    static void DrawButtons(Settlement town, Rect row)
    {
        bool mend = TownHappenings.CanBeMended(town);
        if (TownSavings.Purposes(town) is { Count: > 0 } purposes)
        {
            var button = new Rect(row.x, row.y, mend ? row.width * 0.6f - Gap : row.width, row.height);
            string what = TownSavings.PurposeOf(town)?.SetLabel ?? "PhobosRadioTown_GiftsForAnything".Translate().Resolve();
            TooltipHandler.TipRegion(button, "PhobosRadioTown_GiftsForTip".Translate());
            if (Widgets.ButtonText(button, "PhobosRadioTown_GiftsFor".Translate(what.Named("WHAT"))))
            {
                var options = new List<FloatMenuOption> { new("PhobosRadioTown_GiftsForAnything".Translate().CapitalizeFirst(), () => TownSavings.SetPurpose(town, null)) };
                options.AddRange(purposes.Select(part => new FloatMenuOption(part.SetLabel.CapitalizeFirst(), () => TownSavings.SetPurpose(town, part))));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            row.xMin = button.xMax + Gap;
        }
        if (!mend) return;
        (Caravan? _, Pawn? who, string? refused) = TownHappenings.MendingIn(town);
        TooltipHandler.TipRegion(row, refused ?? "PhobosRadioTown_MendTip".Translate(PhobosTownRadioRulesDef.Only.mendComponents.Named("COUNT"), PhobosTownRadioRulesDef.Only.mendGoodwill.Named("GOODWILL")).Resolve());
        GUI.color = refused == null ? Color.white : ColoredText.SubtleGrayColor;
        string label = who == null ? "PhobosRadioTown_Mend".Translate().Resolve() : "PhobosRadioTown_MendWho".Translate(who.LabelShort.Named("COLONIST")).Resolve();
        // Pressed all the same, it says why not.
        if (Widgets.ButtonText(row, label.Truncate(row.width - 8f))) TownHappenings.Mend(town);
        GUI.color = Color.white;
    }

    static string ViewOf(Settlement town) => "town:" + town.ID;

    static void DrawPast(Settlement town, TownRadios.Card card, Rect area)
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
            WhatIsNew.Mark(new Vector2(area.x - WhatIsNew.Size / 2f - 1f, y + 11f), new Rect(area.x, y, YearWidth, Row), ViewOf(town), "past" + year + "." + GenText.StableStringHash(words), year.ToString());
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
        SettlementRadios.KitOf(town) == null ? (TownSavings.Purposes(town).Count > 0 ? "PhobosRadioTown_HintFirst" : "PhobosRadioTown_NoRadio").Translate().Resolve()
        : !TownRadios.AllKnown(town) ? "PhobosRadioTown_HintListen".Translate().Resolve()
        : TownRadios.CardOf(town).Parts.Any(static each => each.Known != TownRadioKnown.None) ? "PhobosRadioTown_HintAll".Translate().Resolve()
        : "PhobosRadioTown_HintNothing".Translate().Resolve();

    static string TextOf(TownRadioKnown known) => (known switch
    {
        TownRadioKnown.Heard => "PhobosRadioTown_Heard",
        TownRadioKnown.Told => "PhobosRadioTown_Told",
        TownRadioKnown.None => "PhobosRadioTown_None",
        TownRadioKnown.Silent => "PhobosRadioTown_SilentNow",
        _ => "PhobosRadioTown_NotHeard",
    }).Translate();

    static Color ColourOf(TownRadioKnown known) => known switch
    {
        TownRadioKnown.Heard => new Color(0.55f, 0.9f, 0.55f),
        TownRadioKnown.Told => new Color(0.75f, 0.85f, 1f),
        TownRadioKnown.None => new Color(0.85f, 0.6f, 0.5f),
        TownRadioKnown.Silent => new Color(0.95f, 0.8f, 0.45f),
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
