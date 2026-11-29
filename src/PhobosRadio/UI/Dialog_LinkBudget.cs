using System;
using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The link-budget window. Opens at the player's display mode and can be switched to any depth, as the design says; re-reads the net's
/// cache every frame so it follows the pawn. Since Radio 0.98.0 its lower half is <see cref="LinkSheetView"/> (the owner's screenshot of 30
/// Nov 2026: "needs similar treatment" to the station Log tab), and Plain, Operator and Engineer are a set of toggles in place of Show more
/// and Show less.
/// </summary>
public class Dialog_LinkBudget : Window
{
    private const float ToggleWidth = 96f;
    private const float ButtonHeight = 32f;

    private readonly string title;
    private readonly Func<LinkEvaluation?> link;
    private DisplayMode depth;
    private Vector2 scroll;
    private float viewHeight = 300f;

    public Dialog_LinkBudget(string title, Func<LinkEvaluation?> link)
    {
        this.title = title;
        this.link = link;
        depth = RadioMod.Settings.displayMode;
        doCloseX = true;
        draggable = true;
        forcePause = false;
        absorbInputAroundWindow = false;
        closeOnClickedOutside = false;
        preventCameraMotion = false;
    }

    /// <summary>Wide enough for Engineer's two step charts and two tables side by side; the sheet below the charts scrolls.</summary>
    public override Vector2 InitialSize => new(660f, 480f + PathProfile.Height + BudgetSteps.Height + 20f);

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0f, 0f, inRect.width - 40f, 36f), title);
        Text.Font = GameFont.Small;

        var current = link();
        var top = 40f;
        // The side view of the path (Radio 0.3.0); its station's map is the map the path crosses.
        if (current != null && current.B.Thing.MapHeld is { } map)
        {
            PathProfile.Draw(new Rect(0f, top, inRect.width, PathProfile.Height), LinkPath.For(map, current), current, depth);
            top += PathProfile.Height + 10f;
        }
        // The step chart of the budget (Radio 0.6.0), at Operator and Engineer depth: Plain shows no decibels.
        if (current != null && depth != DisplayMode.Plain)
        {
            BudgetSteps.Draw(new Rect(0f, top, inRect.width, BudgetSteps.Height), current, depth);
            top += BudgetSteps.Height + 10f;
        }

        var body = new Rect(0f, top, inRect.width, inRect.height - top - ButtonHeight - 8f);
        float width = body.width - 16f;
        Widgets.BeginScrollView(body, ref scroll, new Rect(0f, 0f, width, viewHeight));
        try { viewHeight = LinkSheetView.Draw(current, depth, width, 0f) + 4f; }
        finally
        {
            Widgets.EndScrollView();
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        // The depth, one toggle each; the display mode setting picks the one the window opens at.
        float y = inRect.height - ButtonHeight;
        DepthToggle(new Rect(0f, y + 4f, ToggleWidth, ButtonHeight - 8f), DisplayMode.Plain, "PhobosRadio_DisplayModePlain".Translate(),
            "PhobosRadio_DisplayModePlainDesc".Translate());
        DepthToggle(new Rect(ToggleWidth + 4f, y + 4f, ToggleWidth, ButtonHeight - 8f), DisplayMode.Operator, "PhobosRadio_DisplayModeOperator".Translate(),
            "PhobosRadio_DisplayModeOperatorDesc".Translate());
        DepthToggle(new Rect(2f * (ToggleWidth + 4f), y + 4f, ToggleWidth, ButtonHeight - 8f), DisplayMode.Engineer, "PhobosRadio_DisplayModeEngineer".Translate(),
            "PhobosRadio_DisplayModeEngineerDesc".Translate());
        if (Widgets.ButtonText(new Rect(inRect.width - 120f, y, 120f, ButtonHeight), "CloseButton".Translate())) Close();
    }

    private void DepthToggle(Rect rect, DisplayMode mode, string label, string tip)
    {
        if (PhobosRows.Toggle(rect, label, depth == mode, tip)) depth = mode;
    }
}
