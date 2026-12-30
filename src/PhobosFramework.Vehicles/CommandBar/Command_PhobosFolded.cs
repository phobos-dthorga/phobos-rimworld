using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A button of ours on its way to the command bar (Framework 0.1035.0; docs/development/screens-and-first-steps/gizmo-crowding.md). Every button of a
/// family comes in one of these, and the game itself merges them into one tile, as it merges the same button of several vehicles, so nothing of the bar
/// is patched. Alone in its family, or pinned, it draws and acts as the button inside it. Presentation only: a press is always the button's own.
/// </summary>
public sealed class Command_PhobosFolded : Command
{
    public readonly Gizmo Inner;
    public readonly PhobosBarFamilyDef Family;
    public readonly string Id;
    public readonly bool Request;
    public readonly BarPlace Place;

    readonly List<BarEntry> entries = new(1);
    /// <summary>The first button merged into this one. The game may merge the same buttons again in one frame, and this one coming back starts them afresh.</summary>
    Gizmo? firstMerged;

    public Command_PhobosFolded(Gizmo inner, PhobosBarFamilyDef family, string id, bool request, BarPlace place)
    {
        Inner = inner;
        Family = family;
        Id = id;
        Request = request;
        Place = place;
        defaultLabel = family.label;
        icon = family.Icon;
        shrinkable = true;
        Order = place == BarPlace.Folded ? family.order : inner.Order;
        entries.Add(new BarEntry(id, request, inner));
    }

    /// <summary>What the tile holds, a button of several vehicles counted once.</summary>
    public IReadOnlyList<BarEntry> Entries => entries;

    /// <summary>Whether this draws as its family's tile; otherwise it draws as the one button it holds.</summary>
    public bool IsTile => Place == BarPlace.Folded && entries.Count >= BarRule.FewestFolded;

    BarEntry Only => entries[0];

    /// <summary>Never greyed as a whole: the game would then draw another of its group, which holds nothing. Greying is each button's own.</summary>
    public override bool Disabled
    {
        get => false;
        set => Inner.Disabled = value;
    }

    public override bool Visible => IsTile || Only.Lead.Visible;

    /// <summary>Other code may grey a vehicle's buttons after it has them all, through a field this class cannot see being set: hand it on.</summary>
    void PassOnGreying()
    {
        if (!disabled) return;
        Inner.Disable(disabledReason);
        disabled = false;
        disabledReason = null;
    }

    // ---- Merging ----

    public override bool GroupsWith(Gizmo other)
    {
        if (other is not Command_PhobosFolded folded || (folded.Place == BarPlace.Folded) != (Place == BarPlace.Folded)) return false;
        return Place == BarPlace.Folded ? folded.Family == Family : folded.Id == Id && Inner.GroupsWith(folded.Inner);
    }

    public override void MergeWith(Gizmo other)
    {
        if (other is not Command_PhobosFolded folded) return;
        if (other == firstMerged)
        {
            entries.Clear();
            entries.Add(new BarEntry(Id, Request, Inner));
        }
        firstMerged ??= other;
        folded.PassOnGreying();
        foreach (BarEntry entry in entries)
        {
            if (!entry.TakesIn(folded.Id, folded.Inner)) continue;
            entry.Gizmos.Add(folded.Inner);
            return;
        }
        entries.Add(new BarEntry(folded.Id, folded.Request, folded.Inner));
    }

    // ---- Drawing ----

    public override float GetWidth(float maxWidth) => IsTile ? base.GetWidth(maxWidth) : Only.Lead.GetWidth(maxWidth);

    public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
    {
        PassOnGreying();
        if (!IsTile) return Only.Lead.GizmoOnGUI(topLeft, maxWidth, parms);
        parms.lowLight |= AllGreyed;
        return base.GizmoOnGUI(topLeft, maxWidth, parms);
    }

    public override GizmoResult GizmoOnGUIShrunk(Vector2 topLeft, float size, GizmoRenderParms parms)
    {
        PassOnGreying();
        if (IsTile)
        {
            parms.lowLight |= AllGreyed;
            return base.GizmoOnGUIShrunk(topLeft, size, parms);
        }
        if (Only.Lead is not Command command) return new GizmoResult(GizmoState.Clear);
        GizmoResult result = command.GizmoOnGUIShrunk(topLeft, size, parms);
        // The game draws no tick on a small switch, so nobody could tell whether it is on.
        if (command is Command_Toggle toggle)
            GUI.DrawTexture(new Rect(topLeft.x + size - SmallTick, topLeft.y, SmallTick, SmallTick), toggle.isActive() ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
        return result;
    }

    const float SmallTick = 14f;

    bool AllGreyed
    {
        get
        {
            foreach (BarEntry entry in entries)
            {
                if (!entry.Disabled) return false;
            }
            return true;
        }
    }

    static readonly Dictionary<int, string> Corners = new();

    /// <summary>How many can be pressed now, of how many: "3/5", or "5" with none greyed. On the switches' tile, how many are on.</summary>
    public override string? TopRightLabel
    {
        get
        {
            if (!IsTile) return null;
            int usable = 0, on = 0;
            foreach (BarEntry entry in entries)
            {
                if (!entry.Disabled) usable++;
                if (!entry.Request && entry.On) on++;
            }
            if (Family.switches && on == 0) return null;
            int key = Family.switches ? -on : usable * 1000 + entries.Count;
            if (Corners.TryGetValue(key, out string? text)) return text;
            text = Family.switches ? "PhobosBar_CountOn".Translate(on.Named("COUNT")).Resolve() : usable == entries.Count ? entries.Count.ToString() : usable + "/" + entries.Count;
            return Corners[key] = text;
        }
    }

    string? tip;

    /// <summary>What the tile holds, each greyed one with its reason. Put together only while the mouse is on it.</summary>
    public override string Desc
    {
        get
        {
            if (tip != null) return tip;
            var text = new StringBuilder(Family.description);
            text.Append("\n");
            foreach (BarEntry entry in entries)
            {
                text.Append("\n  - ").Append(entry.Label);
                if (entry.Disabled && !entry.Reason.NullOrEmpty()) text.Append((": " + entry.Reason).Colorize(KitColours.Dim));
                else if (entry.Toggle != null) text.Append(": ").Append((entry.On ? "On" : "Off").Translate().Resolve());
            }
            text.Append("\n\n").Append(CommandBar.ClickLine(Family));
            return tip = text.ToString();
        }
    }

    public override void GizmoUpdateOnMouseover()
    {
        if (!IsTile) Only.Lead.GizmoUpdateOnMouseover();
    }

    // ---- Presses ----

    /// <summary>The tile holds the others already, so the game must not press them as well.</summary>
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    public override void ProcessInput(Event ev)
    {
        if (!IsTile)
        {
            Only.Press(ev);
            return;
        }
        base.ProcessInput(ev);
        CommandBar.Open(this);
    }

    public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
    {
        get
        {
            if (IsTile) return CommandBar.TileOptions(this);
            IEnumerable<FloatMenuOption> own = Only.Lead.RightClickFloatMenuOptions;
            return Place == BarPlace.Pinned ? own.Append(CommandBar.PutBackOption(this)) : own;
        }
    }
}
