using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>How a vehicle's standing switches show on the command bar (the owner's cards of 31 Dec 2026, gb-switches and the settings card).
/// Saved by name in the settings: append only.</summary>
public enum SwitchesShown
{
    /// <summary>One tile, which opens the Dashboard with every switch in it.</summary>
    Dashboard,
    /// <summary>One tile, which opens a list of the switches.</summary>
    List,
    /// <summary>A button each, which the game may draw small.</summary>
    SmallIcons,
    /// <summary>A button each, as they were before Framework 0.1035.0.</summary>
    AsBefore,
}

/// <summary>Where one button of ours goes on the command bar.</summary>
public enum BarPlace
{
    /// <summary>On the bar, untouched.</summary>
    AsBefore,
    /// <summary>On the bar on its own, and the game may draw it small.</summary>
    Small,
    /// <summary>On the bar on its own, because the player pinned it there.</summary>
    Pinned,
    /// <summary>Inside its family's tile.</summary>
    Folded,
}

/// <summary>
/// Where a button goes, and what a preset asks of a switch, game-free (docs/development/screens-and-first-steps/gizmo-crowding.md). The command
/// bar, the Dashboard and the presets all ask here, so the three never disagree.
/// </summary>
public static class BarRule
{
    /// <summary>The start of a switched load's id. The rest is the load's own name.</summary>
    public const string LoadPrefix = "load.";

    /// <summary>The fewest different buttons worth a tile: one alone is shown as itself.</summary>
    public const int FewestFolded = 2;

    public static BarPlace Place(bool switches, SwitchesShown shown, bool folds, bool pinned)
    {
        if (switches)
        {
            if (shown == SwitchesShown.AsBefore) return BarPlace.AsBefore;
            if (shown == SwitchesShown.SmallIcons) return BarPlace.Small;
        }
        else if (!folds) return BarPlace.AsBefore;
        return pinned ? BarPlace.Pinned : BarPlace.Folded;
    }

    /// <summary>The state a preset wants one switch in: true on, false off, null left as it is. "Everything else off" reaches the switched loads
    /// only, never a standing order such as the transponder, and never one the preset keeps.</summary>
    public static bool? Wanted(string id, ICollection<string>? on, ICollection<string>? off, ICollection<string>? keep, bool restOff)
    {
        if (on != null && on.Contains(id)) return true;
        if (off != null && off.Contains(id)) return false;
        if (keep != null && keep.Contains(id)) return null;
        return restOff && id.StartsWith(LoadPrefix, StringComparison.Ordinal) ? false : null;
    }

    /// <summary>How a saved preset keeps one switch: its id, then "=1" on or "=0" off.</summary>
    public static string Write(string id, bool on) => id + (on ? "=1" : "=0");

    /// <summary>Reads what <see cref="Write"/> wrote; false for anything else.</summary>
    public static bool TryRead(string? text, out string id, out bool on)
    {
        id = "";
        on = false;
        if (text == null || text.Length < 3 || text[^2] != '=' || text[^1] is not ('0' or '1')) return false;
        id = text[..^2];
        on = text[^1] == '1';
        return true;
    }
}
