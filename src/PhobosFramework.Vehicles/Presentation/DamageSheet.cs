using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The damage sheet (Framework 0.78.0; docs/development/vehicle-presentation-design.md, P7a): a vehicle's own picture, seen from above,
/// with every hurt part's cells tinted by its health, as a car-hire firm's damage diagram. A cell shows the worst part covering it; a part
/// at full health leaves its cells clear. Presentation only: it draws what it is given and says which part the mouse is over.
/// </summary>
public static class DamageSheet
{
    /// <summary>How strongly a hurt cell is tinted over the picture (authored).</summary>
    const float TintAlpha = 0.38f;
    /// <summary>The tint of a part that is only slightly worn (Framework 0.114.0, authored): faint, so an engine a fraction below full does
    /// not paint the whole picture yellow (found by the owner, 16 Nov 2026, on the Harrier).</summary>
    const float SlightTintAlpha = 0.12f;
    /// <summary>The thickness of the line round the part under the mouse.</summary>
    const float OutlineWidth = 2f;
    static readonly HashSet<IntVec2> outlineScratch = new();
    /// <summary>A part at or above this share is whole and left clear.</summary>
    const float WholeShare = 0.999f;
    static readonly Color Background = new(0.09f, 0.09f, 0.1f);

    /// <summary>One part's place on the sheet: its key, label and health share.</summary>
    public readonly struct SheetPart
    {
        public readonly string Key;
        public readonly string Label;
        public readonly float Share;

        public SheetPart(string key, string label, float share)
        {
            Key = key;
            Label = label;
            Share = share;
        }
    }

    /// <summary>Every part of a vehicle as the sheet shows it: key, label and share of its own maximum health.</summary>
    public static List<SheetPart> PartsOf(VehiclePawn vehicle)
    {
        var parts = new List<SheetPart>();
        if (vehicle.statHandler?.components == null) return parts;
        foreach (VehicleComponent part in vehicle.statHandler.components)
        {
            if (AbsentParts.Is(vehicle, part)) continue;    // a spall liner not fitted would paint the cab red (Framework 0.209.0); a turbo likewise (0.320.0)
            parts.Add(new SheetPart(part.props.key, (part.props.label ?? part.props.key).CapitalizeFirst(), part.MaxHealth > 0f ? part.Health / part.MaxHealth : 0f));
        }
        return parts;
    }

    /// <summary>The size of the sheet that follows the mouse (authored: as wide as the Health tab's column).</summary>
    const float PopupSize = 210f;
    const float PopupGap = 16f;
    const string PopupGuardKey = "The damage picture beside the mouse";
    static readonly int PopupId = 0x50684453; // "PhDS": one id, so the game keeps one sheet on screen

    /// <summary>
    /// The sheet as a tooltip beside the mouse (Framework 0.84.0: the fleet board's pictures), on the game's own immediate window, the way
    /// its drawn tooltips are made; kept on screen. Call it each frame the mouse is over the thing it describes.
    /// </summary>
    public static void Popup(VehicleDef def, IReadOnlyList<SheetPart> parts)
    {
        Vector2 mouse = UI.MousePositionOnUIInverted;
        var rect = new Rect(mouse.x + PopupGap, mouse.y + PopupGap, PopupSize, PopupSize);
        if (rect.xMax > UI.screenWidth) rect.x = mouse.x - PopupGap - PopupSize;
        if (rect.yMax > UI.screenHeight) rect.y = mouse.y - PopupGap - PopupSize;
        if (KitGuard.Resting(PopupGuardKey)) return;
        Find.WindowStack.ImmediateWindow(PopupId, rect, WindowLayer.Super, () =>
        {
            try { Draw(new Rect(0f, 0f, PopupSize, PopupSize), def, parts, null); }
            catch (System.Exception e) { KitGuard.Report(PopupGuardKey, e); }
        }, doBackground: false);
    }

    static readonly Dictionary<string, SheetPart> sharesScratch = new();
    static readonly Dictionary<IntVec2, float> worstScratch = new();
    static readonly Dictionary<IntVec2, (string key, int size)> smallestScratch = new();

