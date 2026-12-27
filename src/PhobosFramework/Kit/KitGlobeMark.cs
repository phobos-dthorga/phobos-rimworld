using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>When a mark's label shows (GAT1, docs/development/frameworks-to-gather-2026-12-06.md).</summary>
public enum KitLabelShow
{
    /// <summary>Never; the hover card still shows.</summary>
    Never,
    /// <summary>Only while the mouse is over the mark.</summary>
    OnHover,
    /// <summary>While the mark's home (<see cref="KitGlobeMark.Home"/>) is selected, and on hover.</summary>
    ForSelectedHome,
    /// <summary>Always, up to the kit's limit a frame (<see cref="KitGlobe.AlwaysLabelLimit"/>), the lowest <see cref="KitGlobeMark.Order"/> first; the rest on hover.</summary>
    Always,
}

/// <summary>How a mark is drawn.</summary>
public enum KitMarkShape
{
    /// <summary>A blip or icon of a fixed size on the screen, for a place known well.</summary>
    Blip,
    /// <summary>A soft patch about <see cref="KitGlobeMark.Tiles"/> tiles wide on the globe, for a place known only roughly.</summary>
    Patch,
    /// <summary>Nothing drawn: only the label, hover card and click, beside something the game draws itself (its own icon for a real object).</summary>
    Beside,
}

/// <summary>
/// What a mark shows once it is selected through the kit's one selected-mark object (GAT2): its inspect text and its buttons. The game's
/// own info pane draws both, so a mark with no world object of its own behaves as one that has.
/// </summary>
public interface IKitGlobeSelection
{
    /// <summary>The inspect text, asked only while the mark is selected.</summary>
    string Inspect();

    /// <summary>The buttons, asked only while the mark is selected.</summary>
    IEnumerable<Gizmo> Gizmos();
}

/// <summary>
/// One mark on the globe for one frame (GAT1): where it is, how it looks, its label and hover card, and what a click on it does. Made by
/// whatever draws it and handed to <see cref="KitGlobe.Mark"/> during a world component's update, each frame the planet is shown.
/// </summary>
public sealed class KitGlobeMark
{
    /// <summary>Who the mark stands for, the same object each frame: it keeps a selected mark following its thing as it moves.</summary>
    public object Key;

    /// <summary>Its point on the globe's surface.</summary>
    public Vector3 At;

    /// <summary>The tile under it; a mark with no valid tile can be jumped to, but not selected.</summary>
    public PlanetTile Tile;

    public KitMarkShape Shape = KitMarkShape.Blip;

    /// <summary>The blip's picture, drawn in <see cref="Colour"/> where it is white; none draws a soft dot.</summary>
    public Texture2D? Icon;

    /// <summary>The mark of its kind (Framework 0.873.0, LC76), drawn in <see cref="Colour"/> in place of a picture or dot; give it a <see cref="Size"/> of
    /// <see cref="KitFaces.Size"/>, or its letter may not be read.</summary>
    public KindMarkFace? Face;

    public Color Colour = Color.white;

    /// <summary>A blip's size on the screen, in pixels.</summary>
    public float Size = 16f;

    /// <summary>A patch's width, in tiles.</summary>
    public float Tiles = 1f;

    /// <summary>The label, short.</summary>
    public string? Label;

    public KitLabelShow LabelShow = KitLabelShow.OnHover;

    /// <summary>Which labels shown always come first when there are more than the limit (lowest first: the nearest, say).</summary>
    public float Order;

    /// <summary>The home whose selection shows this mark's label (<see cref="KitLabelShow.ForSelectedHome"/>).</summary>
    public WorldObject? Home;

    /// <summary>The hover card's text, built only while the mouse is over the mark.</summary>
    public Func<string>? Hover;

    /// <summary>
    /// A real thing or world object the mark stands for (RMV14 in docs/development/radar-on-the-move.md): a click selects that itself, so its
    /// own buttons work. Left invalid, a click selects the kit's selected-mark object.
    /// </summary>
    public GlobalTargetInfo Real = GlobalTargetInfo.Invalid;

    /// <summary>What the selected-mark object shows for it: inspect text and buttons.</summary>
    public IKitGlobeSelection? Selection;

    /// <summary>Only to be read (Framework 0.922.0): a click on it goes to what lies under it, so words beside a line never take a click meant for a
    /// place while one is being picked.</summary>
    public bool ReadOnly;

    public KitGlobeMark(object key, Vector3 at, PlanetTile tile)
    {
        Key = key;
        At = at;
        Tile = tile;
    }
}
