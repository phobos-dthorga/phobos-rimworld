using System;
using RimWorld;
using UnityEngine;

namespace Phobos.Framework.Kit;

/// <summary>
/// The base of a page on the bottom bar in the D'thorga UI kit (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md), as the game's
/// Work and Schedule pages are: the screen guard, and a size kept on the screen. A page gives the size it would like in
/// <see cref="WantedSize"/> and draws in <see cref="DrawBody"/>.
/// </summary>
public abstract class KitMainTab : MainTabWindow
{
    /// <summary>The name the screen guard logs a fault under; the page's type by default.</summary>
    protected virtual string GuardKey => KitGuard.KeyOf(GetType());

    /// <summary>The size the page would like; the kit keeps it on the screen.</summary>
    protected abstract Vector2 WantedSize { get; }

    public sealed override Vector2 RequestedTabSize => KitWindow.OnScreen(WantedSize);

    public sealed override void DoWindowContents(Rect inRect)
    {
        if (KitGuard.Resting(GuardKey))
        {
            KitGuard.Fallback(inRect);
            return;
        }
        try
        {
            DrawBody(inRect);
        }
        catch (Exception e)
        {
            KitGuard.Report(GuardKey, e);
        }
    }

    /// <summary>Draws the page in <paramref name="inRect"/>.</summary>
    protected abstract void DrawBody(Rect inRect);
}
