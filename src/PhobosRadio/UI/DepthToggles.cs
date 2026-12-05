using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The three reading depths (Plain, Operator, Engineer) as a row of toggles, under the link windows on the map and on the world map
/// (Radio 0.231.0; each window had its own copy). The display mode setting picks the one a window opens at.
/// </summary>
public static class DepthToggles
{
    /// <summary>One toggle's width.</summary>
    public const float Width = 96f;
    /// <summary>The gap between two toggles.</summary>
    public const float Gap = 4f;

    /// <summary>Draws the three toggles from (<paramref name="x"/>, <paramref name="y"/>), each <paramref name="height"/> tall; a click
    /// sets <paramref name="depth"/>.</summary>
    public static void Draw(float x, float y, float height, ref DisplayMode depth)
    {
        One(new Rect(x, y, Width, height), DisplayMode.Plain, "PhobosRadio_DisplayModePlain", ref depth);
        One(new Rect(x + Width + Gap, y, Width, height), DisplayMode.Operator, "PhobosRadio_DisplayModeOperator", ref depth);
        One(new Rect(x + 2f * (Width + Gap), y, Width, height), DisplayMode.Engineer, "PhobosRadio_DisplayModeEngineer", ref depth);
    }

    static void One(Rect rect, DisplayMode mode, string key, ref DisplayMode depth)
    {
        if (KitRows.Toggle(rect, key.Translate(), depth == mode, (key + "Desc").Translate())) depth = mode;
    }
}
