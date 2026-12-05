using System;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The base of a world-map tab in the D'thorga UI kit (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md): the world map's own
/// <see cref="KitTab"/>, with the same screen guard, margin and height kept on the screen. A tab draws in <see cref="DrawTab"/> and gives
/// the height it would like in <see cref="WantedHeight"/>. A map tab and a world tab that show the same thing share a static draw method
/// with no guard of its own: each base guards its side.
/// </summary>
public abstract class KitWorldTab : WITab
{
    /// <summary>The name the screen guard logs a fault under; the tab's type by default.</summary>
    protected virtual string GuardKey => KitGuard.KeyOf(GetType());

    /// <summary>How wide the tab is.</summary>
    protected abstract float Width { get; }

    /// <summary>How tall the tab would like to be, margins included; the kit keeps it on the screen.</summary>
    protected abstract float WantedHeight { get; }

    protected override void UpdateSize()
    {
        base.UpdateSize();
        size = new Vector2(Width, Mathf.Min(WantedHeight, PaneTopY - KitTab.TopRoom));
    }

    protected sealed override void FillTab()
    {
        var rect = new Rect(0f, 0f, size.x, size.y).ContractedBy(KitTab.Margin);
        if (KitGuard.Resting(GuardKey))
        {
            KitGuard.Fallback(rect);
            return;
        }
        try
        {
            DrawTab(rect);
        }
        catch (Exception e)
        {
            KitGuard.Report(GuardKey, e);
        }
    }

    /// <summary>Draws the tab in <paramref name="rect"/>, inside the margin.</summary>
    protected abstract void DrawTab(Rect rect);
}
