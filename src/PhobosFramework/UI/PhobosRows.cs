using UnityEngine;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// The list pieces' first name (Framework 0.393.0). They live in the UI kit as <see cref="Kit.KitRows"/> since Framework 0.475.0; this name
/// forwards to it and stays until the next version that raises the first number.
/// </summary>
[System.Obsolete("Use Phobos.Framework.Kit.KitRows, the D'thorga UI kit's name since Framework 0.475.0; this one goes at the next first-number version.")]
public static class PhobosRows
{
    public const float SectionHeight = Kit.KitRows.SectionHeight;
    public const float IconSize = Kit.KitRows.IconSize;
    public const float EdgeWidth = Kit.KitRows.EdgeWidth;
    public const float PillHeight = Kit.KitRows.PillHeight;

    public static float SectionBar(float y, float width, Texture2D? icon, string label, string? count = null, float rightReserve = 0f) =>
        Kit.KitRows.SectionBar(y, width, icon, label, count, rightReserve);

    public static float Pill(float x, float y, string text, Color colour) => Kit.KitRows.Pill(x, y, text, colour);

    public static void Pill(Rect rect, string text, Color colour) => Kit.KitRows.Pill(rect, text, colour);

    public static float Tag(float x, float y, string text) => Kit.KitRows.Tag(x, y, text);

    public static void Edge(Rect row, Color colour) => Kit.KitRows.Edge(row, colour);

    public static void SegmentMeter(Rect rect, int lit, int segments, int warnFrom, Color on, Color warn, Color off) =>
        Kit.KitRows.SegmentMeter(rect, lit, segments, warnFrom, on, warn, off);

    public static void ThinBar(Rect rect, float share, Color colour) => Kit.KitRows.ThinBar(rect, share, colour);

    public static bool Toggle(Rect rect, string label, bool lit, string? tip = null) => Kit.KitRows.Toggle(rect, label, lit, tip);

    public static bool Switch(Rect rect, string label, bool on, string? tip = null) => Kit.KitRows.Switch(rect, label, on, tip);

    public static void Tile(Rect rect, string label, string value, Color valueColour, string? tip = null) => Kit.KitRows.Tile(rect, label, value, valueColour, tip);

    public static void Plaque(Rect rect, Texture2D? icon, string label, Color frame, Color fill, Color ink) => Kit.KitRows.Plaque(rect, icon, label, frame, fill, ink);
}
