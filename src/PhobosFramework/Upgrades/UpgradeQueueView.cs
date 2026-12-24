using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// A queue drawn in a window (Framework 0.884.0; docs/development/upgrade-queues.md, "The screens"): its heading with the Hold button, then each job with its
/// place, what it waits for, and the arrows and cross the game's own bills have. Presentation only: every button is one call to <see cref="IUpgradeWork"/>.
/// Every window that shows a queue draws it through this, so it reads the same everywhere.
/// </summary>
public sealed class UpgradeQueueView
{
    /// <summary>How long the lines are kept, in seconds: what a job waits for is counted afresh after that.</summary>
    const float KeptSeconds = 0.5f;
    const float Icon = 24f, HoldWidth = 130f, Row = 26f, PlaceWidth = 26f;

    readonly IUpgradeWork work;
    List<UpgradeLine> lines = new();
    float until;

    public UpgradeQueueView(IUpgradeWork work) => this.work = work;

    /// <summary>The lines as last worked out.</summary>
    public List<UpgradeLine> Lines
    {
        get
        {
            if (Time.realtimeSinceStartup < until) return lines;
            lines = work.Lines();
            until = Time.realtimeSinceStartup + KeptSeconds;
            return lines;
        }
    }

    /// <summary>Draws the queue at the top of <paramref name="at"/>; returns the height it took, nothing where there is no job.</summary>
    /// <param name="heading">The heading: the plain word where none is given.</param>
    public float Draw(Rect at, string? heading = null)
    {
        List<UpgradeLine> shown = Lines;
        if (shown.Count == 0) return 0f;
        float y = at.y;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            string title = heading ?? "PhobosUpgradeQueue_Heading".Translate(shown.Count.Named("COUNT")).Resolve();
            Widgets.Label(new Rect(at.x, y, at.width - HoldWidth - 8f, Row), title.Truncate(at.width - HoldWidth - 8f));
        }
        var hold = new Rect(at.xMax - HoldWidth, y, HoldWidth, Row);
        if (KitButtons.Act(hold, (work.Held ? "PhobosUpgradeQueue_Release" : "PhobosUpgradeQueue_Hold").Translate(), null,
                (work.Held ? "PhobosUpgradeQueue_ReleaseTip" : "PhobosUpgradeQueue_HoldTip").Translate()))
        {
            work.SetHeld(!work.Held);
            Pressed();
        }
        y += Row + 2f;
        string? stopped = work.Held ? "PhobosUpgradeQueue_HeldLine".Translate().Resolve() : work.WaitsToStart;
        if (stopped != null) y += Wrapped(at.x, y, at.width, stopped, GameFont.Small, KitColours.Caution) + 2f;
        for (int i = 0; i < shown.Count; i++) y += DrawLine(new Rect(at.x, y, at.width, 0f), shown[i], i, shown.Count);
        return y - at.y + 6f;
    }

    float DrawLine(Rect at, UpgradeLine line, int index, int count)
    {
        float textX = at.x + PlaceWidth, textWidth = at.width - PlaceWidth - Icon * 3f - 12f;
        float says;
        using (new TextBlock(GameFont.Tiny)) says = Text.CalcHeight(line.Says, textWidth);
        float height = 22f + says + 4f;
        var row = new Rect(at.x, at.y, at.width, height);
        if (line.UnderWay) Widgets.DrawHighlightSelected(row);
        else if (index % 2 == 1) Widgets.DrawLightHighlight(row);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Widgets.Label(new Rect(at.x + 4f, at.y, PlaceWidth, 22f), (index + 1).ToString());
            string label = line.UnderWay ? "PhobosUpgradeQueue_UnderWay".Translate(line.Label.Named("UPGRADE")).Resolve() : line.Label;
            var where = new Rect(textX, at.y, textWidth, 22f);
            string cut = label.Truncate(textWidth);
            Widgets.Label(where, cut);
            if (cut != label) TooltipHandler.TipRegion(where, label);
        }
        Wrapped(textX, at.y + 21f, textWidth, line.Says, GameFont.Tiny, line.Waits ? KitColours.Caution : KitColours.Quiet);

        float x = at.xMax - Icon * 3f - 4f;
        if (index > 0 && line.Up && Press(new Rect(x, at.y + 1f, Icon, Icon), TexButton.ReorderUp, "PhobosUpgradeQueue_Earlier")) work.Move(line.Id, -1);
        if (index < count - 1 && line.Down && Press(new Rect(x + Icon, at.y + 1f, Icon, Icon), TexButton.ReorderDown, "PhobosUpgradeQueue_Later")) work.Move(line.Id, 1);
        if (Press(new Rect(x + Icon * 2f, at.y + 1f, Icon, Icon), TexButton.Delete, line.UnderWay ? "PhobosUpgradeQueue_StopTip" : "PhobosUpgradeQueue_OutTip")) work.TakeOut(line.Id);
        return height;
    }

    bool Press(Rect at, Texture2D icon, string tip)
    {
        TooltipHandler.TipRegionByKey(at, tip);
        if (!Widgets.ButtonImage(at, icon)) return false;
        Pressed();
        return true;
    }

    /// <summary>Something was pressed: the click is heard, and the next frame shows the list as it then is.</summary>
    public void Pressed()
    {
        SoundDefOf.Tick_High.PlayOneShotOnCamera();
        until = 0f;
    }

    static float Wrapped(float x, float y, float width, string text, GameFont font, Color colour)
    {
        using (new TextBlock(font, TextAnchor.UpperLeft, colour))
        {
            float height = Text.CalcHeight(text, width);
            Widgets.Label(new Rect(x, y, width, height), text);
            return height;
        }
    }

    /// <summary>The goods still to be brought for these lines, added up, the most first.</summary>
    public static List<(ThingDef what, int count)> Total(IEnumerable<UpgradeLine> lines) =>
        lines.SelectMany(line => line.Needs).GroupBy(need => need.what).Select(group => (what: group.Key, count: group.Sum(need => need.count)))
            .OrderByDescending(need => need.count).ToList();
}
