using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// The run harness (the owner's GR1 of 6 Dec 2026, <c>docs/development/game-runs.md</c>): started with
/// <c>-dthorga-run=KIND:FOLDER</c>, the game loads, waits at the main menu until it has settled, does the kind's work, writes
/// FOLDER/run.json and closes itself. Started without the argument, nothing happens, so players never meet it.
/// </summary>
/// <remarks>
/// Kinds: <c>startup</c> (GR1, the start-up check), which only reaches the main menu and says so: the tools read the game's log for
/// what went wrong on the way, as only a full start shows; and <c>kit-pictures</c>, the UI kit's gallery pictures
/// (<see cref="KitPictures"/>, which still answers its own argument as well); and <c>screens</c> (GR3), which loads the save its
/// request names and saves a picture of each screen on its list (<see cref="RunScreens"/>; the request is FOLDER/request.txt,
/// <see cref="GameRunRule.ReadRequest"/>), writing FOLDER/screens.json with what was taken and what was passed over; and <c>colony</c>
/// (gate review item 4), which starts a new colony, runs it, saves it and loads it again (<see cref="RunColony"/>); and <c>round-trip</c>
/// (rooms that close, step 5), which loads the request's save and makes its trip lines' round trips (<see cref="RoundTrips"/>), writing
/// FOLDER/trips.jsonl, and screens.json to say whether the save loaded; and <c>pictures</c> (huge pictures, HM78 to HM81), which starts a
/// new colony and holds each of the request's test pictures in turn (<see cref="RunPictures"/>), writing FOLDER/pictures.jsonl. The tools (phobos-modkit's <c>game-runs</c>) start the
/// game with a data folder of its own, so a run never writes the player's saves, settings or mod list.
/// </remarks>
[StaticConstructorOnStartup]
public static class GameRuns
{
    /// <summary>The command-line argument that starts a run: KIND:FOLDER.</summary>
    public const string Argument = "dthorga-run";

    /// <summary>The file a run leaves in its folder, last, so the tools know it finished.</summary>
    public const string RunFile = "run.json";

    /// <summary>What the tools ask of a run beyond its kind: the save and the screens (<see cref="GameRunRule.ReadRequest"/>).</summary>
    public const string RequestFile = "request.txt";

    /// <summary>What a screens run took and passed over, written before run.json.</summary>
    public const string ScreensFile = "screens.json";

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Runs");

    /// <summary>
    /// Makes a round-trip run's trips and writes their prints to the folder (Framework 0.954.0, slice fh-s2.2): given at start-up by the part
    /// that has rooms that close (the vehicle part's <c>RunTrips.Take</c>), so the harness names none. Null with no such part: the run says so.
    /// </summary>
    public static Func<IEnumerable<RunTrip>, string, IEnumerator>? RoundTrips;

    /// <summary>
    /// Whether the game was started for one of the tools' runs (this harness, the kit's pictures or the setup wizard's), which want the
    /// main menu to themselves and must not count the player's news or wizard pages as seen.
    /// </summary>
    public static bool StartedForARun() =>
        GenCommandLine.TryGetCommandLineArg(Argument, out _)
        || GenCommandLine.TryGetCommandLineArg(KitPictures.Argument, out _)
        || GenCommandLine.TryGetCommandLineArg(Setup.SetupPictures.Argument, out _);

    static GameRuns()
    {
        if (!GenCommandLine.TryGetCommandLineArg(Argument, out string value) || value.NullOrEmpty()) return;
        if (!GameRunRule.TryParse(value, out string kind, out string folder))
        {
            Logger.Error("The run argument -" + Argument + "=" + value + " is not KIND:FOLDER, so no run starts.");
            return;
        }
        RunHost.Begin(Run(kind, folder));
    }

