using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One view a strip offers: its key (never shown), its label, and an optional tooltip.</summary>
public readonly record struct KitView(string Key, string Label, string? Tip = null);

/// <summary>
/// A strip of views to choose between, with memory (Framework 0.475.0; the owner's card of 6 Dec 2026, "one look, one memory"): an inspector
/// tab remembers the view chosen for each thing, and a window remembers its last view, until the game is closed. Nothing is saved with a
/// colony. The views are drawn as the kit's toggles (<see cref="KitRows.Toggle"/>).
/// </summary>
public static class KitViews
{
    /// <summary>How tall a strip is.</summary>
    public const float Height = 24f;
    /// <summary>The gap between two views of a strip.</summary>
    public const float Gap = 4f;
    /// <summary>The narrowest a view's button is.</summary>
    public const float LeastWidth = 64f;

    static readonly Dictionary<(string strip, int thing), string> chosen = new();

    /// <summary>
    /// The view chosen in strip <paramref name="strip"/> (for an inspector tab, for the thing with ID <paramref name="thingId"/>), or the
    /// first view when none was chosen or the chosen one is no longer offered.
    /// </summary>
    public static string Chosen(string strip, IReadOnlyList<KitView> views, int thingId = -1)
    {
        if (chosen.TryGetValue((strip, thingId), out string? key))
            for (int i = 0; i < views.Count; i++)
                if (views[i].Key == key) return key;
        return views.Count > 0 ? views[0].Key : "";
    }

    /// <summary>Chooses a view from code, as if the player had pressed it.</summary>
    public static void Choose(string strip, string key, int thingId = -1) => chosen[(strip, thingId)] = key;

    /// <summary>
    /// Draws the strip from the left of <paramref name="rect"/>, each view as wide as its label needs. Returns the view chosen now. Returns the
    /// width used in <paramref name="used"/>, so the caller can put its own things after it.
    /// </summary>
    public static string Strip(Rect rect, string strip, IReadOnlyList<KitView> views, out float used, int thingId = -1)
    {
        string current = Chosen(strip, views, thingId);
        float x = rect.x;
        using (new TextBlock(GameFont.Tiny))
        {
            for (int i = 0; i < views.Count; i++)
            {
                KitView view = views[i];
                float width = Mathf.Max(LeastWidth, Text.CalcSize(view.Label).x + 20f);
                if (KitRows.Toggle(new Rect(x, rect.y, width, Mathf.Min(Height, rect.height)), view.Label, view.Key == current, view.Tip))
                {
                    Choose(strip, view.Key, thingId);
                    current = view.Key;
                }
                x += width + Gap;
            }
        }
        used = Mathf.Max(0f, x - rect.x - Gap);
        return current;
    }

    /// <summary>The same, when the caller needs no width back.</summary>
    public static string Strip(Rect rect, string strip, IReadOnlyList<KitView> views, int thingId = -1) => Strip(rect, strip, views, out _, thingId);
}
