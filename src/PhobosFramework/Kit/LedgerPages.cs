using System;
using System.Collections.Generic;
using UnityEngine;

namespace Phobos.Framework.Kit;

/// <summary>A page another part or mod adds to the colony's Ledger: its key, its words, how it draws, and whether it has anything to show.</summary>
public sealed class LedgerPage
{
    public string Key { get; }
    public Func<string> Label { get; }
    public Func<string?> Tip { get; }
    public Action<Rect> Draw { get; }
    public Func<bool> Shown { get; }

    public LedgerPage(string key, Func<string> label, Func<string?> tip, Action<Rect> draw, Func<bool> shown)
    {
        Key = key;
        Label = label;
        Tip = tip;
        Draw = draw;
        Shown = shown;
    }
}

/// <summary>
/// Pages added to the colony's Ledger by other parts and mods (Framework 0.592.0; first the harbourmaster's ledger, working boats WB59). The Ledger
/// is D'thorga Radio Framework's window; a part that should not depend on the radio registers its page here at start-up, and the Ledger lists each
/// page that has something to show. Presentation only: a page reads its own saved records.
/// </summary>
public static class LedgerPages
{
    static readonly List<LedgerPage> pages = new();

    public static IReadOnlyList<LedgerPage> All => pages;

    /// <summary>Adds a page, once per key.</summary>
    public static void Register(LedgerPage page)
    {
        if (pages.Exists(p => p.Key == page.Key)) return;
        pages.Add(page);
    }

    /// <summary>The page with this key that has something to show, or null.</summary>
    public static LedgerPage? Find(string key) => pages.Find(p => p.Key == key && p.Shown());

    /// <summary>Whether any page has something to show: then the Ledger is worth its button.</summary>
    public static bool AnyShown => pages.Exists(p => p.Shown());
}
