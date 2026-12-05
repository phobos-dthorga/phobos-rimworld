using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A scroll view whose height is what was drawn on the last frame (Framework 0.475.0; the census found sixteen copies): a list need not add
/// up its rows' heights before it draws them. One per scrolling area, held in a field (or in a tab's per-thing state):
/// <code>
/// Rect view = scroll.Begin(outRect);
/// float y = 0f;
/// // ... draw rows inside view, moving y on ...
/// scroll.End(y);
/// </code>
/// The scrollbar is the game's own width, and takes room only while there is something to scroll.
/// </summary>
public sealed class KitScroll
{
    /// <summary>Where the view is scrolled to.</summary>
    public Vector2 Position;

    float height;
    float outHeight;

    /// <summary>The height drawn on the last frame.</summary>
    public float Height => height;

    /// <summary>Whether there is more than fits, so the scrollbar shows.</summary>
    public bool Scrolls => height > outHeight;

    /// <summary>Opens the scroll view in <paramref name="outRect"/>; returns the view's rect to draw in, from (0, 0).</summary>
    public Rect Begin(Rect outRect)
    {
        outHeight = outRect.height;
        var view = new Rect(0f, 0f, outRect.width - (Scrolls ? GenUI.ScrollBarWidth : 0f), Mathf.Max(height, outRect.height));
        Widgets.BeginScrollView(outRect, ref Position, view);
        return view;
    }

    /// <summary>Closes the scroll view, keeping <paramref name="drawnHeight"/> for the next frame.</summary>
    public void End(float drawnHeight)
    {
        height = drawnHeight;
        Widgets.EndScrollView();
    }

    /// <summary>Whether a row at <paramref name="y"/> shows at all, so rows out of view are skipped rather than drawn.</summary>
    public bool InView(float y, float rowHeight) => KitRows.InView(y, rowHeight, Position, outHeight);

    /// <summary>Back to the top, for a list whose contents have changed.</summary>
    public void ToTop() => Position = Vector2.zero;
}
