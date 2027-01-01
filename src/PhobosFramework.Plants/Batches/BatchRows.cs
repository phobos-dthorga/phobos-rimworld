using System;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>The three rows of a works whose batches are begun by hand, in its window (Framework 0.1069.0): how much to keep, who may begin one, and one batch now.</summary>
public static class BatchRows
{
    const float RowHeight = 26f, Step = RowHeight + 4f, ButtonWidth = PlantControls.OptionWidth, NowWidth = 2 * ButtonWidth + 4f;
    public const float Height = 3 * Step;

    public static void Draw(Rect space, CompPhobosBatches batches)
    {
        string good = batches.Props.product?.label ?? "";
        Row(space, 0, "PhobosBatch_KeepAtLeast".Translate(), "PhobosBatch_KeepAtLeastTip".Translate(good.Named("GOOD")), CompPhobosBatches.KeepSteps, batches.KeepAtLeast, value => batches.KeepAtLeast = value, null);
        Row(space, 1, "PhobosBatch_LeastSkill".Translate(), "PhobosBatch_LeastSkillTip".Translate(), CompPhobosBatches.SkillSteps, batches.LeastSkill, value => batches.LeastSkill = value,
            value => "PhobosBatch_LeastSkillGives".Translate(value.Named("SKILL"), batches.GivesAt(value).Named("COUNT"), batches.Whole.Named("WHOLE"), good.Named("GOOD")));
        DrawNow(new Rect(space.x, space.y + 2 * Step, space.width, RowHeight), batches, good);
    }

    static void Row(Rect space, int row, string label, string tip, int[] steps, int chosen, Action<int> choose, Func<int, string>? tips)
    {
        var at = new Rect(space.x, space.y + row * Step, space.width, RowHeight);
        Label(at, label, tip);
        float x = at.x + PlantControls.LabelWidth;
        foreach (int step in steps)
        {
            if (KitRows.Toggle(new Rect(x, at.y, ButtonWidth, RowHeight), step.ToString(), step == chosen, tips?.Invoke(step) ?? tip)) choose(step);
            x += ButtonWidth + 4f;
        }
    }

    static void Label(Rect row, string label, string tip)
    {
        var rect = new Rect(row.x, row.y, PlantControls.LabelWidth, row.height);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(rect, label.Truncate(rect.width));
        TooltipHandler.TipRegion(rect, tip);
    }

    /// <summary>One batch now, and beside it who would begin it and what they would get.</summary>
    static void DrawNow(Rect row, CompPhobosBatches batches, string good)
    {
        Label(row, "PhobosBatch_Order".Translate(), "PhobosBatch_NowTip".Translate());
        var button = new Rect(row.x + PlantControls.LabelWidth, row.y, NowWidth, row.height);
        Pawn? best = batches.Best();
        string? why = batches.OneNow ? null : batches.WhyNot() ?? (best == null ? "PhobosBatch_NobodySkilled".Translate(batches.LeastSkill.Named("SKILL")).Resolve() : null);
        if (why != null) KitRows.Unusable(button, "PhobosBatch_Now".Translate(), why);
        else if (KitRows.Switch(button, "PhobosBatch_Now".Translate(), batches.OneNow, "PhobosBatch_NowTip".Translate())) batches.OneNow = !batches.OneNow;
        string words = why ?? (best == null ? "PhobosBatch_NobodySkilled".Translate(batches.LeastSkill.Named("SKILL")).Resolve()
            : "PhobosBatch_Who".Translate(best.LabelShort.Named("PAWN"), CompPhobosBatches.SkillOf(best).Named("SKILL"), batches.GivesAt(CompPhobosBatches.SkillOf(best)).Named("COUNT"),
                batches.Whole.Named("WHOLE"), good.Named("GOOD")).Resolve());
        var text = new Rect(button.xMax + 8f, row.y, row.xMax - button.xMax - 8f, row.height);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, why != null ? KitColours.Quiet : Color.white)) Widgets.Label(text, words.Truncate(text.width));
        TooltipHandler.TipRegion(text, words);
    }
}
