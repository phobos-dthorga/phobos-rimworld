using System;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The base of every window in the D'thorga UI kit (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md). It gives a window, written
/// once: the screen guard (<see cref="KitGuard"/>), an optional title line clear of the close X, a size that never runs off the screen, and
/// <see cref="Open{T}"/>, which replaces any window of the same type. A window derives from one of its two kinds, never from this directly:
/// <list type="bullet">
/// <item><see cref="KitPanel"/>, kept open while playing: it neither pauses nor blocks the map, and a click on the map leaves it open, as the
/// game's inspect panes do.</item>
/// <item><see cref="KitDialog"/>, which asks something: it pauses the game, blocks what is behind it, and a click outside closes it, as the
/// game's own dialogs do.</item>
/// </list>
/// (The owner's card of 6 Dec 2026: "panels stay, dialogs close".) A window draws its body in <see cref="DrawBody"/>.
/// </summary>
public abstract class KitWindow : Window
{
    /// <summary>How close to the screen's sides a window may come.</summary>
    public const float ScreenSideRoom = 20f;
    /// <summary>How close to the screen's top and foot a window may come (the game's bottom bar included).</summary>
    public const float ScreenFootRoom = 60f;

    private protected KitWindow()
    {
        doCloseX = true;
    }

    /// <summary>The name the screen guard logs a fault under; the window's type by default.</summary>
    protected virtual string GuardKey => GetType().FullName ?? GetType().Name;

    /// <summary>The title drawn across the top, or null for none (a window that draws its own).</summary>
    protected virtual string? Title => null;

    /// <summary>Room the title leaves at its right for the window's own buttons in that line, beyond the close X.</summary>
    protected virtual float TitleRightReserve => 0f;

    /// <summary>The size the window would like; the kit keeps it on the screen.</summary>
    protected abstract Vector2 WantedSize { get; }

    public sealed override Vector2 InitialSize => OnScreen(WantedSize);

    /// <summary>A size no larger than the screen allows, leaving room at its sides and foot.</summary>
    public static Vector2 OnScreen(Vector2 wanted) =>
        new(Mathf.Min(wanted.x, Verse.UI.screenWidth - ScreenSideRoom), Mathf.Min(wanted.y, Verse.UI.screenHeight - ScreenFootRoom));

    public sealed override void DoWindowContents(Rect inRect)
    {
        if (KitGuard.Resting(GuardKey))
        {
            KitGuard.Fallback(inRect);
            return;
        }
        try
        {
            Rect body = Title is { } title ? KitText.Title(inRect, title, TitleRightReserve + (doCloseX ? KitText.CloseXRoom : 0f)) : inRect;
            DrawBody(body, inRect);
        }
        catch (Exception e)
        {
            KitGuard.Report(GuardKey, e);
        }
    }

    /// <summary>Draws the window under its title. <paramref name="whole"/> is the whole window, title line included, for a window that
    /// puts its own buttons in that line.</summary>
    protected abstract void DrawBody(Rect body, Rect whole);

    /// <summary>Opens <paramref name="window"/>, closing any open window of the same type first, so there is only ever one.</summary>
    public static T Open<T>(T window) where T : Window
    {
        Find.WindowStack.TryRemove(window.GetType(), doCloseSound: false);
        Find.WindowStack.Add(window);
        return window;
    }
}

/// <summary>
/// A window kept open while playing (Framework 0.475.0): it does not pause, leaves the map usable, can be dragged, and stays open when the map
/// is clicked. Its close X closes it.
/// </summary>
public abstract class KitPanel : KitWindow
{
    protected KitPanel()
    {
        draggable = true;
        forcePause = false;
        absorbInputAroundWindow = false;
        closeOnClickedOutside = false;
        preventCameraMotion = false;
    }
}

/// <summary>
/// A window that asks something (Framework 0.475.0): it pauses the game, blocks what is behind it, and a click outside it closes it, as the
/// game's own dialogs do.
/// </summary>
public abstract class KitDialog : KitWindow
{
    protected KitDialog()
    {
        forcePause = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
    }
}
