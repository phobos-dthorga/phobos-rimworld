using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a letter says, kept as data beside its words (Framework 0.506.0; docs/development/radio-mail-answers.md, MA9): "near=12,40;weak=7;short=MealSurvivalPack", so a reply can
/// read the neighbours, the weakened town or the goods it named. Names and values are plain words and numbers: '=', ';' and ',' are taken out of them. Game-free, with tests.
/// </summary>
public static class MailFactsRule
{
    static string Clean(string text) => new(text.Where(static c => c != '=' && c != ';' && c != ',').ToArray());

    /// <summary>The values kept under a name; none for a name not there.</summary>
    public static IReadOnlyList<string> Get(string data, string name)
    {
        foreach (string part in data.Split(';'))
        {
            int at = part.IndexOf('=');
            if (at > 0 && part.Substring(0, at) == name)
                return part.Substring(at + 1).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        }
        return Array.Empty<string>();
    }

    /// <summary>The data with these values under a name, in place of any it had; with none, the name is taken out.</summary>
    public static string Set(string data, string name, IEnumerable<string> values)
    {
        name = Clean(name);
        string joined = string.Join(",", values.Select(Clean).Where(static each => each.Length > 0));
        var parts = data.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Where(part => !part.StartsWith(name + "=", StringComparison.Ordinal)).ToList();
        if (joined.Length > 0) parts.Add(name + "=" + joined);
        return string.Join(";", parts);
    }

    /// <summary>The whole numbers kept under a name, such as places' numbers; what is not a number is left out.</summary>
    public static List<int> Numbers(string data, string name) =>
        Get(data, name).Select(static each => int.TryParse(each, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) ? (int?)n : null)
            .Where(static n => n != null).Select(static n => n!.Value).ToList();

    /// <summary>The first value under a name as a long number, such as a tick; 0 where there is none (Framework 0.528.0).</summary>
    public static long Long(string data, string name) =>
        Get(data, name).FirstOrDefault() is { } text && long.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long n) ? n : 0L;

    /// <summary>The data with one long number under a name; 0 takes the name out (Framework 0.528.0).</summary>
    public static string SetLong(string data, string name, long value) =>
        Set(data, name, value == 0 ? Array.Empty<string>() : new[] { value.ToString(System.Globalization.CultureInfo.InvariantCulture) });
}
