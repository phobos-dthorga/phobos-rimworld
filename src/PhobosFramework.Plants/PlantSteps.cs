using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A batch's steps in a row (Framework 0.1022.0, FC66), in a plant's window: each step by its name in the order they come, those done with a tick, the one
/// under way with how far it is and filled that far, and below them the one thing the batch waits for. It draws what it is given and decides nothing.
/// </summary>
public static class PlantSteps
{
    const float StepHeight = 24f, Between = 4f;
    static readonly Color Ground = new(0.16f, 0.17f, 0.19f), Edge = new(1f, 1f, 1f, 0.16f);

    /// <param name="at">Where the batch stands, as <see cref="StepRule"/> counts.</param>
    /// <param name="waits">What it waits for, in words, or null.</param>
    /// <param name="making">What the batch makes, where the works makes more than one thing (Framework 0.1067.0), or none.</param>
    /// <param name="byHand">Somebody begins each batch (Framework 0.1069.0).</param>
    public static void Draw(Rect space, IReadOnlyList<PlantStepSpec> steps, double at, string? waits, float labelWidth, string making = "", bool byHand = false)
    {
        var label = new Rect(space.x, space.y, labelWidth, StepHeight);
        string name = making == "" ? "PhobosPlant_Batch".Translate().Resolve() : making.CapitalizeFirst();
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(label, name.Truncate(labelWidth - 4f));
        TooltipHandler.TipRegion(label, (byHand ? "PhobosBatch_Tip" : "PhobosPlant_BatchTip").Translate());
        int under = StepRule.StepOf(at, steps.Count);
        float each = (space.width - labelWidth + Between) / Mathf.Max(1, steps.Count) - Between;
        for (int i = 0; i < steps.Count; i++) Step(new Rect(label.xMax + i * (each + Between), space.y, each, StepHeight), steps[i].label, i + 1 - under, under, (float)StepRule.Share(at));
        string? line = waits ?? (under == 0 ? "PhobosPlant_BatchNone".Translate().Resolve() : null);
        if (line == null) return;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, waits != null ? PhobosWidgets.Caution : KitColours.Quiet))
            Widgets.Label(new Rect(label.xMax, space.y + StepHeight, space.width - labelWidth, space.height - StepHeight), line);
    }

    /// <summary>One step: before the one under way (below 0), that one (0) or still to come.</summary>
    static void Step(Rect rect, string name, int from, int under, float share)
    {
        bool done = under > 0 && from < 0, now = under > 0 && from == 0;
        Widgets.DrawBoxSolid(rect, Ground);
        if (now) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * share, rect.height), PhobosWidgets.Good * new Color(1f, 1f, 1f, 0.35f));
        GUI.color = now ? Color.white : Edge;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        string percent = share.ToStringPercent();
        string words = done ? "\u2713 " + name.CapitalizeFirst() : now ? name.CapitalizeFirst() + " " + percent : name.CapitalizeFirst();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, now ? Color.white : KitColours.Quiet)) Widgets.Label(rect, words.Truncate(rect.width - 6f));
        string key = done ? "PhobosPlant_StepDone" : now ? "PhobosPlant_StepTip" : "PhobosPlant_StepToCome";
        TooltipHandler.TipRegion(rect, key.Translate(name.CapitalizeFirst().Named("STEP"), percent.Named("SHARE")));
    }
}
