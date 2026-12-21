using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DthorgaUiExample;

/// <summary>
/// A page on the bottom bar built on the D'thorga UI kit: the colony's people in rows, a strip of views, and a button refused with
/// its reason beside it, and a flat map with a mark of its own. It only reads the game: its buttons move the camera and open a note, and never change anything.
/// </summary>
public sealed class MainTabWindow_Roster : KitMainTab
{
    const float RowHeight = 30f;
    const float ButtonWidth = 90f;
    const float NameWidth = 220f;

    static readonly KitView[] Views =
    {
        new("everyone", "DthorgaUiExample_ViewEveryone"),
        new("hurt", "DthorgaUiExample_ViewHurt"),
        new("map", "DthorgaUiExample_ViewMap"),
    };

    readonly KitScroll scroll = new();
    readonly List<Pawn> shown = new();
    readonly List<KitGlobeMark> marks = new();
    KitMap? map;

    protected override Vector2 WantedSize => new(640f, 520f);

    protected override void DrawBody(Rect inRect)
    {
        Rect under = KitText.Title(inRect, "DthorgaUiExample_Title".Translate());
        float y = under.y;
        y += KitText.Quiet(new Rect(inRect.x, y, inRect.width, 40f), "DthorgaUiExample_About".Translate()) + 6f;
        string view = KitViews.Strip(new Rect(inRect.x, y, inRect.width, KitViews.Height), "DthorgaUiExample.Roster", Labelled());
        y += KitViews.Height + 8f;
        if (view == "map")
        {
            DrawMap(new Rect(inRect.x, y, inRect.width, inRect.yMax - y));
            return;
        }

        Gather(view == "hurt");
        y = KitRows.SectionBar(y, inRect.width, null, "DthorgaUiExample_Section".Translate(), shown.Count.ToString());
        Rect list = new(inRect.x, y, inRect.width, inRect.yMax - y);
        if (shown.Count == 0)
        {
            KitText.Empty(list, (view == "hurt" ? "DthorgaUiExample_NobodyHurt" : "DthorgaUiExample_Nobody").Translate());
            return;
        }

        Rect inside = scroll.Begin(list);
        for (int i = 0; i < shown.Count; i++)
        {
            float top = i * RowHeight;
            if (scroll.InView(top, RowHeight)) DrawRow(new Rect(0f, top, inside.width, RowHeight), i, shown[i]);
        }
        scroll.End(shown.Count * RowHeight);
    }

    /// <summary>A flat map of the country round the colony, with one mark; a click on the mark goes to it on the globe.</summary>
    void DrawMap(Rect rect)
    {
        if (Find.AnyPlayerHomeMap is not { } home)
        {
            KitText.Empty(rect, "DthorgaUiExample_NoHome".Translate());
            return;
        }
        if (map == null)
        {
            // Made once, when the view is first opened: the ground is painted in spare time and then kept.
            map = new KitMap(rect.width / (rect.height - KitMap.FootHigh), 640);
            map.Show(new[] { home.Tile });
            marks.Clear();
            marks.Add(new KitGlobeMark(home.Parent, Find.WorldGrid.GetTileCenter(home.Tile), home.Tile)
            {
                Label = home.Parent.LabelCap, LabelShow = KitLabelShow.Always, Colour = KitColours.Good, Real = home.Parent,
            });
        }
        KitGlobeMark? clicked = null;
        map.Draw(rect, (inside, click) =>
        {
            clicked = map.Marks(marks, inside, click);
            return clicked != null;
        });
        if (clicked != null) KitGlobe.Select(clicked);
    }

    /// <summary>The map's pictures are let go with the page.</summary>
    public override void PostClose()
    {
        base.PostClose();
        map?.Free();
        map = null;
    }

    /// <summary>One person's row: their name (press it for a note), a pill saying whether they are drafted, and a Look button.</summary>
    static void DrawRow(Rect row, int index, Pawn pawn)
    {
        KitRows.Row(row, index, selected: Find.Selector.IsSelected(pawn));
        if (pawn.health.HasHediffsNeedingTend()) KitRows.Edge(row, KitColours.Caution);
        Rect name = new(row.x + 10f, row.y, NameWidth, row.height);
        using (new TextBlock(TextAnchor.MiddleLeft)) Widgets.Label(name, pawn.LabelShortCap);
        if (Widgets.ButtonInvisible(name)) KitWindow.Open(new Dialog_RosterNote(pawn));

        bool drafted = pawn.Drafted;
        KitRows.Pill(row.x + NameWidth + 20f, row.y + (row.height - KitRows.PillHeight) / 2f,
            (drafted ? "DthorgaUiExample_Drafted" : "DthorgaUiExample_Free").Translate(), drafted ? KitColours.Caution : KitColours.Good);

        string? refused = pawn.Spawned ? null : "DthorgaUiExample_Away".Translate();
        if (KitButtons.ActInRow(row, ButtonWidth, "DthorgaUiExample_Look".Translate(), refused))
            CameraJumper.TryJumpAndSelect(pawn);
    }

    /// <summary>The people to show: the colonist bar's, in its order, and only the hurt ones in that view.</summary>
    void Gather(bool hurtOnly)
    {
        shown.Clear();
        foreach (Pawn pawn in Find.ColonistBar.GetColonistsInOrder())
            if (!hurtOnly || pawn.health.HasHediffsNeedingTend()) shown.Add(pawn);
    }

    static IReadOnlyList<KitView> Labelled()
    {
        var views = new KitView[Views.Length];
        for (int i = 0; i < Views.Length; i++) views[i] = Views[i] with { Label = Views[i].Label.Translate() };
        return views;
    }
}
