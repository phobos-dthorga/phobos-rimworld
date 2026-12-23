using System;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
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
    protected virtual string GuardKey => KitGuard.KeyOf(GetType());

    /// <summary>The title drawn across the top, or null for none (a window that draws its own).</summary>
    protected virtual string? Title => null;

    /// <summary>Room the title leaves at its right for the window's own buttons in that line, beyond the close X.</summary>
    protected virtual float TitleRightReserve => 0f;

    /// <summary>
    /// The name the window's page of the in-game guide knows it by, or null for none (Framework 0.869.0; IG16 in
    /// docs/development/in-game-guide.md). A page of the player guide names the window in a covers line at its foot,
    /// <c>&lt;!-- guide covers: window NAME at ANCHOR --&gt;</c>, and a window with a title that gives the same name draws a small "?" after
    /// its title, which opens the guide at that section. With no page that names it, nothing is drawn. Looked up once, as the window opens.
    /// </summary>
    protected virtual string? GuideName => null;

    /// <summary>How wide the "?" after a title is, with its gap.</summary>
    const float GuideMark = 24f;

    Guide.GuidePlaceOfWindow? guidePlace;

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
            Rect body = inRect;
            if (Title is { } title)
            {
                float reserve = TitleRightReserve + (doCloseX ? KitText.CloseXRoom : 0f);
                guidePlace ??= Guide.ModGuide.PlaceForWindow(GuideName);
                bool guide = guidePlace.Value.Page != null;
                body = KitText.Title(inRect, title, reserve + (guide ? GuideMark : 0f));
                if (guide) GuideButton(inRect, title, reserve);
            }
            DrawBody(body, inRect);
        }
        catch (Exception e)
        {
            KitGuard.Report(GuardKey, e);
        }
    }

    /// <summary>The "?" just after the title's words, or at the end of the title's room where the title fills it.</summary>
    void GuideButton(Rect inRect, string title, float reserve)
    {
        float wide;
        using (new TextBlock(GameFont.Medium)) wide = Text.CalcSize(title).x;
        float x = Mathf.Min(inRect.x + wide + 6f, inRect.xMax - reserve - GuideMark + 4f);
        var mark = new Rect(x, inRect.y + (KitText.TitleHeight - 20f) / 2f, 20f, 20f);
        if (Guide.GuideMark.Button(mark)) Guide.ModGuide.Open(guidePlace!.Value.Page, guidePlace.Value.Section);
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

/// <summary>The side of the screen a <see cref="KitEdgePanel"/> stands at.</summary>
public enum KitEdge { Right, Left }

/// <summary>
/// A panel that takes a side of the screen (LC36 in docs/development/launch-control.md, Framework 0.843.0) and stands clear of what the game
/// keeps there: on the right, left of the alerts and letters and above the clock and date; on either side, above the bar at the screen's foot.
/// It cannot be dragged, and places itself again when the screen, the interface scale or the game's own block changes. Enter does not close
/// it, so a <see cref="KitBoard"/> in it can use the key. Its body is the whole room under its title. Promised from Framework 0.847.0.
/// <para>On the left it stands over the game's own panes at that side (the inspect pane, the stock list); at the top, a long row of colonists'
/// pictures may run in under it.</para>
/// </summary>
public abstract class KitEdgePanel : KitPanel
{
    /// <summary>The column the game draws its alerts and letters in, down the right edge (<c>Alert.DrawAt</c>).</summary>
    public const float AlertColumn = 154f;
    /// <summary>How far the game's block at the foot of that edge reaches in at its widest, on the world map.</summary>
    public const float ClockWidth = WorldGlobalControls.Width;
    /// <summary>The bar of main buttons along the screen's foot.</summary>
    public const float MainBar = 35f;

    /// <summary>A line of the game's block there: the weather, the temperature, a counter, the real-time clock.</summary>
    const float ClockLine = 26f;
    /// <summary>The gap the game leaves between the parts of its block.</summary>
    const float ClockGap = 4f;
    /// <summary>The rows of small buttons over the bar taken as there while the game's own count cannot be read.</summary>
    const int UsualButtonRows = 2;

    static readonly FieldInfo? WorldButtons = AccessTools.Field(typeof(WorldGlobalControls), "rowVisibility");
    static readonly FieldInfo? MapButtons = AccessTools.Field(typeof(GlobalControls), "rowVisibility");

    protected KitEdgePanel()
    {
        draggable = false;
        closeOnAccept = false;
    }

    /// <summary>The side it stands at.</summary>
    protected virtual KitEdge Side => KitEdge.Right;

    /// <summary>How wide it would like to be; it never takes more than <see cref="EdgePanelRule.MostShare"/> of the screen.</summary>
    protected virtual float WantedWidth => 420f;

    /// <summary>Whether it stands left of the clock's block rather than above it, and so runs the whole way down to the bar (Framework 0.871.0): for a window that
    /// needs its height more than the strip beside the alerts. Of no matter on the left, where it does so anyway.</summary>
    protected virtual bool Tall => false;

    /// <summary>False when it has no more business on the screen, and it closes itself: a window for the world map alone, once off it.</summary>
    protected virtual bool StillWanted => true;

    protected sealed override Vector2 WantedSize => Placed().size;

    protected sealed override void SetInitialSizeAndPosition() => windowRect = Placed();

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!StillWanted)
        {
            Close(doCloseSound: false);
            return;
        }
        // The game's block grows and shrinks as its buttons, the date and the view change.
        Rect placed = Placed();
        if (placed != windowRect) windowRect = placed;
    }

    Rect Placed() => Place(new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight), WantedWidth, Side, ClockTop(), Tall);

    /// <summary>Where such a window stands on a screen of a given size, with the top of the game's clock block at <paramref name="clockTop"/>, and
    /// whether it stands beside that block (<see cref="Tall"/>).</summary>
    public static Rect Place(Vector2 screen, float wantedWidth, KitEdge side, float clockTop, bool tall = false)
    {
        (float x, float y, float width, float height) = EdgePanelRule.Place(screen.x, screen.y, wantedWidth, side == KitEdge.Right,
            new ScreenKept(AlertColumn, ClockWidth, clockTop, MainBar), tall);
        return new Rect(x, y, width, height).Rounded();
    }

    /// <summary>
    /// The top of the block with the clock and date, added up as the game does (<c>WorldGlobalControls</c>, <c>GlobalControls</c>): the rows of
    /// small buttons, which mods add to, then the speed buttons, the date, and on a colony's map the weather and temperature.
    /// </summary>
    static float ClockTop()
    {
        float bar = Verse.UI.screenHeight - MainBar;
        if (Current.ProgramState != ProgramState.Playing) return bar;
        bool world = WorldRendererUtility.WorldSelected;
        object? buttons = world ? WorldButtons?.GetValue(Find.WorldInterface.globalControls) : MapButtons?.GetValue(Find.MapUI.globalControls);
        float top = (buttons as WidgetRow)?.FinalY ?? 0f;
        // Not drawn yet, or drawn by another mod in its own way.
        if (top <= 0f || top > bar) top = bar - ClockGap - UsualButtonRows * (TimeControls.TimeButSize.y + ClockGap);
        top -= ClockGap + TimeControls.TimeButSize.y + ClockGap + DateReadout.Height;
        if (!world) top -= 2f * ClockLine;
        if (DebugViewSettings.showTpsCounter) top -= ClockLine;
        if (DebugViewSettings.showFpsCounter) top -= ClockLine;
        if (Prefs.ShowRealtimeClock) top -= ClockLine;
        return top - ClockGap;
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
