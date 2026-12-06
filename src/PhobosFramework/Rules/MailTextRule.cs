using System.Collections.Generic;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// The words of a letter as they go on paper, and the holes an empty value leaves in them (Framework 0.504.1; docs/development/radio-mail-answers.md, MA2 and MA5). Game-free.
/// </summary>
public static class MailTextRule
{
    const string ColourOpen = "<color=", ColourClose = "</color>";

    /// <summary>
    /// The words without their colour tags, for paper (MA2): the game's text resolver colours time spans, sums and counts for its dark windows, and on cream they are pale. Bold and
    /// every other tag stay. The same text comes back when there is nothing to take out.
    /// </summary>
    public static string OnPaper(string words)
    {
        if (words.IndexOf("color", System.StringComparison.OrdinalIgnoreCase) < 0) return words;
        var kept = new StringBuilder(words.Length);
        int at = 0;
        while (at < words.Length)
        {
            if (Starts(words, at, ColourClose))
            {
                at += ColourClose.Length;
                continue;
            }
            if (Starts(words, at, ColourOpen) && words.IndexOf('>', at) is var end and >= 0)
            {
                at = end + 1;
                continue;
            }
            kept.Append(words[at++]);
        }
        return kept.ToString();
    }

    static bool Starts(string words, int at, string tag) => string.Compare(words, at, tag, 0, tag.Length, System.StringComparison.OrdinalIgnoreCase) == 0;

    /// <summary>
    /// What in a letter's words looks like a value that came empty (MA5): a pair of empty brackets, two spaces together inside a line, or a space before a full stop or comma.
    /// Empty when nothing does. For a Debug line, never for the player: a hole is a fault of ours to chase.
    /// </summary>
    public static List<string> Holes(string words)
    {
        var holes = new List<string>();
        if (words.Contains("()")) holes.Add("()");
        if (DoubledSpace(words)) holes.Add("two spaces");
        if (words.Contains(" .") || words.Contains(" ,")) holes.Add("a space before a stop");
        return holes;
    }

    /// <summary>Two spaces together between words; a line's indent is a choice, not a hole.</summary>
    static bool DoubledSpace(string words)
    {
        for (int i = 1; i + 1 < words.Length; i++)
            if (words[i] == ' ' && words[i + 1] == ' ' && words[i - 1] != ' ' && words[i - 1] != '\n') return true;
        return false;
    }
}
