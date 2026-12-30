using System;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A plant's settings, each a row of buttons (its own class since Framework 0.1029.0, so a drawing can show one).</summary>
public static class PlantControls
{
    /// <summary>The label before a row's buttons, a button at its widest, and the switch at the end of the row it turns itself down by.</summary>
    public const float LabelWidth = 120f, OptionWidth = 92f, EaseWidth = 190f;

    /// <param name="chosen">The option the player chose, which is lit.</param>
    /// <param name="works">The option it works at: edged in amber where it has turned itself down to it.</param>
    /// <param name="needs">The upgrade an option still needs, or null.</param>
    /// <param name="eases">Whether it turns itself down as the batteries run low, or null for a setting that never does.</param>
    public static void DrawRow(Rect row, ControlSpec control, int chosen, int works, Func<ControlOption, string?> needs, Action<int> choose, bool? eases, Action switchEasing)
    {
        var label = new Rect(row.x, row.y, LabelWidth, row.height);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(label, control.label.CapitalizeFirst().Truncate(LabelWidth));
        TooltipHandler.TipRegion(label, control.description);
        float x = label.xMax, width = Mathf.Min(OptionWidth, (row.xMax - x - (eases == null ? 0f : EaseWidth + 8f)) / Mathf.Max(1, control.options.Count) - 4f);
        for (int o = 0; o < control.options.Count; o++, x += width + 4f)
        {
            ControlOption option = control.options[o];
            var button = new Rect(x, row.y, width, row.height);
            if (needs(option) is { } upgrade) KitRows.Unusable(button, option.label.CapitalizeFirst(), "PhobosPlant_OptionNeeds".Translate(upgrade.Named("UPGRADE")).Resolve());
            else if (KitRows.Toggle(button, option.label.CapitalizeFirst(), chosen == o, control.description)) choose(o);
            if (o != works || works == chosen) continue;
            GUI.color = PhobosWidgets.Caution;
            Widgets.DrawBox(button, 2);
            GUI.color = Color.white;
        }
        if (eases is { } on && KitRows.Switch(new Rect(row.xMax - EaseWidth, row.y, EaseWidth, row.height), "PhobosPlant_EaseSwitch".Translate(), on, "PhobosPlant_EaseSwitchTip".Translate())) switchEasing();
    }
}