    static IEnumerator Run(string kind, string folder)
    {
        Directory.CreateDirectory(folder);
        File.Delete(Path.Combine(folder, RunFile));
        yield return KitPictures.SettleAtMainMenu();
        var found = new Dictionary<string, string>();
        switch (kind)
        {
            case "startup":
                break;
            case "colony":
                yield return RunColony.Run(found);
                break;
            case "kit-pictures":
                yield return KitPictures.Take(folder, closeAfter: false);
                break;
            case "screens":
                RunRequest request = GameRunRule.ReadRequest(File.Exists(Path.Combine(folder, RequestFile))
                    ? File.ReadAllLines(Path.Combine(folder, RequestFile)) : new string[0]);
                bool loaded = false;
                if (request.Save.Length > 0) yield return RunScreens.LoadSave(request.Save, ok => loaded = ok);
                found["loadedSave"] = loaded ? "true" : "false";
                var taken = new List<string>();
                var passed = new List<(string key, string why)>();
                if (loaded) yield return RunScreens.Take(request.Screens, folder, taken, passed);
                WriteScreens(folder, request.Save, loaded, taken, passed);
                break;
            case "round-trip":
                RunRequest trips = GameRunRule.ReadRequest(File.Exists(Path.Combine(folder, RequestFile))
                    ? File.ReadAllLines(Path.Combine(folder, RequestFile)) : new string[0]);
                bool opened = false;
                if (trips.Save.Length > 0) yield return RunScreens.LoadSave(trips.Save, ok => opened = ok);
                found["loadedSave"] = opened ? "true" : "false";
                if (opened && RoundTrips == null) Logger.Error("No part here makes round trips (the vehicle part does, with Vehicle Framework), so none was made.");
                else if (opened) yield return RoundTrips!(trips.Trips, folder);
                WriteScreens(folder, trips.Save, opened, new List<string>(), new List<(string key, string why)>());
                break;
            case "pictures":
                RunRequest held = GameRunRule.ReadRequest(File.Exists(Path.Combine(folder, RequestFile))
                    ? File.ReadAllLines(Path.Combine(folder, RequestFile)) : new string[0]);
                yield return RunPictures.Run(held, folder, found);
                break;
            default:
                Logger.Error("No run of kind \"" + kind + "\" is known; the game closes without doing one.");
                found["unknownKind"] = GameRunRule.Quote(kind);
                break;
        }
        Write(folder, kind, found);
        Logger.Info("The " + kind + " run is done and written to " + folder + "; the game closes now.");
        Root.Shutdown();
    }

    /// <summary>screens.json: the save, whether it loaded, the screens taken and those passed over with why.</summary>
    static void WriteScreens(string folder, string save, bool loaded, List<string> taken, List<(string key, string why)> passed)
    {
        IEnumerable<string> passedOnes = passed.Select(p => "{\"key\": " + GameRunRule.Quote(p.key) + ", \"why\": " + GameRunRule.Quote(p.why) + "}");
        var lines = new List<string>
        {
            "  \"save\": " + GameRunRule.Quote(save),
            "  \"loaded\": " + (loaded ? "true" : "false"),
            "  \"taken\": " + GameRunRule.List(taken),
            "  \"passed\": [" + string.Join(", ", passedOnes) + "]",
        };
        File.WriteAllText(Path.Combine(folder, ScreensFile), "{\n" + string.Join(",\n", lines) + "\n}\n");
    }

    /// <summary>run.json: which run, when it finished, at which builds and with which mods, as the game loaded them.</summary>
    static void Write(string folder, string kind, Dictionary<string, string> found)
    {
        IEnumerable<string> mods = LoadedModManager.RunningModsListForReading.Select(m => m.PackageIdPlayerFacing);
        var lines = new List<string>
        {
            "  \"kind\": " + GameRunRule.Quote(kind),
            "  \"finished\": " + GameRunRule.Quote(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")),
            "  \"reachedMainMenu\": true",
            "  \"game\": " + GameRunRule.Quote(VersionControl.CurrentVersionStringWithRev),
            "  \"framework\": " + GameRunRule.Quote(BuiltVersionRule.Of(typeof(GameRuns).Assembly)),
            "  \"mods\": " + GameRunRule.List(mods),
        };
        lines.AddRange(found.Select(pair => "  " + GameRunRule.Quote(pair.Key) + ": " + pair.Value));
        File.WriteAllText(Path.Combine(folder, RunFile), "{\n" + string.Join(",\n", lines) + "\n}\n");
    }
}
