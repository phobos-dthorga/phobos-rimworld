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

    /// <summary>
    /// Reads a run's request (GR3, 6 Dec 2026), the file <c>request.txt</c> the tools write into the run's folder: one line each, its
    /// fields apart by tabs. <c>save NAME</c> names the save to load (in the run's own data folder), and <c>screen KEY FIELD=VALUE ...</c>
    /// names a screen to open and save as KEY.png. A screen's fields: <c>select</c> (what to select first: a defName, with * for any
    /// letters, a thing's or comp's class, or <c>colonist</c>), <c>tab</c> (an inspect tab's class, opened on what is selected, or on
    /// the first thing that has it), <c>mainTab</c> (a main button's defName) and <c>open</c> (a window's class, made new, or <c>Class:Method</c>, a static method that opens one).
    /// Or (Framework 0.938.0) <c>thing</c>, a defName put down on clear ground for its picture alone, with <c>stage</c>, how many of its stages
    /// stand where it is built in stages; a stage that is no whole number is passed over.
    /// <c>trip KEY select=KIND times=N</c> (Framework 0.732.0, rooms that close RL8) asks for N round trips of every place of a kind
    /// registered with <c>RoomTrips</c> (* for any letters); times is 1 to <see cref="MostTrips"/>, else <see cref="DefaultTrips"/>.
    /// <c>picture KEY folder=FOLDER path=PATH cells=N</c> (Framework 0.1016.0, huge pictures HM78) asks for one test picture: the mod folder that
    /// holds it, its path as a Def gives it, and how many cells wide its building stands; one without a folder and a path is passed over.
    /// <c>measure settle=S hold=S</c> gives the seconds to wait before a reading and those it lasts, 1 to <see cref="MostSeconds"/>. Blank lines,
    /// lines starting with #, unknown lines and unknown fields are passed over, so an older game reads a newer request.
    /// </summary>
    public static RunRequest ReadRequest(IEnumerable<string> lines)
    {
        var request = new RunRequest();
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            string[] parts = line.Split('\t');
            if (parts[0] == "save" && parts.Length > 1) request.Save = parts[1].Trim();
            else if (parts[0] == "screen" && parts.Length > 1 && parts[1].Trim().Length > 0)
            {
                var screen = new RunScreen { Key = parts[1].Trim() };
                for (int i = 2; i < parts.Length; i++)
                {
                    int equals = parts[i].IndexOf('=');
                    if (equals <= 0) continue;
                    string name = parts[i].Substring(0, equals).Trim(), value = parts[i].Substring(equals + 1).Trim();
                    switch (name)
                    {
                        case "select": screen.Select = value; break;
                        case "tab": screen.Tab = value; break;
                        case "mainTab": screen.MainTab = value; break;
                        case "open": screen.Open = value; break;
                        case "thing": screen.Thing = value; break;
                        case "stage":
                            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int stage)) screen.Stage = stage;
                            break;
                    }
                }
                request.Screens.Add(screen);
            }
            else if (parts[0] == "trip" && parts.Length > 1 && parts[1].Trim().Length > 0)
            {
                var trip = new RunTrip { Key = parts[1].Trim() };
                for (int i = 2; i < parts.Length; i++)
                {
                    int equals = parts[i].IndexOf('=');
                    if (equals <= 0) continue;
                    string name = parts[i].Substring(0, equals).Trim(), value = parts[i].Substring(equals + 1).Trim();
                    if (name == "select") trip.Select = value;
                    else if (name == "times" && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int times))
                        trip.Times = times >= 1 && times <= MostTrips ? times : DefaultTrips;
                }
                if (trip.Select.Length > 0) request.Trips.Add(trip);
            }
            else if (parts[0] == "picture" && parts.Length > 1 && parts[1].Trim().Length > 0)
            {
                var picture = new RunPicture { Key = parts[1].Trim() };
                foreach ((string name, string value) in Fields(parts, 2))
                    switch (name)
                    {
                        case "folder": picture.Folder = value; break;
                        case "path": picture.Path = value; break;
                        case "cells": picture.Cells = Within(value, MostCells, picture.Cells); break;
                    }
                if (picture.Folder.Length > 0 && picture.Path.Length > 0) request.Pictures.Add(picture);
            }
            else if (parts[0] == "measure")
            {
                foreach ((string name, string value) in Fields(parts, 1))
                    if (name == "settle") request.SettleSeconds = Within(value, MostSeconds, request.SettleSeconds);
                    else if (name == "hold") request.HoldSeconds = Within(value, MostSeconds, request.HoldSeconds);
            }
        }
        return request;
    }

    /// <summary>The NAME=VALUE fields of a line from its <paramref name="from"/>th part on; a part with no name is passed over.</summary>
    static IEnumerable<(string name, string value)> Fields(string[] parts, int from)
    {
        for (int i = from; i < parts.Length; i++)
        {
            int equals = parts[i].IndexOf('=');
            if (equals > 0) yield return (parts[i].Substring(0, equals).Trim(), parts[i].Substring(equals + 1).Trim());
        }
    }

    /// <summary>A whole number from 1 to <paramref name="most"/>, or <paramref name="otherwise"/> for anything else.</summary>
    static int Within(string value, int most, int otherwise) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number >= 1 && number <= most ? number : otherwise;

    /// <summary>The most cells a test picture's building may stand on along a side, so a new colony's map has clear ground for it.</summary>
    public const int MostCells = 40;

    /// <summary>The longest a pictures run may wait before a reading, or read for, in seconds.</summary>
    public const int MostSeconds = 120;

    /// <summary>The round trips a trip line asks for when it says none, or a number out of range: SB6's "a hundred times".</summary>
    public const int DefaultTrips = 100;

    /// <summary>The most round trips one line may ask for, as phobos-modkit's game_trips allows.</summary>
    public const int MostTrips = 1000;

    /// <summary>Whether a name matches a pattern with * for any letters, ignoring case ("PhobosRadio_*" matches "PhobosRadio_Station").</summary>
    public static bool Matches(string? name, string? pattern)
    {
        if (name == null || string.IsNullOrEmpty(pattern)) return false;
        return Match(name.ToLowerInvariant(), 0, pattern!.ToLowerInvariant(), 0);
    }

    static bool Match(string name, int n, string pattern, int p)
    {
        while (p < pattern.Length)
        {
            if (pattern[p] == '*')
            {
                for (int skip = n; skip <= name.Length; skip++)
                    if (Match(name, skip, pattern, p + 1)) return true;
                return false;
            }
            if (n >= name.Length || name[n] != pattern[p]) return false;
            n++;
            p++;
        }
        return n == name.Length;
    }

    /// <summary>Splits an <c>open</c> field into its class and, after a colon, its static method ("" when it names a class to make new).</summary>
    public static (string type, string method) SplitOpen(string open)
    {
        int colon = open.LastIndexOf(':');
        return colon <= 0 ? (open, "") : (open.Substring(0, colon), open.Substring(colon + 1));
    }
}

