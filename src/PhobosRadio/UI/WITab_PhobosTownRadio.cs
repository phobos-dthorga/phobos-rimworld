using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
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
public class WITab_PhobosTownRadio : KitWorldTab
{
    const float Row = 26f, Button = 30f, Gap = 8f, StateWidth = 150f, LeftWidth = 402f, RightWidth = 360f, Between = 20f, YearWidth = 52f;

    public WITab_PhobosTownRadio() => labelKey = "PhobosRadioTown_Tab";

    protected override float Width => KitTab.Margin * 2f + LeftWidth + Between + RightWidth;

    Settlement? Town => SelObject is Settlement { Faction.IsPlayer: false } town && TownKinds.Of(town) != null ? town : null;

    public override bool IsVisible => Town != null;

    protected override float WantedHeight
    {
        get
        {
            if (Town is not { } town) return 380f;
            using var small = new TextBlock(GameFont.Small);
            TownRadios.Card card = TownRadios.CardOf(town);
        float left = 34f + Text.CalcHeight(About(town), LeftWidth) + Gap + Text.CalcHeight(Hint(town), LeftWidth);
            if (SettlementRadios.KitOf(town) != null) left += card.Parts.Count * Row + Gap;
            if (!card.State.NullOrEmpty()) left += Text.CalcHeight(card.State, LeftWidth) + Gap;
            if (Buttons(town)) left += Button + Gap;
            if (RadioMod.Settings.townGoods) left += Button + Gap;
            if (RadioMod.Settings.creditUnions) left += Button + Gap;
            float right = 34f + Text.CalcHeight(PastHint(card), RightWidth);
            foreach ((int _, string words) in card.Past) right += Text.CalcHeight(words, RightWidth - YearWidth) + Gap;
            return KitTab.Margin * 2f + Mathf.Max(left, right) + TownYearsView.HeightFor(town);
        }
    }

