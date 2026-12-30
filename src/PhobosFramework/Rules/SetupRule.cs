using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// The setup wizard's game-free rules (Framework 0.362.0; docs/development/first-load-setup-wizard.md, the owner's cards of 28 Nov 2026):
/// which pages are due, which preset a page's settings match now, and which of its settings no preset sets. Since round two (the owner's
/// cards of 10 Dec 2026), the questions too: which are shown, given the mods loaded and the answers before them; which answer a play style
/// picks; and which pathways are broken.
/// </summary>
public static class SetupRule
{
    /// <summary>The three play styles the wizard asks first (the owner's card of 10 Dec 2026, "one style up front"), as answers name them.</summary>
    public const string Gentle = "gentle";
    public const string Standard = "standard";
    public const string Harsh = "harsh";

    /// <summary>The styles, gentlest first.</summary>
    public static readonly IReadOnlyList<string> Styles = new[] { Gentle, Standard, Harsh };

    /// <summary>A page is due when it was never seen, or was seen at an older version than it has now.</summary>
    public static bool Due(IReadOnlyDictionary<string, int> seen, string page, int version) =>
        !seen.TryGetValue(page, out int at) || at < version;

    /// <summary>The pages due, in the order given.</summary>
    public static List<string> DuePages(IReadOnlyDictionary<string, int> seen, IEnumerable<(string Page, int Version)> pages) =>
        pages.Where(p => Due(seen, p.Page, p.Version)).Select(p => p.Page).ToList();

    /// <summary>
    /// The first preset whose every value the settings hold now, or -1 for none (the player's own mix). A value for a setting that is not
    /// there (<paramref name="current"/> answers null: a tie-in's setting with its mod inactive) is passed over; a preset with no value
    /// that can be read matches nothing. An answer's settings are read the same way.
    /// </summary>
    public static int MatchingPreset(IReadOnlyList<IReadOnlyList<(string Setting, string Value)>> presets, Func<string, string?> current)
    {
        for (int i = 0; i < presets.Count; i++)
        {
            bool any = false;
            bool all = true;
            foreach ((string setting, string value) in presets[i])
            {
                if (current(setting) is not { } now) continue;
                any = true;
                if (!string.Equals(now, value, StringComparison.OrdinalIgnoreCase))
                {
                    all = false;
                    break;
                }
            }
            if (any && all) return i;
        }
        return -1;
    }

    /// <summary>The page's settings that no preset sets: shown at all times, where the preset's own are shown on request.</summary>
    public static List<string> OutsidePresets(IEnumerable<string> settings, IEnumerable<IEnumerable<(string Setting, string Value)>> presets)
    {
        var set = new HashSet<string>(presets.SelectMany(p => p.Select(v => v.Setting)), StringComparer.Ordinal);
        return settings.Where(s => !set.Contains(s)).ToList();
    }

    /// <summary>
    /// Whether the mods loaded let a question be asked: every mod of <paramref name="all"/> active, at least one of <paramref name="any"/>
    /// when it names any, and none of <paramref name="none"/>.
    /// </summary>
    public static bool ModsAllow(IEnumerable<string> all, IEnumerable<string> any, IEnumerable<string> none, Func<string, bool> active)
    {
        if (!all.All(active)) return false;
        bool anyNamed = false;
        bool anyActive = false;
        foreach (string mod in any)
        {
            anyNamed = true;
            if (!active(mod)) continue;
            anyActive = true;
            break;
        }
        return (!anyNamed || anyActive) && !none.Any(active);
    }

    /// <summary>
    /// The questions shown, in the order given (the wizard's pathway): a question is shown when its mods allow it and every earlier answer it
    /// waits on was given. A hidden question has no answer, so whatever waits on it is hidden too. <paramref name="chosen"/> answers a
    /// question's chosen answer, or null for none yet.
    /// </summary>
    public static List<string> Shown(IReadOnlyList<(string Question, bool ModsAllow, IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers)> When)> ordered,
        Func<string, string?> chosen)
    {
        var shown = new List<string>();
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach ((string question, bool modsAllow, IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers)> when) in ordered)
        {
            if (!modsAllow) continue;
            bool led = when.All(w => asked.Contains(w.Question) && chosen(w.Question) is { } answer
                && w.Answers.Contains(answer, StringComparer.OrdinalIgnoreCase));
            if (!led) continue;
            shown.Add(question);
            asked.Add(question);
        }
        return shown;
    }

    /// <summary>
    /// The answer a play style picks: the first tagged with the style; else, for the standard style, the recommended one; else the
    /// recommended one; else the first. Null when there are no answers.
    /// </summary>
    public static string? StyleAnswer(IReadOnlyList<(string Key, IReadOnlyCollection<string> Styles, bool Recommended)> answers, string style)
    {
        if (answers.Count == 0) return null;
        foreach ((string key, IReadOnlyCollection<string> styles, _) in answers)
            if (styles.Contains(style, StringComparer.OrdinalIgnoreCase)) return key;
        foreach ((string key, _, bool recommended) in answers)
            if (recommended) return key;
        return answers[0].Key;
    }

    /// <summary>
    /// What is wrong with the pathways, in the order given: a question that waits on one that is not asked before it (or not at all), or on
    /// an answer that question does not have. Each line names the question.
    /// </summary>
    public static List<string> PathwayErrors(
        IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers, IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers)> When)> ordered)
    {
        var errors = new List<string>();
        var before = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal);
        foreach ((string question, IReadOnlyCollection<string> answers, IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers)> when) in ordered)
        {
            foreach ((string earlier, IReadOnlyCollection<string> wanted) in when)
            {
                if (!before.TryGetValue(earlier, out IReadOnlyCollection<string>? has))
                {
                    errors.Add(question + " waits on " + earlier + ", which is not asked before it");
                    continue;
                }
                foreach (string answer in wanted)
                    if (!has.Contains(answer, StringComparer.OrdinalIgnoreCase))
                        errors.Add(question + " waits on answer " + answer + " of " + earlier + ", which it does not have");
                if (wanted.Count == 0) errors.Add(question + " waits on " + earlier + " but names no answer");
            }
            before[question] = answers;
        }
        return errors;
    }

    /// <summary>
    /// Whether a question on the pathway is put to the player: one they asked for (<paramref name="everything"/>) or have not seen
    /// (<paramref name="due"/>), and, on the short way, only a main one. The rest are answered all the same, by the play style.
    /// </summary>
    public static bool Put(bool everything, bool due, bool shortWay, bool main) => (everything || due) && (!shortWay || main);

    /// <summary>The things not yet seen, in the order given: tie-ins found since the player last finished the wizard.</summary>
    public static List<string> NotSeen(IEnumerable<string> things, IReadOnlyDictionary<string, int> seen) =>
        things.Where(t => !seen.ContainsKey(t)).ToList();
}
