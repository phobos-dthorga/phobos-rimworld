using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One covers line of a guide page, as the rule reads it: a name or pattern (* for any run of letters), the page, and where it opens.</summary>
/// <param name="Page">The page, by its file's name ("radar").</param>
/// <param name="Order">The page's place in the guide's index, so the earlier page wins a tie.</param>
/// <param name="Pattern">A defName, or a pattern with * ("PhobosRadar_*").</param>
/// <param name="Section">The heading's anchor the page opens at for it; empty for the page's top.</param>
public sealed record GuideCover(string Page, int Order, string Pattern, string Section);

/// <summary>Where the guide opens for a thing: its page and section.</summary>
public sealed record GuidePlace(string Page, string Section);

/// <summary>
/// The in-game guide's game-free rules (Framework 0.718.0; docs/development/in-game-guide.md): which page a thing opens, whether a page
/// has changed since the player last read it, and whether a page answers a search.
/// </summary>
public static class GuideRule
{
    /// <summary>Whether <paramref name="name"/> fits <paramref name="pattern"/>, where * stands for any run of letters, none included.</summary>
    public static bool Matches(string pattern, string name)
    {
        if (pattern.IndexOf('*') < 0) return string.Equals(pattern, name, StringComparison.Ordinal);
        string[] parts = pattern.Split('*');
        if (!name.StartsWith(parts[0], StringComparison.Ordinal)) return false;
        int at = parts[0].Length;
        for (int i = 1; i < parts.Length - 1; i++)
        {
            int found = name.IndexOf(parts[i], at, StringComparison.Ordinal);
            if (found < 0) return false;
            at = found + parts[i].Length;
        }
        string last = parts[parts.Length - 1];
        return name.Length - at >= last.Length && name.EndsWith(last, StringComparison.Ordinal);
    }

    /// <summary>
    /// The place a thing named <paramref name="name"/> opens, or null when no page covers it. A line naming it exactly beats a pattern; among
    /// patterns, the one with the most letters of its own (the narrowest) wins; then the page earlier in the index.
    /// </summary>
    public static GuidePlace? PlaceFor(IEnumerable<GuideCover> covers, string name)
    {
        GuideCover? best = covers
            .Where(c => Matches(c.Pattern, name))
            .OrderByDescending(c => c.Pattern.IndexOf('*') < 0)
            .ThenByDescending(c => c.Pattern.Replace("*", "").Length)
            .ThenBy(c => c.Order)
            .FirstOrDefault();
        return best == null ? null : new GuidePlace(best.Page, best.Section);
    }

    /// <summary>
    /// The page a web address of the guide names, its file's name without .md ("radar"), or null for an address that names no page: how a mod's
    /// setup card, which gives its chapter's address, finds that chapter in the game.
    /// </summary>
    public static string? PageOfAddress(string? address)
    {
        const string ending = ".md";
        if (string.IsNullOrEmpty(address)) return null;
        string path = address!.Split('#', '?')[0];
        string file = path.Substring(path.LastIndexOf('/') + 1);
        return file.Length > ending.Length && file.EndsWith(ending, StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - ending.Length) : null;
    }

    /// <summary>Whether a page read before has changed since: it was read at another revision. A page never read has not "changed".</summary>
    public static bool ChangedSinceRead(string? readAt, string revision) => readAt != null && readAt != revision;

    /// <summary>Whether a page answers a search: every word of it is in the page's words, whatever the case. An empty search answers all.</summary>
    public static bool Answers(string search, string words)
    {
        foreach (string word in search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            if (words.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
        return true;
    }
}
