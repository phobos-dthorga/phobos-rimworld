using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// "Seen in play" notes for testing (Framework 0.118.0; owner, 17 Nov 2026: tests the owner sees pass rarely reach the test list).
/// With the setting on, the first time each feature is seen working in a session, one line goes to a file beside the colony mood file
/// and one to the log. phobos-modkit's test-pass tool reads the file, and D'thorga Companion's Tests page shows the rows it flags as
/// "seen working, awaiting the owner's word": a line proves the code ran without error, never that the result looked right, so only the
/// owner's verdict passes a row. Off by default: one boolean is read and nothing else happens. Never saved with a game.
/// Framework 0.138.0 (docs/development/seen-in-play-checks.md): a note says what it was seen on, which case and its figures, is new
/// once a session per key, case and thing (a few keys only for the first ten things of a case, Framework 0.863.0), and with dev mode and the second setting on, a message says when a listed test happened.
/// Framework 0.877.0 (docs/development/accepting-tests.md, TA5): a result that did not hold is written too, even after a good one, so
/// "no fault noted" means something; our own errors and each session's start are noted by <see cref="OwnErrors"/>.
/// Framework 0.960.0 (the owner's answer to card seen-log-lines, 29 Dec 2026: "One log line for each key and case, each start"): the
/// file keeps every note, and the log one line for each key and case a session, since the test list reads the file and never the log.
/// </summary>
public static class SeenInPlay
{
    public const string FileName = "SeenInPlay.jsonl";

    /// <summary>The file the notes go to, in the game's own data folder beside the colony mood file.</summary>
    public static string OutputPath => Path.Combine(GenFilePaths.SaveDataFolderPath, Mood.ColonyMoodFile.FolderName, FileName);

    /// <summary>Read without a lock (Framework 0.442.1): code that runs every tick asks <see cref="Wants"/>, hundreds of times a second in a large
    /// colony, and nearly always about something already seen.</summary>
    static readonly ConcurrentDictionary<(string Key, string Variant, int Thing), bool> seenThisSession = new();
    /// <summary>How many things each case of a sampled key was noted on this session (Framework 0.863.0; <see cref="SeenSampleRule"/>).</summary>
    static readonly ConcurrentDictionary<(string Key, string Variant), int> sampledThisSession = new();
    /// <summary>What went wrong this session (Framework 0.877.0), apart from what was seen working: a good first result never hides a bad second.</summary>
    static readonly ConcurrentDictionary<(string Key, string Variant, int Thing), bool> failedThisSession = new();
    /// <summary>The keys and cases the log has had a line for this session (Framework 0.960.0): the file takes every note, the log the first of
    /// each. About 1,450 notes in the ten minutes after a load were each a log line, against the 400 Info lines the log allows a mod in that
    /// time, so hundreds were held back and other lines of ours with them.</summary>
    static readonly ConcurrentDictionary<(string Key, string Variant), bool> loggedThisSession = new();
    static readonly HashSet<string> rowsSaidThisSession = new();
    static readonly object gate = new();
    static bool failureLogged;
    static List<TestRowsRule.Entry>? testRows;

    /// <summary>Whether notes are being taken (the setting).</summary>
    public static bool On => FrameworkMod.Settings.noteSeenInPlay;

    /// <summary>One frame in this many is a frame a screen may work a result out on (authored: a few times a second at most).</summary>
    const int ScreenFrames = 15;

    /// <summary>
    /// For a screen that must work something out before it can ask whether a result is wanted (<see cref="WantsResult"/> needs to know
    /// whether it held first): whether notes are being taken and this is one of the frames to do that work on (Framework 0.959.0). A
    /// screen is drawn every frame, and three of ours did that work at every one of them while notes were taken. What a screen shows
    /// stands for many frames, so nothing it would have noted is missed.
    /// </summary>
    public static bool OnThisFrame => FrameworkMod.Settings.noteSeenInPlay && RealTime.frameCount % ScreenFrames == 0;

    /// <summary>
    /// Whether a note would be written now: the setting is on and this key, case and thing have not been seen this session (Framework
    /// 0.138.1). Makes nothing, so a call site can ask it before putting a note's text together; tests/test_seen_note_cost.py holds every
    /// note that builds text to it or to <see cref="On"/>.
    /// </summary>
    public static bool Wants(string key, string? variant = null, Thing? on = null)
    {
        if (!FrameworkMod.Settings.noteSeenInPlay || SampledEnough(key, variant)) return false;
        return !seenThisSession.ContainsKey(SeenLineRule.Identity(key, variant, on?.thingIDNumber));
    }

    /// <summary>Whether a result would be written now (Framework 0.877.0): one that held as <see cref="Wants"/> says, one that did not hold once a
    /// session for each key, case and thing, whatever was seen before and however many of a sampled key were noted.</summary>
    public static bool WantsResult(string key, bool held, string? variant = null, Thing? on = null) => held
        ? Wants(key, variant, on)
        : FrameworkMod.Settings.noteSeenInPlay && !failedThisSession.ContainsKey(SeenLineRule.Identity(key, variant, on?.thingIDNumber));

    /// <summary>Whether this session has noted all it needs of a sampled key's case. Never asked of a result that did not hold
    /// (<see cref="WantsResult"/>), which is always written.</summary>
    static bool SampledEnough(string key, string? variant) => SeenSampleRule.Sampled(key)
        && sampledThisSession.TryGetValue((key, variant ?? ""), out int noted) && SeenSampleRule.Enough(noted);

