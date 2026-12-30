using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a switch's mark says: on and working, on and waiting (its rule, its power), off, or no state at all (a button).</summary>
public enum SwitchLight
{
    None,
    Off,
    Waiting,
    On,
}

/// <summary>One switch or button of the Dashboard's grid, as it stands.</summary>
public sealed class SwitchTile
{
    public string Label = "";
    public string Tip = "";
    /// <summary>How it stands, in words ("on", "kept off on this vehicle"), so nothing rests on the mark alone. Null for a button.</summary>
    public string? Position;
    public Texture2D? Icon;
    public Color IconColour = Color.white;
    public SwitchLight Light;
    /// <summary>Why it cannot be pressed now, or null.</summary>
    public string? Refused;
    public Action Press = static () => { };
}

/// <summary>
/// The Dashboard's switches with their names, three to a row (the owner's card of 31 Dec 2026: "Pictures with names"): the picture, the name, and a tick, a
/// dash or a cross. Presentation only, and free of Vehicle Framework, so it can be drawn without the game.
/// </summary>
public static class SwitchPanel
{
    public const int Columns = 3;
    public const float RowHeight = 36f, Gap = 4f, HeadHeight = 28f;
    const float IconSize = 28f, MarkSize = 20f, Pad = 4f, ButtonWidth = 110f;

    static readonly Color Back = new(0.13f, 0.14f, 0.15f), Edge = new(0.36f, 0.38f, 0.40f);
    static readonly Dictionary<string, string> Shortened = new();

    /// <summary>Draws a heading, with a button at its right where <paramref name="button"/> is given, then the tiles. Moves <paramref name="y"/> on.</summary>
    public static void Draw(float x, ref float y, float width, string heading, IReadOnlyList<SwitchTile> tiles, string? button = null, string? buttonTip = null, Action? pressed = null)
    {
        if (tiles.Count == 0) return;
        var head = new Rect(x, y, width, HeadHeight - 2f);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(head, heading);
        if (button != null)
        {
            var at = new Rect(head.xMax - ButtonWidth, head.y, ButtonWidth, head.height - 2f);
            TooltipHandler.TipRegion(at, buttonTip);
            if (Widgets.ButtonText(at, button)) pressed?.Invoke();
        }
        y += HeadHeight;
        float cell = (width - Gap * (Columns - 1)) / Columns;
        for (int i = 0; i < tiles.Count; i++)
        {
            int column = i % Columns;
            if (i > 0 && column == 0) y += RowHeight + Gap;
            Tile(new Rect(x + column * (cell + Gap), y, cell, RowHeight), tiles[i]);
        }
        y += RowHeight + Gap;
    }

    static void Tile(Rect rect, SwitchTile tile)
    {
        bool refused = tile.Refused != null;
        Widgets.DrawBoxSolid(rect, Back);
        if (!refused) Widgets.DrawHighlightIfMouseover(rect);
        GUI.color = Edge;
        Widgets.DrawBox(rect);
        var icon = new Rect(rect.x + Pad, rect.center.y - IconSize / 2f, IconSize, IconSize);
        GUI.color = refused ? KitColours.Dim : tile.IconColour;
        if (tile.Icon != null) Widgets.DrawTextureFitted(icon, tile.Icon, 1f);
        float right = rect.xMax - Pad;
        if (tile.Light != SwitchLight.None)
        {
            right -= MarkSize;
            GUI.color = refused ? KitColours.Dim : Color.white;
            GUI.DrawTexture(new Rect(right, rect.center.y - MarkSize / 2f, MarkSize, MarkSize), tile.Light switch
            {
                SwitchLight.On => Widgets.CheckboxOnTex,
                SwitchLight.Waiting => Widgets.CheckboxPartialTex,
                _ => Widgets.CheckboxOffTex,
            });
        }
        var words = new Rect(icon.xMax + Pad, rect.y + 1f, right - icon.xMax - Pad * 2f, rect.height - 2f);
        GUI.color = refused ? KitColours.Dim : Color.white;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(words, Fit(tile.Label, words));
        GUI.color = Color.white;
        TooltipHandler.TipRegion(rect, new TipSignal(() => tile.Label + (tile.Position == null ? "" : ": " + tile.Position) + (tile.Tip.NullOrEmpty() ? "" : "\n\n" + tile.Tip)
            + (refused ? "\n\n" + tile.Refused!.CapitalizeFirst().Colorize(ColorLibrary.RedReadable) : ""), tile.Label.GetHashCode() ^ 0x5B1D));
        if (!Widgets.ButtonInvisible(rect)) return;
        if (refused) Messages.Message(tile.Refused!.CapitalizeFirst(), MessageTypeDefOf.RejectInput, historical: false);
        else tile.Press();
    }

    /// <summary>The name in two lines at most, cut with dots where it is longer; its whole is in the tooltip.</summary>
    static string Fit(string label, Rect room)
    {
        if (Text.CalcHeight(label, room.width) <= room.height) return label;
        string key = (int)room.width + label;
        if (Shortened.TryGetValue(key, out string? text)) return text;
        text = label;
        while (text.Length > 4 && Text.CalcHeight(text + "...", room.width) > room.height) text = text[..^1].TrimEnd();
        return Shortened[key] = text + "...";
    }
}
