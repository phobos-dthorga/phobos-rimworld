using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The list a tile opens: each button with its picture, a tick where it is a switch, and its reason where it is greyed. A button with choices of its own
/// (an attack run's) has them behind the three dots. A button that draws something on the map while the mouse is on it does so from here too.
/// </summary>
public sealed class BarMenu : FloatMenu
{
    const float TickSize = 24f, DotsWidth = 30f;

    static Gizmo? hovered;

    BarMenu(List<FloatMenuOption> options, string title) : base(options, title) { }

    /// <summary>Opens the list of what <paramref name="tile"/> holds.</summary>
    public static void Open(PhobosBarFamilyDef family, IEnumerable<BarEntry> entries)
    {
        hovered = null;
        var options = entries.Select(entry => Option(family, entry)).ToList();
        if (options.Count > 0) Find.WindowStack.Add(new BarMenu(options, family.LabelCap));
    }

    static FloatMenuOption Option(PhobosBarFamilyDef family, BarEntry entry)
    {
        Gizmo lead = entry.Lead;
        var command = lead as Command;
        string label = entry.Label;
        if (lead.Disabled && !lead.disabledReason.NullOrEmpty()) label = "PhobosFlight_OptionRefused".Translate(label.Named("OPTION"), lead.disabledReason.Named("WHY")).Resolve();
        bool dots = command != null && lead.RightClickFloatMenuOptions.Any();
        Command_Toggle? toggle = entry.Toggle;
        var option = new FloatMenuOption(label, lead.Disabled ? null : () => entry.Press(Event.current), command?.icon as Texture2D ?? family.Icon, command?.IconDrawColor ?? Color.white,
            mouseoverGuiAction: _ => hovered = lead,
            extraPartWidth: dots ? DotsWidth : toggle != null ? TickSize + 4f : 0f,
            extraPartOnGUI: dots ? rect => Dots(rect, lead) : toggle != null ? rect => Tick(rect, toggle) : null, extraPartRightJustified: true);
        if (command != null && !command.Desc.NullOrEmpty()) option.tooltip = new TipSignal(() => command.Desc + command.DescPostfix, option.GetHashCode());
        return option;
    }

    static bool Tick(Rect rect, Command_Toggle toggle)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.center.y - TickSize / 2f, TickSize, TickSize), toggle.isActive() ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
        return false;
    }

    static bool Dots(Rect rect, Gizmo lead)
    {
        var button = new Rect(rect.x, rect.y + 2f, DotsWidth - 2f, rect.height - 4f);
        TooltipHandler.TipRegionByKey(button, "PhobosBar_ItsChoices");
        if (!Widgets.ButtonText(button, "...")) return false;
        Find.WindowStack.Add(new FloatMenu(lead.RightClickFloatMenuOptions.ToList()));
        return true;
    }

    public override void DoWindowContents(Rect rect)
    {
        if (Event.current.type == EventType.Repaint) hovered = null;
        base.DoWindowContents(rect);
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        hovered?.GizmoUpdateOnMouseover();
    }

    public override void PostClose()
    {
        base.PostClose();
        hovered = null;
    }
}
