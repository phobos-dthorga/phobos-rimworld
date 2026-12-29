using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Interface;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One line of a section in a hull's window: what it says, what its tooltip adds, and a small picture before it.</summary>
public readonly record struct HullWindowLine(string Text, string? Tip = null, Texture2D? Icon = null, Color? IconColour = null, Action? Do = null);

/// <summary>
/// A section of a hull's window given by the mod whose hull it is (Framework 0.970.0; WM5 in docs/development/strategic-submarine-world.md): words, and since
/// Framework 0.981.0 a line that can be clicked for an order of its mod's, so every section looks alike and none decides anything itself.
/// </summary>
public sealed class HullWindowSection
{
    const float IconSize = 20f, IconGap = 6f, LineGap = 3f;

    public string Title = "";
    /// <summary>What the section is, on its heading.</summary>
    public string? Tip;
    /// <summary>What it says while it has no lines.</summary>
    public string Empty = "";
    public List<HullWindowLine> Lines = new();

    /// <summary>Draws it from <paramref name="y"/> down, each line wrapped to the width.</summary>
    public void Draw(ref float y, float x, float width)
    {
        Rect heading = PhobosWidgets.Section(ref y, x, width, Title);
        if (Tip != null) TooltipHandler.TipRegion(heading, Tip);
        if (Lines.Count == 0) y += PhobosWidgets.WrappedLine(x, y, width, Empty) + LineGap;
        foreach (HullWindowLine line in Lines)
        {
            float indent = line.Icon == null ? 0f : IconSize + IconGap;
            float height = Mathf.Max(PhobosWidgets.WrappedLine(x + indent, y, width - indent, line.Text), line.Icon == null ? 0f : IconSize);
            if (line.Icon != null)
            {
                GUI.color = line.IconColour ?? Color.white;
                GUI.DrawTexture(new Rect(x, y, IconSize, IconSize), line.Icon);
                GUI.color = Color.white;
            }
            var row = new Rect(x, y, width, height);
            if (line.Tip != null)
            {
                Widgets.DrawHighlightIfMouseover(row);
                TooltipHandler.TipRegion(row, line.Tip);
            }
            if (line.Do != null && Widgets.ButtonInvisible(row)) line.Do();
            y += height + LineGap;
        }
        y += LineGap;
    }
}

/// <summary>The sections mods add to a hull's window. Each is asked what it says of a hull, a couple of times a second while her window is open and never otherwise.</summary>
public static class HullWindowSections
{
    static readonly List<Func<VehiclePawn, HullWindowSection?>> all = new();

    /// <summary>Adds a section: what it says of a hull, or null where it has nothing to do with her. Call once, at start-up.</summary>
    public static void Add(Func<VehiclePawn, HullWindowSection?> section) => all.Add(section);

    internal static List<HullWindowSection> Of(VehiclePawn hull)
    {
        var said = new List<HullWindowSection>();
        foreach (Func<VehiclePawn, HullWindowSection?> each in all)
            if (each(hull) is { } section) said.Add(section);
        return said;
    }
}
