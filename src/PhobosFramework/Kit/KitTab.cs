using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The base of an inspector tab in the D'thorga UI kit (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md): the screen guard, and a
/// height that never runs up past the top of the screen above the inspect pane. A tab draws in <see cref="DrawTab"/>, inside the game's
/// margin, and gives the height it would like in <see cref="WantedHeight"/>.
/// </summary>
public abstract class KitTab : ITab
{
    /// <summary>The margin round a tab's contents, as the game's own tabs keep.</summary>
    public const float Margin = 10f;
    /// <summary>How much of the screen above the inspect pane a tab leaves clear at the top.</summary>
    public const float TopRoom = 40f;

    /// <summary>The name the screen guard logs a fault under; the tab's type by default.</summary>
    protected virtual string GuardKey => GetType().FullName ?? GetType().Name;

    /// <summary>How wide the tab is.</summary>
    protected abstract float Width { get; }

    /// <summary>How tall the tab would like to be, margins included; the kit keeps it on the screen.</summary>
    protected abstract float WantedHeight { get; }

    protected override void UpdateSize()
    {
        base.UpdateSize();
        size = new Vector2(Width, Mathf.Min(WantedHeight, PaneTopY - TopRoom));
    }

    protected sealed override void FillTab()
    {
        var rect = new Rect(0f, 0f, size.x, size.y).ContractedBy(Margin);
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

    /// <summary>Draws the tab's contents inside the margin.</summary>
    protected abstract void DrawTab(Rect rect);
}

/// <summary>
/// State an inspector tab keeps for each thing it shows (scroll positions, a chosen view, a pending scroll target), by the thing's ID
/// (Framework 0.475.0; first as TabState). The game makes one shared instance of each tab type, so a tab keeps per-thing state here and
/// clears it when it closes.
/// </summary>
public class KitTabState<T> where T : class, new()
{
    readonly Dictionary<int, T> states = new();

    public T Get(int thingId)
    {
        if (!states.TryGetValue(thingId, out T? state))
        {
            state = new T();
            states[thingId] = state;
        }
        return state;
    }

    public bool TryGet(int thingId, out T? state) => states.TryGetValue(thingId, out state);

    public void Remove(int thingId) => states.Remove(thingId);

    public void Clear() => states.Clear();

    public int Count => states.Count;

    public IEnumerable<int> Keys => states.Keys;
}
