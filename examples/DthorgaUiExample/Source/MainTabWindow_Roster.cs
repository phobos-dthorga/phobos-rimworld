using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DthorgaUiExample;

/// <summary>
/// A page on the bottom bar built on the D'thorga UI kit: the colony's people in rows, a strip of views, and a button refused with
/// its reason beside it. It only reads the game: its buttons move the camera and open a note, and never change anything.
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
    };

    readonly KitScroll scroll = new();
    readonly List<Pawn> shown = new();

    protected override Vector2 WantedSize => new(640f, 520f);

    protected override void DrawBody(Rect inRect)
    {
        Rect under = KitText.Title(inRect, "DthorgaUiExample_Title".Translate());
        float y = under.y;
        y += KitText.Quiet(new Rect(inRect.x, y, inRect.width, 40f), "DthorgaUiExample_About".Translate()) + 6f;
        string view = KitViews.Strip(new Rect(inRect.x, y, inRect.width, KitViews.Height), "DthorgaUiExample.Roster", Labelled());
        y += KitViews.Height + 8f;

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