    /// <summary>
    /// Draws the sheet in <paramref name="rect"/> and returns the key of the part under the mouse (the smallest part covering that cell),
    /// or null. The <paramref name="lit"/> part's cells are outlined, so hovering its row elsewhere shows where it sits.
    /// </summary>
    public static string? Draw(Rect rect, VehicleDef def, IReadOnlyList<SheetPart> parts, string? lit)
    {
        Widgets.DrawBoxSolid(rect, Background);
        Widgets.DrawBox(rect);
        Rect area = rect.ContractedBy(6f);
        VehiclePicture.Draw(area, def, facingNorth: true);

        Rect picture = PictureRect(area, def);
        Vector2 drawSize = ((GraphicData?)def.graphicData)?.drawSize ?? Vector2.one;
        float perCell = picture.width / Mathf.Max(0.01f, drawSize.x);
        CellRect footprint = def.VehicleRect(IntVec3.Zero, Rot4.North);
        float centreX = (footprint.minX + footprint.maxX + 1) / 2f;
        float centreZ = (footprint.minZ + footprint.maxZ + 1) / 2f;

        Rect CellRectOf(IntVec2 cell) => new(
            picture.center.x + (cell.x - centreX) * perCell,
            picture.center.y - (cell.z + 1 - centreZ) * perCell,
            perCell, perCell);

        // The same three maps are filled again each frame, never made again (the performance pass, Framework 0.94.0). A sheet is never
        // drawn from inside another, so one set serves every caller.
        Dictionary<string, SheetPart> shares = sharesScratch;
        shares.Clear();
        foreach (SheetPart part in parts) shares[part.Key] = part;

        // The worst part on each cell, and the smallest part on each cell for the mouse.
        Dictionary<IntVec2, float> worst = worstScratch;
        Dictionary<IntVec2, (string key, int size)> smallest = smallestScratch;
        worst.Clear();
        smallest.Clear();
        foreach (VehicleComponentProperties props in def.components ?? new List<VehicleComponentProperties>())
        {
            if (props.hitbox?.Hitbox is not { Count: > 0 } cells || !shares.TryGetValue(props.key, out SheetPart part)) continue;
            foreach (IntVec2 cell in cells)
            {
                if (!worst.TryGetValue(cell, out float share) || part.Share < share) worst[cell] = part.Share;
                if (!smallest.TryGetValue(cell, out var held) || cells.Count < held.size) smallest[cell] = (props.key, cells.Count);
            }
        }
        foreach (KeyValuePair<IntVec2, float> pair in worst)
        {
            if (pair.Value >= WholeShare) continue;
            Color colour = PhobosWidgets.HealthColour(pair.Value);
            colour.a = pair.Value >= PhobosWidgets.HealthImpairedBelow ? SlightTintAlpha : TintAlpha;
            Widgets.DrawBoxSolid(CellRectOf(pair.Key), colour);
        }

        string? hovered = null;
        if (Mouse.IsOver(area))
        {
            foreach (KeyValuePair<IntVec2, (string key, int size)> pair in smallest)
            {
                if (!Mouse.IsOver(CellRectOf(pair.Key))) continue;
                hovered = pair.Value.key;
                break;
            }
        }
        string? outline = hovered ?? lit;
        if (outline != null)
        {
            foreach (VehicleComponentProperties props in def.components ?? new List<VehicleComponentProperties>())
            {
                if (props.key != outline || props.hitbox?.Hitbox is not { } cells) continue;
                // One line round the whole part, not a box a cell (Framework 0.114.0; owner, 16 Nov 2026: a part of many cells, such as
                // an airframe, drew as a grid of squares): an edge is drawn only where the cell beside it is not the part's.
                HashSet<IntVec2> own = outlineScratch;
                own.Clear();
                foreach (IntVec2 cell in cells) own.Add(cell);
                foreach (IntVec2 cell in cells)
                {
                    Rect box = CellRectOf(cell);
                    if (!own.Contains(new IntVec2(cell.x, cell.z + 1))) Widgets.DrawBoxSolid(new Rect(box.x, box.y, box.width, OutlineWidth), Color.white);
                    if (!own.Contains(new IntVec2(cell.x, cell.z - 1))) Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - OutlineWidth, box.width, OutlineWidth), Color.white);
                    if (!own.Contains(new IntVec2(cell.x - 1, cell.z))) Widgets.DrawBoxSolid(new Rect(box.x, box.y, OutlineWidth, box.height), Color.white);
                    if (!own.Contains(new IntVec2(cell.x + 1, cell.z))) Widgets.DrawBoxSolid(new Rect(box.xMax - OutlineWidth, box.y, OutlineWidth, box.height), Color.white);
                }
            }
        }
        if (hovered != null && shares.TryGetValue(hovered, out SheetPart over))
        {
            bool figures = VehicleSystemsMod.Settings.displayMode != Phobos.Framework.DisplayMode.Plain;
            TooltipHandler.TipRegion(area, over.Label + ": " + (figures ? PhobosWidgets.HealthPercent(over.Share) : HealthWords.Of(over.Share)));
        }
        return hovered;
    }

    /// <summary>Where Vehicle Framework puts the picture in a rect (facing north): fitted to the drawn size and the Def's icon scale,
    /// centred, then moved by the Def's display offset, as its own picture drawing does (VehicleDef.ScaleDrawRatio, VehicleGui.GetBlitData).</summary>
    internal static Rect PictureRect(Rect rect, VehicleDef def)
    {
        Vector2 drawSize = ((GraphicData?)def.graphicData)?.drawSize ?? Vector2.one;
        float width = rect.width * def.uiIconScale, height = rect.height * def.uiIconScale;
        if (width < height) height = width * (drawSize.y / Mathf.Max(0.01f, drawSize.x));
        else width = height * (drawSize.x / Mathf.Max(0.01f, drawSize.y));
        Vector3 offset = VehiclePicture.DisplayOffsetNorth(def);
        return new Rect(rect.x + (rect.width - width) / 2f + offset.x * rect.width, rect.y + (rect.height - height) / 2f + offset.y * rect.height, width, height);
    }
}
