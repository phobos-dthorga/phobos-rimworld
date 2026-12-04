using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Phobos.Radio.Physics;

/// <summary>One thing that happened in a town, as the save keeps it: the year, its Def's name, which of the Def's wordings, whom it was about ("" for nobody), and whether the colony was told.</summary>
public readonly record struct TownLineEvent(int Year, string Name, int Wording, string Person, bool Told);

/// <summary>All the save keeps of one town. <see cref="Has"/> is null for a town not drawn yet, and <see cref="Past"/> for one whose past nobody has asked for.</summary>
public sealed record TownLine(int Id, bool Whole, bool Told, IReadOnlyList<string>? Has, IReadOnlyList<string> Heard, IReadOnlyList<TownLineEvent>? Past);

/// <summary>
/// A town as one short line of a save (Radio 0.201.0): about 45 letters for its radios and 115 more for its past, where a list of XML takes some 1,100. The owner asked
/// about compressing it (4 Dec 2026): for all 485 settlements of their world it comes to some 80 KB of a save of 440 MB, so it stays text that can be read. Game-free.
/// <para>As in "1043; told; has VHF HF; heard VHF; past 5463 Founded 2, 5509* StormMast 1 Mara Okafor". A name of ours loses the beginning all of ours share; another's is whole.</para>
/// </summary>
public static class TownLineRule
{
    public const string PartPrefix = "PhobosRadio_Town", EventPrefix = "PhobosRadio_Past";

    public static string Write(TownLine town)
    {
        var text = new StringBuilder(town.Id.ToString(CultureInfo.InvariantCulture));
        if (town.Whole) text.Append("; whole");
        if (town.Told) text.Append("; told");
        if (town.Has != null) text.Append("; has").Append(Names(town.Has));
        if (town.Heard.Count > 0) text.Append("; heard").Append(Names(town.Heard));
        if (town.Past != null)
            text.Append("; past ").Append(string.Join(", ", town.Past.Select(static each =>
                each.Year.ToString(CultureInfo.InvariantCulture) + (each.Told ? "* " : " ") + Short(each.Name, EventPrefix) + " " + each.Wording.ToString(CultureInfo.InvariantCulture)
                + (each.Person.Length > 0 ? " " + Clean(each.Person) : ""))));
        return text.ToString();
    }

    /// <summary>The town a line is of, or null for a line that is of none. What cannot be read of one is left out, and the rest kept.</summary>
    public static TownLine? Read(string? line)
    {
        if (line == null) return null;
        string[] fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (!int.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id < 0) return null;
        bool whole = false, told = false;
        List<string>? has = null;
        var heard = new List<string>();
        List<TownLineEvent>? past = null;
        foreach (string field in fields.Skip(1))
        {
            int space = field.IndexOf(' ');
            string name = space < 0 ? field : field[..space], rest = space < 0 ? "" : field[(space + 1)..];
            switch (name)
            {
                case "whole": whole = true; break;
                case "told": told = true; break;
                case "has": has = Long(rest); break;
                case "heard": heard = Long(rest); break;
                case "past": past = rest.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Event).Where(static each => each != null).Select(static each => each!.Value).ToList(); break;
            }
        }
        return new TownLine(id, whole, told, has, heard, past);
    }

    static TownLineEvent? Event(string text)
    {
        string[] words = text.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 3 || !int.TryParse(words[0].TrimEnd('*'), NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)
            || !int.TryParse(words[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int wording)) return null;
        return new TownLineEvent(year, Full(words[1], EventPrefix), wording, words.Length > 3 ? words[3] : "", words[0].EndsWith('*'));
    }

    static string Names(IReadOnlyList<string> parts) => string.Concat(parts.Select(static part => " " + Short(part, PartPrefix)));

    static List<string> Long(string names) => names.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(static name => Full(name, PartPrefix)).ToList();

    /// <summary>Another's name is marked, so that it is never taken for one of ours.</summary>
    static string Short(string name, string prefix) => name.StartsWith(prefix, StringComparison.Ordinal) ? name[prefix.Length..] : "=" + name;

    static string Full(string name, string prefix) => name.StartsWith('=') ? name[1..] : prefix + name;

    static string Clean(string person) => person.Replace(';', ' ').Replace(',', ' ').Trim();
}
