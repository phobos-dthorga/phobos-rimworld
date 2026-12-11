using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>One piece of a mod's news as the rule reads it: its Def's name, its mod, the version it is about, and how it is shown.</summary>
/// <param name="Name">The news Def's defName: what the player's settings remember it by.</param>
/// <param name="Mod">The mod it belongs to, by package ID.</param>
/// <param name="ModOrder">The mod's place in the load order, so news shows mod by mod in that order.</param>
/// <param name="Version">The version it is about ("0.610.0"), or null.</param>
/// <param name="Revision">Raised by its author to show it again to players who saw it before.</param>
/// <param name="Major">Major news opens by itself at the main menu; the rest waits in the news archive.</param>
public sealed record NewsItem(string Name, string Mod, int ModOrder, string? Version, int Revision, bool Major);

/// <summary>What to do with news at start-up: what to show, and what to count as seen without showing it.</summary>
public sealed record NewsPlan(IReadOnlyList<NewsItem> Show, IReadOnlyList<NewsItem> Quiet);

/// <summary>
/// The news window's game-free rules (Framework 0.610.0; docs/development/mod-news.md): which news opens by itself at the main menu, which
/// is counted as seen without being shown, and the order of the archive. Remembered by defName at the revision seen, as the setup wizard
/// remembers its pages (<see cref="SetupRule.Due"/>).
/// </summary>
public static class NewsRule
{
    /// <summary>
    /// The plan at start-up. A new install of D'thorga Framework shows nothing and counts everything as seen: the setup wizard welcomes a
    /// new player, and old news would only bury it. Otherwise each piece of major news not seen at its revision is shown, except that for a
    /// mod with none of its news seen before (a mod just added), only its newest is shown and the older are counted as seen. Minor news
    /// never opens by itself and is never counted as seen here: it waits in the archive.
    /// </summary>
    public static NewsPlan AtStartup(IReadOnlyDictionary<string, int> seen, IEnumerable<NewsItem> items, bool newInstall)
    {
        List<NewsItem> all = items.ToList();
        if (newInstall) return new NewsPlan(Array.Empty<NewsItem>(), all);
        var show = new List<NewsItem>();
        var quiet = new List<NewsItem>();
        foreach (IGrouping<string, NewsItem> mod in all.Where(i => i.Major).GroupBy(i => i.Mod, StringComparer.OrdinalIgnoreCase))
        {
            List<NewsItem> newestFirst = Newest(mod).ToList();
            bool modKnown = newestFirst.Any(i => seen.ContainsKey(i.Name));
            List<NewsItem> due = newestFirst.Where(i => SetupRule.Due(seen, i.Name, i.Revision)).ToList();
            if (modKnown)
            {
                show.AddRange(due);
                continue;
            }
            show.AddRange(due.Take(1));
            quiet.AddRange(due.Skip(1));
        }
        return new NewsPlan(InOrder(show).ToList(), quiet);
    }

    /// <summary>Every piece of news, for the archive: mod by mod in the load order, each mod's newest first.</summary>
    public static List<NewsItem> Archive(IEnumerable<NewsItem> items) => InOrder(items).ToList();

    static IEnumerable<NewsItem> InOrder(IEnumerable<NewsItem> items) =>
        items.GroupBy(i => i.Mod, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Min(i => i.ModOrder))
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .SelectMany(Newest);

    static IEnumerable<NewsItem> Newest(IEnumerable<NewsItem> items) =>
        items.OrderByDescending(i => i.Version, VersionOrder.Instance).ThenBy(i => i.Name, StringComparer.Ordinal);

    /// <summary>
    /// Compares two versions part by part, numbers as numbers ("0.610.0" after "0.99.0"); a part that is not a number is compared as text,
    /// and a missing version comes before any version.
    /// </summary>
    public static int CompareVersions(string? a, string? b) => VersionOrder.Instance.Compare(a, b);

    sealed class VersionOrder : IComparer<string?>
    {
        public static readonly VersionOrder Instance = new();
        static readonly char[] Separators = { '.', '-', '+', ' ' };

        public int Compare(string? a, string? b)
        {
            if (string.IsNullOrWhiteSpace(a)) return string.IsNullOrWhiteSpace(b) ? 0 : -1;
            if (string.IsNullOrWhiteSpace(b)) return 1;
            string[] left = a!.Trim().TrimStart('v', 'V').Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            string[] right = b!.Trim().TrimStart('v', 'V').Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < Math.Max(left.Length, right.Length); i++)
            {
                if (i >= left.Length) return -1;
                if (i >= right.Length) return 1;
                bool leftNumber = long.TryParse(left[i], out long l);
                bool rightNumber = long.TryParse(right[i], out long r);
                int order = leftNumber && rightNumber ? l.CompareTo(r)
                    : leftNumber ? 1 : rightNumber ? -1 : string.Compare(left[i], right[i], StringComparison.OrdinalIgnoreCase);
                if (order != 0) return order;
            }
            return 0;
        }
    }
}
