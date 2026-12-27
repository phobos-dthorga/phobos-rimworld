using UnityEngine;

namespace Phobos.Framework.Kit;

/// <summary>
/// The D'thorga UI kit's one palette (Framework 0.475.0; the owner's card of 6 Dec 2026, "one palette"; docs/development/ui-kit-2026-12-06.md):
/// two greys, three states and one for what is only planned, the same meaning in the same colour on every screen. Kept apart on purpose: real tag colours (triage) and
/// anything drawn as a real instrument (a radio's front panel, a radar scope), which keep their own.
/// </summary>
public static class KitColours
{
    /// <summary>Quiet text: a secondary line, a label beside a figure, a hint.</summary>
    public static readonly Color Quiet = new(0.74f, 0.77f, 0.79f);

    /// <summary>Dimmed or empty: something switched off, out of reach, or a "nothing here" line. The game's own grey.</summary>
    public static readonly Color Dim = new(0.5f, 0.5f, 0.5f);

    /// <summary>Working, in reach, done.</summary>
    public static readonly Color Good = new(0.36f, 0.72f, 0.36f);

    /// <summary>Wants attention: running low, held back, a reason a button is refused.</summary>
    public static readonly Color Caution = new(0.92f, 0.70f, 0.28f);

    /// <summary>Failed, broken, dangerous.</summary>
    public static readonly Color Bad = new(0.85f, 0.32f, 0.28f);

    /// <summary>Not so yet: ordered, on its way, or what would become of a thing if the player did what is pointed at (Framework 0.910.0). Neither
    /// good nor bad, so it is none of the three states' colours.</summary>
    public static readonly Color Planned = new(0.45f, 0.72f, 0.95f);
}