/// <summary>What a run is asked to do beyond its kind: the save to load and the screens to open (<see cref="GameRunRule.ReadRequest"/>).</summary>
public sealed class RunRequest
{
    /// <summary>The save to load, by its name without .rws; empty for none.</summary>
    public string Save = "";

    /// <summary>The screens to open, in order.</summary>
    public readonly List<RunScreen> Screens = new();

    /// <summary>The round trips to make, in order (Framework 0.732.0).</summary>
    public readonly List<RunTrip> Trips = new();

    /// <summary>The test pictures to hold, in order (Framework 0.1016.0).</summary>
    public readonly List<RunPicture> Pictures = new();

    /// <summary>Seconds a pictures run waits before each reading, so what came before has settled.</summary>
    public int SettleSeconds = 8;

    /// <summary>Seconds each reading of a pictures run lasts.</summary>
    public int HoldSeconds = 10;
}

/// <summary>One test picture a run holds (<see cref="GameRunRule.ReadRequest"/>), made by the tools and kept outside every mod.</summary>
public sealed class RunPicture
{
    /// <summary>The picture's name in the answers.</summary>
    public string Key = "";

    /// <summary>The folder that holds it, laid out as a mod's (Textures/...).</summary>
    public string Folder = "";

    /// <summary>Its path as a Def gives it, without Textures and the file's ending.</summary>
    public string Path = "";

    /// <summary>How many cells a side its building stands on.</summary>
    public int Cells = 16;
}

/// <summary>One line of round trips a run makes (<see cref="GameRunRule.ReadRequest"/>): every place of a kind, put away and brought back.</summary>
public sealed class RunTrip
{
    /// <summary>The line's key, which starts each print's place name ("cabins: ...").</summary>
    public string Key = "";

    /// <summary>The kind of place, as hosts register it with <c>RoomTrips</c>; * for any letters.</summary>
    public string Select = "";

    /// <summary>How many round trips of each place.</summary>
    public int Times = GameRunRule.DefaultTrips;
}

/// <summary>One screen a run opens and saves as a picture (<see cref="GameRunRule.ReadRequest"/> says what each field holds).</summary>
public sealed class RunScreen
{
    /// <summary>The picture's name, KEY.png.</summary>
    public string Key = "";

    /// <summary>What to select first; empty for nothing.</summary>
    public string Select = "";

    /// <summary>An inspect tab's class to open on what is selected.</summary>
    public string Tab = "";

    /// <summary>A main button's defName to open.</summary>
    public string MainTab = "";

    /// <summary>A window's class, or Class:Method.</summary>
    public string Open = "";

    /// <summary>A thing's defName, put down for its picture alone and taken away again; empty for none.</summary>
    public string Thing = "";

    /// <summary>How many of the thing's stages stand in the picture; null for a thing that is not built in stages.</summary>
    public int? Stage;
}
