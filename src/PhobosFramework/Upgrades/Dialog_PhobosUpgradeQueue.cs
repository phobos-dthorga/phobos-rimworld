using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>One thing's upgrade queue in a window that stays open while the game runs (Framework 0.886.0; docs/development/upgrade-queues.md): for a
/// vehicle, whose upgrades are chosen in Vehicle Framework's own tab. Presentation only (<see cref="UpgradeQueueView"/>).</summary>
public class Dialog_PhobosUpgradeQueue : KitPanel
{
    readonly IUpgradeWork work;
    readonly UpgradeQueueView view;
    readonly KitScroll scroll = new();

    public Dialog_PhobosUpgradeQueue(IUpgradeWork work)
    {
        this.work = work;
        view = new UpgradeQueueView(work);
    }

    protected override Vector2 WantedSize => new(520f, 380f);

    protected override string Title => "PhobosUpgradeQueue_WindowTitle".Translate(work.Thing.LabelShortCap.Named("THING")).Resolve();

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (work.Thing.Destroyed)
        {
            Close();
            return;
        }
        UpgradeQueues.ListButton(new Rect(inRect.xMax - 170f, inRect.yMax - 30f, 170f, 30f));
        inRect.height -= 36f;
        Rect at = scroll.Begin(inRect);
        float height = view.Draw(new Rect(0f, 0f, at.width, 0f));
        if (height <= 0f) height = KitText.Empty(at, "PhobosUpgradeQueue_Empty".Translate());
        scroll.End(height);
    }
}