    protected override void DrawTab(Rect rect)
    {
        if (Town is not { } town) return;
        // What happened to it over the years goes right across, below both halves (Radio 0.214.0).
        float years = TownYearsView.HeightFor(town);
        var area = new Rect(rect.x, rect.y, LeftWidth, rect.height - years);
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(area.x, area.y, area.width, 32f), town.LabelCap.Truncate(area.width));
        float y = area.y + 34f;
        Paragraph(About(town), area, ref y);
        y += Gap;
        if (SettlementRadios.KitOf(town) != null)
        {
            IReadOnlyList<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> parts = TownRadios.CardOf(town).Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var row = new Rect(area.x, y, area.width, Row);
                KitRows.Row(row, i);
                TooltipHandler.TipRegion(row, parts[i].Part.description);
                // Radio 0.213.0 (docs/development/history-views.md, HV6): a dot where a row says something else than when the player last had this tab open.
                WhatIsNew.Mark(new Vector2(row.x - WhatIsNew.Size / 2f - 1f, row.center.y), row, ViewOf(town), parts[i].Part.defName, TextOf(parts[i].Known));
                using (new TextBlock(TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 4f, row.y, row.width - StateWidth - 4f, row.height), parts[i].Part.LabelCap);
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, ColourOf(parts[i].Known)))
                    Widgets.Label(new Rect(row.xMax - StateWidth, row.y, StateWidth - 4f, row.height), TextOf(parts[i].Known));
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
        if (RadioMod.Settings.townGoods)
        {
            DrawOrder(town, new Rect(area.x, y, area.width, Button));
            y += Button + Gap;
        }
        if (RadioMod.Settings.creditUnions)
        {
            DrawBank(town, new Rect(area.x, y, area.width, Button));
            y += Button + Gap;
        }
        using (new TextBlock(KitColours.Quiet)) Paragraph(Hint(town), area, ref y);
        DrawPast(town, TownRadios.CardOf(town), new Rect(area.xMax + Between, area.y, RightWidth, area.height));
        if (years > 0f) TownYearsView.Draw(town, new Rect(rect.x, area.yMax, rect.width, years));
        if (Seen.OnThisFrame && Event.current.type == EventType.Repaint && town.Faction?.HostileTo(Faction.OfPlayer) == true) NoteEnemy(town);
    }

    /// <summary>Test row 1735: an enemy's town that would save for something tells nothing of it: no line of its state is the one about savings, and there is no button for gifts.</summary>
    static void NoteEnemy(Settlement town)
    {
        string opening = "PhobosRadioTown_Saving".Translate("|".Named("SET"), "|".Named("ALONG")).Resolve().Split('|')[0];
        bool line = opening.Length > 0 && (TownRadios.CardOf(town).State ?? "").Split('\n').Any(each => each.StartsWith(opening, System.StringComparison.Ordinal)), button = TownSavings.Purposes(town).Count > 0;
        if (!Seen.WantsResult("radio.enemy-savings", !line && !button) || TownSavings.Next(town, TownRadios.HeldOf(town)) is not { } next || !Seen.On) return;
        Seen.Result("radio.enemy-savings", !line && !button, null, town.LabelCap + ", " + next.label, null, new[]
        {
            new KeyValuePair<string, double>("line", line ? 1 : 0), new KeyValuePair<string, double>("button", button ? 1 : 0),
        });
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
        string label = who == null ? "PhobosRadioTown_Mend".Translate().Resolve() : "PhobosRadioTown_MendWho".Translate(who.LabelShort.Named("COLONIST")).Resolve();
        // Pressed all the same, it says why not.
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (Widgets.ButtonText(row, label.Truncate(row.width - 8f))) TownHappenings.Mend(town);
    }

    /// <summary>Ordering goods from the town by radio (Radio 0.341.0, MD17): greyed with its reason while no home reaches it, or nobody can be called to a desk (Radio 0.346.0).</summary>
    static void DrawOrder(Settlement town, Rect row)
    {
        (Map? home, Pawn? caller, Thing? desk, string? refused) = TownGoods.ByRadio(town);
        TooltipHandler.TipRegion(row, refused ?? "PhobosRadioGoods_TabTip".Translate(town.LabelCap.Named("TOWN"), caller!.LabelShort.Named("CALLER")).Resolve());
        // Pressed all the same, it says why not.
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (Widgets.ButtonText(row, "PhobosRadioGoods_Tab".Translate().Resolve()))
            {
                if (refused != null || home == null || caller == null || desk == null) Messages.Message(refused ?? "", MessageTypeDefOf.RejectInput, historical: false);
                else KitWindow.Open(new Dialog_PhobosTownGoods(town, home, caller, desk));
            }
    }

    /// <summary>MD18 (Radio 0.342.0): the credit union's counter, with the account as last heard; greyed with its reason where it cannot open.</summary>
    static void DrawBank(Settlement town, Rect row)
    {
        string? refused = CreditUnion.Refusal(town);
        TooltipHandler.TipRegion(row, refused ?? CreditUnion.TabLine(town));
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (Widgets.ButtonText(row, "PhobosRadioBank_Tab".Translate().Resolve()))
            {
                if (refused != null) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
                else KitWindow.Open(new Dialog_PhobosCreditUnion(town));
            }
    }

    static string ViewOf(Settlement town) => "town:" + town.ID;

    static void DrawPast(Settlement town, TownRadios.Card card, Rect area)
    {
        Widgets.DrawLineVertical(area.x - Between / 2f, area.y, area.height);
        // Clear of the tab's own close button.
        using (new TextBlock(TextAnchor.LowerLeft)) Widgets.Label(new Rect(area.x, area.y, area.width - 24f, 28f), "PhobosRadioTown_PastTitle".Translate());
        float y = area.y + 34f;
        foreach ((int year, string words) in card.Past)
        {
            using (new TextBlock(ColoredText.DateTimeColor)) Widgets.Label(new Rect(area.x, y, YearWidth, Row), year.ToString());
            WhatIsNew.Mark(new Vector2(area.x - WhatIsNew.Size / 2f - 1f, y + 11f), new Rect(area.x, y, YearWidth, Row), ViewOf(town), "past" + year + "." + GenText.StableStringHash(words), year.ToString());
            Paragraph(words, new Rect(area.x + YearWidth, area.y, area.width - YearWidth, area.height), ref y);
            y += Gap;
        }
        using (new TextBlock(KitColours.Quiet)) Paragraph(PastHint(card), area, ref y);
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

    internal static string TextOf(TownRadioKnown known) => (known switch
    {
        TownRadioKnown.Heard => "PhobosRadioTown_Heard",
        TownRadioKnown.Told => "PhobosRadioTown_Told",
        TownRadioKnown.None => "PhobosRadioTown_None",
        TownRadioKnown.Silent => "PhobosRadioTown_SilentNow",
        _ => "PhobosRadioTown_NotHeard",
    }).Translate();

    internal static Color ColourOf(TownRadioKnown known) => known switch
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