    /// <summary>
    /// Notes that a feature was seen working, once a session per key, case and thing. <paramref name="key"/> is stable and dotted
    /// ("vehicles.field-refit"); the test list's map (config/test-evidence.json in the repository) ties keys to test rows.
    /// <paramref name="detail"/> says what it was seen on, in a few words; <paramref name="on"/> is the thing itself, written as its ID and
    /// kind; <paramref name="variant"/> is which case of the feature (a stage's label); <paramref name="values"/> are its figures.
    /// </summary>
    public static void Note(string mod, string version, string key, string? detail = null, Thing? on = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null, bool failed = false)
    {
        if (!FrameworkMod.Settings.noteSeenInPlay || !failed && SampledEnough(key, variant)) return;
        if (!(failed ? failedThisSession : seenThisSession).TryAdd(SeenLineRule.Identity(key, variant, on?.thingIDNumber), true)) return;
        if (!failed && SeenSampleRule.Sampled(key)) sampledThisSession.AddOrUpdate((key, variant ?? ""), 1, (_, noted) => noted + 1);
        // Built only for a sighting that is new: a thing's ID is text the game puts together each time it is asked.
        // The log gets the first note of each key and case a session; a result that did not hold is a fault, and always gets its line.
        bool toLog = failed || loggedThisSession.TryAdd((key, variant ?? ""), true);
        if (toLog && !failed && loggedThisSession.Count == 1)
            FrameworkMod.Logger.Info("Seen-in-play notes: the log has one line for each kind of note, and " + OutputPath + " has every note.");
        Write(mod, version, key, detail, on?.ThingID, on?.def?.defName, variant, values, failed, toLog: toLog);
        if (!failed) SayTestRow(key, variant, detail, on);
    }

    /// <summary>Writes one line to the file, whatever was written before: the caller has asked whether it is wanted. The log gets its
    /// line too unless <paramref name="toLog"/> says not: <see cref="Note"/> gives the log only the first note of each key and case a
    /// session, and every result that did not hold (that a fault always gets its line is the agent's choice, for the owner to revise).
    /// A caller that writes here itself (our own errors, a session's start) writes few lines, and each goes to the log.</summary>
    internal static void Write(string mod, string version, string key, string? detail, string? onId = null, string? kind = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null, bool failed = false, IReadOnlyList<string>? through = null, bool toLog = true)
    {
        string line = SeenLineRule.Line(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), key, mod, version, detail,
            onId, kind, variant, values, failed, through);
        if (toLog)
            FrameworkMod.Logger.Info((failed ? "seen going wrong: " : "seen in play: ") + key + (string.IsNullOrEmpty(variant) ? "" : " [" + variant + "]")
                + (string.IsNullOrEmpty(detail) ? "" : " (" + detail + ")") + ", " + mod + " " + version);
        try
        {
            string path = OutputPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            lock (gate) File.AppendAllText(path, line + "\n", new System.Text.UTF8Encoding(false));
        }
        catch (Exception problem)
        {
            if (!failureLogged)
            {
                failureLogged = true;
                FrameworkMod.Logger.Warn("The seen-in-play notes could not be written (" + problem.Message + "). Nothing else is affected. "
                    + "This is said once a session.");
            }
        }
    }

    /// <summary>
    /// The test-moment message (Framework 0.138.0, E8): with dev mode and its setting on, the first time a session sees a note standing for
    /// a row still waiting for the owner, a message says which. Dev mode only, as it names a test row. The rows come from the installed
    /// mod's TestRows.tsv, written by scripts/deploy.py; without it nothing is said.
    /// </summary>
    static void SayTestRow(string key, string? variant, string? detail, Thing? on)
    {
        if (!FrameworkMod.Settings.sayWhenTestHappens || !Prefs.DevMode || !UnityData.IsInMainThread) return;
        foreach (TestRowsRule.Entry row in TestRows())
        {
            if (!row.Matches(key, variant, detail)) continue;
            lock (gate)
            {
                if (!rowsSaidThisSession.Add(row.Row)) continue;
            }
            string text = "PhobosFramework_SeenTestRow".Translate(row.Row.Named("ROW"), row.Title.Named("TITLE"), (detail ?? key).Named("DETAIL"));
            Messages.Message(text, on is { Spawned: true } ? new LookTargets(on) : LookTargets.Invalid, MessageTypeDefOf.SilentInput, historical: false);
        }
    }

    /// <summary>The rows from the installed mod's TestRows.tsv, read once; none when it is missing or unreadable.</summary>
    static List<TestRowsRule.Entry> TestRows()
    {
        if (testRows != null) return testRows;
        var found = new List<TestRowsRule.Entry>();
        try
        {
            string? root = FrameworkMod.Instance?.Content?.RootDir;
            string path = root == null ? "" : Path.Combine(root, TestRowsRule.FileName);
            if (path.Length > 0 && File.Exists(path)) found = TestRowsRule.Parse(File.ReadAllLines(path));
        }
        catch (Exception problem)
        {
            FrameworkMod.Logger.Warn("The test rows could not be read (" + problem.Message + "); no test-moment messages this session.");
        }
        return testRows = found;
    }
}
