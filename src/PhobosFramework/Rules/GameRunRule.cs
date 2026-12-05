using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// The game-free half of the run harness (the owner's GR1, 6 Dec 2026, <c>docs/development/game-runs.md</c>): reading
/// the run argument, and writing the small JSON file a run leaves for the tools. The harness itself is <c>Phobos.Framework.Runs.GameRuns</c>.
/// </summary>
public static class GameRunRule
{
    /// <summary>
    /// Splits a run argument's value, <c>KIND:FOLDER</c>, at its first colon, so a Windows folder keeps its own ("startup:K:\runs" is
    /// kind "startup" and folder "K:\runs"). False when either part is empty or the kind holds anything but letters, digits and dashes.
    /// </summary>
    public static bool TryParse(string? value, out string kind, out string folder)
    {
        kind = folder = "";
        if (string.IsNullOrEmpty(value)) return false;
        int colon = value!.IndexOf(':');
        if (colon <= 0 || colon == value.Length - 1) return false;
        string named = value.Substring(0, colon);
        foreach (char c in named)
            if (!char.IsLetterOrDigit(c) && c != '-') return false;
        kind = named.ToLowerInvariant();
        folder = value.Substring(colon + 1);
        return true;
    }

    /// <summary>A text as a JSON string, quotes included: backslashes, quotes and control characters escaped.</summary>
    public static string Quote(string? text)
    {
        var quoted = new StringBuilder("\"");
        foreach (char c in text ?? "")
        {
            switch (c)
            {
                case '"': quoted.Append("\\\""); break;
                case '\\': quoted.Append("\\\\"); break;
                case '\n': quoted.Append("\\n"); break;
                case '\r': quoted.Append("\\r"); break;
                case '\t': quoted.Append("\\t"); break;
                default:
                    if (c < ' ') quoted.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else quoted.Append(c);
                    break;
            }
        }
        return quoted.Append('"').ToString();
    }

    /// <summary>A JSON list of texts, on one line.</summary>
    public static string List(IEnumerable<string> texts)
    {
        var list = new StringBuilder("[");
        foreach (string text in texts)
        {
            if (list.Length > 1) list.Append(", ");
            list.Append(Quote(text));
        }
        return list.Append(']').ToString();
    }
}
