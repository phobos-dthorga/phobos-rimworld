using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Phobos.Radio.Physics;

/// <summary>One thing that happened in a town, as the save keeps it: the year, its Def's name, which of the Def's wordings, whom it was about ("" for nobody), and whether the colony was told.</summary>
public readonly record struct TownLineEvent(int Year, string Name, int Wording, string Person, bool Told);

/// <summary>A part of a town's radio that is silent: its Def's name, the game days it went and comes back, and whether the colony knows.</summary>
public readonly record struct TownLineDown(string Name, int From, int Until, bool Known);

/// <summary>The voice a town had when it changed hands: how it is now, on which game day that was, whether the colony has met it since, and the name ("" where nobody knew one).</summary>
public readonly record struct TownLineVoice(string How, int Day, bool Met, string Name);

/// <summary>All the save keeps of one town. <see cref="Has"/> is null for a town not drawn yet, and <see cref="Past"/> for one whose past nobody has asked for.</summary>
public sealed record TownLine(int Id, bool Whole, bool Told, IReadOnlyList<string>? Has, IReadOnlyList<string> Heard, IReadOnlyList<TownLineEvent>? Past)
{
    // All since Radio 0.208.0: a line of an earlier version has none of them.
    /// <summary>It was given its radio, and keeps it whatever its faction keeps.</summary>
    public bool Given { get; init; }
    /// <summary>Its set is as strong as its faction's kit makes one, whatever its size.</summary>
    public bool Full { get; init; }
    public IReadOnlyList<TownLineDown> Down { get; init; } = Array.Empty<TownLineDown>();
    /// <summary>Silver put by towards its next radio, as it stood on a game day; the day is -1 for a town that has not begun.</summary>
    public int Saved { get; init; }
    public int SavedOn { get; init; } = -1;
    /// <summary>How much of it came from the colony's trade and gifts.</summary>
    public int Helped { get; init; }
    /// <summary>What the colony's gifts are for; "" for whatever the town chooses.</summary>
    public string Wish { get; init; } = "";
    /// <summary>The number of the faction that held it when last looked at, or -1.</summary>
    public int Owner { get; init; } = -1;
    public TownLineVoice? Voice { get; init; }
    // Both since Radio 0.214.0: what its strip of years shows.
    public IReadOnlyList<TownLineDid> Did { get; init; } = Array.Empty<TownLineDid>();
    public TownLineCurve? Curve { get; init; }
}

/// <summary>
/// A town as one short line of a save (Radio 0.201.0): about 45 letters for its radios and 115 more for its past, where a list of XML takes some 1,100. The owner asked
/// about compressing it (4 Dec 2026): for all 485 settlements of their world it comes to some 80 KB of a save of 440 MB, so it stays text that can be read. Game-free.
/// <para>Since Radio 0.208.0 also what is silent, what is saved, what gifts are for, who held it and the voice it had, as in "down HF 812 830*; saved 340 812 200; wish HF; of 12; voice Careful 812* Mara Okafor".
/// An earlier version leaves out what it does not know.</para>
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
        if (town.Given) text.Append("; given");
        if (town.Full) text.Append("; full");
        if (town.Down.Count > 0)
            text.Append("; down ").Append(string.Join(", ", town.Down.Select(static each => Short(each.Name, PartPrefix) + " " + Number(each.From) + " " + Number(each.Until) + (each.Known ? "*" : ""))));
        if (town.SavedOn >= 0) text.Append("; saved ").Append(Number(town.Saved)).Append(' ').Append(Number(town.SavedOn)).Append(' ').Append(Number(town.Helped));
        if (town.Wish.Length > 0) text.Append("; wish ").Append(Short(town.Wish, PartPrefix));
        if (town.Owner >= 0) text.Append("; of ").Append(Number(town.Owner));
        if (town.Voice is { } voice) text.Append("; voice ").Append(voice.How).Append(' ').Append(Number(voice.Day)).Append(voice.Met ? "* " : " ").Append(Clean(voice.Name));
        if (town.Did.Count > 0) text.Append("; did ").Append(TownYearsRule.Write(town.Did));
        if (town.Curve is { Shares.Count: > 0 } curve) text.Append("; curve ").Append(TownYearsRule.Write(curve));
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
        bool given = false, full = false;
        var down = new List<TownLineDown>();
        int saved = 0, savedOn = -1, helped = 0, owner = -1;
        string wish = "";
        TownLineVoice? voice = null;
        List<TownLineDid>? did = null;
        TownLineCurve? curve = null;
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
                case "given": given = true; break;
                case "full": full = true; break;
                case "down": down = rest.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Silent).Where(static each => each != null).Select(static each => each!.Value).ToList(); break;
                case "saved":
                    if (rest.Split(' ') is { Length: 3 } sum && Number(sum[0], out int silver) && Number(sum[1], out int on) && Number(sum[2], out int ours)) (saved, savedOn, helped) = (silver, on, ours);
                    break;
                case "wish": wish = rest.Length > 0 ? Full(rest, PartPrefix) : ""; break;
                case "of":
                    if (Number(rest, out int held)) owner = held;
                    break;
                case "voice":
                    string[] said = rest.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
                    if (said.Length >= 2 && Number(said[1].TrimEnd('*'), out int day)) voice = new TownLineVoice(said[0], day, said[1].EndsWith('*'), said.Length > 2 ? said[2] : "");
                    break;
                case "did": did = TownYearsRule.Read(rest); break;
                case "curve": curve = TownYearsRule.ReadCurve(rest); break;
                case "past": past = rest.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Event).Where(static each => each != null).Select(static each => each!.Value).ToList(); break;
            }
        }
        return new TownLine(id, whole, told, has, heard, past) { Given = given, Full = full, Down = down, Saved = saved, SavedOn = savedOn, Helped = helped, Wish = wish, Owner = owner, Voice = voice,
            Did = did ?? new List<TownLineDid>(), Curve = curve };
    }

    static TownLineDown? Silent(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: 3 } words && Number(words[1], out int from) && Number(words[2].TrimEnd('*'), out int until)
            ? new TownLineDown(Full(words[0], PartPrefix), from, until, words[2].EndsWith('*')) : null;

    static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    static bool Number(string text, out int number) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);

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

    internal static string ShortPart(string name) => Short(name, PartPrefix);

    internal static string FullPart(string name) => Full(name, PartPrefix);

    internal static string Clean(string person) => person.Replace(';', ' ').Replace(',', ' ').Trim();
}
