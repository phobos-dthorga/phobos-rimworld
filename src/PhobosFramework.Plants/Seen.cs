using System.Collections.Generic;
using Phobos.Framework.Debug;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// The plants part's "seen in play" notes for testing (the core's own Seen is not open to another code file): a shell over D'thorga Framework's <see cref="SeenNotes"/>, which holds every rule a
/// note follows (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md). Behind the Framework's setting, off by default; each key is
/// tied to test rows by config/test-evidence.json, and tests/test_test_evidence.py holds the two to each other.
/// </summary>
static class Seen
{
    static readonly SeenNotes Notes = new("D'thorga Framework", FrameworkMod.ModVersion);

    /// <summary>Whether notes are being taken: check it before building a note's key at the call.</summary>
    public static bool On => Notes.On;

    /// <summary>Whether this note would be written now: check it before building a note's text or figures at the call.</summary>
    public static bool Wants(string key, Thing? on = null, string? variant = null) => Notes.Wants(key, on, variant);

    /// <summary>Notes a feature seen working, with the thing it was seen on, which case and its figures.</summary>
    public static void Note(string key, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null) => Notes.Note(key, on, what, variant, values);

    /// <summary>Whether this result would be written now: check it before building its text or figures at the call.</summary>
    public static bool WantsResult(string key, bool held, Thing? on = null, string? variant = null) => Notes.WantsResult(key, held, on, variant);

    /// <summary>Notes how something the code can check turned out; one that did not hold is written even after a good one.</summary>
    public static void Result(string key, bool held, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null) => Notes.Result(key, held, on, what, variant, values);
}
