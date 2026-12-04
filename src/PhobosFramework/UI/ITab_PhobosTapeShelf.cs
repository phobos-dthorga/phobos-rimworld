using System.Collections.Generic;
using Phobos.Framework.Tapes;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// What is on a tape shelf or in a recorder (Framework 0.468.0; docs/development/radio-care-mail.md, CL13): the game's own tab for a bookcase, which draws every line each frame, remade to
/// draw only those in sight. A press on one selects it; the arrow takes it down.
/// </summary>
public class ITab_PhobosTapeShelf : ITab
{
    const float RowHeight = 28f, TitleHeight = 24f;
    static readonly CachedTexture Drop = new("UI/Buttons/Drop");

    Vector2 scroll;

    public ITab_PhobosTapeShelf()
    {
        size = new Vector2(460f, 450f);
        labelKey = "TabCasketContents";
    }

    public override bool IsVisible => SelThing is Building_PhobosTapeShelf { Faction.IsPlayer: true };

    protected override void FillTab()
    {
        if (SelThing is not Building_PhobosTapeShelf shelf) return;
        Rect area = new Rect(Vector2.zero, size).ContractedBy(10f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(area.x, area.y, area.width - 30f, TitleHeight), "PhobosTapes_ShelfTab".Translate(shelf.HeldBooks.Count.Named("COUNT"), shelf.MaximumBooks.Named("ROOM"), shelf.TapesHeld.Named("TAPES")));
        area.yMin += TitleHeight + 6f;
        IReadOnlyList<Book> held = shelf.HeldBooks;
        var view = new Rect(0f, 0f, area.width - 16f, held.Count * RowHeight);
        Book? down = null;
        Widgets.BeginScrollView(area, ref scroll, view);
        int first = Mathf.Max(0, (int)(scroll.y / RowHeight)), last = Mathf.Min(held.Count - 1, (int)((scroll.y + area.height) / RowHeight));
        for (int i = first; i <= last; i++)
            if (Row(new Rect(0f, i * RowHeight, view.width, RowHeight), held[i], i)) down = held[i];
        Widgets.EndScrollView();
        if (down != null) shelf.TakeDown(down);
    }

    /// <summary>One line. Whether it is to be taken down.</summary>
    static bool Row(Rect row, Book book, int index)
    {
        if (Mouse.IsOver(row)) Widgets.DrawHighlightSelected(row);
        else if (index % 2 == 1) Widgets.DrawLightHighlight(row);
        Widgets.InfoCardButton(row.x, row.y + 2f, book);
        Widgets.ThingIcon(new Rect(row.x + 26f, row.y, RowHeight, RowHeight), book);
        var button = new Rect(row.xMax - 24f, row.y + 2f, 24f, 24f);
        var words = new Rect(row.x + 60f, row.y, button.x - row.x - 64f, row.height);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(words, book.LabelCap.Truncate(words.width));
        TooltipHandler.TipRegion(button, "PhobosTapes_TakeDownTip".Translate());
        if (Mouse.IsOver(words)) TooltipHandler.TipRegion(words, book.DescriptionDetailed);
        if (Widgets.ButtonImage(button, Drop.Texture)) return true;
        if (Widgets.ButtonInvisible(words))
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(book);
            InspectPaneUtility.OpenTab(typeof(ITab_Book));
        }
        return false;
    }
}
