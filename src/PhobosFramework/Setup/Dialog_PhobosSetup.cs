using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// The setup wizard's window on the main menu (Framework 0.362.0; round two, the owner's cards of 10 Dec 2026;
/// docs/development/first-load-setup-wizard.md): the steps and what each shows are <see cref="SetupView"/>'s, which a new colony's page
/// draws too (0.682.0); this window adds its footer (skip, back, next, finish). Presentation only: every change goes through
/// <see cref="SetupSession"/>.
/// </summary>
public class Dialog_PhobosSetup : KitDialog
{
    const float FooterHeight = 38f;
    const float FooterButtonWidth = 150f;

    readonly SetupView view;

    protected override Vector2 WantedSize => new(1040f, 740f);

    public Dialog_PhobosSetup(SetupSession session)
    {
        view = new SetupView(session);
        // The kit's one exception for this dialog (docs/development/ui-kit-2026-12-06.md): the wizard is finished, never clicked away.
        doCloseX = false;
        closeOnAccept = false;
        closeOnCancel = false;
        closeOnClickedOutside = false;
    }

    /// <summary>The steps' keys as they stand, for the picture run (<see cref="SetupPictures"/>).</summary>
    internal List<string> StepKeys() => view.Steps().Select(s => s.Key).ToList();

    /// <summary>Shows the step at <paramref name="index"/>, as a click on the step list does: the picture run's way through.</summary>
    internal void ShowStep(int index) => view.GoTo(index);

    /// <summary>The session behind the window, so the picture run can put the settings back.</summary>
    internal SetupSession Session => view.Session;

    protected override void DrawBody(Rect titled, Rect inRect)
    {
        view.Draw(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - FooterHeight - 8f));
        DrawFooter(new Rect(inRect.x, inRect.yMax - FooterHeight, inRect.width, FooterHeight));
    }

    // Keyboard over mouse: Enter goes on, Escape goes back.
    public override void OnAcceptKeyPressed()
    {
        if (view.OnLast) FinishAndClose();
        else view.Next();
    }

    public override void OnCancelKeyPressed()
    {
        if (!view.OnFirst) view.Back();
    }

    void DrawFooter(Rect rect)
    {
        (int at, int count) = view.Place();
        var skip = new Rect(rect.x, rect.y, FooterButtonWidth, rect.height);
        if (KitButtons.Act(skip, "PhobosFramework_SetupSkip".Translate(), null, "PhobosFramework_SetupSkipDesc".Translate()))
        {
            view.Session.Skip();
            Close();
        }
        var next = new Rect(rect.xMax - FooterButtonWidth, rect.y, FooterButtonWidth, rect.height);
        bool last = at >= count - 1;
        if (KitButtons.Act(next, (last ? "PhobosFramework_SetupFinish" : "PhobosFramework_SetupNext").Translate(), null))
        {
            if (last) FinishAndClose();
            else view.Next();
        }
        var back = new Rect(next.x - FooterButtonWidth - 10f, rect.y, FooterButtonWidth, rect.height);
        if (at > 0 && KitButtons.Act(back, "PhobosFramework_SetupBack".Translate(), null)) view.Back();
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet))
            Widgets.Label(new Rect(skip.xMax, rect.y, back.x - skip.xMax, rect.height),
                "PhobosFramework_SetupStepOf".Translate((at + 1).Named("STEP"), count.Named("COUNT")));
    }

    /// <summary>However it closes, the mods' news waiting at start-up shows now (Framework 0.610.0): the wizard comes first.</summary>
    public override void PostClose()
    {
        base.PostClose();
        News.ModNews.ShowWaiting();
    }

    void FinishAndClose()
    {
        Close();
        view.Session.Finish();
    }
}
