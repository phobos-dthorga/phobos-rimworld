using System;

namespace Phobos.Framework.Rules;

/// <summary>What the game keeps at the edges of its screen, in its own pixels.</summary>
/// <param name="Column">How wide the column of alerts and letters down the right edge is.</param>
/// <param name="FootWidth">How far the block with the clock and the date reaches in from the right edge.</param>
/// <param name="FootTop">The y of that block's top.</param>
/// <param name="Bar">How tall the bar along the foot of the screen is.</param>
public readonly record struct ScreenKept(float Column, float FootWidth, float FootTop, float Bar);

/// <summary>
/// Where a window at the side of the screen stands (LC36, Framework 0.843.0), clear of what the game keeps there. Game-free, with tests.
/// </summary>
public static class EdgePanelRule
{
    /// <summary>The most of the screen's width it takes.</summary>
    public const float MostShare = 0.4f;
    /// <summary>The least height it keeps, on a screen with room for no more.</summary>
    public const float LeastHeight = 120f;

    /// <summary>
    /// From the screen's top to above the bar at its foot. On the right it stands left of the alerts' column, and where the clock's block
    /// reaches in under it, it ends above that block. On the left it stands at the edge. With <paramref name="tall"/> (Framework 0.871.0) it stands left of
    /// that block instead, so on the right too it runs down to the bar.
    /// </summary>
    public static (float X, float Y, float Width, float Height) Place(float screenWidth, float screenHeight, float wantedWidth, bool right, ScreenKept kept, bool tall = false)
    {
        float width = Math.Min(wantedWidth, screenWidth * MostShare);
        float beside = tall ? Math.Max(kept.Column, kept.FootWidth) : kept.Column;
        float x = right ? Math.Max(0f, screenWidth - beside - width) : 0f;
        float foot = screenHeight - kept.Bar;
        if (x + width > screenWidth - kept.FootWidth) foot = Math.Min(foot, kept.FootTop);
        return (x, 0f, width, Math.Max(LeastHeight, foot));
    }
}
